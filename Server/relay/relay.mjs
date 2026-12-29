import { randomBytes } from 'node:crypto';
import { createServer } from 'node:http';
import { isIP } from 'node:net';
import { WebSocket, WebSocketServer } from 'ws';

// Ative apenas no serviço público Free do Render, onde toda entrada passa pelo proxy.
const trustRenderProxy = process.env.TRUST_RENDER_PROXY === '1' && process.env.RENDER === 'true';

const maxRooms = 64;
const maxGuests = 15;
const maxPayload = 32772;
const maxTotalConnections = Math.max(32, Number(process.env.MAX_TOTAL_CONNECTIONS) || 512);
const maxConnectionsPerIp = Math.max(4, Number(process.env.MAX_CONNECTIONS_PER_IP) || 32);
const maxHostedRoomsPerIp = 4;
const maxRoomsRequestsPerIpPerMinute = 30;
const maxUpgradesPerIpPerMinute = Math.max(10, Number(process.env.MAX_UPGRADES_PER_IP_PER_MINUTE) || 120);
const metaWindowMs = 10000;
const metaMaxPerWindow = 10;
const claimWindowMs = 10000;
const claimMaxPerWindow = 6;
const migrateMs = 12000;
const ticketWaitMs = 8000;
const heartbeatMs = 12000;
// O host anuncia a cada 12 s. Dois intervalos mantêm tolerância para
// congelamento transitório sem deixar sala fantasma por muito tempo em /rooms.
const listingLeaseMs = 24000;

const rooms = new Map();
const tickets = new Map();
const ipConnections = new Map();
const ipUpgrades = new Map();
const websocket = new WebSocketServer({ noServer: true, maxPayload });

function log(level, event, fields = {}) {
    const entry = { ts: new Date().toISOString(), level, event, ...fields };
    const line = JSON.stringify(entry);
    if (level === 'error') console.error(line);
    else if (level === 'warn') console.warn(line);
    else console.log(line);
}

function cleanText(value, limit, fallback) {
    if (typeof value !== 'string') return fallback;
    const trimmed = value.replace(/[\r\n\t\0]/g, ' ').trim().slice(0, limit);
    return trimmed.length > 0 ? trimmed : fallback;
}

function clientIp(request) {
    const forwarded = trustRenderProxy ? request.headers['cf-connecting-ip'] : undefined;
    if (typeof forwarded === 'string' && isIP(forwarded))
        return forwarded;
    return request.socket.remoteAddress || 'unknown';
}

const maxRateEntries = 8192;

function hitRateLimit(map, key, windowMs, limit, now = Date.now()) {
    // Token bucket (burst = limit, refill = limit/windowMs): sem burst 2x na virada da janela fixa.
    let entry = map.get(key);
    if (!entry) {
        if (map.size >= maxRateEntries) {
            const oldest = map.keys().next().value;
            if (oldest !== undefined) map.delete(oldest);
        }
        entry = { tokens: limit, updated: now, windowMs };
        map.set(key, entry);
    }
    const elapsed = Math.max(0, now - entry.updated);
    entry.tokens = Math.min(limit, entry.tokens + elapsed * (limit / windowMs));
    entry.updated = now;
    entry.windowMs = windowMs;
    if (entry.tokens >= 1) {
        entry.tokens -= 1;
        return false;
    }
    return true;
}

function hostedRoomsForIp(ip) {
    // O mapa rooms só guarda salas vivas ou em migração; fechadas já são removidas.
    let count = 0;
    for (const room of rooms.values())
        if (room.hostIp === ip) count += 1;
    return count;
}

function consumeDataPlaneRate(source, bytes, now = Date.now()) {
    // Folgado vs. tráfego legítimo: frames de até 32768B, <=40 comandos/s guest->host
    // e estado do anfitrião na cadência do TickHost (~32KB máx.). Burst alto absorve rajadas;
    // excesso sustentado esgota o bucket e o chamador fecha o par.
    if (source._dpMsgTokens === undefined) {
        source._dpMsgTokens = 600;
        source._dpMsgAt = now;
        source._dpByteTokens = 8 * 1024 * 1024;
        source._dpByteAt = now;
    }
    const msgElapsed = Math.max(0, now - source._dpMsgAt) / 1000;
    source._dpMsgTokens = Math.min(600, source._dpMsgTokens + msgElapsed * 300);
    source._dpMsgAt = now;
    const byteElapsed = Math.max(0, now - source._dpByteAt) / 1000;
    source._dpByteTokens = Math.min(8 * 1024 * 1024, source._dpByteTokens + byteElapsed * 4 * 1024 * 1024);
    source._dpByteAt = now;
    if (source._dpMsgTokens < 1 || source._dpByteTokens < bytes)
        return false;
    source._dpMsgTokens -= 1;
    source._dpByteTokens -= bytes;
    return true;
}

function trackIpConnection(ip) {
    const count = (ipConnections.get(ip) || 0) + 1;
    ipConnections.set(ip, count);
    return count;
}

function untrackIpConnection(ip) {
    const count = (ipConnections.get(ip) || 0) - 1;
    if (count <= 0) ipConnections.delete(ip);
    else ipConnections.set(ip, count);
}

function publicRoomsPayload() {
    const list = [];
    const now=performance.now();
    for (const [code, room] of rooms) {
        if (!room.isPublic || room.migrating || room.host.readyState !== WebSocket.OPEN || room.guests.size >= maxGuests ||
            !Number.isFinite(room.lastMetaAt)||now-room.lastMetaAt>=listingLeaseMs)
            continue;
        list.push({
            code,
            name: room.name,
            host: room.hostName,
            players: Math.max(1, room.players || (1 + room.guests.size)),
            maxPlayers: room.maxPlayers || (maxGuests + 1),
            locked: room.hasPassword === true,
            protocol: room.protocol || 0,
            mode: room.mode || 0
        });
    }
    return JSON.stringify({ rooms: list });
}

const server = createServer((request, response) => {
    try {
        if (request.method === 'GET' && request.url === '/health') {
            response.writeHead(200, { 'content-type': 'text/plain' });
            response.end('Costa Livre 2 relay\n');
            return;
        }
        if (request.method === 'GET' && request.url === '/rooms') {
            if (hitRateLimit(ipUpgrades, 'rooms:' + clientIp(request), 60000, maxRoomsRequestsPerIpPerMinute)) {
                response.writeHead(429, { 'content-type': 'text/plain' });
                response.end('Too Many Requests\n');
                return;
            }
            response.writeHead(200, {
                'content-type': 'application/json; charset=utf-8',
                'cache-control': 'no-store'
            });
            response.end(publicRoomsPayload());
            return;
        }
        response.writeHead(404, { 'content-type': 'text/plain' });
        response.end('Not found\n');
    } catch (err) {
        log('error', 'http_request_error', { message: err?.message, url: request.url });
        try { response.destroy(); } catch { /* ignore */ }
    }
});

server.requestTimeout = 10000;
server.headersTimeout = 10000;
server.keepAliveTimeout = 5000;
server.maxHeadersCount = 40;
server.maxConnections = maxTotalConnections + 128;

server.on('clientError', (err, socket) => {
    log('warn', 'http_client_error', { message: err?.message });
    try { socket.destroy(); } catch { /* ignore */ }
});

function reject(socket, status, reason) {
    try {
        const extra = reason ? 'X-Costa-Reason: ' + reason + '\r\n' : '';
        socket.end('HTTP/1.1 ' + status + '\r\nConnection: close\r\n' + extra + 'Content-Length: 0\r\n\r\n', () => {
            try { socket.destroy(); } catch { /* ignore */ }
        });
    } catch {
        try { socket.destroy(); } catch { /* ignore */ }
    }
}

function safeTerminate(ws) {
    try { ws.terminate(); } catch { /* ignore */ }
}

function safeClose(ws, code, reason) {
    try { ws.close(code, reason); } catch { safeTerminate(ws); }
}

function attachHostHandlers(code, room, host, ip) {
    room.host = host;
    room.hostIp = ip;
    room.migrating = false;
    if (room.migrateTimer) {
        clearTimeout(room.migrateTimer);
        room.migrateTimer = null;
    }
    host._metaWindowStart = Date.now();
    host._metaCount = 0;

    host.on('message', (data, binary) => {
        // Metadados atrasados de um controle substituído nunca reabrem a sala.
        if (room.host !== host || room.migrating) return;
        if (binary || data.length > 512) {
            log('warn', 'host_bad_message', { code, ip, binary, size: data.length });
            safeTerminate(host);
            return;
        }
        const text = data.toString('utf8');
        if (text === 'close') {
            room.closingVoluntarily = true;
            room.isPublic = false;
            room.lastMetaAt = -Infinity;
            safeClose(host, 1000, 'room closed');
            return;
        }
        if (!text.startsWith('meta ')) {
            const loggedAt = Date.now();
            if (!host._invalidControlLoggedAt || loggedAt - host._invalidControlLoggedAt >= 10000) {
                host._invalidControlLoggedAt = loggedAt;
                log('warn', 'host_invalid_control', { code, ip });
            }
            return;
        }
        const now = Date.now();
        if (now - (host._metaWindowStart || 0) >= metaWindowMs) {
            host._metaWindowStart = now;
            host._metaCount = 0;
        }
        host._metaCount = (host._metaCount || 0) + 1;
        if (host._metaCount > metaMaxPerWindow) {
            // Dropa só a atualização (log apenas no primeiro excesso da janela); nunca derruba a sala.
            if (host._metaCount === metaMaxPerWindow + 1)
                log('warn', 'host_meta_rate_limited', { code, ip, count: host._metaCount });
            return;
        }
        try {
            const meta = JSON.parse(text.slice(5));
            room.name = cleanText(meta.name, 32, 'Santa Luz');
            room.hostName = cleanText(meta.host, 20, 'Jogador');
            room.isPublic = meta.public === true;
            room.hasPassword = meta.locked === true;
            // Anúncios legados continuam visíveis; zero não participa da busca rápida.
            room.protocol = Number.isSafeInteger(meta.protocol) && meta.protocol > 0 && meta.protocol <= 2147483647
                ? meta.protocol : 0;
            room.mode = Number.isInteger(meta.mode) && meta.mode >= 1 && meta.mode <= 3 ? meta.mode : 0;
            const reported = Number(meta.players);
            if (Number.isInteger(reported) && reported >= 1 && reported <= maxGuests + 1)
                room.players = reported;
            const cap = Number(meta.maxPlayers);
            if (Number.isInteger(cap) && cap >= 2 && cap <= maxGuests + 1)
                room.maxPlayers = cap;
            // Só uma atualização válida do controle vigente renova o lease.
            // A descoberta expira, não o código ou o transporte em andamento.
            room.lastMetaAt=performance.now();
        } catch {
            log('warn', 'host_meta_invalid_json', { code, ip });
        }
    });

    const cleanupHost = (closeCode, closeReason) => {
        if (room.host !== host) return;
        const reasonText = Buffer.isBuffer(closeReason) ? closeReason.toString('utf8') : String(closeReason || '');
        const voluntary = room.closingVoluntarily === true || (closeCode === 1000 && reasonText === 'room closed');
        // A conexão ainda à espera de um peer não é uma sessão que possa migrar.
        // Fechamento voluntário encerra a sala imediatamente sem migração fantasma.
        const hadGuests = !voluntary && room.migTokens.size > 0;
        // Retém os tokens de migração: os closes dos guests abaixo não podem apagá-los.
        const retainedMigTokens = room.migTokens;
        // Marcar antes de terminar pares: os callbacks de close são livres
        // para chegar imediatamente. Não perca os tokens de migração.
        room.migrating = hadGuests;
        room.isPublic = false;
        room.lastMetaAt = -Infinity;
        for (const guest of room.guests) safeTerminate(guest);
        room.guests.clear();
        if (hadGuests) {
            room.migTokens = retainedMigTokens || new Set();
            room.migrateTimer = setTimeout(() => {
                if (room.migrating) {
                    if (room.migTokens) room.migTokens.clear();
                    rooms.delete(code);
                    log('info', 'room_migration_expired', { code });
                }
            }, migrateMs);
            log('info', 'room_migrating', { code, migrateMs });
        } else {
            if (room.migTokens) room.migTokens.clear();
            rooms.delete(code);
            log('info', voluntary ? 'room_closed_voluntary' : 'room_closed', { code });
        }
    };
    host.on('close', cleanupHost);

    if (host.readyState !== WebSocket.OPEN) {
        cleanupHost();
        return;
    }
    try {
        host.send('room ' + code);
    } catch {
        safeTerminate(host);
        cleanupHost();
        return;
    }
    log('info', 'room_ready', { code, ip, guests: room.guests.size, migrating: false });
}

function createRoom(host, ip) {
    let code;
    do {
        code = randomBytes(5).toString('hex').toUpperCase();
    } while (rooms.has(code));
    const room = {
        host,
        hostIp: ip,
        guests: new Set(),
        migTokens: new Set(),
        name: 'Santa Luz',
        hostName: 'Jogador',
        isPublic: false,
        hasPassword: false,
        players: 1,
        maxPlayers: 12,
        migrating: false,
        lastMetaAt: -Infinity,
        migrateTimer: null
    };
    rooms.set(code, room);
    log('info', 'room_created', { code, ip, rooms: rooms.size });
    attachHostHandlers(code, room, host, ip);
}

function claimRoom(code, newHost, ip, token) {
    const room = rooms.get(code);
    if (!room || !room.migrating || !token || !room.migTokens || !room.migTokens.has(token)) {
        log('warn', 'claim_rejected', { code, ip, exists: !!room, migrating: !!room?.migrating, hasToken: !!token });
        safeTerminate(newHost);
        return;
    }
    room.migTokens.delete(token);
    room.migTokens.clear();
    // Claim não contém metadados do novo host. O anúncio anterior não é
    // prova de consentimento para anunciar a sala promovida.
    room.isPublic = false;
    room.hasPassword = false;
    room.name = 'Santa Luz';
    room.hostName = 'Jogador';
    room.players = 1;
    room.maxPlayers = 12;
    room.lastMetaAt=-Infinity;
    room.protocol = 0;
    room.mode = 0;
    log('info', 'room_claimed', { code, ip });
    attachHostHandlers(code, room, newHost, ip);
}

function addGuest(room, guest, ip) {
    const ticket = randomBytes(16).toString('hex');
    const token = randomBytes(16).toString('hex');
    if (!room.migTokens) room.migTokens = new Set();
    // O token é anunciado cedo para manter o protocolo do cliente, mas
    // só se torna utilizável depois de parear o transporte com o anfitrião.
    guest._migToken = token;
    room.guests.add(guest);
    const waiting = setTimeout(() => {
        tickets.delete(ticket);
        room.guests.delete(guest);
        log('warn', 'ticket_timeout', { ip });
        safeTerminate(guest);
    }, ticketWaitMs);
    tickets.set(ticket, { guest, waiting, ip, room, host: room.host });
    guest.on('message', rejectEarlyData);
    guest.on('close', () => {
        tickets.delete(ticket);
        room.guests.delete(guest);
        clearTimeout(waiting);
        // Só apaga o token em saída voluntária com anfitrião vivo; em migração ele é retido para o Claim.
        if (!room.migrating && room.host && guest._migToken && room.migTokens)
            room.migTokens.delete(guest._migToken);
    });
    log('info', 'guest_waiting', { ip, guests: room.guests.size });
    try {
        guest.send('mig ' + token);
    } catch (err) {
        log('warn', 'mig_notify_failed', { ip, message: err?.message });
        safeTerminate(guest);
        return;
    }
    try {
        room.host.send('peer ' + ticket);
    } catch (err) {
        log('warn', 'peer_notify_failed', { ip, message: err?.message });
        safeTerminate(guest);
    }
}

function rejectEarlyData() {
    safeTerminate(this);
}

function pair(ticket, hostPeer, ip) {
    const entry = tickets.get(ticket);
    if (!entry) {
        log('warn', 'pair_missing_ticket', { ip });
        safeTerminate(hostPeer);
        return;
    }
    const { guest, waiting, room, host } = entry;
    tickets.delete(ticket);
    clearTimeout(waiting);
    if (room.migrating || room.host !== host || host.readyState !== WebSocket.OPEN ||
        guest.readyState !== WebSocket.OPEN) {
        safeTerminate(guest);
        safeTerminate(hostPeer);
        return;
    }
    guest.off('message', rejectEarlyData);
    room.migTokens.add(guest._migToken);

    let closed = false;
    const closeBoth = () => {
        if (closed) return;
        closed = true;
        safeTerminate(guest);
        safeTerminate(hostPeer);
    };

    const forward = (source, destination, direction) => {
        source.on('message', (data, binary) => {
            if (!binary || destination.readyState !== WebSocket.OPEN || destination.bufferedAmount > 256 * 1024) {
                log('warn', 'forward_drop', { direction, binary, ready: destination.readyState, buffered: destination.bufferedAmount });
                closeBoth();
                return;
            }
            if (!consumeDataPlaneRate(source, data.length || 0)) {
                log('warn', 'forward_rate_limited', { direction });
                closeBoth();
                return;
            }
            try {
                destination.send(data, { binary: true });
            } catch {
                closeBoth();
            }
        });
        source.on('close', closeBoth);
        source.on('error', closeBoth);
    };
    forward(guest, hostPeer, 'guest->host');
    forward(hostPeer, guest, 'host->guest');
    log('info', 'peer_paired', { ip });
}

server.on('upgrade', (request, socket, head) => {
    socket.on('error', () => {
        try { socket.destroy(); } catch { /* ignore */ }
    });
    if (shuttingDown) {
        reject(socket, '503 Service Unavailable');
        return;
    }
    try {
        socket.setTimeout(5000, () => {
            try { socket.destroy(); } catch { /* ignore */ }
        });
    } catch { /* ignore */ }
    const ip = clientIp(request);
    const now = Date.now();
    if (websocket.clients.size >= maxTotalConnections) {
        log('warn', 'upgrade_rejected_total_limit', { ip, total: websocket.clients.size });
        reject(socket, '503 Service Unavailable');
        return;
    }
    const ipCount = ipConnections.get(ip) || 0;
    if (ipCount >= maxConnectionsPerIp) {
        log('warn', 'upgrade_rejected_ip_limit', { ip, ipCount });
        reject(socket, '429 Too Many Requests');
        return;
    }
    if (hitRateLimit(ipUpgrades, ip, 60000, maxUpgradesPerIpPerMinute, now)) {
        log('warn', 'upgrade_rate_limited', { ip });
        reject(socket, '429 Too Many Requests');
        return;
    }

    const path = request.url || '';
    let handle;
    let kind = 'unknown';
    if (path === '/host') {
        if (rooms.size >= maxRooms) {
            log('warn', 'host_rejected_rooms_full', { ip, rooms: rooms.size });
            reject(socket, '503 Service Unavailable');
            return;
        }
        const hosted = hostedRoomsForIp(ip);
        if (hosted >= maxHostedRoomsPerIp) {
            log('warn', 'host_rejected_ip_room_quota', { ip, rooms: rooms.size, hosted });
            reject(socket, '503 Service Unavailable');
            return;
        }
        kind = 'host';
        handle = (connection) => createRoom(connection, ip);
    } else {
        const claim = /^\/claim\/([A-F0-9]{10})\/([a-f0-9]{32})$/.exec(path);
        const join = /^\/join\/([A-F0-9]{10})$/.exec(path);
        const peer = /^\/peer\/([a-f0-9]{32})$/.exec(path);
        const claimTarget = claim && rooms.get(claim[1]);
        const room = join && rooms.get(join[1]);
        if (claim) {
            kind = 'claim';
            if (hitRateLimit(ipUpgrades, 'claim:' + ip, claimWindowMs, claimMaxPerWindow, now)) {
                log('warn', 'claim_rate_limited', { ip, code: claim[1] });
                reject(socket, '429 Too Many Requests');
                return;
            }
            if (claimTarget && claimTarget.migrating) {
                if (claimTarget.hostIp !== ip && hostedRoomsForIp(ip) >= maxHostedRoomsPerIp) {
                    log('warn', 'claim_rejected_ip_room_quota', { ip, code: claim[1] });
                    reject(socket, '503 Service Unavailable');
                    return;
                }
                handle = (newHost) => claimRoom(claim[1], newHost, ip, claim[2]);
            }
        } else if (join) {
            kind = 'join';
            if (!room || room.closingVoluntarily || room.host.readyState !== WebSocket.OPEN) {
                reject(socket, '404 Not Found', 'closed');
                return;
            }
            if (room.migrating) {
                reject(socket, '409 Conflict', 'migrating');
                return;
            }
            if (room.guests.size >= maxGuests) {
                reject(socket, '409 Conflict', 'full');
                return;
            }
            handle = (guest) => addGuest(room, guest, ip);
        } else if (peer) {
            kind = 'peer';
            if (tickets.has(peer[1]))
                handle = (hostPeer) => pair(peer[1], hostPeer, ip);
        }
    }

    if (!handle) {
        reject(socket, '404 Not Found');
        return;
    }

    websocket.handleUpgrade(request, socket, head, (connection) => {
        try { socket.setTimeout(0); } catch { /* ignore */ }
        connection._ip = ip;
        connection.alive = true;
        trackIpConnection(ip);
        let cleaned = false;
        const cleanup = () => {
            if (cleaned) return;
            cleaned = true;
            untrackIpConnection(ip);
        };
        connection.on('error', (err) => {
            log('warn', 'ws_error', { ip, kind, message: err?.message });
            safeTerminate(connection);
        });
        connection.on('pong', () => { connection.alive = true; });
        connection.on('close', cleanup);
        log('info', 'ws_upgrade', { ip, kind });
        try {
            handle(connection);
        } catch (err) {
            log('error', 'upgrade_handler_error', { ip, kind, message: err?.message });
            cleanup();
            safeTerminate(connection);
        }
    });
});

const heartbeat = setInterval(() => {
    for (const connection of websocket.clients) {
        if (!connection.alive) {
            log('warn', 'heartbeat_timeout', { ip: connection._ip });
            safeTerminate(connection);
            continue;
        }
        connection.alive = false;
        try { connection.ping(); } catch { safeTerminate(connection); }
    }

    // prune stale per-IP rate windows to avoid unbounded growth
    const now = Date.now();
    for (const [ip, entry] of ipUpgrades) {
        if (now - entry.updated >= (entry.windowMs || 60000)) ipUpgrades.delete(ip);
    }
}, heartbeatMs);
heartbeat.unref();

let shuttingDown = false;
let listening = false;
function shutdown(signal) {
    if (shuttingDown) return;
    shuttingDown = true;
    log('info', 'shutdown_start', { signal, rooms: rooms.size, clients: websocket.clients.size });
    try { clearInterval(heartbeat); } catch { /* ignore */ }
    for (const room of rooms.values()) {
        if (room.migrateTimer) {
            clearTimeout(room.migrateTimer);
            room.migrateTimer = null;
        }
    }
    for (const [, ticket] of tickets) {
        try { clearTimeout(ticket.waiting); } catch { /* ignore */ }
    }
    tickets.clear();

    for (const client of websocket.clients) {
        try { safeClose(client, 1001, 'shutdown'); } catch { /* ignore */ }
    }
    setTimeout(() => {
        for (const client of websocket.clients) safeTerminate(client);
    }, 2000).unref();

    server.close((err) => {
        if (err) log('error', 'shutdown_server_close_error', { message: err.message });
        log('info', 'shutdown_complete', { signal });
        process.exit(err ? 1 : 0);
    });

    setTimeout(() => {
        log('warn', 'shutdown_forced_exit', { signal });
        process.exit(1);
    }, 10000).unref();
}

process.on('SIGTERM', () => shutdown('SIGTERM'));
process.on('SIGINT', () => shutdown('SIGINT'));
process.on('uncaughtException', (err) => {
    log('error', 'uncaught_exception', { message: err?.message, stack: err?.stack });
    if (!listening) process.exit(1);
});
process.on('unhandledRejection', (reason) => {
    log('error', 'unhandled_rejection', { message: reason?.message || String(reason) });
});

const port = Number(process.env.PORT || 8080);
if (!Number.isInteger(port) || port < 1 || port > 65535) {
    log('error', 'invalid_port', { port: process.env.PORT || 8080 });
    process.exit(1);
}
const bind = process.env.BIND || '0.0.0.0';
server.on('error', (err) => {
    log('error', 'server_error', { message: err?.message, code: err?.code, listening });
    process.exit(1);
});
server.listen(port, bind, () => {
    listening = true;
    log('info', 'relay_listening', { bind, port, maxRooms, maxGuests, maxTotalConnections, maxConnectionsPerIp });
});

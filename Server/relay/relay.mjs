import { randomBytes } from 'node:crypto';
import { createServer } from 'node:http';
import { WebSocket, WebSocketServer } from 'ws';

const maxRooms = 64;
const maxGuests = 15;
const maxPayload = 32772;
const maxTotalConnections = Math.max(32, Number(process.env.MAX_TOTAL_CONNECTIONS) || 512);
const maxConnectionsPerIp = Math.max(4, Number(process.env.MAX_CONNECTIONS_PER_IP) || 32);
const maxUpgradesPerIpPerMinute = Math.max(10, Number(process.env.MAX_UPGRADES_PER_IP_PER_MINUTE) || 120);
const metaWindowMs = 10000;
const metaMaxPerWindow = 10;
const claimWindowMs = 10000;
const claimMaxPerWindow = 6;
const migrateMs = 12000;
const ticketWaitMs = 8000;
const heartbeatMs = 25000;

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
    const forwarded = request.headers['x-forwarded-for'];
    if (typeof forwarded === 'string' && forwarded.length > 0) {
        const first = forwarded.split(',')[0].trim();
        if (first) return first.slice(0, 120);
    }
    if (Array.isArray(forwarded) && forwarded.length > 0) {
        const first = String(forwarded[0]).split(',')[0].trim();
        if (first) return first.slice(0, 120);
    }
    return (request.socket.remoteAddress || 'unknown').slice(0, 120);
}

function pruneRateWindow(map, ip, windowMs, now) {
    let entry = map.get(ip);
    if (!entry || now - entry.start >= windowMs) {
        entry = { start: now, count: 0 };
        map.set(ip, entry);
    }
    return entry;
}

function hitRateLimit(map, ip, windowMs, limit, now = Date.now()) {
    const entry = pruneRateWindow(map, ip, windowMs, now);
    entry.count += 1;
    return entry.count > limit;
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
    for (const [code, room] of rooms) {
        if (!room.isPublic || room.migrating || room.host.readyState !== WebSocket.OPEN || room.guests.size >= maxGuests)
            continue;
        list.push({
            code,
            name: room.name,
            host: room.hostName,
            players: Math.max(1, room.players || (1 + room.guests.size)),
            maxPlayers: room.maxPlayers || (maxGuests + 1),
            locked: room.hasPassword === true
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
            response.writeHead(200, {
                'content-type': 'application/json; charset=utf-8',
                'cache-control': 'no-store',
                'access-control-allow-origin': '*'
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

server.on('clientError', (err, socket) => {
    log('warn', 'http_client_error', { message: err?.message });
    try { socket.destroy(); } catch { /* ignore */ }
});

function reject(socket, status) {
    try {
        socket.end('HTTP/1.1 ' + status + '\r\nConnection: close\r\nContent-Length: 0\r\n\r\n');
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
    room.migrating = false;
    if (room.migrateTimer) {
        clearTimeout(room.migrateTimer);
        room.migrateTimer = null;
    }
    host._metaWindowStart = Date.now();
    host._metaCount = 0;
    host.send('room ' + code);
    log('info', 'room_ready', { code, ip, guests: room.guests.size, migrating: false });

    host.on('message', (data, binary) => {
        if (binary || data.length > 512) {
            log('warn', 'host_bad_message', { code, ip, binary, size: data.length });
            safeTerminate(host);
            return;
        }
        const text = data.toString('utf8');
        if (!text.startsWith('meta ')) {
            log('warn', 'host_invalid_control', { code, ip });
            safeTerminate(host);
            return;
        }
        const now = Date.now();
        if (now - (host._metaWindowStart || 0) >= metaWindowMs) {
            host._metaWindowStart = now;
            host._metaCount = 0;
        }
        host._metaCount = (host._metaCount || 0) + 1;
        if (host._metaCount > metaMaxPerWindow) {
            log('warn', 'host_meta_rate_limited', { code, ip, count: host._metaCount });
            safeTerminate(host);
            return;
        }
        try {
            const meta = JSON.parse(text.slice(5));
            room.name = cleanText(meta.name, 32, 'Santa Luz');
            room.hostName = cleanText(meta.host, 20, 'Jogador');
            room.isPublic = meta.public === true;
            room.hasPassword = meta.locked === true;
            const reported = Number(meta.players);
            if (Number.isInteger(reported) && reported >= 1 && reported <= maxGuests + 1)
                room.players = reported;
            const cap = Number(meta.maxPlayers);
            if (Number.isInteger(cap) && cap >= 2 && cap <= maxGuests + 1)
                room.maxPlayers = cap;
        } catch {
            log('warn', 'host_meta_invalid_json', { code, ip });
            safeTerminate(host);
        }
    });

    host.on('close', () => {
        if (room.host !== host) return;
        const hadGuests = room.guests.size > 0;
        for (const guest of room.guests) safeTerminate(guest);
        room.guests.clear();
        if (hadGuests) {
            room.migrating = true;
            room.migrateTimer = setTimeout(() => {
                if (room.migrating) {
                    rooms.delete(code);
                    log('info', 'room_migration_expired', { code });
                }
            }, migrateMs);
            log('info', 'room_migrating', { code, migrateMs });
        } else {
            rooms.delete(code);
            log('info', 'room_closed', { code });
        }
    });
}

function createRoom(host, ip) {
    let code;
    do {
        code = randomBytes(5).toString('hex').toUpperCase();
    } while (rooms.has(code));
    const room = {
        host,
        guests: new Set(),
        name: 'Santa Luz',
        hostName: 'Jogador',
        isPublic: false,
        hasPassword: false,
        players: 1,
        maxPlayers: 12,
        migrating: false,
        migrateTimer: null
    };
    rooms.set(code, room);
    log('info', 'room_created', { code, ip, rooms: rooms.size });
    attachHostHandlers(code, room, host, ip);
}

function claimRoom(code, newHost, ip) {
    const room = rooms.get(code);
    if (!room || !room.migrating) {
        log('warn', 'claim_rejected', { code, ip, exists: !!room, migrating: !!room?.migrating });
        safeTerminate(newHost);
        return;
    }
    log('info', 'room_claimed', { code, ip });
    attachHostHandlers(code, room, newHost, ip);
}

function addGuest(room, guest, ip) {
    const ticket = randomBytes(16).toString('hex');
    room.guests.add(guest);
    const waiting = setTimeout(() => {
        tickets.delete(ticket);
        room.guests.delete(guest);
        log('warn', 'ticket_timeout', { ip });
        safeTerminate(guest);
    }, ticketWaitMs);
    tickets.set(ticket, { guest, waiting, ip });
    guest.on('message', rejectEarlyData);
    guest.on('close', () => {
        tickets.delete(ticket);
        room.guests.delete(guest);
        clearTimeout(waiting);
    });
    log('info', 'guest_waiting', { ip, guests: room.guests.size });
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
    const { guest, waiting } = entry;
    tickets.delete(ticket);
    clearTimeout(waiting);
    guest.off('message', rejectEarlyData);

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
    if (path === '/host' && rooms.size < maxRooms) {
        kind = 'host';
        handle = (connection) => createRoom(connection, ip);
    } else if (path === '/host') {
        log('warn', 'host_rejected_rooms_full', { ip, rooms: rooms.size });
        reject(socket, '503 Service Unavailable');
        return;
    } else {
        const claim = /^\/claim\/([A-F0-9]{10})$/.exec(path);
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
            if (claimTarget && claimTarget.migrating)
                handle = (newHost) => claimRoom(claim[1], newHost, ip);
        } else if (join) {
            kind = 'join';
            if (room && !room.migrating && room.host.readyState === WebSocket.OPEN && room.guests.size < maxGuests)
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
        log('info', 'ws_upgrade', { ip, kind, path });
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
        if (now - entry.start > 60000) ipUpgrades.delete(ip);
    }
}, heartbeatMs);
heartbeat.unref();

let shuttingDown = false;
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
});
process.on('unhandledRejection', (reason) => {
    log('error', 'unhandled_rejection', { message: reason?.message || String(reason) });
});

const port = Number(process.env.PORT || 8080);
const bind = process.env.BIND || '0.0.0.0';
server.listen(port, bind, () => {
    log('info', 'relay_listening', { bind, port, maxRooms, maxGuests, maxTotalConnections, maxConnectionsPerIp });
});

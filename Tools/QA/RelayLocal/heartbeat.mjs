// Teste de integração separado, de ~50 s. Exercita o tempo real do relay
// sem responder aos pings nem enviar FIN; nunca conecta à infraestrutura pública.
import assert from 'node:assert/strict';
import { spawn } from 'node:child_process';
import { once } from 'node:events';
import { createServer } from 'node:net';
import { setTimeout as delay } from 'node:timers/promises';
import { WebSocket } from '../../../Server/relay/node_modules/ws/wrapper.mjs';

const reserva = createServer();
reserva.listen(0, '127.0.0.1');
await once(reserva, 'listening');
const { port } = reserva.address();
await new Promise(resolve => reserva.close(resolve));
const relay = spawn(process.execPath, ['Server/relay/relay.mjs'], {
    env: { ...process.env, PORT: String(port), BIND: '127.0.0.1', TRUST_RENDER_PROXY: '0' },
    stdio: ['ignore', 'pipe', 'pipe']
});
let hosts = [];
let refresh;
try {
    const abort = AbortSignal.timeout(65_000);
    let pronto = '';
    await new Promise((resolve,reject) => {
        relay.stdout.on('data', b => {
            pronto += b.toString();
            if (pronto.includes('"event":"relay_listening"')) resolve();
        });
        relay.once('exit', () => reject(new Error('relay encerrou antes da prova')));
        abort.addEventListener('abort', () => reject(abort.reason), { once: true });
    });
    // Não acumular os registros do servidor no teste de duração.
    relay.stdout.removeAllListeners('data');
    relay.stdout.resume();
    relay.stderr.resume();
    const url = `ws://127.0.0.1:${port}/host`;
    async function host(name, responde) {
        const ws = new WebSocket(url, { autoPong: responde });
        hosts.push(ws);
        const [message] = await once(ws, 'message', { signal: abort });
        const code = message.toString().slice(5);
        assert.match(code, /^[A-F0-9]{10}$/);
        const anunciar=()=>ws.send('meta '+JSON.stringify({name,host:name,public:true,
            players:1,maxPlayers:16,locked:false,protocol:59,mode:1}));
        anunciar();
        return {ws,code,anunciar};
    }
    const fantasma = await host('Sem pong', false);
    const vivo = await host('Com pong', true);
    // Um socket de background pode responder ao ping mesmo se a lógica
    // Unity travou. A lista deve exigir sinais do jogo, não só do TCP.
    const congelado=await host('Jogo parado, socket vivo',true);
    refresh=setInterval(()=>vivo.anunciar(),12000);
    const inicio = performance.now();
    const terminou = once(fantasma.ws, 'close', { signal: abort });
    async function lista() {
        const r = await fetch(`http://127.0.0.1:${port}/rooms`, { signal: abort });
        assert.equal(r.status,200);
        return (await r.json()).rooms.map(room=>room.code);
    }
    await delay(250, undefined, { signal: abort });
    const iniciais=await lista();
    assert.ok(iniciais.includes(fantasma.code)&&iniciais.includes(vivo.code)&&iniciais.includes(congelado.code),
        'anúncios iniciais não apareceram');
    await delay(36_700,undefined,{signal:abort});
    const antesDoTimeout=await lista();
    assert.ok(!antesDoTimeout.includes(congelado.code),'sala congelada com pong ficou pública sem atualizar meta');
    assert.ok(congelado.ws.readyState===WebSocket.OPEN,'expiração do anúncio não deve derrubar o socket');
    assert.ok(antesDoTimeout.includes(vivo.code),'host que renova meta sumiu');
    congelado.anunciar();
    await delay(250,undefined,{signal:abort});
    assert.ok((await lista()).includes(congelado.code),'novo anúncio válido não reabriu a descoberta');
    console.log('Lease local OK: anúncio sem meta expirou antes do socket; sinal novo voltou à lista.');
    await terminou;
    const elapsed=performance.now()-inicio;
    const finais=await lista();
    assert.ok(!finais.includes(fantasma.code),'anúncio permaneceu após heartbeat');
    assert.ok(finais.includes(vivo.code),'anúncio saudável desapareceu');
    assert.ok(elapsed<=53_000,'prazo de expiração maior que 53s');
    console.log(`Heartbeat local OK: sala sem FIN/pong removida em ${(elapsed/1000).toFixed(2)} s; sala saudável permanece.`);
} finally {
    clearInterval(refresh);
    for (const ws of hosts) ws.terminate();
    relay.kill('SIGTERM');
    if(relay.exitCode===null) {
        const limite=setTimeout(()=>relay.kill('SIGKILL'),3000);
        await once(relay,'exit');
        clearTimeout(limite);
    }
}

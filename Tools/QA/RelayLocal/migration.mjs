// Local only: a waiting socket must never keep a dead room alive or claim it.
import assert from 'node:assert/strict';
import { spawn } from 'node:child_process';
import { once } from 'node:events';
import { createServer } from 'node:net';
import { WebSocket } from '../../../Server/relay/node_modules/ws/wrapper.mjs';

const reserva=createServer();
reserva.listen(0,'127.0.0.1');
await once(reserva,'listening');
const {port}=reserva.address();
await new Promise(resolve=>reserva.close(resolve));
const relay=spawn(process.execPath,[process.argv[2]||'Server/relay/relay.mjs'],{
    env:{...process.env,PORT:String(port),BIND:'127.0.0.1',TRUST_RENDER_PROXY:'0'},
    stdio:['ignore','pipe','pipe']
});
const signal=AbortSignal.timeout(15000), sockets=[];
let asserts=0;
function check(ok,msg){assert.ok(ok,msg);asserts++;}
const abort=()=>signal.throwIfAborted();
const base='ws://127.0.0.1:'+port;
function sock(path){
    abort();
    const ws=new WebSocket(base+path);
    ws.on('error',()=>{});sockets.push(ws);return ws;
}
async function text(ws){
    const [msg,binary]=await once(ws,'message',{signal});
    check(!binary,'unexpected binary');return msg.toString();
}
async function host(){
    const ws=sock('/host');
    const room=await text(ws);
    check(/^room [A-F0-9]{10}$/.test(room),'invalid room response');
    return {ws,code:room.slice(5)};
}
async function waitGuest(h){
    const ticketPromise=text(h.ws);
    const guest=sock('/join/'+h.code);
    const mig=await text(guest), ticket=await ticketPromise;
    check(/^mig [a-f0-9]{32}$/.test(mig),'invalid mig token');
    check(/^peer [a-f0-9]{32}$/.test(ticket),'invalid peer ticket');
    return {guest,token:mig.slice(4),ticket:ticket.slice(5)};
}
async function claim(code,token){
    const ws=sock('/claim/'+code+'/'+token);
    return await Promise.race([
        once(ws,'message',{signal}).then(([data,binary])=>({ws,ok:!binary&&data.toString()==='room '+code})).catch(()=>({ws,ok:false})),
        once(ws,'close',{signal}).then(()=>({ws,ok:false})).catch(()=>({ws,ok:false}))
    ]);
}
try{
    let out='';
    await new Promise((resolve,reject)=>{
        relay.stdout.on('data',b=>{out+=b.toString();if(out.includes('"event":"relay_listening"'))resolve();});
        relay.once('exit',()=>reject(new Error('relay exited')));
        signal.addEventListener('abort',()=>reject(signal.reason),{once:true});
    });
    relay.stdout.removeAllListeners('data');relay.stdout.resume();relay.stderr.resume();
    // Baseline reproducer: guest waits for pair that never existed.
    const h=await host(), waiting=await waitGuest(h);
    const closed=once(waiting.guest,'close',{signal});
    h.ws.terminate(); await closed;
    const rejected=await claim(h.code,waiting.token);
    check(!rejected.ok,'waiting-only guest claimed a dead, never-paired room');
    rejected.ws.terminate();

    // Positive: paired guest can claim; simultaneously waiting guest cannot.
    const h2=await host(), active=await waitGuest(h2), pending=await waitGuest(h2);
    const pair=sock('/peer/'+active.ticket);
    await once(pair,'open',{signal});
    const data=once(active.guest,'message',{signal});
    pair.send(Buffer.from([1,2,3,4]));
    const [payload,binary]=await data;
    check(binary&&payload.equals(Buffer.from([1,2,3,4])),'actual relay pair failed');
    const aClose=once(active.guest,'close',{signal}),pClose=once(pending.guest,'close',{signal});
    h2.ws.terminate();await Promise.all([aClose,pClose]);
    const pendingClaim=await claim(h2.code,pending.token);
    check(!pendingClaim.ok,'unpaired guest displaced a paired guest in migration');
    pendingClaim.ws.terminate();
    const accepted=await claim(h2.code,active.token);
    check(accepted.ok,'paired guest lost legitimate migration');
    const r=await fetch('http://127.0.0.1:'+port+'/rooms',{signal});
    check(r.status===200&&(await r.json()).rooms.length===0,'migrated room became public without consent');
    accepted.ws.terminate();
    console.log(asserts+' local relay migration checks passed');
}finally{
    for(const ws of sockets)ws.terminate();
    relay.kill('SIGTERM');
    if(relay.exitCode===null){const timer=setTimeout(()=>relay.kill('SIGKILL'),3000);
        await once(relay,'exit');clearTimeout(timer);}
}

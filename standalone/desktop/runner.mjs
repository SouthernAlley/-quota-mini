import { spawn } from 'node:child_process';

import { fileURLToPath } from 'node:url';
import { createInterface } from 'node:readline';
import { makeMonitor } from '../lib/sources.mjs';
import {resetIndependent} from '../lib/gemini.mjs';

process.env.QM_LAUNCHER = fileURLToPath(new URL('../QuotaMini.exe', import.meta.url));
const action = process.argv[2];
if (process.platform !== 'win32' || !['open', 'close'].includes(action)) process.exit(1);
const child = spawn(fileURLToPath(new URL('../QuotaWindow.exe',import.meta.url)), [action], { windowsHide: true, shell: false, stdio: ['pipe', 'pipe', 'ignore'] });
const lines = createInterface({ input: child.stdout });
import {locate,openBrowser} from '../lib/browser.mjs';
import {beginManual,endManual} from '../lib/gemini-session.mjs';
const send=snapshot=>{
  if (!child.killed && child.stdin.writable) child.stdin.write(JSON.stringify(snapshot) + '\n');
};
const monitor=makeMonitor(send);
const report=code=>send({id:'browser',code});
let windows=0,dirty=false;
async function account(action){
  windows++;
  async function done(){
    if(--windows)return;
    endManual();
    if(dirty){
      dirty=false;
      await resetIndependent();
      await monitor.gemini();
    }
  }
  try{
    const browser=locate();
    if(browser.error){report(browser.error);return done()}
    const pending=beginManual();
    if(pending){report('waiting');await pending.catch(()=>{})}
    if(action!=='usage')await resetIndependent();
    const proc=await openBrowser(browser,action);
    dirty=true;
    proc.once('exit',code=>{
      if(code)report('launch'+code);
      void done();
    });
    if(action==='login')report('login');
  }catch(e){report(e.code||'failed');await done()}
}
let interval;
function select(mask){
  if(!(mask&2))void resetIndependent();
  void monitor.select(mask);
}

let acknowledged = false;
const timeout = setTimeout(() => { child.kill(); process.exit(1); }, 20000);
function acknowledge(status) {
  if (acknowledged) return;
  acknowledged = true;
  clearTimeout(timeout);
  if (process.send) process.send({ ok: true, status }, () => { if (process.connected) process.disconnect(); });
  else process.stdout.write(JSON.stringify({ status }) + '\n');
}
lines.on('line', line => {
  if (line.length > 8192) return;
  let message;
  try { message = JSON.parse(line); } catch { return; }
  if (message.type === 'ready') {
    acknowledge('opened');
    select(message.mask);
    interval = setInterval(()=>monitor.refresh(), 60000);
  } else if (message.type === 'already-open') acknowledge('already-open');
  else if (message.type === 'closed' && action === 'close') acknowledge('closed');
  else if (message.type === 'not-open') acknowledge('not-open');
  else if (message.type === 'selection') select(message.mask);
  else if (message.type === 'refresh') void monitor.refresh(true);
  else if (message.type === 'retry-ag') void monitor.ag();
  else if(['login','usage','signout'].includes(message.type))void account(message.type);
});
child.stdin.on('error', () => {});
child.on('error', () => process.exit(1));
child.on('exit', () => {
  clearTimeout(timeout); clearInterval(interval); lines.close();
  // Closing the window must also stop its quota refresh process.
  process.exit(acknowledged ? 0 : 1);
});
process.on('SIGTERM', () => { child.kill(); process.exit(0); });

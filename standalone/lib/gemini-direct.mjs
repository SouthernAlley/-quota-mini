import {runtime,backgroundPage} from './gemini-session.mjs';
import {extract,validate} from './gemini-data.mjs';
import {execFile} from 'node:child_process';
import {promisify} from 'node:util';
import {join} from 'node:path';

const origin='https://gemini.google.com';
async function proxy(){
  if(process.platform!=='win32')return;
  const script="& { $p=Get-ItemProperty 'HKCU:\\Software\\Microsoft\\Windows\\CurrentVersion\\Internet Settings'; if($p.ProxyEnable -eq 1){$p.ProxyServer} }";
  const {stdout}=await promisify(execFile)(join(process.env.SystemRoot,'System32/WindowsPowerShell/v1.0/powershell.exe'),['-NoProfile','-NonInteractive','-Command',script],{windowsHide:true,timeout:4500});
  const server=stdout.trim();
  if(/^(?:127\.0\.0\.1|localhost):\d+$/.test(server))return {server:'http://'+server};
}
export function endpoint(signature){
  const u=new URL('/_/BardChatUi/graphql/schemas/GEMINI_WEB_GRAPHQL/executeQuery',origin);
  u.searchParams.set('query_signature',signature||'2/5lDNmBrHIZkSoin7wYb4bP/STTnKMgWgTsrorauoKeg=');
  u.searchParams.set('variables',JSON.stringify({g1Request:{entrypoints:['GEMINI_USAGE_SETTINGS_UPGRADE_BANNER']},workspaceRequest:{recommendationsForSurfaceRequests:[]},includeUsageLimits:true}));
  return u.href;
}
let client,url,epoch=0;
export async function release(){
  epoch++;
  const old=client;client=null;url=null;
  await old?.dispose().catch(()=>{});
}
export async function prepare(){
  await release();
  const generation=epoch;
  return backgroundPage(async(ctx,sig)=>{
    const storageState={cookies:await ctx.cookies(endpoint(sig)),origins:[]};
    const next=await runtime().request.newContext({storageState,proxy:await proxy(),timeout:14000});
    if(generation!==epoch){await next.dispose();return}
    client=next;
    url=endpoint(sig);
  });
}
export async function direct(){
  if(!client)return {status:'error',code:'empty'};
  let res;
  try{
    res=await client.get(url,{maxRedirects:0,headers:{Referer:origin+'/usage',Accept:'application/json'}});
    if(res.status()!==200)return {status:'error',code:'http'+res.status()};
    const raw=await res.text();
    if(raw.length>524288)return {status:'error',code:'size'};
    const obj=JSON.parse(raw.replace(/^\)\]\}'\s*/,''));
    const pools=parseUsageResponse(obj);
    return {...validate(pools),source:'direct'};
  }catch(e){return {status:'error',code:res?(['schema','value','missing','range'].includes(e.message)?e.message:'format'):'network'}}
  finally{await res?.dispose().catch(()=>{})}
}

export function parseUsageResponse(obj){
  const entries=Array.isArray(obj)?obj:[obj];
  const matches=[];
  for(const entry of entries){
    if(!entry?.data?.viewer)continue;
    const viewer=entry.data.viewer;
    const info=('if_can_see_usage_limits' in viewer?viewer.if_can_see_usage_limits:viewer)?.rpcs?.getUsageInfo;
    if(info)matches.push(extract({viewer:{getUsageInfo:info}}));
  }
  if(matches.length!==1)throw Error('schema');
  return matches[0];
}



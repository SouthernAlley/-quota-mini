import {join} from 'node:path';
import {createRequire} from 'node:module';
import {existsSync} from 'node:fs';

const require=createRequire(import.meta.url);
import {locate} from './browser.mjs';
export function runtime(){
  return require('playwright-core');
}
export function usageURL(raw){
  const u=new URL(raw);
  return u.origin==='https://gemini.google.com' && /^\/(?:u\/\d+\/)?usage\/?$/.test(u.pathname);
}
let pending=null,manual=false;
export function beginManual(){manual=true;return pending}
export function endManual(){manual=false}
export function backgroundPage(onUsage){
  if(manual||pending)return Promise.resolve({error:'busy'});
  pending=loadPage(onUsage).finally(()=>{pending=null});
  return pending;
}
async function loadPage(onUsage){
  const browser=locate();
  if(browser.error)return browser;
  const {dir:sessionDir,path:chromePath}=browser;
  if(!existsSync(join(sessionDir,'Default')))return {error:'login'};
  let ctx;
  try{
    ctx=await runtime().chromium.launchPersistentContext(sessionDir,{
      executablePath:chromePath,headless:true,timeout:13000,
      chromiumSandbox:true,acceptDownloads:false,
      args:['--disable-background-mode','--no-default-browser-check']
    });
    const page=ctx.pages()[0]||await ctx.newPage();
    let usageSignature;
    if(onUsage)page.on('request',request=>{
      const url=new URL(request.url());
      if(url.origin==='https://gemini.google.com'&&url.pathname.endsWith('/GEMINI_WEB_GRAPHQL/executeQuery')&&
        url.searchParams.get('variables')?.includes('GEMINI_USAGE_SETTINGS_UPGRADE_BANNER')){
        usageSignature=url.searchParams.get('query_signature');
      }
    });
    const response=await page.goto('https://gemini.google.com/usage',{waitUntil:'domcontentloaded',timeout:22000});
    if(response?.status()===429)return {error:'limited'};
    if(!usageURL(page.url()))return {error:'login'};
    const result=await page.waitForFunction(()=>{
      if(location.origin!=='https://gemini.google.com'||!/^\/(?:u\/\d+\/)?usage\/?$/.test(location.pathname))return {error:'login'};
      const rows=[];
      for(const el of document.querySelectorAll('li,[role=listitem]')){
        const name=(el.getAttribute('aria-label')||el.innerText||'').trim();
        if(name.length<200&&/^(当前用量|目前用量|當前用量|当前时段|每周|每週|本周|5\s*[- ]?(小时|小時|hours?)|current (usage|session)|weekly)/i.test(name)&&/[%％]/.test(name))rows.push(name);
      }
      if(rows.length>=2)return {rows};
      if(document.querySelector('a[href^="https://accounts.google.com/ServiceLogin"]'))return {error:'login'};
      return false;
    },null,{timeout:15000,polling:500});
    const data=await result.jsonValue();
    if(data.rows&&onUsage&&usageURL(page.url()))await onUsage(ctx,usageSignature);
    return data;
  }catch(e){
    if(!ctx)return {error:'busy'};
    return {error:e.name==='TimeoutError'?'timeout':'network'};
  }finally{await ctx?.close().catch(()=>{})}
}

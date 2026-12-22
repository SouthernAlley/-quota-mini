import {join,isAbsolute,basename} from 'node:path';
import {existsSync} from 'node:fs';
import {execFileSync,spawn} from 'node:child_process';
export const home=join(process.env.LOCALAPPDATA||'.','QuotaMiniBeta');
function registered(exe){
  const paths=[];
  for(const hive of ['HKCU','HKLM']){
    try{
      const value=execFileSync(join(process.env.SystemRoot,'System32','reg.exe'),['query',hive+'\\Software\\Microsoft\\Windows\\CurrentVersion\\App Paths\\'+exe,'/ve'],{timeout:2000,windowsHide:true,stdio:['ignore','pipe','ignore']}).toString().match(/REG_SZ\s+(.+)/)?.[1]?.trim().replace(/^"|"$/g,'');
      if(value&&isAbsolute(value)&&/^[a-z]:\\/i.test(value)&&basename(value).toLowerCase()===exe)paths.push(value);
    }catch{}
  }
  return paths;
}
export function locate(env=process.env,has=existsSync,lookup=registered,root=home){
  const candidates=[
    ['Google','Chrome','chrome.exe','GeminiChrome'],
    ['Microsoft','Edge','msedge.exe','GeminiEdge']
  ];
  // Never silently change a returning user's browser profile.
  const pinned=candidates.find(b=>has(join(root,b[3],'Default')));
  for(const [vendor,name,exe,folder] of pinned?[pinned]:candidates){
    const paths=[env.ProgramFiles,env['ProgramFiles(x86)'],env.LOCALAPPDATA].filter(Boolean)
      .map(d=>join(d,vendor,name,'Application',exe));
    const path=paths.find(has)||lookup(exe).find(has);
    if(path)return {path,name,dir:join(root,folder)};
  }
  return {error:pinned?'missing'+pinned[1]:'noBrowser'};
}
export function openBrowser(browser,action,start=spawn){
  const url=action==='signout'?'https://accounts.google.com/Logout':'https://gemini.google.com/usage';
  return new Promise((resolve,reject)=>{
    const child=start(browser.path,['--user-data-dir='+browser.dir,'--no-first-run','--no-default-browser-check','--disable-background-mode','--new-window',url],
      {shell:false,windowsHide:false,stdio:'ignore',detached:true});
    child.once('error',reject);
    child.once('spawn',()=>{child.unref();resolve(child)});
  });
}

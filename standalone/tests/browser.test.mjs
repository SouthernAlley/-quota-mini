import test from 'node:test';
import assert from 'node:assert/strict';
import {locate,openBrowser} from '../lib/browser.mjs';
import {beginManual,endManual,backgroundPage} from '../lib/gemini-session.mjs';
import {EventEmitter} from 'node:events';
import {join} from 'node:path';
const env={LOCALAPPDATA:'local','ProgramFiles(x86)':'x86'};
const edge=join('x86','Microsoft','Edge','Application','msedge.exe');
const chrome=join('local','Google','Chrome','Application','chrome.exe');
const find=(files,lookup=()=>[])=>locate(env,p=>files.includes(p),lookup,'profile');
test('user Chrome and Edge fallback',()=>{
  assert.equal(find([chrome,edge]).path,chrome);
  assert.equal(find([edge]).path,edge);
  assert.equal(find([]).error,'noBrowser');
  assert.equal(find(['custom'],()=>['custom']).path,'custom');
});
test('profile pinned',()=>{
  assert.equal(find([chrome,edge,join('profile','GeminiEdge','Default')]).name,'Edge');
  assert.equal(find([edge,join('profile','GeminiChrome','Default')]).error,'missingChrome');
});
test('manual profile blocks background page',async()=>{
  beginManual();
  try{assert.equal((await backgroundPage()).error,'busy')}finally{endManual()}
});
test('both actions launch visible dedicated window',async()=>{
  for(const action of ['login','usage']){
    await openBrowser(find([edge]),action,(path,args,opts)=>{
      assert.equal(path,edge);assert.equal(opts.windowsHide,false);
      assert.equal(args.at(-1),'https://gemini.google.com/usage');
      assert.equal(args[0],'--user-data-dir='+join('profile','GeminiEdge'));
      const proc=new EventEmitter();proc.unref=()=>{};queueMicrotask(()=>proc.emit('spawn'));return proc;
    });
  }
});

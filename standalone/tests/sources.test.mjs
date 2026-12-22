import test from 'node:test';
import assert from 'node:assert/strict';
import {parseGemini,parseGeminiPage} from '../lib/gemini.mjs';
import {makeMonitor} from '../lib/sources.mjs';

test('Gemini: only accept clearly labelled percentages; never reuse weekly as short',()=>{
  const a=parseGemini('5 小时用量限额 已使用 21% 每周 已用 0%');
  assert.equal(a.short.remainingPercent,79);
  assert.equal(a.weekly.remainingPercent,100);
  const b=parseGemini('Weekly limit 65% remaining');
  assert.equal(b.weekly.remainingPercent,65);assert.equal(b.short,undefined);
  assert.throws(()=>parseGemini('5-hour limit 12% Weekly 95%'));
  assert.throws(()=>parseGemini('5-hour limit 101% used'));
  assert.throws(()=>parseGemini('5-hour 50% used 5-hour 40% remaining'));
});
test('Gemini usage list: reset in either position, Chinese punctuation, independent periods',()=>{
  const page=parseGeminiPage({rows:['每周限额重置时间：12月27日22:12已使用 0%', '当前用量已使用 85.5％重置时间：23:12'],age:'刚刚更新'},new Date(2026,11,21,22).getTime());
  assert.deepEqual(page.short,{windowMinutes:300,remainingPercent:14.5,resetLabel:'23:12'});
  assert.deepEqual(page.weekly,{windowMinutes:10080,remainingPercent:100,resetLabel:'12/27 22:12'});
  assert.equal(page.pageAge,'刚刚更新');
  const b=parseGeminiPage({rows:['Current usage 60% used']});
  assert.equal(b.short.remainingPercent,40);
  assert.equal(b.weekly,undefined);
  assert.equal(parseGeminiPage({rows:['每周限额已使用 100%']}).short,undefined);
});
test('Gemini rejects conflicting windows, duplicate rows and unclear percentages',()=>{
  for(const error of ['multiple','closed'])assert.deepEqual(parseGeminiPage({error}),{status:'error',code:error});
  for(const rows of [[],['当前用量已使用 2%','当前用量已使用 2%'],['当前用量已使用 < 1%'],['每周限额 60%'],['当前用量已使用 10% 剩余 90%'],['当前用量已使用 0%每周限额已使用 2%']]){
    assert.equal(parseGeminiPage({rows}).code,'layout');
  }
});
test('hidden providers do not poll, AG groups share one request and stale work cannot resurrect a tile',async()=>{
  let counts=[0,0,0],out=[],finish;
  const m=makeMonitor(s=>out.push(s.id),[
    async()=>{counts[0]++;return {codex:{status:'ok'}}},
    async()=>{counts[1]++;throw Error('private')},
    async()=>{counts[2]++;return new Promise(r=>{finish=r})}
  ]);
  const p=m.select(13);await Promise.resolve();
  await m.select(9);finish({agG:{},agC:{}});await p;
  assert.deepEqual(counts,[1,0,1]);assert.deepEqual(out.sort(),['agC','codex']);
  await m.select(0);await m.refresh();assert.deepEqual(counts,[1,0,1]);
  await m.select(2);assert.equal(out.at(-1),'gemini');
  await m.select(14);assert.deepEqual(counts,[1,1,1]);assert.equal(out.at(-2),'agG');
});

import {parseAG} from '../lib/antigravity.mjs';
test('AG uses group and duration keys independently, rejects ambiguous percentages',()=>{
  const groups=[
    {name:'Claude and GPT models',buckets:[{window:'weekly',remaining_fraction:0.7},{window:'5h',remaining_fraction:0}]},
    {name:'Gemini Models',buckets:[{window:'5h',remaining_fraction:0.264,reset_time:'2026-12-17T11:00:00Z'},{window:'weekly',remaining_fraction:1.3}]},
    {name:'Other',buckets:[{window:'5h',remaining_fraction:1}]}];
  const raw={command:{name:'usage',data:{groups}}};
  const actual=parseAG(raw);
  assert.equal(actual.agG.short.remainingPercent,26.4);
  assert.equal(actual.agC.short.remainingPercent,0);
  assert.equal(actual.agC.weekly.remainingPercent,70);
  assert.equal(actual.agG.weekly,undefined);
  assert.equal(actual.agC.weekly.resetsAt,null);
  assert.equal(actual.agG.short.resetsAt,Date.parse('2026-12-17T11:00:00Z')/1000);
  assert.equal(Object.keys(actual).length,2);
  groups.push(groups[0]);assert.throws(()=>parseAG(raw));
});
test('manual refresh bypasses cache, hidden sources stay idle',async()=>{
 let calls=0;
 const monitor=makeMonitor(()=>{},[async()=>{calls++;return {codex:{status:'ok'}}},async()=>{throw Error()},async()=>{throw Error()}],()=>500);
 await monitor.select(1);
 await monitor.refresh();
 assert.equal(calls,1);
 await monitor.refresh(true);
 assert.equal(calls,2);
 await monitor.select(0);
 await monitor.refresh(true);
 assert.equal(calls,2);
});

test('AG setup retries only enabled AG groups and drops cached missing results',async()=>{
  let calls=0,others=0;
  const other=async()=>{others++;return {}};
  const messages=[];
  const m=makeMonitor(d=>messages.push(d),[other,other,async()=>{
    if(++calls===1)throw Object.assign(Error(),{code:'ENOENT'});
    return {agG:{status:'ok'},agC:{status:'ok'}};
  }],()=>0);
  await m.select(3);
  await m.ag();
  assert.equal(calls,0);
  await m.select(7);
  assert.equal(messages.at(-1).code,'missing');
  await m.select(3);
  await m.select(7);
  assert.equal(messages.at(-1).status,'ok');
  await m.select(15);
  await m.ag();
  assert.deepEqual(messages.slice(-2).map(d=>d.id),['agG','agC']);
  assert.equal(calls,3);
  assert.equal(others,2);
  await m.select(0);
  await m.ag();
  assert.equal(calls,3);
});

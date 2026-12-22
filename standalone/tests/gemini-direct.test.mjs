import test from 'node:test';
import assert from 'node:assert/strict';
import {parseUsageResponse,endpoint} from '../lib/gemini-direct.mjs';
const pools=['GXU_FIVE_HOURLY','GXU_WEEKLY'].map((poolType,i)=>({poolType,percentageUsed:i?0.001:0,gxu:{windowRefreshesAt:'2026-12-22T20:00:00Z'}}));
const rpcs={getUsageInfo:{pools}};
const nested={data:{viewer:{if_can_see_usage_limits:{rpcs,if_extra_usage_enabled:{rpcs:{getUsageInfo:{pools:[{poolType:'GXU_WEEKLY',remainingCredits:500}]}}}}}}};
test('direct: batch response excludes extra credits and preserves zero',()=>{
 const out=parseUsageResponse([{},nested,{data:{}}]);
 assert.equal(out.short.remainingPercent,100);
 assert.equal(out.weekly.remainingPercent,99.9);
 assert.deepEqual(parseUsageResponse({data:{viewer:{rpcs}}}),out);
});
test('direct: reject denied, ambiguous and unknown payloads',()=>{
 for(const obj of [[nested,nested],{},[],{data:{viewer:{rpcs,if_can_see_usage_limits:null}}}])assert.throws(()=>parseUsageResponse(obj));
});
test('direct: fixed origin, fixed query variables',()=>{
 const u=new URL(endpoint('foo&redirect=https://example.com'));
 assert.equal(u.origin,'https://gemini.google.com');
 assert.equal(u.searchParams.size,2);
 assert.equal(JSON.parse(u.searchParams.get('variables')).includeUsageLimits,true);
});
import {validate} from '../lib/gemini-data.mjs';
test('reject expired and out-of-range readings without leaking other fields',()=>{
 const now=1800000000000;
 const slot={remainingPercent:0,resetsAt:now/1000+5};
 const valid=validate({short:slot,weekly:slot,ignored:'private'},now);
 assert.equal(valid.short.remainingPercent,0);
 assert.equal(valid.ignored,undefined);
 for(const change of [{resetsAt:0},{resetsAt:now/1000+19000},{remainingPercent:-1},{remainingPercent:110}]){
   assert.throws(()=>validate({short:{...slot,...change},weekly:slot},now));
 }
});

import test from 'node:test';
import assert from 'node:assert/strict';
import {usageURL} from '../lib/gemini-session.mjs';
import {parseGeminiPage} from '../lib/gemini.mjs';

test('dedicated session accepts only the official usage page',()=>{
  for(const path of ['/usage','/usage?hl=zh-CN','/u/1/usage/'])assert.ok(usageURL('https://gemini.google.com'+path));
  for(const path of ['https://gemini.google.com/app','https://accounts.google.com/usage','https://gemini.google.com.example.org/usage','http://gemini.google.com/usage','https://gemini.google.com/usage/extra'])assert.equal(usageURL(path),false);
});
test('dedicated session converts used to remaining across midnight',()=>{
  const result=parseGeminiPage({rows:['当前用量已使用 73%重置时间：4:12','每周限额重置时间：12月27日22:12已使用 31%']},new Date(2026,11,21,23,49).getTime());
  assert.equal(result.short.remainingPercent,27);
  assert.equal(result.weekly.remainingPercent,69);
  assert.equal(result.short.resetLabel,'4:12');
});

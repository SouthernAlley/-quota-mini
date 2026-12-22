import {direct,prepare,release} from './gemini-direct.mjs';

export function parseGemini(text,now=Date.now()) {
  // Accept only labelled, unambiguous percentages. No reset time inference.
  const src=text.normalize('NFKC').replace(/\s+/g,' ').trim();
  const matches=[...src.matchAll(/(?:5\s*[- ]?\s*(?:小时|小時|hours?|hrs?)|five.hour|当前时段|当前用量|目前用量|當前用量|current (?:usage|session)|每周|每週|本周|weekly)/gi)];
  const result={};
  for(const [i,m] of matches.entries()){
    const key=/周|週|week/i.test(m[0])?'weekly':'short';
    const section=src.slice(m.index,matches[i+1]?.index);
    const nums=[...section.matchAll(/(?<![\d.,<>+−-])(\d{1,3}(?:\.\d+)?)\s*%/g)];
    const used=/已(?:经)?(?:用|使用|消耗)|已用掉|\b(?:used|consumed)\b/i.test(section);
    const left=/剩余|还剩|剩餘|remaining|\bleft\b/i.test(section);
    if(nums.length!==1||section.split('%').length!==2||used===left||+nums[0][1]>100||/[<>≤≥]/.test(section))continue;
    if(result[key])throw Error('ambiguous');
    const n=Number(nums[0][1]);
    // Keep the displayed local time. A clock without a date cannot safely
    // be converted to a future timestamp after a reset.
    const reset=section.match(/(?:重置时间|重設時間|重置時間|resets? at)\s*:?\s*(?:(1[0-2]|0?[1-9])月(3[01]|[12]\d|0?[1-9])日\s*)?([01]?\d|2[0-3]):([0-5]\d)(?!\d|\s*[ap]m)/i);
    const entry={windowMinutes:key==='short'?300:10080,remainingPercent:Math.round((used?100-n:n)*10)/10};
    if(reset)entry.resetLabel=(reset[1]?reset[1]+'/'+reset[2]+' ':'')+reset[3]+':'+reset[4];
    result[key]=entry;
  }
  if(!result.short&&!result.weekly)throw Error('no usage');
  return {status:'ok',updatedAt:new Date(now).toISOString(),...result};
}

export function parseGeminiPage(page,now=Date.now()){
  const failed=code=>({status:'error',code});
  if(page.error)return failed(page.error==='multiple'?'multiple':'closed');
  if(!Array.isArray(page.rows)||!page.rows.length||page.rows.length>2)return failed('layout');
  const result={status:'ok',updatedAt:new Date(now).toISOString()};
  for(const row of page.rows){
    let parsed;
    try{parsed=parseGemini(row,now);}catch{return failed('layout');}
    const key=parsed.short?'short':'weekly';
    if(result[key]||(parsed.short&&parsed.weekly))return failed('layout');
    result[key]=parsed[key];
  }
  if(page.age)result.pageAge=page.age;
  if(page.source==='desktop'||page.source==='web')result.source=page.source;
  // A five-hour clock can cross midnight. Ignore seconds because the page
  // only shows minutes. Never treat a past reset as tomorrow's fresh quota.
  const clock=result.short?.resetLabel;
  if(clock && /^\d{1,2}:\d{2}$/.test(clock)){
    const [h,m]=clock.split(':').map(Number);
    const date=new Date(now);
    const delta=(h*60+m-date.getHours()*60-date.getMinutes()+1440)%1440;
    if(delta>300)return failed('stale');
  }
  return result;
}

let retryAt=0;
export function resetIndependent(){retryAt=0;return release()}
export async function readIndependent(){
  if(Date.now()<retryAt)return {status:'error',code:'cooldown'};
  const live=await direct();
  if(live.status==='ok')return live;
  if(live.code==='http429'){
    retryAt=Date.now()+10*60000;
    return {status:'error',code:'limited'};
  }
  if(live.code!=='empty')retryAt=Date.now()+5*60000;
  const page=await prepare();
  if(page.error)retryAt=page.error==='busy'?0:Date.now()+5*60000;
  if(page.error)return {status:'error',code:page.error};
  const fresh=await direct();
  if(fresh.status==='ok'){retryAt=0;return fresh}
  retryAt=Date.now()+(fresh.code==='http429'?10:5)*60000;
  await release();
  const result=parseGeminiPage(page);
  if(result.status==='ok')result.source='independent';
  return result;
}
export async function readGemini(){return {gemini:await readIndependent()};}

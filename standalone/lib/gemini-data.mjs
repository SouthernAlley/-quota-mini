export function extract(data){
  const lists=[];
  function walk(o,depth){
    if(!o||typeof o!=='object'||depth>12)return;
    if(Array.isArray(o.getUsageInfo?.pools))lists.push(o.getUsageInfo.pools);
    for(const child of Object.values(o))walk(child,depth+1);
  }
  walk(data?.viewer,0);
  if(lists.length!==1)throw Error('schema');
  const out={};
  for(const row of lists[0]){
    const key=row?.poolType==='GXU_FIVE_HOURLY'?'short':row?.poolType==='GXU_WEEKLY'?'weekly':null;
    if(!key)continue;
    const used=row.percentageUsed, reset=Date.parse(row.gxu?.windowRefreshesAt);
    if(out[key]||!Number.isFinite(used)||used<0||used>1||!Number.isFinite(reset))throw Error('value');
    out[key]={remainingPercent:Math.round((1-used)*1000)/10,resetsAt:Math.floor(reset/1000)};
  }
  if(!out.short||!out.weekly)throw Error('missing');
  return out;
}
export function validate(payload,now=Date.now()){
  const result={status:'ok',source:'direct',updatedAt:new Date(now).toISOString()};
  for(const [key,windowMinutes] of [['short',300],['weekly',10080]]){
    const {remainingPercent:n,resetsAt:r}=payload[key]??{};
    if(!Number.isFinite(n)||n<0||n>100||!Number.isSafeInteger(r)||r*1000<=now||r*1000>now+(windowMinutes+2)*60000)throw Error('range');
    result[key]={windowMinutes,remainingPercent:n,resetsAt:r};
  }
  return result;
}

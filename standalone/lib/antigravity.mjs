import { execFile } from 'node:child_process';
import { promisify } from 'node:util';
import { join } from 'node:path';

export function parseAG(raw,now=Date.now()){
  const groups=raw?.command?.data?.groups;
  if(raw?.command?.name!=='usage'||!Array.isArray(groups))throw Error('no quota groups');
  const result={};
  for(const group of groups){
    const name=String(group?.name??'').trim();
    const key=/^Gemini (?:Models|模型)$/i.test(name)?'agG':
      /^Claude (?:and|&|与) GPT (?:models|模型)$/i.test(name)?'agC':null;
    if(!key||!Array.isArray(group.buckets))continue;
    if(key in result)throw Error('ambiguous quota');
    const item={status:'ok',updatedAt:new Date(now).toISOString()};
    for(const b of group.buckets){
      const field=b?.window==='5h'?'short':b?.window==='weekly'?'weekly':null;
      const f=b?.remaining_fraction;
      if(!field||!Number.isFinite(f)||f<0||f>1)continue;
      if(item[field])throw Error('duplicate window');
      const reset=Date.parse(b.reset_time);
      item[field]={remainingPercent:Math.round(f*1000)/10,windowMinutes:field==='short'?300:10080,
        resetsAt:Number.isFinite(reset)?Math.floor(reset/1000):null};
    }
    if(item.short||item.weekly)result[key]=item;
  }
  return result;
}
export async function readAG(){
  const exe=join(process.env.LOCALAPPDATA,'agy','bin','agy.exe');
  // The CLI otherwise starts a separate updater every 15 minutes. That
  // subprocess can open Windows Terminal despite windowsHide on the parent.
  const {stdout}=await promisify(execFile)(exe,['usage','--json'],{
    windowsHide:true,timeout:25000,maxBuffer:512*1024,
    env:{...process.env,AGY_CLI_DISABLE_AUTO_UPDATE:'true'},
  });
  return parseAG(JSON.parse(stdout));
}

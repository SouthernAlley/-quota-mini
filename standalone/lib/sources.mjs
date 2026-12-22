import {readQuota} from './codex-quota.mjs';
import {readAG} from './antigravity.mjs';
import {readGemini} from './gemini.mjs';

export const ids = ['codex','gemini','agG','agC'];
export function makeMonitor(send, sources = [async()=>({codex:await readQuota()}), readGemini, readAG], now=Date.now) {
  let active=0;
  const channels = [1,2,12].map((mask,i)=>({mask, read:sources[i], pending:null, completed:-Infinity}));
  function run(c,force=false) {
    if(!(active & c.mask)) return;
    const deliver = result => {
      ids.forEach((id,index)=>{
        if((1<<index)&active&c.mask) send({id,...(result[id]??{status:'error',code:result.code??'unavailable'})});
      });
    };
    if(c.pending)return c.pending;
    if(!force && now()-c.completed<25000 && c.result){ deliver(c.result);return; }
    c.pending=Promise.resolve().then(()=>c.read()).catch(error=>({code:error?.code==='ENOENT'?'missing':'unavailable'}))
      .then(result=>{c.result=result;c.completed=now();deliver(result);}).finally(()=>{c.pending=null;});
    return c.pending;
  }
  return {
    select(mask){
      const added=mask & ~active;
      active=mask & 15;
      return Promise.all(channels.filter(c=>c.mask&added).map(c=>run(c,c.mask===12 && c.result?.code==='missing')));
    },
    refresh(force=false){return Promise.all(channels.map(c=>run(c,force)));},
    gemini(){return run(channels[1],true);},
    ag(){return run(channels[2],true);}
  };
}


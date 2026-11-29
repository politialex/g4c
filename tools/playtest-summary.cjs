// BIT-72 — Aggregate exported v9 deck/draft logs locally; no dependencies or network.
// Usage: node tools/playtest-summary.cjs logs.json BUILD real|simulation|estimate
function summarize(input, build, kind) {
  if (!build || !['real','simulation','estimate'].includes(kind)) throw Error('Specify build and source kind (real|simulation|estimate)');
  const records = Array.isArray(input) ? input : [input], groups = new Map(), rejected = [];
  const median = a => { if (!a.length) return null; a = [...a].sort((x,y)=>x-y); const m = Math.floor(a.length/2); return a.length%2 ? a[m] : (a[m-1]+a[m])/2; };
  const ruleKeys = ['same','plus','combo','elemental','effects'];
  for (const [index,r] of records.entries()) {
    try {
      if (!r || r.v!==9 || !['deck','draft'].includes(r.mode) || !['p','c'].includes(r.first) || typeof r.cpu!=='string' || !r.rules || !ruleKeys.every(k=>typeof r.rules[k]==='boolean') || !Array.isArray(r.moves)) throw Error('Unsupported or incomplete v9 deck/draft record');
      const owners = new Map(), counts = {p:{},c:{}};
      const inc = (w,cause) => counts[w][cause]=(counts[w][cause]||0)+1;
      let expected = r.first; const turns = {p:0,c:0};
      for (const m of r.moves) {
        if (owners.size===16 || (turns.p===8 && turns.c===8) || m.who!==expected || turns[m.who]>=8) throw Error('Invalid turn order or extra move');
        turns[m.who]++; expected=m.who==='p'?'c':'p';
        if (!['p','c'].includes(m.who) || !Array.isArray(m.flips)) throw Error('Malformed move');
        if (m.pass) { if(m.flips.length) throw Error('Pass with captures'); continue; }
        if (!/^[A-D][1-4]$/.test(m.cell) || owners.has(m.cell)) throw Error('Invalid placement');
        owners.set(m.cell,m.who);
        for (const f of m.flips) {
          if (!/^[A-D][1-4]$/.test(f.cell) || !['base','same','plus','combo'].includes(f.cause) || owners.get(f.cell)!==(m.who==='p'?'c':'p')) throw Error('Invalid or duplicate capture');
          owners.set(f.cell,m.who); inc(m.who,f.cause);
        }
      }
      if (owners.size!==16 && (turns.p!==8 || turns.c!==8)) throw Error('Incomplete game');
      const p=[...owners.values()].filter(x=>x==='p').length,c=owners.size-p;
      if (r.result?.p!==p || r.result?.c!==c) throw Error('Final score does not match replay');
      const rules=Object.fromEntries(ruleKeys.map(k=>[k,r.rules[k]]));
      const key=JSON.stringify([r.mode,r.cpu,r.first,rules]);
      if(!groups.has(key))groups.set(key,{mode:r.mode,cpu:r.cpu,first:r.first,rules,n:0,wins:0,losses:0,draws:0,firstCapturesMs:[],missingFirstCapture:0,captures:{p:{},c:{}}});
      const g=groups.get(key);g.n++; if(p>c)g.wins++;else if(c>p)g.losses++;else g.draws++;
      if(Number.isFinite(r.firstCapMs)&&r.firstCapMs>=0)g.firstCapturesMs.push(r.firstCapMs);else g.missingFirstCapture++;
      for(const w of ['p','c'])for(const [cause,count] of Object.entries(counts[w]))g.captures[w][cause]=(g.captures[w][cause]||0)+count;
    } catch(e) { rejected.push({index,reason:e.message}); }
  }
  return {build,kind,inputCount:records.length,accepted:records.length-rejected.length,rejected,groups:[...groups.values()].map(({firstCapturesMs,...g})=>({...g,medianFirstCaptureMs:median(firstCapturesMs)})),limitations:['v9 does not record full game duration; collect it separately','Only rule flags present in the export can be grouped','One invocation must contain logs from one build and source kind','Replay checks consistency, not authenticity or balance']};
}
if (require.main === module) {
 const [file,build,kind] = process.argv.slice(2);
 if (!file) { console.error('Usage: node tools/playtest-summary.cjs logs.json BUILD real|simulation|estimate'); process.exitCode=1; }
 else { try { console.log(JSON.stringify(summarize(JSON.parse(require('node:fs').readFileSync(file,'utf8')),build,kind),null,2)); } catch(e) { console.error(e.message); process.exitCode=1; } }
}
module.exports = summarize;

import fs from 'fs';const SP=process.argv[2];const M=JSON.parse(fs.readFileSync(SP+'/meshes.json'));let V=0,W=0,Wn=0,n=0,big=[];const sz=[4,2,1,1];
for(const[k,m]of Object.entries(M)){if(!m.v||!m.ch[0]?.[3]||!m.ch[1]?.[3])continue;const t=fs.readFileSync(k.split('#')[0],'utf8');const doc=t.split(/^--- /m).find(d=>d.startsWith('!u!43 &'+k.split('#')[1]));
 const b=Buffer.from(/_typelessdata: (\w*)/.exec(doc)[1],'hex');const st=b.length/m.v;if(!Number.isInteger(st))continue;const S=new Set();for(let i=0;i<m.v;i++)S.add(b.toString('latin1',i*st,i*st+st));
 V+=m.v;W+=S.size;n++;m.w=S.size;big.push([m.v-S.size,m.v,S.size,m.tri,k.split('/').pop()])}
fs.writeFileSync(SP+'/meshes.json',JSON.stringify(M));
console.log(n,'mallas; vertices',V,'unicos por bytes',W,(100*(1-W/V)).toFixed(1)+'% soldable');console.log(big.sort((a,b)=>b[0]-a[0]).slice(0,15).map(x=>x.join(' ')).join('\n'));
const I=JSON.parse(fs.readFileSync(SP+'/inst.json')).filter(i=>i.act&&i.en=='1');console.log('escena v',I.reduce((a,i)=>a+(i.v||0),0),'soldada',I.reduce((a,i)=>a+(M[i.mesh]?.w??i.v??0),0));

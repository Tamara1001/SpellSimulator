import fs from 'fs';const SP=process.argv[2];const M=JSON.parse(fs.readFileSync(SP+'/meshes.json')),G=JSON.parse(fs.readFileSync(SP+'/guid.json')),I=JSON.parse(fs.readFileSync(SP+'/inst.json'));
// duplicados exactos
const h={};for(const[k,m]of Object.entries(M))(h[m.hash]??=[]).push(k);const D=Object.values(h).filter(x=>x.length>1).sort((a,b)=>b.length-a.length);
const b=k=>k.split('/').pop().replace('.asset#4300000','');
console.log('grupos dup',D.length,'copias',D.reduce((a,x)=>a+x.length-1,0),'MB',(D.reduce((a,x)=>a+(x.length-1)*M[x[0]].bytes,0)/1e6).toFixed(1));
for(const d of D.sort((a,b)=>b.length*M[b[0]].bytes-a.length*M[a[0]].bytes).slice(0,25))console.log(d.length,M[d[0]].tri,'tri',d.slice(0,5).map(b).join(', '));
// referencias
const walk=d=>fs.readdirSync(d,{withFileTypes:true}).flatMap(e=>e.isDirectory()?walk(d+'/'+e.name):[d+'/'+e.name]);
const ref=new Map();for(const f of walk('Assets').filter(f=>/\.(unity|prefab|asset|mat|controller)$/.test(f)&&!f.includes('_Recovery'))){const t=fs.readFileSync(f,'utf8');if(/^--- !u!43 /m.test(t.slice(0,200)))continue;for(const m of t.matchAll(/guid: (\w{32})/g)){let s=ref.get(m[1]);if(!s)ref.set(m[1],s=new Set());s.add(f)}}
fs.writeFileSync(SP+'/ref.json',JSON.stringify([...ref].map(([k,v])=>[G[k],[...v]])));
const byp={};for(const[g,p]of Object.entries(G))byp[p]=g;
const orf=Object.keys(M).filter(k=>!ref.has(byp[k.split('#')[0]]));const pre={};orf.forEach(k=>{const p=b(k).replace(/[_\d].*/,'');pre[p]=(pre[p]||0)+1});
console.log('huerfanas',orf.length,'MB yaml',(orf.reduce((a,k)=>a+M[k].kb,0)/1024).toFixed(1),pre);
console.log('FBX referenciados directo:');for(const p of Object.keys(byp).filter(p=>/\.fbx$/i.test(p)))if(ref.has(byp[p]))console.log(p,[...ref.get(byp[p])].slice(0,3).join(','));
const L=Object.values(M);console.log('total MB vert',(L.reduce((a,m)=>a+m.bytes,0)/1e6).toFixed(1),'verts',L.reduce((a,m)=>a+m.v,0),'tris',L.reduce((a,m)=>a+m.tri,0),'legibles',L.filter(m=>m.read=='1').length,'subs>1',L.filter(m=>m.sub>1).length);
const F={};for(const m of L){const key=m.ch.map((c,i)=>c[3]?['pos','nor','tan','col','uv0','uv1','uv2','uv3','uv4','uv5','uv6','uv7','bw','bi'][i]+c[3]+'f'+c[2]:'').filter(Boolean).join(' ')+' '+(m.v?Math.round(m.bytes/m.v):0)+'B';(F[key]??=[0,0]);F[key][0]++;F[key][1]+=m.v}console.log(Object.entries(F).sort((a,b)=>b[1][1]-a[1][1]).slice(0,12));
const vis=I.filter(i=>i.act&&i.en=='1');console.log('v/t ratio escena',vis.reduce((a,i)=>a+(i.v||0),0));
const mm={};vis.forEach(i=>i.mats.forEach(m=>mm[m]=(mm[m]||0)+1));console.log('materiales',Object.keys(mm).length,Object.entries(mm).sort((a,b)=>b[1]-a[1]).slice(0,40).map(x=>x.join(':')).join(' '));
const g3={};vis.filter(i=>/ToolPen|InkwellFixedNormal|ToolRag|TowerMap_Board|Prop_SmallBox|BookLantern/.test(i.mesh)).forEach(i=>{const k=b(i.mesh)+' <- '+i.p.split('/').slice(0,4).join('/');g3[k]=(g3[k]||0)+1});console.log(g3);
const C=JSON.parse(fs.readFileSync(SP+'/coll.json'));console.log('meshcolliders',C.length,'convex',C.filter(c=>c.cx=='1').length,'top noconvex',C.filter(c=>c.cx!='1').sort((a,b)=>(b.tri||0)-(a.tri||0)).slice(0,15).map(c=>c.tri+' '+c.p));
const ns=vis.filter(i=>{const s=(i.scale||'').match(/-?[\d.e-]+/g)?.map(Number);return s&&s.some(x=>x<0)});console.log('escala negativa',ns.length,ns.slice(0,8).map(i=>i.p));
const st={};vis.forEach(i=>st[i.stat]=(st[i.stat]||0)+1);console.log('static flags',st);

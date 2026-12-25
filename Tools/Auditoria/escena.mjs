import fs from 'fs';import path from 'path';import crypto from 'crypto';
const SP=process.argv[2];
const walk=d=>fs.readdirSync(d,{withFileTypes:true}).flatMap(e=>e.isDirectory()?walk(path.join(d,e.name)):[path.join(d,e.name)]);
const files=walk('Assets');const guid={};
for(const f of files)if(f.endsWith('.meta')){const m=/guid: (\w+)/.exec(fs.readFileSync(f,'utf8').slice(0,300));if(m)guid[m[1]]=f.slice(0,-5).replace(/\\/g,'/')}
const meshes={};
for(const f of files.filter(f=>f.includes('Generated')&&f.endsWith('.asset'))){
 const t=fs.readFileSync(f,'utf8');
 for(const doc of t.split(/^--- /m)){ const h=/^!u!43 &(-?\d+)/.exec(doc); if(!h)continue;
  const g=(r)=>{const m=r.exec(doc);return m?m[1]:null};
  const idx=[...doc.matchAll(/indexCount: (\d+)/g)].reduce((a,m)=>a+ +m[1],0);
  const ib=g(/m_IndexBuffer: (\w*)/)||'',vd=g(/_typelessdata: (\w*)/)||'';
  const ch=[...(/m_Channels:([\s\S]*?)m_DataSize/.exec(doc)?.[1]||'').matchAll(/stream: (\d+)\s+offset: (\d+)\s+format: (\d+)\s+dimension: (\d+)/g)].map(m=>[+m[1],+m[2],+m[3],+m[4]&15]);
  meshes[f.replace(/\\/g,'/')+'#'+h[1]]={name:g(/m_Name: (.*)/)?.trim(),tri:idx/3,v:+g(/m_VertexCount: (\d+)/),sub:[...doc.matchAll(/indexCount: /g)].length,read:g(/m_IsReadable: (\d)/),comp:g(/m_MeshCompression: (\d)/),bytes:vd.length/2,ext:g(/m_LocalAABB:[\s\S]*?m_Extent: \{(.*?)\}/),ch,hash:crypto.createHash('md5').update(ib+vd).digest('hex').slice(0,12),kb:Math.round(doc.length/1024)}
 }}
fs.writeFileSync(SP+'/meshes.json',JSON.stringify(meshes));fs.writeFileSync(SP+'/guid.json',JSON.stringify(guid));
// scene
const S=fs.readFileSync('Assets/_Project/Scenes/Pradera.unity','utf8').split(/^--- /m).slice(1);
const go={},tr={},mf=[],mr={},lod=[],mc=[];
for(const d of S){const h=/^!u!(\d+) &(-?\d+)/.exec(d);if(!h)continue;const id=h[2];const G=/m_GameObject: \{fileID: (-?\d+)/.exec(d)?.[1];
 if(h[1]=='1')go[id]={n:/m_Name: (.*)/.exec(d)?.[1]?.trim(),act:/m_IsActive: (\d)/.exec(d)?.[1],stat:/m_StaticEditorFlags: (\d+)/.exec(d)?.[1]};
 else if(h[1]=='4'||h[1]=='224'){tr[id]={go:G,f:/m_Father: \{fileID: (-?\d+)/.exec(d)?.[1],s:/m_LocalScale: \{(.*?)\}/.exec(d)?.[1]}}
 else if(h[1]=='33')mf.push({go:G,m:/m_Mesh: \{fileID: (-?\d+)(?:, guid: (\w+))?/.exec(d)});
 else if(h[1]=='23'){mr[G]={en:/m_Enabled: (\d)/.exec(d)?.[1],sh:/m_CastShadows: (\d)/.exec(d)?.[1],mats:[...(/m_Materials:([\s\S]*?)m_StaticBatchInfo/.exec(d)?.[1]||'').matchAll(/guid: (\w+)/g)].map(m=>m[1])}}
 else if(h[1]=='205')lod.push(d); else if(h[1]=='64')mc.push({go:G,m:/m_Mesh: \{fileID: (-?\d+)(?:, guid: (\w+))?/.exec(d),cx:/m_Convex: (\d)/.exec(d)?.[1]});}
const g2t={};for(const[k,t]of Object.entries(tr))g2t[t.go]=k;
const pth=g=>{let p=[],t=g2t[g],a=true;while(t&&tr[t]){const o=go[tr[t].go];p.unshift(o?.n);if(o?.act=='0')a=false;t=tr[t].f}return[p,a]};
const inst=mf.map(x=>{const[p,a]=pth(x.go);const k=x.m&&x.m[2]?(guid[x.m[2]]||x.m[2])+'#'+x.m[1]:'internal#'+x.m?.[1];const r=mr[x.go];return{p:p.join('/'),act:a,mesh:k,tri:meshes[k]?.tri,v:meshes[k]?.v,en:r?.en,sh:r?.sh,mats:(r?.mats||[]).map(g=>path.basename(guid[g]||g)),stat:go[x.go]?.stat,scale:tr[g2t[x.go]]?.s}});
fs.writeFileSync(SP+'/inst.json',JSON.stringify(inst));fs.writeFileSync(SP+'/coll.json',JSON.stringify(mc.map(x=>({p:pth(x.go)[0].join('/'),cx:x.cx,tri:meshes[(guid[x.m?.[2]]||'')+'#'+x.m?.[1]]?.tri,mesh:(guid[x.m?.[2]]||x.m?.[2])}))));
console.log('meshes',Object.keys(meshes).length,'inst',inst.length,'lodgroups',lod.length);
const vis=inst.filter(i=>i.act&&i.en=='1');console.log('visibles',vis.length,'tris',vis.reduce((a,i)=>a+(i.tri||0),0),'sin malla conocida',vis.filter(i=>i.tri==null).length, 'sombra', vis.filter(i=>i.sh!='0').length);
const grp=(f)=>{const o={};for(const i of vis){const k=f(i);(o[k]??=[0,0]);o[k][0]++;o[k][1]+=i.tri||0}return Object.entries(o).sort((a,b)=>b[1][1]-a[1][1]).slice(0,45).map(([k,v])=>v.join('\t')+'\t'+k).join('\n')};
console.log(grp(i=>i.p.split('/').slice(0,3).join('/')));console.log('--- por malla');console.log(grp(i=>i.mesh.replace('Assets/_Project/Art/Generated/','')));
console.log('--- sin malla conocida');const u={};vis.filter(i=>i.tri==null).forEach(i=>u[i.mesh]=(u[i.mesh]||0)+1);console.log(Object.entries(u).sort((a,b)=>b[1]-a[1]).slice(0,30));

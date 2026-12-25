// Uso: node Tools/Auditoria/volcar_generadas.mjs <carpeta de escena.mjs> <regex de nombre> <salida.json>  -> [{n,P,T,C,tri,used}] para laminas.py (modo gen) y props31_laminas.py
import fs from 'fs';const [,,A,re,out]=process.argv;const M=JSON.parse(fs.readFileSync(A+'/meshes.json')),I=JSON.parse(fs.readFileSync(A+'/inst.json'));
const R=new RegExp(re);const used={};I.forEach(i=>used[i.mesh]=(used[i.mesh]||0)+1);const res=[];
for(const k of Object.keys(M).filter(k=>R.test(k.split('/').pop().split('.')[0]))){
 const t=fs.readFileSync(k.split('#')[0],'utf8');const m=M[k];
 const ib=Buffer.from(/m_IndexBuffer: (\w*)/.exec(t)[1],'hex'),vb=Buffer.from(/_typelessdata: (\w*)/.exec(t)[1],'hex');
 const i32=/m_IndexFormat: (\d)/.exec(t)?.[1]=='1';const T=[];for(let i=0;i<ib.length;i+=i32?4:2)T.push(i32?ib.readUInt32LE(i):ib.readUInt16LE(i));
 const size=[4,2,1,1,2,2,1,1,2,2,4,4];const st=[0,0,0,0];m.ch.forEach(c=>{if(c[3])st[c[0]]=Math.max(st[c[0]],c[1]+size[c[2]]*c[3])});st.forEach((x,i)=>st[i]=Math.ceil(x/4)*4);
 const base=[];let o=0;for(let s=0;s<4;s++){base[s]=o;o+=st[s]*m.v;o=Math.ceil(o/16)*16}
 const half=h=>{const s=h>>15?-1:1,e=h>>10&31,f=h&1023;return e?s*2**(e-15)*(1+f/1024):s*2**-14*f/1024};
 const rd=(c,v,j)=>{const p=base[c[0]]+v*st[c[0]]+c[1]+j*size[c[2]];return c[2]==0?vb.readFloatLE(p):c[2]==1?half(vb.readUInt16LE(p)):c[2]==2?vb[p]/255:0};
 const P=[],C=[];for(let v=0;v<m.v;v++){for(let j=0;j<3;j++)P.push(+rd(m.ch[0],v,j).toFixed(5));for(let j=0;j<3;j++)C.push(m.ch[3][3]?+rd(m.ch[3],v,j).toFixed(4):.6)}
 res.push({n:m.name,P,T,C,tri:m.tri,used:used[k]||0})}
fs.writeFileSync(out,JSON.stringify(res));console.log(res.map(r=>r.n+' '+r.tri+'t x'+r.used).join('\n'));

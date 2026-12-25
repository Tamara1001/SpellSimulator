import bpy,bmesh,sys,os,json,hashlib,re,struct
from mathutils import Vector
a=sys.argv[sys.argv.index('--')+1:]; out=a[0]; files=open(a[1]).read().split('\n'); res=[]
for f in files:
    f=f.strip()
    if not f: continue
    bpy.ops.wm.read_factory_settings(use_empty=True)
    raw=open(f,'rb').read()
    r={'f':f,'kb':len(raw)//1024,'md5':hashlib.md5(raw).hexdigest(),'objs':[]}
    r['fbxver']=struct.unpack('<I',raw[23:27])[0] if raw[:6]==b'Kaydar' else 'ascii'
    def prop(n):
        i=raw.find(n)
        if i<0: return None
        j=raw.find(b'D',i+len(n)); 
        # S type S label S flags then D value
        k=i+len(n)
        for _ in range(3):
            if raw[k:k+1]!=b'S': return None
            L=struct.unpack('<I',raw[k+1:k+5])[0]; k+=5+L
        t=raw[k:k+1]
        return struct.unpack('<d',raw[k+1:k+9])[0] if t==b'D' else struct.unpack('<i',raw[k+1:k+5])[0] if t==b'I' else None
    r['unit']=prop(b'UnitScaleFactor'); r['up']=prop(b'UpAxis'); r['front']=prop(b'FrontAxis')
    m=re.search(rb'(Blender[^\x00]{0,60}|Autodesk[^\x00]{0,40}|Maya[^\x00]{0,30}|3ds Max[^\x00]{0,20})',raw); r['app']=m.group(1).decode('latin1')[:50] if m else None
    try: bpy.ops.wm.fbx_import(filepath=f)
    except Exception as e:
        r['err']=str(e)[:200]; res.append(r); continue
    r['actions']=len(bpy.data.actions); r['arm']=[len(o.data.bones) for o in bpy.data.objects if o.type=='ARMATURE']; r['empties']=[o.name for o in bpy.data.objects if o.type=='EMPTY']
    r['images']=[i.name for i in bpy.data.images]
    seen={}
    for o in bpy.data.objects:
        if o.type!='MESH': continue
        me=o.data; bm=bmesh.new(); bm.from_mesh(me)
        d={'n':o.name,'par':o.parent.name if o.parent else None,'mats':[s.material.name if s.material else None for s in o.material_slots],'uv':len(me.uv_layers),'col':[c.name for c in me.color_attributes],'v':len(bm.verts)}
        d['usedmats']=len({p.material_index for p in me.polygons})
        d['tri']=sum(len(p.vertices)-2 for p in me.polygons); d['ngon']=sum(len(p.vertices)>4 for p in me.polygons)
        d['scale']=[round(x,4) for x in o.scale]; d['rot']=[round(x,3) for x in o.rotation_euler]
        mw=o.matrix_world; vs=[mw@v.co for v in me.vertices]
        if vs:
            mn=[min(v[i] for v in vs) for i in range(3)]; mx=[max(v[i] for v in vs) for i in range(3)]
            d['min']=[round(x,4) for x in mn]; d['max']=[round(x,4) for x in mx]
        # split-corner count = GPU verts approx
        cn=me.corner_normals; uvl=me.uv_layers.active.data if me.uv_layers else None
        S=set()
        for i,l in enumerate(me.loops):
            n=cn[i].vector; S.add((l.vertex_index,round(n.x,2),round(n.y,2),round(n.z,2))+((round(uvl[i].uv.x,4),round(uvl[i].uv.y,4)) if uvl else ()))
        d['gpuv']=len(S)
        d['smooth']=sum(p.use_smooth for p in me.polygons)/max(1,len(me.polygons))
        bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=1e-5)
        d['deg']=sum(fc.calc_area()<1e-10 for fc in bm.faces)
        d['loose']=sum(not v.link_faces for v in bm.verts)
        d['open']=sum(len(e.link_faces)==1 for e in bm.edges); d['nm']=sum(len(e.link_faces)>2 for e in bm.edges); d['edges']=len(bm.edges)
        # islands w/ negative volume
        bm.verts.ensure_lookup_table(); vis=set(); neg=0; isl=0
        for fc in bm.faces:
            if fc in vis: continue
            st=[fc]; vis.add(fc); fs=[]
            while st:
                q=st.pop(); fs.append(q)
                for e in q.edges:
                    for g in e.link_faces:
                        if g not in vis: vis.add(g); st.append(g)
            isl+=1
            if all(len(e.link_faces)==2 for q in fs for e in q.edges):
                vol=0
                c0=fs[0].verts[0].co
                for q in fs:
                    p=[v.co-c0 for v in q.verts]
                    for i in range(1,len(p)-1): vol+=p[0].dot(p[i].cross(p[i+1]))
                if vol<-1e-9: neg+=1
        d['isl']=isl; d['neg']=neg
        # duplicate signature independent of position; & scale
        P=sorted([tuple(v.co) for v in me.vertices]) if vs else []
        if P:
            c=[sum(p[i] for p in P)/len(P) for i in range(3)]
            s=max(max(abs(p[i]-c[i]) for p in P) for i in range(3)) or 1
            sg=sorted(tuple(round((p[i]-c[i])/s,2)+0.0 for i in range(3)) for p in P)
            d['sigS']=hashlib.md5(repr((sg,d['tri'])).encode()).hexdigest()[:10]
            sg=sorted(tuple(round((p[i]-c[i]),3)+0.0 for i in range(3)) for p in P)
            d['sig']=hashlib.md5(repr((sg,d['tri'])).encode()).hexdigest()[:10]
        bm.free(); r['objs'].append(d)
    res.append(r)
json.dump(res,open(out,'w'))

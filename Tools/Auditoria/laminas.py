import bpy,sys,json,math
from mathutils import Vector
a=sys.argv[sys.argv.index('--')+1:]; mode,src,out,cols=a[0],a[1],a[2],int(a[3]); lo=int(a[4]) if len(a)>4 else 0; hi=int(a[5]) if len(a)>5 else 9999
bpy.ops.wm.read_factory_settings(use_empty=True); sc=bpy.context.scene
def vmat():
    m=bpy.data.materials.new('v'); m.use_nodes=True; nt=m.node_tree; b=nt.nodes['Principled BSDF']; b.inputs['Roughness'].default_value=.9
    c=nt.nodes.new('ShaderNodeVertexColor'); c.layer_name='Col'; g=nt.nodes.new('ShaderNodeGamma'); g.inputs[1].default_value=2.2
    nt.links.new(c.outputs[0],g.inputs[0]); nt.links.new(g.outputs[0],b.inputs['Base Color']); return m
VM=vmat(); items=[]
if mode=='gen':
    for d in json.load(open(src))[lo:hi]:
        me=bpy.data.meshes.new(d['n']); P=d['P']; T=d['T']; n=len(P)//3
        me.from_pydata([(P[3*i],P[3*i+2],P[3*i+1]) for i in range(n)],[],[(T[i],T[i+2],T[i+1]) for i in range(0,len(T),3)])
        c=me.color_attributes.new('Col','FLOAT_COLOR','POINT'); C=d['C']
        c.data.foreach_set('color',[x for i in range(n) for x in (min(1,C[3*i]),min(1,C[3*i+1]),min(1,C[3*i+2]),1)])
        me.materials.append(VM); o=bpy.data.objects.new(d['n'],me); sc.collection.objects.link(o); items.append(([o],f"{d['n']}  {int(d['tri'])}t x{d['used']}"))
else:
    for f in open(src).read().split('\n'):
        f=f.strip()
        if not f: continue
        bef=set(bpy.data.objects); bpy.ops.wm.fbx_import(filepath=f); new=[o for o in bpy.data.objects if o not in bef]
        import re
        ms=[o for o in new if o.type=='MESH' and not re.search(r'^(COL_|F_|SLOT_)|_Tinta|^OL_|WHA_Ink',o.name)]
        for o in new:
            if o not in ms: o.hide_render=True
        for o in ms:
            mw=o.matrix_world.copy(); o.parent=None; o.matrix_world=mw
        items.append((ms,f.split('/')[-1][:-4]+f"  {sum(len(p.vertices)-2 for o in ms for p in o.data.polygons)}t"))
bpy.context.view_layer.update()
tm=bpy.data.materials.new('t'); tm.use_nodes=True; tm.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=(0,0,0,1)
ang=math.radians(35); el=math.radians(22)
fwd=Vector((math.sin(ang)*math.cos(el),math.cos(ang)*math.cos(el),-math.sin(el))); right=Vector((math.cos(ang),-math.sin(ang),0)); up=right.cross(fwd)
rows=math.ceil(len(items)/cols)
for i,(os_,lab) in enumerate(items):
    pts=[o.matrix_world@v.co for o in os_ for v in o.data.vertices]
    if not pts: continue
    r=[p.dot(right) for p in pts]; u=[p.dot(up) for p in pts]; w=[p.dot(fwd) for p in pts]
    s=.86/max(max(r)-min(r),(max(u)-min(u)),1e-6); c=right*(max(r)+min(r))/2+up*(max(u)+min(u))/2+fwd*(max(w)+min(w))/2
    t=right*(i%cols)+up*(-(i//cols)*1.08)
    from mathutils import Matrix
    M=Matrix.Translation(t)@Matrix.Scale(s,4)@Matrix.Translation(-c)
    for o in os_: o.matrix_world=M@o.matrix_world
    cu=bpy.data.curves.new('l','FONT'); cu.body=lab; cu.size=.055; cu.align_x='CENTER'; cu.materials.append(tm); l=bpy.data.objects.new('l',cu); sc.collection.objects.link(l)
    from mathutils import Matrix
    R=Matrix((right,up,-fwd)).transposed().to_4x4(); l.matrix_world=Matrix.Translation(t-up*.5-fwd*2)@R
from mathutils import Matrix
cam=bpy.data.cameras.new('c'); cam.type='ORTHO'; co=bpy.data.objects.new('c',cam); sc.collection.objects.link(co); W=cols*1.02; Hh=rows*1.08
cam.ortho_scale=max(W,Hh); co.matrix_world=Matrix.Translation(right*(cols-1)/2-up*((rows-1)*1.08/2+.03)-fwd*20)@Matrix((right,up,-fwd)).transposed().to_4x4(); cam.clip_end=100; sc.camera=co
su=bpy.data.lights.new('s','SUN'); su.energy=3; su.angle=.05; s=bpy.data.objects.new('s',su); sc.collection.objects.link(s); s.rotation_euler=(math.radians(50),0,math.radians(10))
wd=bpy.data.worlds.new('w'); wd.use_nodes=True; wd.node_tree.nodes['Background'].inputs[0].default_value=(.72,.74,.8,1); wd.node_tree.nodes['Background'].inputs[1].default_value=.75; sc.world=wd
sc.render.engine='CYCLES'; sc.cycles.device='CPU'; sc.cycles.samples=12; sc.cycles.use_denoising=False; sc.cycles.max_bounces=1; sc.render.threads_mode='FIXED'; sc.render.threads=3
px=300; sc.render.resolution_x=int(W*px); sc.render.resolution_y=int(Hh*px); sc.view_settings.view_transform='Standard'
sc.render.filepath=out; bpy.ops.render.render(write_still=True)

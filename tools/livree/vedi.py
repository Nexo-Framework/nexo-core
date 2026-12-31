import bpy,sys,os,numpy as np
from mathutils import Vector
W=os.path.dirname(os.path.abspath(__file__));sys.path.insert(0,W)
bpy.ops.wm.read_factory_settings(use_empty=True);S=bpy.context.scene
w=bpy.data.worlds.new('w');S.world=w;w.use_nodes=True;w.node_tree.nodes['Background'].inputs[0].default_value=(.8,.85,.9,1)
c=bpy.data.cameras.new('c');C=bpy.data.objects.new('c',c);S.collection.objects.link(C);S.camera=C;c.lens=50
S.render.engine='CYCLES';S.cycles.samples=6;S.cycles.use_denoising=True;S.cycles.max_bounces=2;S.render.resolution_x=640;S.render.resolution_y=400;S.view_settings.view_transform='Standard';S.render.threads_mode='FIXED';S.render.threads=4
for v in sys.argv[sys.argv.index('--')+1:]:
    a=np.array([[float(x) for x in l.split()] for l in open(f'{W}/tex/{v}.tri') if l[0]!='#']);n=len(a)
    me=bpy.data.meshes.new(v);me.from_pydata(a[:,:3].tolist(),[],np.arange(n).reshape(-1,3).tolist());u=me.uv_layers.new();q=a[:,-2:].copy();q[:,1]=1-q[:,1];u.data.foreach_set('uv',q.ravel().astype('f4'))
    m=bpy.data.materials.new(v);m.use_nodes=True;N=m.node_tree;i=N.nodes.new('ShaderNodeTexImage');i.image=bpy.data.images.load(f'{W}/png/{v}.png');N.links.new(i.outputs[0],N.nodes['Principled BSDF'].inputs['Base Color']);N.nodes['Principled BSDF'].inputs['Roughness'].default_value=.4;me.materials.append(m)
    o=bpy.data.objects.new(v,me);S.collection.objects.link(o);lo,hi=a[:,:3].min(0),a[:,:3].max(0);ce=Vector((lo+hi)/2);L=float(hi[1]-lo[1])
    for k,d in {'sx':(-1,.15,.12),'dx':(1,.15,.12),'fr':(-.35,1,.6),'di':(.6,-1,.5)}.items():
        D=Vector(d).normalized()*L*1.65;C.location=ce+D;C.rotation_euler=(-D).to_track_quat('-Z','Y').to_euler();S.render.filepath=f'{W}/viste/{v}_{k}.png';bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(o)

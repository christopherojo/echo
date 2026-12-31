"""Optional opening variant. Called by build_echo_guard.py -- --opening."""
from math import sin, cos, pi, exp
import bpy, bmesh, json, math, os
from mathutils import Vector, Matrix
from pathlib import Path
import echo_art as art
from echo_art import glow, toon, segment
import sword_swings as sw

ROOT=Path(__file__).parent
FBX=ROOT/'FBX'
FBX.mkdir(exist_ok=True)

def sculpt(name,vertices,faces,material,smooth=False):
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata(vertices,[],faces)
    bm=bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:])
    bm.to_mesh(mesh)
    bm.free()
    o=bpy.data.objects.new(name,mesh)
    bpy.context.scene.collection.objects.link(o)
    art.finish(o,material,smooth=smooth)
    return o

def upgrade(g):
    rig=g['rig']
    for obj in list(g['mask_parts'])+[o for o in g['guard_col'].objects if o.name.startswith('Fragment')]:
        bpy.data.objects.remove(obj,do_unlink=True)
    ez=g['eye_z']
    front=g['on_mask'](0,ez).y+.009
    print('Crown landmarks',g['EYES'],front,ez,g['hc'],g['hr'])
    # Curved ivory with a shallow central ridge, recessed orbit and softly bevelled perimeter.
    def point(x,z,lift=0):
        y=front-5.3*x*x-2.03*(z+.012)**2+.004*exp(-(x/.013)**2-((z+.018)/.04)**2)
        y-=.005*exp(-((abs(x)-.032)/.021)**2-(z/.014)**2)
        return Vector((x,y+lift,ez+z))
    def plate(name,rx,top,bottom,offset,mat):
        verts=[point(0,-.019,offset)]
        faces=[]
        n=48
        for i in range(1,18):
            u=min(i/16,1)
            for j in range(n):
                a=2*pi*j/n
                h=cos(a)
                z=-.019+u*h*(top+.019 if h>0 else bottom-.019)
                x=rx*u*sin(a)*(1-.27*max(0,-h)**2)
                verts.append(point(x,z,offset-(.004 if i==17 else 0)))
                p=1+(i-1)*n+j
                q=1+(i-1)*n+(j+1)%n
                faces.append((0,p,q) if i==1 else (p-n,p,q,q-n))
        faces.append(tuple(range(1+16*n,1+17*n)))
        rig(sculpt(name,verts,faces,mat,True),'Head')
    plate('Lining',.086,.079,.122,-.012,toon('void'))
    plate('Porcelain',.074,.068,.111,0,toon('mask'))
    def panel(name,pts,h,mat):
        # Finely sampled edges keep the eye graphic tight to the compound curve.
        c=Vector((sum(p[0] for p in pts)/len(pts),sum(p[1] for p in pts)/len(pts)))
        edge=[Vector(a).lerp(Vector(b),j/4) for a,b in zip(pts,pts[1:]+pts[:1]) for j in range(4)]
        verts=[point(*c,h)]
        faces=[]
        N=len(edge)
        for k in range(1,5):
            for i,v in enumerate(edge):
                verts.append(point(*c.lerp(v,k/4),h))
                a=1+(k-1)*N+i;b=1+(k-1)*N+(i+1)%N
                faces.append((0,a,b) if k==1 else (a-N,a,b,b-N))
        ob=sculpt(name,verts,faces,mat,True)
        if sum(p.normal.y for p in ob.data.polygons)<0:ob.data.flip_normals()
        ob.modifiers.new('Lip','SOLIDIFY').thickness=.0007
        rig(ob,'Head')
    for s in [-1,1]:
        eye=[(.011,-.004),(.022,.006),(.041,.011),(.056,.012),(.049,-.004),(.033,-.012),(.018,-.011)]
        panel('Socket',[(s*x,z) for x,z in eye],.002,toon('void'))
        panel('EyeLight',[(s*x,z) for x,z in [(.021,-.006),(.031,.003),(.044,.006),(.038,-.003),(.029,-.007)]],.0034,glow('echo',3.0))
    def line(points,width,mat):
        for p,q in zip(points,points[1:]):
            rig(segment('Incision',point(*p,.0021),point(*q,.0021),width,mat,6),'Head')
    line([(-.03,.06),(-.022,.044),(-.031,.034),(-.026,.019),(-.034,.006)],.00145,toon('void'))
    line([(-.03,-.009),(-.018,-.024),(-.026,-.044),(-.012,-.056),(-.021,-.083),(-.011,-.105)],.00168,toon('void'))
    line([(-.026,-.044),(-.04,-.042),(-.049,-.048)],.001,toon('crest'))
    line([(-.011,.041),(0,.052),(.012,.041),(.003,.031)],.00165,toon('crest'))
    line([(-.014,.033),(.013,.049)],.0013,toon('void'))
    line([(-.005,.032),(.015,.043)],.00083,toon('void'))
    # Cuff folds stay shaped even with runtime cloth off.
    for o in g['guard_col'].objects:
        if o.name.startswith('Trousers'):
            for v in o.data.vertices:
                x,y,z=v.co
                w=exp(-((z-.39)/.14)**2)
                v.co.y+=.009*w*sin(65*z+14*x)*(1 if y>0 else -1)
        if o.name.startswith('Hood'):
            for v in o.data.vertices:
                x,y,z=v.co
                v.co.x*=1+.035*sin(49*z+7*y)
                if y<g['hc'].y:v.co.y-=.018*exp(-((z-ez)/.085)**2)
    g['scene'].render.fps=30

def preview(g):
    sc=g['scene']
    sc.eevee.taa_render_samples=5
    sc.render.use_freestyle=False
    g['pose'](g['swings']['Guard_Idle'],0)
    z=g['armature'].pose.bones['Head'].head.z+.073
    g['shoot'](str(ROOT/'Mask.png'),12,Vector((0,.055,z)),.435,(660,660),.23)
    g['shoot'](str(ROOT/'Guard.png'),32,Vector((0,0,.85)),2.25,(840,840),1.4)



"""Sample the deformed characters against the Unity hurdle envelope."""
import bpy,json,numpy as np
from pathlib import Path
here=Path(__file__).resolve().parent
bpy.ops.wm.open_mainfile(filepath=str(here/'Tutorial.blend'))
sc=bpy.context.scene
report={}
for rig,land in [('Armature',74),('AssassinRig',56)]:
    meshes=[o for o in sc.objects if o.type=='MESH' and o.find_armature()==bpy.data.objects[rig] and not o.hide_render]
    gap=100
    contacts={}
    for f in range(land-30,land+10):
        sc.frame_set(f)
        graph=bpy.context.evaluated_depsgraph_get()
        points=[]
        for obj in meshes:
            o=obj.evaluated_get(graph)
            co=np.empty(len(o.data.vertices)*3,dtype=np.float32)
            o.data.vertices.foreach_get('co',co)
            m=np.array(o.matrix_world)
            points.append(co.reshape(-1,3)@m[:3,:3].T+m[:3,3])
        x,y,z=np.concatenate(points).T
        above=z[(abs(x)<=1.035)&(abs(y-3)<=.345)]
        if above.size:gap=min(gap,float(above.min()-.63))
        if f in [land-20,land-10,land,land+3,land+8]:
            contacts[f]=[round(float(z.min()),4),round(float(y[z.argmin()]+25),4)]
    report[rig]=dict(meshes=len(meshes),minClearance=gap,lowestHeightAndWorldZ=contacts)
    print(rig,report[rig],flush=True)
    assert 0<gap<2 and abs(contacts[land][0])<.08 and contacts[land][1]>28.345
(here/'vault.json').write_text(json.dumps(report,indent=2))
for f in [15,46,66,74]:
    sc.frame_set(f)
    sc.render.filepath=str(here/('Frame%03d.png'%f))
    bpy.ops.render.render(write_still=True)

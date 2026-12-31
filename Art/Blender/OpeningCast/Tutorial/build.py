"""Echo opening, paired visual memories. Blender 4.2, 30 fps, metres."""
from pathlib import Path
import json,sys,math,bpy
from mathutils import Matrix,Vector,Quaternion
from math import sin,cos,pi
from functools import lru_cache
here=Path(__file__).resolve().parent
src=here.parent
battle='--battle' in sys.argv
if battle:here=here/'LostBattle'
sys.path.insert(0,str(src.parent))
import sword_swings as sw
from sword_swings import V
out=here/'FBX'
out.mkdir(exist_ok=True,parents=True)
bpy.ops.wm.open_mainfile(filepath=str(src/'OpeningDuel.blend'))
bpy.context.preferences.filepaths.save_version=0
sc=bpy.context.scene
sc.render.fps=30
guard=bpy.data.objects['Armature']
ass=bpy.data.objects['AssassinRig']
pair=[guard,ass]
for obj in sc.objects:
    if obj.type=='MESH':obj.hide_viewport=True
for a in pair:
    a.animation_data_clear()
    a.matrix_world=Matrix.Identity(4)
    for b in a.pose.bones:b.matrix_basis=Matrix.Identity(4)
wanted=['Sprint_Loop','Death01','Guard_Idle','Sword_Idle','Slash1','Slash2','Finisher','Lunge','Hit_Chest','Parry']
with bpy.data.libraries.load(str(src/'echo_guard.blend')) as (s,d):
    d.actions=[x for x in s.actions if x.split('|')[-1] in wanted]
acts={a.name.split('|')[-1]:a for a in bpy.data.actions}
# A planted outside foot, a low cross-step, then a trailing foot recovery.
sidestep=[(0,{},'linear'),
 (7,dict(drop=.132,bend=15,twist=-19,shift=(-.12,0,0),r_dir=V(.74,.31,-.63),blade=V(.41,.88,-.12)),'inout'),
 (13,dict(drop=.225,twist=-32,bend=20,shift=(-.10,.04,0),foot_r=(.292,.06,.094),foot_l=(-.28,0,0),l_dir=V(-.89,.3,-.35),blade=V(.54,.65,.19)),'in'),
 (18,dict(shift=(.056,.041,0),drop=.132,foot_l=(-.39,.02,.129),foot_r=(.24,.04,.015),bend=28,twist=-45),'linear'),
 (24,dict(drop=.21,foot_l=(-.16,.02,.025),foot_r=(.086,.02,0),shift=(.12,0,0),bend=23,twist=-35,blade=V(.84,.23,.31)),'out'),
 (34,dict(sw.GUARD,twist=17,drop=.11,blade=V(-.26,.72,.25)),'inout'),
 (45,sw.GUARD,'inout')]
return_step=[(0,{},'linear'),
 (4,dict(drop=.103,twist=15,foot_l=(-.18,0,.09),foot_r=(.089,0,0),shift=(.085,0,0)),'inout'),
 (9,dict(drop=.127,twist=10,foot_l=(-.21,0,0),foot_r=(.256,0,.041),shift=(-.095,0,0)),'linear'),
 (14,dict(drop=.096,twist=7,foot_l=(-.082,0,0),foot_r=(.024,0,.103),shift=(-.078,0,0)),'out'),
 (18,{},'inout'),(23,sw.GUARD,'out')]
vault=[
 (0,dict(drop=.17,bend=30,foot_l=(0,.08,.12),foot_r=(0,.12,0),
         blade=V(.42,-.94,-.14),r_dir=V(.5,-.6,-.65),l_dir=V(-.5,.8,-.3)),'linear'),
 (4,dict(drop=.04,bend=15,foot_l=(0,.23,.28),foot_r=(0,-.13,0)),'in'),
 (13,dict(drop=.09,bend=28,foot_l=(0,.25,.47),foot_r=(0,-.11,.32),
          twist=-14,l_dir=V(-.8,.42,.25),blade=V(.25,-1,.16)),'out'),
 (24,dict(drop=.05,bend=16,foot_l=(0,.08,0),foot_r=(0,-.19,.16),twist=4),'in'),
 (27,dict(drop=.22,bend=34,foot_l=(0,-.22,0),foot_r=(0,.12,.08),l_dir=V(-.5,.6,-.6)),'out'),
 (32,dict(drop=.09,bend=19,foot_l=(0,-.32,.12),foot_r=(0,.28,0)),'inout')]
sw.SWINGS={'Sidestep':dict(keys=sidestep),'Recover':dict(keys=return_step),'Vault':dict(keys=vault)}
acts.update(sw.build_swings(guard,acts['Sword_Idle']))
names=[b.name for b in guard.data.bones]
rest={b.name:b.matrix_local.copy() for b in guard.data.bones}
parent={b.name:b.parent.name if b.parent else None for b in guard.data.bones}
relative={n:rest[parent[n]].inverted()@rest[n] if parent[n] else rest[n] for n in names}
# Same blade axis used to build the fragmented assassin weapon.
armdata=guard.data.bones
grip=sum((armdata[f'{f}_01_r'].head_local for f in ('index','middle','ring','pinky')),Vector())/4+Vector((-.035,0,-.035))
rotation=Matrix.Rotation(-pi/2,4,'X')
bind=rest['hand_r'].inverted()@Matrix.Translation(grip-rotation.to_3x3()@Vector((0,0,-.13)))@rotation
curves={}
for name,ac in acts.items():
    channels={}
    for c in ac.fcurves:
        k=c.data_path.split('"')
        if len(k)!=3 or k[1] not in names:continue
        if k[2]=='].rotation_quaternion':i=c.array_index
        elif k[2]=='].location' and k[1] in ['root','pelvis']:i=4+c.array_index
        else:continue
        channels.setdefault(k[1],{})[i]=c
    curves[name]=channels
@lru_cache(None)
def sample(name,t):
    result={}
    for n in names:
        vals=[1,0,0,0,0,0,0]
        grip=n.endswith('_r') and n.split('_')[0] in ('index','middle','ring','pinky','thumb')
        for j,c in curves['Sword_Idle' if grip else name].get(n,{}).items():
            vals[j]=c.evaluate(1 if grip else t)
        result[n]=(Quaternion(vals[:4]).normalized(),Vector(vals[4:]))
    return result
def interp(a,b,t):
    return {n:(a[n][0].slerp(b[n][0],t),a[n][1].lerp(b[n][1],t)) for n in names}
def ease(t):return t*t*(3-2*t)
def clamp(t):return min(1,max(t,0))
def ramp(t,a,b):return ease(clamp((t-a)/(b-a)))
def path(t,keys):
    for (f,u),(g,v) in zip(keys,keys[1:]):
        if t<=g:return u.lerp(v,ramp(t,f,g))
    return keys[-1][1].copy()
def pose(t,keys):
    for (f,u),(g,v) in zip(keys,keys[1:]):
        if t<=g:return interp(u,v,ramp(t,f,g))
    return keys[-1][1]
def place(p,x=0,y=0,yaw=0,z=0):
    q,l=p['root']
    mat=rest['root'].inverted()@Matrix.Translation((x,y,z))@Matrix.Rotation(yaw,4,'Z')@rest['root']@Matrix.LocRotScale(l,q,None)
    return dict(p,root=(mat.to_quaternion(),mat.translation))
def world(p,n):
    q,v=p[n]
    local=relative[n]@Matrix.LocRotScale(v,q,None)
    return world(p,parent[n])@local if parent[n] else local
def blade(p):return world(p,'hand_r')@bind
def steel(p,l):return blade(p)@Vector((0,0,l))
def distance(p,q):return (p-q).length
def xy(x,y):return Vector((x,y))
idle=sample('Guard_Idle',0)
ready=sample('MemoryAssassin',0)
origin=xy(0,0)
base=Vector(json.loads((src/'blocking.json').read_text())['pivotBlender'][:2])
def opponent(p,at=base,yaw=pi):return place(p,*at,yaw)
def pursuit(t):
    def cross(f,lead):
        # Root passes Y=3 at apex. Brake over two steps on the far paving.
        u=clamp((f-54)/20)
        speed=11.76/64
        brake=16 if lead else 12
        v=clamp((f-74)/brake)
        y=3+speed*(min(f,74)-64+brake*(v-v*v/2))
        running=sample('Sprint_Loop',1+(f*1.36)%20)
        p=interp(running,sample('Vault',max(0,f-50)),ramp(f,45,50))
        p=interp(p,ready if lead else idle,ramp(f,79,74+brake))
        x=.37+.42*ramp(f,74,90) if lead else -.35
        lift=(.032 if lead else .009)*ramp(f,45,53)*(1-ramp(f,82,90))
        return place(p,x,y,pi*ramp(f,81,101) if lead else 0,3.8*u*(1-u)+lift)
    return cross(t,False),cross(t+18,True)
# Three blades meet at progressively different heights. Solve using actual gripped weapon axes.
def clash(g,a):
    m=blade(g);n=blade(opponent(a,origin))
    opts=[]
    for i in range(18,88):
        l=i/100;v=m@Vector((0,0,l))
        if abs(n[2][2])<.001:continue
        r=(v.z-n[2][3])/n[2][2]
        if not (.12<r<.86) or .263<r<.345 or .585<r<.678:continue
        dest=(v-n@Vector((0,0,r))).xy
        score=(dest-base-xy(0,.17)).length+.32*(abs(l-.56)+abs(r-.48))
        opts.append((score,l,r,dest))
    if not opts:return None
    return min(opts,key=lambda k:k[0])
def twist_hand(p,d):
    h=world(p,'hand_r').to_quaternion()
    q,v=p['hand_r']
    return dict(p,hand_r=((q@h.inverted()@d@h).normalized(),v))
def low_block():
    p=sample('Sidestep',6)
    return twist_hand(p,blade(p).to_3x3().col[2].rotation_difference(V(-.24,.59,.74)))
blocks=[sample(act,u) for act,ts in [('MemoryGuard',range(10,28)),('Parry',range(1,14)),('MemoryAssassin',range(14,23)),('Lunge',[0,1,2,11,12,13,14,15]),('Slash1',[9,10,11]),('Sidestep',[4,7,8,9])] for u in ts]
blocks.append(low_block())
hits=[]
for frame,move,middle in [(16,'Slash1',8.55),(38,'Slash2',7.02),(64,'Finisher',12.51)]:
    candidates=[]
    for j in range(-10,11):
        f=middle+j*.045
        g=sample(move,f)
        for u,block in enumerate(blocks):
            for angle in [-29,0,30,48]:
                a=twist_hand(block,Quaternion((1,0,0),math.radians(angle)))
                score=clash(g,a)
                if score:
                    normal=blade(g).to_3x3().col[2].cross(blade(opponent(a)).to_3x3().col[2])
                    view=V(6.7,-2.7,5.2)
                    penalty=abs(j)*.002+1.1*max(0,.59-abs(normal.dot(view)))+abs(angle)*.00065
                    candidates.append((score[0]+penalty,g,a,score,f,angle,u))
    _,g,a,(_,l,r,pos),f,act,u=min(candidates,key=lambda k:k[0])
    print('HIT',frame,f,act,u,l,r,pos,flush=True)
    hits.append((frame,g,a,l,r,pos))




# Settle each recoil before the next telegraph. Sample the spin densely so
# quaternion interpolation cannot shortcut the turn.
attack=[(0,idle),(5,sample('Slash1',3)),(11,sample('Slash1',6)),(14,sample('Slash1',7.5)),
        (16,hits[0][1]),(18,hits[0][1]),(22,sample('Slash1',10)),(27,sample('Slash1',14)),
        (33,sample('Slash2',5)),(36,sample('Slash2',6.35)),(38,hits[1][1]),(40,hits[1][1]),
        (43,sample('Slash2',9)),(47,sample('Slash2',13)),(53,sample('Finisher',4))]
attack.extend((t,sample('Finisher',u)) for t,u in [(55,6),(57,7.5),(59,9),(61,10),(62,11),(63,12)])
attack.extend([(64,hits[2][1]),(67,hits[2][1]),(71,sample('Finisher',17)),(75,sample('Finisher',20)),(90,idle)])
defence=[(0,ready)]
footing=[(0,base)]
for i,(f,g,a,l,r,p) in enumerate(hits):
    pause=3 if i==2 else 2
    defence.extend([(f-3,a),(f+pause,a),(f+8,sample('MemoryGuard',29+i*2))])
    footing.extend([(f-4,p),(f+pause,p),(f+9,p+xy(.032,.08+i*.05))])
defence.append((90,ready));footing.append((90,base))
def combo(t):return pose(t,attack),opponent(pose(t,defence),path(t,footing))

# Aim at the *unmoved* guard. Adjust the thrust once and reuse exactly that
# trajectory on both takes. Clip the point against the tunic, not the head.
chest=world(idle,'spine_03').translation+Vector((0,.143,.016))
thrust=sample('Lunge',5)
tip=steel(opponent(thrust),.94)
wrist=world(opponent(thrust),'hand_r').translation
reach=(tip-wrist).length
delta=math.sqrt(reach**2-(wrist.z-chest.z)**2)
strikePos=base+xy(chest.x-wrist.x,chest.y+delta-wrist.y)
wp=opponent(thrust,strikePos)
w=world(wp,'hand_r')
dq=(steel(wp,.94)-w.translation).rotation_difference(chest-w.translation)
strike=twist_hand(wp,dq)
print('Strike',strikePos,chest,steel(strike,.94))
def stab(t):
    return pose(t,[(0,opponent(ready)),(9,opponent(sample('Lunge',0),base+xy(.02,.081))),
                   (19,opponent(sample('Lunge',0),base+xy(.02,.081))),
                   (24,opponent(sample('Lunge',1.48),base)),(29,strike),(32,strike),
                   (39,opponent(sample('Lunge',14),base+xy(0,.13))),(53,opponent(ready))])
def dodge(t):
    f=max(0,min(45,t-9))
    x=1.13*(ramp(f,8,24)-ramp(t,51,73))
    p=sample('Sidestep',f)
    if t>50:
        p=interp(p,sample('Recover',min(23,t-50)),ramp(t,50,54))
    return place(p,x,0,.43*ramp(t,23,36)*(1-ramp(t,50,73)),.079*sin(pi*clamp((f-9)/13))),stab(t)
def parry(t):return sample('MemoryGuard',t),opponent(sample('MemoryAssassin',t))
def death(t):
    # The delayed response repeats the dodge tell but never leaves the attack line.
    if t<=29:
        p=pose(t,[(0,idle),(13,sample('Guard_Idle',25)),(24,sample('Guard_Idle',25)),(29,idle)])
    elif t<41:
        p=pose(t,[(29,idle),(32,sample('Hit_Chest',5)),(36,sample('Hit_Chest',7)),(41,sample('Death01',5))])
    else:p=sample('Death01',min(73,5+(t-41)*1.09))
    a=stab(t) if t<=39 else pose(t,[(39,stab(39)),(54,opponent(sample('MemoryAssassin',31),base+xy(.07,.27))),
                (75,opponent(ready,base+xy(.15,.45))),(98,opponent(ready,base+xy(.15,.45),pi*.65)),
                (120,opponent(ready,base+xy(.15,.45),pi*.65))])
    return place(p,0,-.145*ramp(t,29,41),0,.085*ramp(t,62,70)),a
# Keep a sloping blade out of the stones while the hand remains on the grip.
def clear(p,reach):
    a=world(p,'hand_r').translation
    b=steel(p,reach)
    if b.z>=.039:return p
    v=b-a
    dest=Vector((v.x,v.y,0)).normalized()*math.sqrt(max(0,v.length_squared-(.039-a.z)**2))
    dest.z=.039-a.z
    return twist_hand(p,v.rotation_difference(dest))
roles=['Guard','Assassin']
series=[('Pursuit',90,pursuit,[('lead takeoff',36),('lead apex',46),('lead land',56),('takeoff',54),('apex',64),('land',74),('turn',73)]),('Combo',90,combo,[('cut',16),('return',38),('finish',64)]),
        ('Dodge',75,dodge,[('tell',9),('evade',18),('miss',29)]),('Parry',45,parry,[('bind',18)]),
        ('Death',120,death,[('tell',9),('impact',29),('memory cut',32),('fall',68),('still',105)])]
if battle:
    def duel(t):
        # Rebase the final pursuit steps on the duel court.
        if t<25:
            g,a=pursuit(74+min(t,16))
            motions=(place(g,.35,-5.94),place(a,-.79+base.x,base.y-6.3075))
            return tuple(interp(p,q,ramp(t,6,25)) for p,q in zip(motions,combo(0)))
        if t<115:return combo(t-25)
        if t<125:return tuple(interp(p,q,ramp(t,115,125)) for p,q in zip(combo(90),dodge(0)))
        if t<200:return dodge(t-125)
        if t<212:return tuple(interp(p,q,ramp(t,200,212)) for p,q in zip(dodge(75),parry(0)))
        if t<257:return parry(t-212)
        if t<273:return tuple(interp(p,q,ramp(t,257,273)) for p,q in zip(parry(45),death(0)))
        return death(t-273)
    series=[('LostBattle',393,duel,[('settle',25),('cut',41),('return',63),('finish',89),
        ('tell',134),('evade',143),('miss',154),('bind',230),('repeat',282),('impact',302),('fall',341),('still',378)])]
for m in list(sc.timeline_markers):sc.timeline_markers.remove(m)
meta={'fps':30,'takes':[]}
master=[[],[]]
def store_action(name,frames):
    action=bpy.data.actions.new(name)
    action.use_fake_user=True
    for n in names:
        keys=[]
        for p in frames:
            q,v=p[n]
            q=q.copy()
            if keys and q.dot(keys[-1][0])<0:q.negate()
            keys.append((q,v))
        for j,prop,size in [(0,'rotation_quaternion',4),(1,'location',3)]:
            if j and n not in ('root','pelvis'):continue
            for k in range(size):
                f=action.fcurves.new('pose.bones["'+n+'"].'+prop,index=k,action_group=n)
                f.keyframe_points.add(len(keys))
                f.keyframe_points.foreach_set('co',[v for i,row in enumerate(keys) for v in (float(i),row[j][k])])
                for key in f.keyframe_points:key.interpolation='LINEAR'
                f.update()
    return action
take_names=[]
for title,duration,fn,events in series:
    start=len(master[0])
    sc.timeline_markers.new(title,frame=start)
    for label,t in events:sc.timeline_markers.new(title+' / '+label,frame=start+t)
    frames=[[],[]]
    for t in range(duration+1):
        p,q=fn(t)
        frames[0].append(clear(p,.99));frames[1].append(clear(q,.94))
    report=dict(name=title,first=start,last=start+duration,events=dict(events))
    if battle:
        errors=[distance(steel(frames[0][25+f],l),steel(frames[1][25+f],r)) for f,_,_,l,r,_ in hits]
        errors.extend([distance(steel(frames[0][230],.57),steel(frames[1][230],.47)),distance(steel(frames[1][302],.94),chest)])
        report['contactErrorsMetres']=errors
        assert max(errors)<.001
        report['evadeGap']=abs(world(frames[0][154],'spine_03').translation.x-steel(frames[1][154],.94).x)
        assert report['evadeGap']>.7
    if title=='Combo':
        report['bladeContacts']=[]
        for f,_,_,l,r,_ in hits:
            pos=steel(frames[0][f],l)
            error=distance(pos,steel(frames[1][f],r))
            report['bladeContacts'].append(dict(frame=f,distances=[l,r],metres=list(pos),error=error))
            assert error<.001,error
    if title=='Dodge':
        report['torsoGapAtExtension']=min(abs(world(frames[0][t],'spine_03').translation.x-steel(frames[1][t],.94).x) for t in range(29,33))
        assert report['torsoGapAtExtension']>.7
    if title=='Death':
        report['impactError']=distance(steel(frames[1][29],.94),chest)
        assert report['impactError']<.001
    if title=='Parry':
        report['axisError']=distance(steel(frames[0][18],.57),steel(frames[1][18],.47))
        assert report['axisError']<.001
    for i,role in enumerate(roles):
        take=title+role
        take_names.append(take)
        store_action(take,frames[i])
        master[i].extend(frames[i])
    print('TAKE',report,flush=True)
    meta['takes'].append(report)
(here/'timeline.json').write_text(json.dumps(meta,indent=2))
for ac in list(bpy.data.actions):
    if ac.name not in take_names:bpy.data.actions.remove(ac)
for a in pair:
    a.animation_data_clear()
    for b in a.pose.bones:
        b.rotation_mode='QUATERNION';b.matrix_basis=Matrix.Identity(4)
guard.animation_data_create()
sc.frame_start=0;sc.frame_end=len(master[0])-1
sc.frame_set(0)
bpy.ops.object.select_all(action='DESELECT');guard.select_set(True)
bpy.context.view_layer.objects.active=guard
if '--draft' not in sys.argv:
    bpy.ops.export_scene.fbx(filepath=str(out/('LostBattle.fbx' if battle else 'TutorialMemories.fbx')),use_selection=True,object_types={'ARMATURE'},
        apply_scale_options='FBX_SCALE_ALL',add_leaf_bones=False,bake_anim=True,bake_anim_use_all_actions=True,
        bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0.0,primary_bone_axis='Y',secondary_bone_axis='X')
for i,a in enumerate(pair):
    a.animation_data_create().action=store_action('Full'+roles[i],master[i])
for obj in sc.objects:
    if obj.type=='MESH':obj.hide_viewport=False


# Reuse the actual plaza surfaces as a preview stage. No scenery in the FBX.
stage=bpy.data.collections.new('Preview only • North walk')
sc.collection.children.link(stage)
with bpy.data.libraries.load(str(src.parent/'Awakening/Awakening.blend')) as (sources,assets):
    assets.objects=['AW_'+k for k in ['Flagstone1','Flagstone2','Flagstone3','PearSeal','WallBreak','Grass','Marker','Petals']]
def prop(i,x,y,angle=0):
    o=assets.objects[i].copy()
    o.location=(x,y,0);o.rotation_euler=(0,0,angle)
    stage.objects.link(o)
for j in range(-6,4):
    for i in range(-2,2):prop((j*5+i)%3,2*i+1,2*j+1,((j+i)%4)*pi/2)
    for s in (-1,1):
        prop(5,s*3.6,j*2+.23,pi/2)
        prop(7,s*3.1,j*2+.7,j)
        if j%3==0:prop(6,s*3.67,j*2-.2)
        if j%2==0:prop(4,s*3.77,j*2+1.0,s*pi/2)
prop(3,.05,.88)
for i in range(0 if battle else 3):
    bpy.ops.mesh.primitive_cube_add(size=1,location=((i-1)*.69,3,.315))
    block=bpy.context.object
    block.name='Preview rubble'
    block.dimensions=(.69,.69,.63)
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    block.data.materials.append(assets.objects[0].data.materials[0])
    bevel=block.modifiers.new('Worn edges','BEVEL')
    bevel.width=.036
    for frame,z in [(90,.315),(91,-2)]:
        block.location.z=z
        block.keyframe_insert('location',frame=frame)
sun=bpy.data.objects['Key']
sun.rotation_euler=(.54,.43,-.78);sun.data.energy=2.05;sun.data.color=(1,.87,.85)
sc.world.color=(.21,.145,.335)
sc.render.film_transparent=False
sc.eevee.taa_render_samples=3
sc.render.resolution_percentage=100;sc.render.resolution_x=960;sc.render.resolution_y=540
cam=sc.camera;target=bpy.data.objects['CameraTarget']
cam.data.type='ORTHO'
for t in range(0 if battle else 91):
    sc.frame_set(t)
    g,a=master[0][t],master[1][t]
    y=(world(g,'root').translation.y+world(a,'root').translation.y)*.5
    focus=Vector((.13,y,.81+.43*ramp(t,31,44)*(1-ramp(t,64,78))))
    target.location=focus;cam.location=focus+Vector((6.7,-2.7,5.2))
    target.keyframe_insert('location',frame=t);cam.keyframe_insert('location',frame=t)
    cam.data.ortho_scale=7.3-1.8*ramp(t,64,90)
    cam.data.keyframe_insert('ortho_scale',frame=t)
for t,x,y,w in [(91,.13,.88,5.21),(180,.13,.88,5.21),(210,.61,.88,5.66),(240,.61,.88,5.66),(257,.13,.88,5.21),(330,.13,.88,5.21),(349,.16,.59,5.43),(379,.12,.13,5.96),(424,.12,.13,5.96)]:
    focus=Vector((x,y,.81))
    target.location=focus;cam.location=focus+Vector((6.7,-2.7,5.2))
    target.keyframe_insert('location',frame=t);cam.keyframe_insert('location',frame=t)
    cam.data.ortho_scale=w;cam.data.keyframe_insert('ortho_scale',frame=t)
if battle:
    for o in [target,cam,cam.data]:o.animation_data_clear()
    target.location=(.28,.85,.85)
    cam.location=target.location+Vector((6.7,-2.7,5.2))
    cam.data.ortho_scale=5.9
sc.frame_set(41 if battle else 107)
if '--draft' not in sys.argv:
    bpy.ops.wm.save_as_mainfile(filepath=str(here/('LostBattle.blend' if battle else 'Tutorial.blend')),compress=True)
if '--no-stills' not in sys.argv:
    for t in ([0,41,154,230,302,378] if battle else [15,46,66,74,107,129,155,211,276,333,372,413]):
        sc.frame_set(t)
        sc.render.filepath=str(here/('Frame%03d.png'%t))
        bpy.ops.render.render(write_still=True)


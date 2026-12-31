"""Layered guard variant. All cloth follows existing game bones."""
from math import sin,cos,pi
import bpy
from echo_art import toon
from OpeningCast.cast import sculpt

def tailor(g):
    rig=g['rig']
    sh=g['sh']
    def cloth(name,fn,rows,cols,material,weights,closed=False):
        n=cols if closed else cols+1
        vertices=[fn(j/cols,i/rows) for i in range(rows+1) for j in range(n)]
        faces=[]
        for i in range(rows):
            for j in range(cols):
                a=i*n+j
                b=i*n+(j+1)%n
                faces.append((a,b,b+n,a+n))
        o=sculpt(name,vertices,faces,toon(material),True)
        o.modifiers.new('Folded edge','SOLIDIFY').thickness=.003
        rig(o,weights)

    # Replace the flat shoulder bell with overlapping bias-cut linen.
    for key in ['capelet','cloak']:
        bpy.data.objects.remove(g[key],do_unlink=True)
    def mantle(u,v):
        a=u*2*pi
        r=1+.045*sin(9*a+v)+.022*cos(15*a-2*v)
        return ((.155+.154*v+.025*sin(pi*v))*r*sin(a),(.167+.041*v)*r*cos(a)-.013,
                sh+.083-.199*v-.051*cos(a)**4*v+.025*sin(a*2+.6)*v+.009*cos(9*a)*v)
    def shoulder(p):
        return g['nearest_weights'](p,('spine_03','clavicle','upperarm','neck_01'))
    cloth('Mantle',mantle,9,80,'cloak',shoulder,True)
    cloth('Hem',lambda u,v:mantle(u,.993+.062*v),2,80,'bandage_dark',shoulder,True)
    for k in range(2):
        def wrap(u,v):
            a=2*pi*u
            r=.153+.017*k+.026*sin(pi*v)
            return (r*sin(a),r*cos(a)-.006,sh+.111-.045*k-.072*v-.055*cos(a)**4+(-1)**k*.037*sin(2*a))
        cloth('Cowl',wrap,6,56,'bandage' if k else 'cloak','spine_03',True)
    def train(u,v):
        a=(u-.5)*2.94
        edge=[.12,.02,.06,-.06,.015,.15,.03,.075,-.08,-.04,.065,.018,.15,.09,.02,-.07,.005,.08,.04,.145,.04,.01,.095,.055,.14]
        i=min(23,int(u*24))
        tear=edge[i]+(edge[i+1]-edge[i])*(24*u-i)
        pleat=.023*sin(12*a+v)+.011*cos(21*a-v)
        return ((.226+.104*v+pleat)*sin(a),-(.168+.11*v+pleat)*cos(a)-.03-.12*v*v,
                sh-.024-(sh-.59)*v+v**5*tear+.022*sin(4*a)*v)
    cloth('BackCloak',train,18,96,'cloak',g['cloak_weights'])
    cloth('Fray',lambda u,v:train(u,.988+.014*v),1,96,'bandage_dark',g['cloak_weights'])
    for side in (-1,1):
        def seam(u,v):
            return train(.5+side*(.479+.012*v),u)
        cloth('Selvedge',seam,1,40,'bandage',g['cloak_weights'])
    # Fold the hood around its opening without changing mask landmarks.
    h=g['hood']
    for vertex in h.data.vertices:
        p=vertex.co
        p.x*=1+.03*sin(67*p.z+8*p.y)
        p.y-=.023*max(0,min(1,(g['hc'].y-p.y)*8))

from pathlib import Path
import json,math
root=Path(__file__).parent
routes=json.loads((root/'paths.json').read_text())['routes']
trace=json.loads((root/'traversal.json').read_text())['direct']
def point(x,z,*_):return (520+2.15*x,803-2.15*z)
def line(points,c,w,dash=''):
 data=' '.join('%.1f,%.1f'%point(*p) for p in points)
 return f'<polyline points="{data}" stroke="{c}" stroke-width="{w}" stroke-linejoin="round" stroke-linecap="round" fill="none" stroke-dasharray="{dash or "none"}"/>'
out=['<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1160 875" width="1160" height="875"><rect width="1160" height="875" fill="#132a37"/><g font-family="Segoe UI, sans-serif" fill="#f4ecdd">']
def label(x,y,t,size=16,c='#f4ecdd'):
 out.append(f'<text x="{x}" y="{y}" font-size="{size}" fill="{c}">{t}</text>')
label(32,46,'SALTCOAST   /   THE BROKEN SHORE',23)
label(32,73,'Traversal study    ·    north up    ·    metres',15,'#a1c3d1')
for p in routes.values():
 out.append(line(p,'#294b55',41))
for name,p in routes.items():
 out.append(line(p,dict(west='#62cdc1',east='#f2bb68',landing='#e6e2cc',headland='#e6e2cc').get(name,'#ac99da'),8))
out.append(line([(-52,110),(-52,175)],'#f4ecdd',3,'5 7'))
out.append(line(trace['path'],'#f18b88',3,'3 6'))
for x,z,title,ox,oy in [(0,0,'Landfall',20,6),(78,40,'Lookout',15,7),(-52,110,'Split',-17,34),(-156,157,'Salt basin',-45,43),(-196,188,'Grotto',-48,-20),(84,190,'Ridge',15,-17),(-52,175,'Winch',-65,12),(94,265,'Last yard',15,5),(0,332,'Pans',18,4)]:
 a,b=point(x,z);out.append(f'<circle cx="{a}" cy="{b}" r="7" fill="#fff5de" stroke="#132a37" stroke-width="3"/>');label(a+ox,b+oy,title)
for i,(txt,sub,c) in enumerate([('LOW SHORE','337 m   /   48 sec','#62cdc1'),('HIGH RIDGE','407 m   /   58 sec','#f2bb68'),('SIDE PATHS','Lookout and grotto','#ac99da'),('RAISED CROSSING','65 m   /   9 sec','#f4ecdd'),('TERRAIN TRACE','652 m   /   93 sec total','#f18b88')]):
 label(882,194+i*96,txt,16,c);label(882,221+i*96,sub,17)
label(882,693,'At 7 m/s, no combat.',15);label(882,717,'Trace excludes jumps,',15);label(882,739,'props and the lift.',15)
out.append('<path d="M42 808h215" stroke="#fff" stroke-width="3"/>')
label(42,833,'100 m')
(root/'Routes.svg').write_text(''.join(out)+'</g></svg>',encoding='utf8')

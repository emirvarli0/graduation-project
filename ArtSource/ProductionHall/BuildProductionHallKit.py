import bpy, math, json
from mathutils import Vector
from pathlib import Path

PROJECT=Path(__file__).resolve().parents[2]
OUT=PROJECT/'Assets/Art/ProductionHall/Models';OUT.mkdir(parents=True,exist_ok=True)
SRC=PROJECT/'ArtSource/ProductionHall';SRC.mkdir(exist_ok=True)
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
for data in list(bpy.data.collections):
 if data.name!='Collection': bpy.data.collections.remove(data)
base=bpy.data.collections.get('Collection');base.name='Studio / empty'
COLORS={'EnamelGreen':(.28,.38,.32),'MachineOlive':(.40,.43,.29),'DarkSteel':(.17,.20,.21),'BareSteel':(.50,.54,.53),'SafetyOchre':(.72,.49,.18),'Timber':(.45,.29,.15),'Rust':(.40,.24,.14),'Paper':(.82,.76,.59),'Rubber':(.11,.12,.12),'Red':(.56,.13,.10),'Blue':(.19,.33,.38)}
M={}
for n,c in COLORS.items():
 m=bpy.data.materials.new(n);m.diffuse_color=(*c,1);m.use_nodes=True;bs=next(x for x in m.node_tree.nodes if x.type=='BSDF_PRINCIPLED');bs.inputs['Base Color'].default_value=(*c,1);bs.inputs['Roughness'].default_value=.48 if n in ('BareSteel','DarkSteel') else .67;bs.inputs['Metallic'].default_value=.6 if n in ('BareSteel','DarkSteel') else .12 if n in ('EnamelGreen','MachineOlive','SafetyOchre','Rust') else 0;M[n]=m
active=None;records=[]
def place(o,n,mat):
 o.name=n
 for c in list(o.users_collection):c.objects.unlink(o)
 active.objects.link(o);o.data.materials.append(M[mat]);return o
def clean(o,bevel=.025,segments=2):
 bpy.context.view_layer.objects.active=o;o.select_set(True)
 if bevel>0:
  mod=o.modifiers.new('Machined radius','BEVEL');mod.width=bevel;mod.segments=segments;mod.limit_method='ANGLE';mod.harden_normals=True
  bpy.ops.object.modifier_apply(modifier=mod.name)
 for poly in o.data.polygons: poly.use_smooth=False
 mod=o.modifiers.new('Weighted corner normals','WEIGHTED_NORMAL');mod.keep_sharp=True;mod.weight=50
 try:bpy.ops.object.modifier_apply(modifier=mod.name)
 except RuntimeError:pass
 o.select_set(False);return o
def box(n,loc,dim,mat,bevel=.025,rot=None):
 bpy.ops.mesh.primitive_cube_add(size=1,location=loc);o=bpy.context.object;o.dimensions=dim
 if rot:o.rotation_euler=rot
 bpy.ops.object.transform_apply(location=False,rotation=False,scale=True);place(o,n,mat);return clean(o,min(bevel,min(dim)*.23))
def cyl(n,loc,r,depth,mat,axis='Z',v=24,bev=.018):
 rot=(0,0,0) if axis=='Z' else (math.pi/2,0,0) if axis=='Y' else (0,math.pi/2,0)
 bpy.ops.mesh.primitive_cylinder_add(vertices=v,radius=r,depth=depth,location=loc,rotation=rot);o=place(bpy.context.object,n,mat);clean(o,min(bev,r*.2,depth*.2));return o
def torus(n,loc,r,t,mat,axis='Z',major=32,minor=8):
 rot=(0,0,0) if axis=='Z' else (math.pi/2,0,0) if axis=='Y' else (0,math.pi/2,0)
 bpy.ops.mesh.primitive_torus_add(major_segments=major,minor_segments=minor,location=loc,rotation=rot,major_radius=r,minor_radius=t);o=place(bpy.context.object,n,mat);o.select_set(False);return o
def beam(n,a,b,dim,mat,bev=.02):
 a,b=Vector(a),Vector(b);v=b-a;o=box(n,(a+b)/2,(dim[0],dim[1],v.length),mat,bev);o.rotation_euler=v.to_track_quat('Z','Y').to_euler();return o
def tube(n,pts,r,mat):
 curve=bpy.data.curves.new(n,'CURVE');curve.dimensions='3D';curve.bevel_depth=r;curve.bevel_resolution=2;curve.resolution_u=10
 spline=curve.splines.new('BEZIER');spline.bezier_points.add(len(pts)-1)
 for p,co in zip(spline.bezier_points,pts):p.co=co;p.handle_left_type='AUTO';p.handle_right_type='AUTO'
 o=bpy.data.objects.new(n,curve);active.objects.link(o);bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o;bpy.ops.object.convert(target='MESH');o.data.materials.append(M[mat]);o.select_set(False);return o
def profile(n,points,y,depth,mat,bev=.05):
 count=len(points);vs=[(x,y-depth/2,z) for x,z in points]+[(x,y+depth/2,z) for x,z in points];faces=[tuple(reversed(range(count))),tuple(range(count,count*2))]+[(i,(i+1)%count,(i+1)%count+count,i+count) for i in range(count)]
 mesh=bpy.data.meshes.new(n);mesh.from_pydata(vs,[],faces);mesh.update();o=bpy.data.objects.new(n,mesh);active.objects.link(o);o.data.materials.append(M[mat]);bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o;bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.uv.smart_project();bpy.ops.object.mode_set(mode='OBJECT');return clean(o,bev)
def hexbolt(n,loc,r=.08,axis='Y',mat='BareSteel'):
 cyl(n,loc,r,.065,mat,axis,v=6,bev=.008)
def wheel(n,center,r,axis='X',mat='SafetyOchre'):
 x,y,z=center;torus(n+' / cast rim',center,r-.07,.10,mat,axis,36,8);cyl(n+' / hub',center,.17,.22,'DarkSteel',axis)
 for i in range(6):
  a=i*math.tau/6
  if axis=='X': q=(x,y+math.cos(a)*(r-.13),z+math.sin(a)*(r-.13))
  else:q=(x+math.cos(a)*(r-.13),y,z+math.sin(a)*(r-.13))
  beam(n+' / spoke '+str(i),center,q,(.12,.14),mat,.018)
 cyl(n+' / axle',center,.085,.27,'BareSteel',axis)
def stripes(n,x,y,z,w,h=.19,count=8):
 box(n+' / warning plate',(x,y,z),(w,.045,h),'SafetyOchre',.01)
 for i in range(count):
  px=x-w/2+w*(i+.5)/count
  box(n+' / diagonal '+str(i),(px,y-.026,z),(w/count*.34,.014,h*.86),'DarkSteel',.002,rot=(0,-.40,0))
def start(n):
 global active
 active=bpy.data.collections.new(n);bpy.context.scene.collection.children.link(active)
def export(n,offset):
 objs=[o for o in active.objects if o.type=='MESH']; triangles=sum(len(o.data.polygons) for o in objs)
 # Keep source components editable. Export static components combined by surface material.
 temporary=bpy.data.collections.new('EXPORT_TMP');bpy.context.scene.collection.children.link(temporary)
 joined=[]
 for mat in sorted(set(o.data.materials[0].name for o in objs)):
  copies=[]
  for o in objs:
   if o.data.materials[0].name!=mat:continue
   c=o.copy();c.data=o.data.copy();temporary.objects.link(c);copies.append(c)
  bpy.ops.object.select_all(action='DESELECT')
  for c in copies:c.select_set(True)
  bpy.context.view_layer.objects.active=copies[0]
  if len(copies)>1:bpy.ops.object.join()
  o=bpy.context.object;o.name=n+'_'+mat;bpy.ops.object.transform_apply(location=True,rotation=True,scale=True);joined.append(o)
 bpy.ops.object.select_all(action='DESELECT')
 for o in joined:o.select_set(True)
 bpy.context.view_layer.objects.active=joined[0]
 bpy.ops.export_scene.fbx(filepath=str(OUT/(n+'.fbx')),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,add_leaf_bones=False,mesh_smooth_type='FACE',bake_anim=False)
 for o in joined:bpy.data.objects.remove(o,do_unlink=True)
 bpy.data.collections.remove(temporary)
 for o in objs:o.location+=Vector(offset)
 records.append({'model':n,'source_parts':len(objs),'faces':triangles,'export_material_meshes':len(joined)})
 print('FINISHED',n,len(objs),triangles,flush=True)

# Main hero: an original early mechanical/hydraulic press with cast H-frame and exposed flywheel.
start('01 / P03 cast press')
box('Foundation skid',(0,0,.12),(4.24,2.95,.24),'DarkSteel',.10)
box('Cast lower plinth',(0,0,.49),(4.00,2.72,.64),'EnamelGreen',.12)
box('Recessed front inspection cover',(0,-1.37,.48),(2.65,.08,.46),'DarkSteel',.055)
box('Service cover inset',(0,-1.423,.48),(2.30,.045,.31),'MachineOlive',.025)
for x in (-1.78,1.78):
 for y in (-1.22,1.22):
  box('Anchor foot',(x,y,.23),(.48,.47,.24),'DarkSteel',.035);hexbolt('Foundation bolt',(x,y,.39),.095,'Z')
# Frames are shaped castings with shoulder and lip instead of plain cuboids.
for side in (-1,1):
 pts=[(side*x,z) for x,z in [(1.01,.78),(1.92,.78),(2.03,1.10),(1.96,3.65),(1.68,4.17),(1.07,4.17),(.96,3.87),(.98,1.55)]]
 profile('Side frame casting '+str(side),pts,0,1.82,'EnamelGreen',.10)
 box('Raised front column inset',(side*1.47,-.935,2.52),(.42,.09,2.40),'MachineOlive',.065)
 for z in (1.1,3.85):hexbolt('Frame cover bolt',(side*1.48,-.995,z),.075)
 for z in (1.35,1.75,2.15,2.55,2.95,3.35):box('Cast rib',(side*1.96,.25,z),(.12,1.35,.12),'DarkSteel',.025)
box('Crosshead casting',(0,0,4.34),(4.04,2.09,.79),'EnamelGreen',.12)
box('Top access lid',(0,.04,4.76),(3.62,1.85,.16),'MachineOlive',.06)
box('Front name panel',(0,-1.07,4.38),(2.25,.10,.46),'DarkSteel',.06)
box('Name panel inset',(0,-1.134,4.38),(1.95,.03,.30),'Paper',.02)
for x in (-1.67,1.67):
 for y in (-.73,.73):hexbolt('Header fixing',(x,y,4.87),.095,'Z')
# Tool stack, cylinders and bolsters are readable inside open frame.
box('Bed plate',(0,0,1.24),(2.40,1.72,.30),'DarkSteel',.065)
box('Machined tool bed',(0,-.06,1.43),(2.04,1.45,.15),'BareSteel',.035)
for x in (-.78,-.3,.3,.78):box('Bolster slot',(x,-.06,1.511),(.065,1.38,.016),'DarkSteel',.002)
box('Lower die block',(0,-.02,1.65),(1.32,1.03,.30),'Rust',.035)
box('Lower die working face',(0,-.02,1.82),(1.10,.82,.06),'BareSteel',.015)
cyl('Ram cylinder body',(0,.08,3.64),.48,.96,'DarkSteel','Z',32,.055)
cyl('Ram piston',(0,.08,2.92),.28,.87,'BareSteel','Z',28,.035)
cyl('Ram collar',(0,.08,3.08),.41,.22,'MachineOlive','Z',32,.025)
box('Upper die carrier',(0,.08,2.55),(1.48,1.08,.20),'DarkSteel',.055)
stripes('Upper crush warning',0,-.53,2.55,1.36,.16,7)
stripes('Bed hazard plate',0,-.92,1.25,2.16,.19,10)
# side powertrain: rim, driven shaft and motor. Left camera-facing plane.
wheel('Power flywheel',(-1.96,.30,3.78),.87,'X','SafetyOchre')
cyl('Flywheel housing',(1.88,.68,3.62),.49,.28,'DarkSteel','X',24,.04)
cyl('Motor stator',(-1.82,.46,1.32),.36,.56,'DarkSteel','X',24,.04)
for x in (-2.04,-1.94,-1.84,-1.74):torus('Motor cooling fin',(x,.46,1.32),.32,.045,'BareSteel','X',20,6)
cyl('Motor pulley',(-2.03,.46,1.32),.22,.13,'SafetyOchre','X',24)
# Belt runs at rear edge within column footprint.
beam('Drive belt / upper',(-2.08,.46,1.55),(-2.08,.80,3.05),(.07,.11),'Rubber',.008)
beam('Drive belt / return',(-2.08,.22,1.42),(-2.08,-.20,3.12),(.07,.11),'Rubber',.008)
# Front control face and copper lubrication routing.
box('Right control box',(1.69,-1.03,2.15),(.60,.42,.87),'DarkSteel',.06)
box('Control fascia',(1.69,-1.27,2.15),(.53,.045,.75),'MachineOlive',.025)
cyl('Emergency stop',(1.69,-1.35,2.36),.12,.15,'Red','Y',24)
cyl('Start key',(1.53,-1.33,2.08),.055,.08,'SafetyOchre','Y',20)
cyl('Selector key',(1.83,-1.33,2.08),.055,.08,'BareSteel','Y',20)
for x in (1.55,1.83):hexbolt('Fascia fixing',(x,-1.32,1.87),.035)
tube('Oil return / left',[(-1.58,-.99,4.04),(-1.58,-1.04,3.40),(-1.28,-1.07,3.13),(-.48,-.64,3.20)],.055,'Rust')
tube('Hydraulic feed right',[(1.6,.8,1),(1.84,.84,2),(1.73,.77,3.7),(.40,.79,3.85)],.072,'DarkSteel')
# Serial plate recess follows the existing readable DS-18 scene label.
box('Serial plate mounting bracket',(0,-1.49,1.56),(1.02,.09,.43),'DarkSteel',.035)
for x in (-.45,.45):hexbolt('Serial plate rivet',(x,-1.555,1.57),.035)
export('P03_Press',(0,0,0))

start('02 / P02 abrasive cutting station')
box('Base skid',(0,0,.12),(4.05,2.24,.24),'DarkSteel',.07)
box('Cut saw cabinet',(0,0,.57),(3.25,2.05,.77),'EnamelGreen',.09)
box('Front access panel',(0,-1.04,.57),(2.63,.10,.57),'MachineOlive',.055)
for x in (-1.20,1.20):
 for z in (.38,.76):hexbolt('Panel bolts',(x,-1.10,z),.055)
box('Machine tray',(0,0,1.1),(4.1,2.1,.18),'DarkSteel',.07)
box('Vice bed',(-.35,-.15,1.25),(2.30,1.0,.18),'BareSteel',.03)
for x in (-1.45,.55):box('Vice jaw',(x,-.15,1.44),(.23,.76,.35),'DarkSteel',.04)
cyl('Vice leadscrew',(-.51,-.58,1.32),.07,2.30,'BareSteel','X',18)
wheel('Vice handwheel',(-1.72,-.58,1.32),.25,'X','DarkSteel')
profile('Cast motor neck',[(.6,1.18),(1.75,1.18),(1.65,2.45),(1.32,2.78),(.87,2.52)],.43,.95,'EnamelGreen',.075)
# blade axis along Y, teeth as a readable faceted rim
cyl('Abrasive cutting disc',(.1,-.36,2.18),.82,.065,'BareSteel','Y',48,.008)
for i in range(24):
 a=i*math.tau/24;px=.1+.79*math.cos(a);pz=2.18+.79*math.sin(a)
 box('Disc tooth',(px,-.36,pz),(.16,.085,.08),'DarkSteel',.005,rot=(0,-a,0))
# Curved guard using extruded upper semicircle, with visible lower cutting edge.
points=[(.1+.93*math.cos(math.pi*i/16),2.18+.93*math.sin(math.pi*i/16)) for i in range(17)]+[(.1+.70*math.cos(math.pi*i/16),2.18+.70*math.sin(math.pi*i/16)) for i in reversed(range(17))]
profile('Upper blade safety guard',points,-.33,.23,'SafetyOchre',.035)
cyl('Blade hub',(.1,-.48,2.18),.19,.20,'DarkSteel','Y',24)
cyl('Motor barrel',(1.21,.39,2.25),.34,.84,'DarkSteel','X',28)
for x in (.89,1.04,1.19,1.34,1.49):torus('Motor fin',(x,.39,2.25),.31,.035,'BareSteel','X',20,6)
beam('Saw handle',(1.10,.20,2.66),(.65,-.73,3.00),(.11,.11),'DarkSteel',.025)
cyl('Rubber grip',(.64,-.78,3.0),.10,.32,'Rubber','Y')
box('Power switch panel',(1.41,-.86,1.72),(.48,.23,.48),'DarkSteel',.055)
cyl('Emergency stop',(1.41,-1.04,1.83),.10,.13,'Red','Y')
stripes('Saw hazard',0,-1.08,1.1,1.9,.15,9)
export('P02_CutSaw',(8,0,0))

start('03 / P04 geared lathe')
box('Lathe plinth',(0,0,.14),(4.12,2.18,.28),'DarkSteel',.07)
for x in (-1.35,1.35):
 box('Cast machine pedestal',(x,0,.70),(1.2,1.50,.96),'EnamelGreen',.09);box('Access door',(x,-.77,.72),(.82,.06,.62),'MachineOlive',.04)
 for z in (.44,.98):hexbolt('Pedestal screw',(x-.32,-.82,z),.045)
box('Drip pan',(0,0,1.20),(4.2,2,.22),'DarkSteel',.06)
for y in (-.49,.49):box('Machined bed ways',(0,y,1.40),(4.00,.25,.25),'BareSteel',.035)
box('Bed end cap',(1.97,0,1.42),(.18,1.25,.28),'DarkSteel',.02)
profile('Geared headstock',[(-2.05,1.48),(-.82,1.48),(-.78,2.28),(-1.03,2.76),(-1.85,2.76),(-2.05,2.45)],0,1.4,'EnamelGreen',.085)
box('Headstock cover',(-1.47,-.73,2.12),(.88,.10,.76),'MachineOlive',.05)
for z in (1.82,2.42):hexbolt('Cover bolt',(-1.8,-.80,z),.055)
cyl('Chuck housing',(-.71,0,2.12),.41,.31,'DarkSteel','X',32,.04)
cyl('Three jaw chuck',(-.49,0,2.12),.36,.16,'BareSteel','X',32)
for i in range(3):
 a=i*math.tau/3;box('Chuck jaw',(-.38,.22*math.sin(a),2.12+.22*math.cos(a)),(.14,.16,.29),'DarkSteel',.02,rot=(a,0,0))
cyl('Work stock',(.18,0,2.12),.18,1.20,'Rust','X',28)
profile('Tailstock body',[(.97,1.48),(1.89,1.48),(1.84,2.08),(1.64,2.42),(1.10,2.42),(.97,2.06)],0,.9,'EnamelGreen',.07)
cyl('Quill',(.85,0,2.12),.15,.50,'BareSteel','X',24)
wheel('Tail handwheel',(1.99,0,2.12),.28,'X','DarkSteel')
box('Carriage saddle',(.35,0,1.66),(.95,1.25,.23),'MachineOlive',.035)
box('Cross slide',(.35,-.24,1.82),(.72,.71,.18),'BareSteel',.03)
box('Toolpost',(.35,-.22,2.01),(.40,.40,.28),'DarkSteel',.035)
hexbolt('Toolpost clamp',(.35,-.22,2.19),.09,'Z')
wheel('Carriage wheel',(.35,-.82,1.73),.24,'Y','SafetyOchre')
for x in (-1.80,-1.45,-1.1):cyl('Speed selector',(x,-.80,2.14),.065,.12,'BareSteel','Y',16)
stripes('Chuck warning',-.75,-.79,1.5,.85,.15,4)
export('P04_Lathe',(16,0,0))

# Utility props have true wooden slats, metal edging and hardware, not single cubes.
start('04 / shipping crate')
for z in (.08,.92):
 for x in (-.4,.4):box('Corner rail',(x,0,z),(.13,1.0,.14),'Timber',.018)
 for y in (-.4,.4):box('Side rail',(0,y,z),(1.0,.12,.14),'Timber',.018)
for i in range(5):
 z=.12+i*.185
 for y in (-.47,.47):box('Horizontal plank',(0,y,z),(.96,.055,.173),'Timber',.012)
 for x in (-.47,.47):box('End plank',(x,0,z),(.055,.96,.173),'Timber',.012)
for i in range(5):box('Lid plank',(0,-.39+i*.195,.974),(1.0,.185,.055),'Timber',.012)
for y in (-.48,.48):
 for x in (-.40,.40):
  box('Corner brace',(x,y,.50),(.105,.055,.91),'Rust',.012)
  for z in (.20,.80):hexbolt('Brace rivet',(x,y+math.copysign(.04,y),z),.028,'Y','DarkSteel')
beam('Diagonal timber brace',(-.33,-.515,.17),(.33,-.515,.83),(.11,.055),'Timber',.012)
box('Manifest slip',(.13,-.51,.70),(.34,.018,.23),'Paper',.006)
for i in range(3):box('Manifest rule',(.13,-.523,.64+i*.05),(.24,.008,.009),'DarkSteel',.001)
export('TimberCrate',(0,7,0))

start('05 / shop workbench')
for x in (-1.30,1.30):
 for y in (-.64,.64):
  box('Angle iron leg',(x,y,.68),(.15,.15,1.36),'DarkSteel',.018);box('Foot plate',(x,y,.045),(.30,.28,.09),'BareSteel',.012)
for y in (-.63,.63):
 box('Long stretcher',(0,y,.28),(2.65,.10,.11),'DarkSteel',.018)
 box('Top apron',(0,y,1.32),(2.93,.15,.22),'EnamelGreen',.025)
for x in (-1.32,1.32):box('Cross stretcher',(x,0,.28),(.10,1.25,.11),'DarkSteel',.015)
for i in range(5):box('Thick wood top plank',(0,-.67+i*.335,1.42),(3.2,.325,.16),'Timber',.03)
for x in (-1.4,1.4):box('Steel protected edge',(x,0,1.43),(.08,1.69,.16),'DarkSteel',.015)
box('Under top drawer',(-.85,-.03,1.13),(.95,1.1,.22),'MachineOlive',.035)
box('Drawer front',(-.85,-.62,1.13),(1.02,.08,.26),'DarkSteel',.025)
box('Drawer handle',(-.85,-.70,1.13),(.40,.12,.075),'BareSteel',.012)
export('Workbench',(5,7,0))

start('06 / evidence paper and toolbox kit')
# Plane of tabletop is z=0 for this small accessory kit.
for i in range(3):
 box('Sheet '+str(i),(-.48+.06*i,-.02+.03*i,.015+i*.014),(.68,.53,.012),'Paper',.004,rot=(0,0,.05*i))
box('Clipboard',( .39,-.05,.025),(.65,.51,.05),'Timber',.025)
box('Form sheet',(.39,-.05,.055),(.54,.40,.012),'Paper',.004)
for i in range(5):box('Printed form line',(.39,-.18+i*.06,.064),(.41,.012,.004),'DarkSteel',.001)
box('Spring clip',(.39,.17,.09),(.25,.10,.07),'BareSteel',.015)
cyl('Pencil',(.76,-.28,.055),.022,.48,'SafetyOchre','X',12,.003)
box('Camera body',(-1.08,.26,.18),(.42,.24,.34),'DarkSteel',.035)
cyl('Camera lens',(-1.08,.08,.18),.13,.13,'BareSteel','Y',24,.012)
cyl('Lens front',(-1.08,.005,.18),.10,.025,'Blue','Y',24,.004)
box('Camera finder',(-1.08,.26,.374),(.16,.17,.10),'DarkSteel',.015)
export('EvidenceDeskProps',(10,7,0))

start('07 / rolled steel stock on pallet')
for x in (-1.08,0,1.08):box('Pallet stringer',(x,0,.09),(.16,1.15,.18),'Timber',.015)
for y in (-.46,-.15,.15,.46):box('Pallet deck',(0,y,.23),(3.0,.19,.10),'Timber',.012)
for i in range(3):
 for j in range(4):cyl('Stock tube',(0,-.45+j*.30,.40+i*.26),.135,2.95,'BareSteel' if i%2==0 else 'DarkSteel','X',20,.012)
for x in (-1,1):
 for z in (.32,1.03):box('Steel band',(x,0,z),(.08,1.22,.025),'DarkSteel',.004)
 for y in (-.62,.62):box('Band side',(x,y,.67),(.08,.025,.68),'DarkSteel',.004)
export('SteelStockPallet',(15,7,0))

start('08 / overhead crane structure')
# Models centered at origin in factory coordinates, preserving all old structural positions.
for x in (-16,16):
 for y in (-8,9):
  box('Column foot plate',(x,y,.10),(.85,.80,.20),'DarkSteel',.035)
  box('Column web',(x,y,3.28),(.18,.49,6.36),'DarkSteel',.03)
  for side in (-1,1):box('I-section flange',(x+side*.255,y,3.28),(.12,.56,6.36),'EnamelGreen',.025)
  box('Impact guard sleeve',(x,y,.75),(.62,.61,1.25),'SafetyOchre',.055)
  for sx in (-1,1):
   for sy in (-1,1):hexbolt('Column anchor',(x+sx*.30,y+sy*.29,.245),.07,'Z')
  box('Column cap',(x,y,6.45),(.77,.75,.19),'DarkSteel',.035)
  for side in (-1,1):beam('Knee brace',(x,y+side*.27,5.60),(x,y+side*.82,6.37),(.15,.16),'DarkSteel',.015)
for x in (-16,16):
 box('Runway web',(x,.5,6.42),(.18,19.0,.43),'DarkSteel',.035)
 for z in (6.13,6.71):box('Runway flange',(x,.5,z),(.58,19,.11),'EnamelGreen',.018)
 box('Crane rail',(x,.5,6.81),(.15,19,.12),'BareSteel',.012)
for z in (6.02,6.51):box('Bridge flange',(0,7,z),(32.45,.72,.10),'SafetyOchre',.025)
box('Bridge web',(0,7,6.26),(32.45,.22,.44),'MachineOlive',.022)
for i in range(-7,8):
 x=i*2.1;box('Gantry web stiffener',(x,7,6.26),(.10,.55,.43),'DarkSteel',.012)
box('Hoist trolley',(0,7,6.08),(1.55,1.10,.50),'DarkSteel',.065)
box('Hoist drum',(0,7,5.66),(.91,.73,.39),'SafetyOchre',.06)
for y in (6.82,7.18):cyl('Hoist cable',(0,y,5.09),.035,1.0,'DarkSteel','Z',12,.003)
box('Hook block',(0,7,4.52),(.62,.53,.35),'SafetyOchre',.05)
tube('Forged hook',[(0,7,4.37),(0,7,4.05),(.20,7,3.90),(.38,7,4.02),(.33,7,4.20)],.075,'BareSteel')
export('OverheadCrane',(0,26,0))

# Each collection is arranged on a studio grid; meshes inside retain local pivots.
bpy.ops.object.select_all(action='DESELECT')
bpy.ops.wm.save_as_mainfile(filepath=str(SRC/'ProductionHall_Kit.blend'))
(SRC/'ModelInventory.json').write_text(json.dumps(records,indent=2),encoding='utf-8')
print(json.dumps(records),flush=True)

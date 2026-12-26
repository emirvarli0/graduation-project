import bpy, math, json
from pathlib import Path
from mathutils import Vector

ROOT=Path(__file__).resolve().parents[3]
SRC=ROOT/'ArtSource/ProductionHall/P03_V2';OUT=ROOT/'Builds/ProductionArt/P03_V2';OUT.mkdir(exist_ok=True,parents=True)
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
for c in list(bpy.data.collections):
 if c.name!='Collection':bpy.data.collections.remove(c)
bpy.data.collections.get('Collection').name='Studio'
MODEL=bpy.data.collections.new('P-03 / mechanical eccentric press');bpy.context.scene.collection.children.link(MODEL)
C={}
for name,gray,rough in [('Cast iron',.46,.48),('Machined steel',.64,.29),('Drive and gear',.30,.38),('Sheet metal',.40,.50),('Rubber',.20,.68),('Glass',.77,.26)]:
 m=bpy.data.materials.new(name);m.diffuse_color=(gray,gray,gray,1);m.use_nodes=True;bs=next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED');bs.inputs['Base Color'].default_value=(gray,gray,gray,1);bs.inputs['Roughness'].default_value=rough;bs.inputs['Metallic'].default_value=.08 if name=='Machined steel' else 0;C[name]=m
G={}
def section(name):
 if name not in G:
  c=bpy.data.collections.new(name);MODEL.children.link(c);G[name]=c
 return G[name]
active=section('01 / cast body and foundation')
def clean(o,n,mat,bevel=.025,smooth=False):
 o.name=n
 for c in list(o.users_collection):c.objects.unlink(o)
 active.objects.link(o);o.data.materials.append(C[mat]);bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o
 if bevel:
  m=o.modifiers.new('Foundry radius','BEVEL');m.width=bevel;m.segments=3;m.limit_method='ANGLE';m.harden_normals=True
  bpy.ops.object.modifier_apply(modifier=m.name)
 if smooth:
  for p in o.data.polygons:p.use_smooth=True
  m=o.modifiers.new('Weighted face normals','WEIGHTED_NORMAL');m.keep_sharp=True;m.weight=50
  try:bpy.ops.object.modifier_apply(modifier=m.name)
  except RuntimeError:pass
 o.select_set(False);return o

def box(n,loc,dim,mat='Cast iron',bev=.03,rot=None):
 bpy.ops.mesh.primitive_cube_add(size=1,location=loc);o=bpy.context.object;o.dimensions=dim
 if rot:o.rotation_euler=rot
 bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
 return clean(o,n,mat,min(bev,min(dim)*.24),True)
def cyl(n,loc,r,depth,mat='Machined steel',axis='Z',verts=40,bev=.02):
 rotation=(0,0,0) if axis=='Z' else (math.pi/2,0,0) if axis=='Y' else (0,math.pi/2,0)
 bpy.ops.mesh.primitive_cylinder_add(vertices=verts,radius=r,depth=depth,location=loc,rotation=rotation)
 return clean(bpy.context.object,n,mat,min(bev,depth*.23,r*.2),True)
def extrusion(n,points,center,depth,mat,axis='Y',bev=.055):
 # points in the profile plane; axis defines the direction of extrusion
 cx,cy,cz=center;v=[]
 for side in (-1,1):
  for a,b in points:
   v.append((cx+a,cy+side*depth/2,cz+b) if axis=='Y' else (cx+side*depth/2,cy+a,cz+b) if axis=='X' else (cx+a,cy+b,cz+side*depth/2))
 k=len(points);faces=[tuple(reversed(range(k))),tuple(range(k,2*k))]+[(i,(i+1)%k,(i+1)%k+k,i+k) for i in range(k)]
 mesh=bpy.data.meshes.new(n);mesh.from_pydata(v,[],faces);mesh.update();o=bpy.data.objects.new(n,mesh);active.objects.link(o);bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o
 bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.uv.smart_project();bpy.ops.object.mode_set(mode='OBJECT')
 return clean(o,n,mat,bev,True)
def band(n,center,outer,inner,depth,axis='X',mat='Drive and gear',N=64):
 cx,cy,cz=center;v=[]
 for side in (-1,1):
  for r in (outer,inner):
   for i in range(N):
    t=2*math.pi*i/N;a,b=r*math.cos(t),r*math.sin(t);v.append((cx+side*depth/2,cy+a,cz+b) if axis=='X' else (cx+a,cy+side*depth/2,cz+b))
 faces=[]
 for i in range(N):
  j=(i+1)%N;faces += [(i,j,j+N,i+N),(2*N+i,3*N+i,3*N+j,2*N+j),(i,2*N+i,2*N+j,j),(N+i,N+j,3*N+j,3*N+i)]
 mesh=bpy.data.meshes.new(n);mesh.from_pydata(v,[],faces);mesh.update();o=bpy.data.objects.new(n,mesh);active.objects.link(o);bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o;bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.uv.smart_project();bpy.ops.object.mode_set(mode='OBJECT');return clean(o,n,mat,.025,True)
def pipe(n,pts,r,mat='Machined steel'):
 cu=bpy.data.curves.new(n,'CURVE');cu.dimensions='3D';cu.bevel_depth=r;cu.bevel_resolution=3;cu.resolution_u=12
 sp=cu.splines.new('BEZIER');sp.bezier_points.add(len(pts)-1)
 for p,co in zip(sp.bezier_points,pts):p.co=co;p.handle_left_type='AUTO';p.handle_right_type='AUTO'
 o=bpy.data.objects.new(n,cu);active.objects.link(o);bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o;bpy.ops.object.convert(target='MESH');return clean(o,n,mat,0,True)
def bolt(n,loc,r=.065,axis='Y'):
 cyl(n+' / washer',loc,r*1.2,.035,'Drive and gear',axis,32,.006)
 shift={'X':(.035,0,0),'Y':(0,-.035,0),'Z':(0,0,.035)}[axis]
 cyl(n+' / hex head',tuple(a+b for a,b in zip(loc,shift)),r,.07,'Machined steel',axis,6,.012)

def rotate2(a,b,t):return(a*math.cos(t)-b*math.sin(t),a*math.sin(t)+b*math.cos(t))
# Footing with stepped cast plinth, beveled corners and real anchoring pads.
basepoly=[(-1.94,-1.35),(1.94,-1.35),(2.14,-1.12),(2.14,1.12),(1.94,1.35),(-1.94,1.35),(-2.14,1.12),(-2.14,-1.12)]
extrusion('Lower foundation / clipped steel silhouette',basepoly,(0,0,.105),.21,'Drive and gear','Z',.065)
box('Cast foundation slab',(0,0,.32),(3.87,2.48,.34),'Cast iron',.095)
for x in (-1.76,1.76):
 for y in (-1.10,1.10):
  box('Cast anchoring lug',(x,y,.27),(.57,.49,.30),'Cast iron',.075)
  bolt('Anchor fastener',(x,y,.45),.105,'Z')
# The body is a single extruded crescent-shaped foundry casting, with a curved arch opening.
outer=[(-1.76,.44),(-1.97,.70),(-1.87,1.30),(-1.76,2.05),(-1.69,2.92),(-1.55,3.58),(-1.30,4.04),(-.91,4.36),(-.49,4.54),(0,4.60),(.49,4.54),(.91,4.36),(1.30,4.04),(1.55,3.58),(1.69,2.92),(1.76,2.05),(1.87,1.30),(1.97,.70),(1.76,.44)]
inner=[(.92,.44),(.90,1.15),(.89,1.85),(.86,2.43),(.79,2.77),(.61,3.04),(.36,3.20),(0,3.25),(-.36,3.20),(-.61,3.04),(-.79,2.77),(-.86,2.43),(-.89,1.85),(-.90,1.15),(-.92,.44)]
extrusion('Main C-arch casting / continuous shaped geometry',outer+inner,(0,.09,0),1.82,'Cast iron','Y',.105)
# Two smoothly shaped raised ribs follow actual load paths up to the crown.
for side in (-1,1):
 pts=[(side*x,z) for x,z in [(.99,.78),(1.52,.78),(1.63,1.24),(1.48,2.75),(1.38,3.28),(1.13,3.67),(.76,4.03),(.43,4.21),(.54,3.92),(.86,3.63),(1.03,3.17),(1.10,2.6),(1.15,1.62)]]
 extrusion('Front cast reinforcement rib '+str(side),pts,(0,-.86,0),.17,'Cast iron','Y',.075)
 # Side inspection cover, cast stiffeners and fastenings
 for z in (1.30,1.78,2.26,2.74):
  pts2=[(-.47,z-.13),(.67,z-.13),(.77,z+.03),(.56,z+.12),(-.47,z+.12)]
  extrusion('Lateral load rib '+str(side),pts2,(side*1.67,0,0),.19,'Cast iron','X',.035)
 x=side*1.86
 box('Lower side service panel',(x,.20,.89),(.10,1.01,.61),'Sheet metal',.08)
 for yy in (-.20,.60):
  for zz in (.65,1.10):bolt('Cover rivet',(x+side*.055,yy,zz),.05,'X')
# Crown geometry has smooth gearbox bulges and a real transverse bearing, rather than a flat top box.
active=section('02 / crank drive and flywheel')
cyl('Crank bearing housing left',(-1.32,.12,3.54),.50,.48,'Drive and gear','X',48,.07)
cyl('Crank bearing housing right',(1.32,.12,3.54),.46,.45,'Cast iron','X',48,.06)
cyl('Bearing cap left',(-1.61,.12,3.54),.40,.13,'Machined steel','X',48,.025)
cyl('Main crank shaft',(-1.85,.12,3.54),.17,.73,'Machined steel','X',40,.022)
# Prominent mechanically readable rim with profile depth and six tapered, curved spokes.
center=(-2.01,.12,3.54);R=1.18
band('Flywheel / outer cast rim',center,R,.96,.24,'X','Drive and gear',72)
band('Flywheel / machined belt track',(-2.01,.12,3.54),1.195,1.12,.15,'X','Machined steel',72)
for i in range(6):
 t=i*math.tau/6
 spoke=[(.20,-.13),(.43,-.15),(.75,-.10),(.97,-.06),(.97,.10),(.70,.14),(.39,.16),(.20,.11)]
 extrusion('Flywheel / tapered spoke %02d'%i,[rotate2(a,b,t) for a,b in spoke],center,.16,'Cast iron','X',.038)
cyl('Flywheel hub',center,.31,.36,'Drive and gear','X',48,.04)
cyl('Flywheel hub collar',(-2.23,.12,3.54),.20,.10,'Machined steel','X',40,.022)
cyl('Keyed shaft end',(-2.30,.12,3.54),.13,.10,'Machined steel','X',32,.017)
for i in range(6):
 t=i*math.tau/6;bolt('Hub retaining fastener',(-2.22,.12+.235*math.cos(t),3.54+.235*math.sin(t)),.032,'X')
# Side motor and a belt drive, visible from left, with a small protective lower guard.
cyl('Motor body',(-1.89,.20,1.15),.35,.64,'Drive and gear','X',40,.06)
for x in (-2.10,-1.99,-1.88,-1.77):band('Motor cooling ring',(x,.20,1.15),.39,.31,.055,'X','Sheet metal',32)
cyl('Motor end bell',(-2.28,.20,1.15),.27,.13,'Cast iron','X',32,.035)
band('Drive pulley',(-2.30,.20,1.15),.27,.17,.11,'X','Drive and gear',48)
# Belt wraps around matching outer diameters; side runs tangent along the drive plane.
for yy,up in [(-.94,-.05),(1.18,.46)]:
 pipe('Flexible drive belt',[(-2.19,yy,3.54),(-2.19,(yy+up)/2,2.15),(-2.19,up,1.15)],.043,'Rubber')
extrusion('Curved belt motor safety guard',[(-.35,.77),(.61,.77),(.69,1.12),(.57,1.53),(.32,1.60),(.16,1.43),(.33,1.14),(.26,.97),(-.25,.97)],(-2.33,0,0),.09,'Sheet metal','X',.037)
# Die tooling, ram, guide surface and clamp hardware distinguish the operational station.
active=section('03 / working ram, die and guide surfaces')
box('Bolster support block',(0,.12,.77),(1.90,1.76,.46),'Cast iron',.09)
box('Machined bolster',(0,-.04,1.06),(2.18,1.73,.20),'Machined steel',.045)
for x in (-.82,-.43,0,.43,.82):box('Bolster recessed T-slot',(x,-.04,1.165),(.064,1.62,.018),'Drive and gear',.004)
box('Lower tool shoe',(0,-.05,1.29),(1.50,1.19,.25),'Drive and gear',.05)
box('Lower forming die',(0,-.05,1.48),(1.0,.69,.15),'Machined steel',.025)
box('Workpiece on die',(0,-.05,1.601),(.82,.60,.10),'Sheet metal',.018)
for x in (-.66,.66):
 box('Clamp foot',(x,-.20,1.45),(.26,.55,.10),'Machined steel',.025);bolt('Tool clamp bolt',(x,-.20,1.52),.07,'Z')
# Thick guides are cast/ground surfaces down both columns, with sliding ram carriage.
for x in (-.77,.77):
 box('Ground ram guide',(x,.03,2.56),(.23,1.01,1.33),'Machined steel',.035)
 for z in (2.05,3.04):bolt('Guide fastening',(x,-.49,z),.044,'Y')
# Eccentric rod and cylindrical piston occupy the crown/working gap.
cyl('Crank eccentric / inside crown',(0,.10,3.52),.34,.55,'Drive and gear','Y',48,.045)
extrusion('Forged connection rod',[(-.16,2.65),(.16,2.65),(.22,3.40),(.18,3.57),(-.18,3.57),(-.22,3.40)],(0,.1,0),.46,'Machined steel','Y',.065)
cyl('Ram spindle',(0,.10,2.89),.31,.86,'Machined steel','Z',44,.035)
cyl('Ram retaining collar',(0,.10,2.56),.41,.18,'Drive and gear','Z',40,.023)
box('Reciprocating ram carriage',(0,.02,2.30),(1.30,1.07,.42),'Cast iron',.075)
box('Upper shoe',(0,-.03,2.03),(1.10,.91,.14),'Machined steel',.028)
box('Upper forming tool',(0,-.03,1.92),(.77,.60,.10),'Drive and gear',.018)
for x in (-.47,.47):bolt('Upper tool fixing',(x,-.30,2.12),.056,'Y')
# Side stops/guards and physically grounded feed support.
for x in (-1.14,1.14):
 box('Guard mounting lug',(x,-.92,1.60),(.28,.33,.21),'Cast iron',.05)
 cyl('Guide roller pin',(x,-.94,1.70),.10,.35,'Machined steel','Y',24,.018)
# Sparse true mechanical details, grouped by their job.
active=section('04 / controls, service covers and lubrication')
box('Front service access plate',(0,-1.235,.48),(2.30,.10,.43),'Sheet metal',.065)
box('Service hatch seam inset',(0,-1.296,.48),(1.92,.024,.28),'Drive and gear',.022)
for x in (-1.0,1.0):
 for z in (.37,.61):bolt('Hatch screw',(x,-1.31,z),.044,'Y')
# Operator control panel on angled bracket, machined indicator bezels rather than solid cubes.
box('Control panel pedestal',(1.83,-.56,1.25),(.19,.23,1.40),'Drive and gear',.04)
box('Operator control enclosure',(1.85,-.84,2.06),(.55,.50,.92),'Sheet metal',.085,rot=(.13,0,0))
box('Angled fascia',(1.85,-1.113,2.09),(.49,.06,.80),'Drive and gear',.045,rot=(.13,0,0))
for i,x in enumerate((1.70,1.99)):
 cyl('Control button bezel',(x,-1.17,1.99),.072,.07,'Machined steel','Y',28,.01)
 cyl('Push control',(x,-1.22,1.99),.050,.07,'Rubber','Y',24,.01)
cyl('Emergency stop collar',(1.85,-1.19,2.35),.139,.075,'Machined steel','Y',32,.015)
cyl('Mushroom stop plunger',(1.85,-1.27,2.35),.108,.12,'Drive and gear','Y',32,.025)
# Pressure gauge body and dial, with real tick geometry and needle.
cyl('Gauge rear case',(1.37,-.91,3.12),.20,.16,'Drive and gear','Y',40,.025)
cyl('Recessed gauge dial',(1.37,-1.01,3.12),.16,.035,'Glass','Y',40,.009)
for i in range(9):
 a=math.radians(216+i*26);rr=.125;x=1.37+rr*math.cos(a);z=3.12+rr*math.sin(a)
 box('Dial tick',(x,-1.035,z),(.028,.01,.012),'Drive and gear',.002,rot=(0,-a,0))
box('Gauge needle',(1.40,-1.041,3.15),(.108,.019,.016),'Drive and gear',.003,rot=(0,-.72,0))
pipe('Gauge feed line',[(1.37,-.90,2.94),(1.37,-.90,2.75),(1.64,-1.01,2.70),(1.70,-.69,2.57),(1.37,.74,2.86)],.038,'Machined steel')
pipe('Lubrication line / crown',[(-1.34,-.77,4.00),(-1.34,-.94,3.72),(-1.20,-1.02,3.30),(-.83,-.75,3.11),(-.52,-.28,3.03)],.045,'Machined steel')
pipe('Electrical flexible conduit',[(1.84,-.83,.65),(1.91,-.60,.88),(1.86,-.59,1.55),(1.85,-.59,1.86)],.065,'Rubber')
# Serial and manufacturer recesses are separate meshes, with true chamfered perimeter and bolts.
box('Raised serial plate mount',(0,-1.18,1.00),(.85,.10,.28),'Drive and gear',.035)
box('Serial badge blank',(0,-1.245,1.00),(.72,.028,.22),'Machined steel',.021)
for x in (-.31,.31):bolt('Serial badge fastener',(x,-1.265,1.00),.025,'Y')
box('Curved crown manufacturer plate',(0,-.90,4.06),(1.14,.085,.32),'Drive and gear',.07)
for x in (-.48,.48):bolt('Badge screw',(x,-.965,4.06),.038,'Y')
# The base houses a shallow removable scrap tray with actual side walls.
box('Scrap drip tray bottom',(0,-1.14,.60),(1.58,.62,.07),'Sheet metal',.03)
for x in (-.76,.76):box('Tray side lip',(x,-1.14,.68),(.065,.64,.17),'Sheet metal',.02)
box('Tray front lip',(0,-1.43,.68),(1.58,.065,.17),'Sheet metal',.02)

# Geometry review render: neutral materials only, with readable form and scale.
scene=bpy.context.scene
studio=bpy.data.collections.get('Studio')
# export an actual ready-to-review geometry FBX in source folder, with the Unity orientation corrected.
objects=[o for c in MODEL.children for o in c.objects if o.type=='MESH'];triangles=0
for o in objects:o.data.calc_loop_triangles();triangles+=len(o.data.loop_triangles)
bpy.ops.object.select_all(action='DESELECT')
for o in objects:o.select_set(True)
bpy.context.view_layer.objects.active=objects[0]
bpy.ops.export_scene.fbx(filepath=str(SRC/'P03_HeroPress_V2.fbx'),use_selection=True,object_types={'MESH'},axis_forward='Z',axis_up='Y',apply_unit_scale=True,add_leaf_bones=False,bake_anim=False)
# studio is in a separate collection and excluded from FBX.
bpy.ops.object.select_all(action='DESELECT');bpy.ops.mesh.primitive_plane_add(size=200);floor=bpy.context.object;floor.name='Studio floor only';floor.location.z=-.012
for c in list(floor.users_collection):c.objects.unlink(floor)
studio.objects.link(floor)
floor_mat=bpy.data.materials.new('Studio floor');floor_mat.diffuse_color=(.15,.17,.19,1);floor_mat.use_nodes=True;bs=next(n for n in floor_mat.node_tree.nodes if n.type=='BSDF_PRINCIPLED');bs.inputs['Base Color'].default_value=(.17,.19,.21,1);bs.inputs['Roughness'].default_value=.88;floor.data.materials.append(floor_mat)
def area(n,pos,strength,size,color=(1,1,1)):
 data=bpy.data.lights.new(n,'AREA');data.energy=strength;data.shape='DISK';data.size=size;data.color=color;o=bpy.data.objects.new(n,data);studio.objects.link(o);o.location=pos;o.rotation_euler=(Vector((0,0,2.2))-o.location).to_track_quat('-Z','Y').to_euler();return o
area('Large soft key',(-6,-8,9),1700,6,(1,.96,.90));area('Fill',(6,-3,6),1000,5,(.90,.94,1));area('Rim',(1,5,8),2200,5,(1,1,1))
cam_data=bpy.data.cameras.new('Review camera');cam=bpy.data.objects.new('Review camera',cam_data);studio.objects.link(cam);scene.camera=cam;cam_data.type='ORTHO';cam_data.ortho_scale=6.70
scene.render.engine='CYCLES';scene.cycles.samples=24;scene.cycles.use_denoising=True;scene.world.color=(.20,.20,.20);scene.render.resolution_x=1280;scene.render.resolution_y=1060;scene.render.resolution_percentage=100;scene.view_settings.view_transform='AgX';scene.render.image_settings.file_format='PNG'
def shot(n,pos,target=(0,0,2.45),scale=6.70):
 cam.location=pos;cam.rotation_euler=(Vector(target)-cam.location).to_track_quat('-Z','Y').to_euler();cam_data.ortho_scale=scale;scene.render.filepath=str(OUT/n);bpy.ops.render.render(write_still=True)
shot('01-front-three-quarter.png',(-8,-11,7));shot('02-rear-drive-side.png',(-10,7,6.5));shot('03-mechanism-close.png',(-6,-8,5.0),(0,0,2.25),4.8)
cam.location=(-8,-11,7);cam.rotation_euler=(Vector((0,0,2.45))-cam.location).to_track_quat('-Z','Y').to_euler();cam_data.ortho_scale=6.70
bpy.ops.wm.save_as_mainfile(filepath=str(SRC/'P03_HeroPress_V2.blend'))
(SRC/'GeometryAudit.json').write_text(json.dumps({'mesh_objects':len(objects),'triangles':triangles,'materials':'neutral clay; no textures','model':'P03_HeroPress_V2','status':'geometry review only'},indent=2),encoding='utf8')
print('P03 V2 geometry',len(objects),triangles,flush=True)

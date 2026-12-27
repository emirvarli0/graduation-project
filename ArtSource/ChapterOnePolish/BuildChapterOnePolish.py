import bpy, math, json
from pathlib import Path
from mathutils import Vector
PROJECT=Path(__file__).resolve().parents[2]
OUT=PROJECT/'Assets/Art/ChapterOnePolish/Models'; OUT.mkdir(parents=True,exist_ok=True)
SRC=PROJECT/'ArtSource/ChapterOnePolish'; SRC.mkdir(exist_ok=True)
bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete(use_global=False)
for c in list(bpy.data.collections):
 if c.name!='Collection': bpy.data.collections.remove(c)
COLORS={'EnamelGreen':(.28,.38,.32),'MachineOlive':(.40,.43,.29),'DarkSteel':(.17,.20,.21),'BareSteel':(.50,.54,.53),'SafetyOchre':(.72,.49,.18),'Timber':(.45,.29,.15),'Rust':(.40,.24,.14),'Paper':(.82,.76,.59),'Rubber':(.11,.12,.12),'Red':(.56,.13,.10),'Blue':(.19,.33,.38),'Concrete':(.43,.44,.42)}
COLORS.update({'LightTimber':(.65,.42,.21),'Leather':(.28,.14,.10),'MemorialCloth':(.035,.05,.06),'MemorialTrim':(.09,.12,.14),'MemorialSoil':(.22,.18,.12),'MemorialStone':(.48,.53,.52),'MemorialBark':(.20,.15,.10),'MemorialLeaves':(.09,.18,.13),'MemorialLeavesLit':(.15,.26,.17),'MemorialGrass':(.17,.25,.14),'MemorialGround':(.16,.22,.16),'MemorialPuddle':(.14,.23,.30),'MemorialPetal':(.65,.55,.35)})
COLORS.update({'DarkWood':(.23,.12,.06),'OfficeVeneer':(.38,.21,.10),'Laminate':(.40,.34,.24),'Ceramic':(.68,.67,.54),'PaintedCream':(.48,.48,.35),'FabricCream':(.55,.52,.41),'FabricBlue':(.13,.24,.34),'VinylBlue':(.12,.23,.32),'GlassBlue':(.10,.20,.25),'WaterDark':(.09,.17,.2),'Cardboard':(.39,.26,.12),'Cork':(.27,.16,.08),'BookCover':(.14,.24,.12),'StainlessSteel':(.55,.61,.63),'BrassMetal':(.49,.32,.12)})
COLORS['MemorialEngraving']=(.48,.50,.48)
COLORS['HardHatShell']=(.55,.35,.10)
COLORS["EntranceAsphalt"]=(.24,.25,.24)
M={}
for name,color in COLORS.items():
 mat=bpy.data.materials.new(name);mat.diffuse_color=(*color,1);mat.use_nodes=True
 bs=next(n for n in mat.node_tree.nodes if n.type=='BSDF_PRINCIPLED');bs.inputs['Base Color'].default_value=(*color,1);bs.inputs['Roughness'].default_value=.68
 M[name]=mat
current=None; records=[]
def put(o,name,mat):
 o.name=name
 for c in list(o.users_collection): c.objects.unlink(o)
 current.objects.link(o);o.data.materials.append(M[mat]);return o
def bevel(o,r):
 if r<=0:return o
 bpy.context.view_layer.objects.active=o;o.select_set(True)
 m=o.modifiers.new('Soft worn edges','BEVEL');m.width=r;m.segments=3;m.limit_method='ANGLE';m.harden_normals=True
 try:bpy.ops.object.modifier_apply(modifier=m.name)
 except RuntimeError:pass
 for face in o.data.polygons:face.use_smooth=True
 w=o.modifiers.new('Weighted surface normals','WEIGHTED_NORMAL');w.keep_sharp=True;w.weight=40
 try:bpy.ops.object.modifier_apply(modifier=w.name)
 except RuntimeError:pass
 o.select_set(False);return o
def box(name,p,d,mat,b=.035,rotation=None):
 bpy.ops.mesh.primitive_cube_add(size=1,location=p);o=bpy.context.object;o.dimensions=d
 if rotation:o.rotation_euler=rotation
 bpy.ops.object.transform_apply(location=False,rotation=False,scale=True);put(o,name,mat);return bevel(o,min(b,min(d)*.24))
def cyl(name,p,r,h,mat,axis='Z',sides=20,b=.018):
 rot=(0,0,0) if axis=='Z' else (math.pi/2,0,0) if axis=='Y' else (0,math.pi/2,0)
 bpy.ops.mesh.primitive_cylinder_add(vertices=sides,radius=r,depth=h,location=p,rotation=rot);o=put(bpy.context.object,name,mat);return bevel(o,min(b,r*.18,h*.2))
def ring(name,p,r,t,mat,axis='Z'):
 rot=(0,0,0) if axis=='Z' else (math.pi/2,0,0) if axis=='Y' else (0,math.pi/2,0)
 bpy.ops.mesh.primitive_torus_add(major_segments=20,minor_segments=8,location=p,rotation=rot,major_radius=r,minor_radius=t);return put(bpy.context.object,name,mat)
def beam(name,a,b,width,mat):
 a,b=Vector(a),Vector(b);v=b-a;o=box(name,(a+b)/2,(width,width,v.length),mat,.018);o.rotation_euler=v.to_track_quat('Z','Y').to_euler();return o
def ico(name,p,r,scale,mat):
 bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1,radius=r,location=p);o=bpy.context.object;o.scale=scale;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True);return put(o,name,mat)
def mesh(name,verts,faces,mat):
 m=bpy.data.meshes.new(name);m.from_pydata(verts,[],faces);m.update()
 uv=m.uv_layers.new(name='Painted surface UV')
 for poly in m.polygons:
  axis=max(range(3),key=lambda k:abs(poly.normal[k]))
  axes=[k for k in range(3) if k!=axis]
  for i in poly.loop_indices:
   v=m.vertices[m.loops[i].vertex_index].co
   uv.data[i].uv=(v[axes[0]]*.42+.5,v[axes[1]]*.42+.5)
 o=bpy.data.objects.new(name,m);current.objects.link(o);m.materials.append(M[mat]);return o
def start(name):
 global current
 current=bpy.data.collections.new(name);bpy.context.scene.collection.children.link(current)
def export(name,combine=True):
 objs=[o for o in current.objects if o.type=='MESH']; tmp=bpy.data.collections.new('EXPORT TEMP');bpy.context.scene.collection.children.link(tmp);copies=[]
 if combine:
  for mat in sorted({o.data.materials[0].name for o in objs}):
   group=[]
   for o in objs:
    if o.data.materials[0].name!=mat:continue
    c=o.copy();c.data=o.data.copy();tmp.objects.link(c);group.append(c)
   bpy.ops.object.select_all(action='DESELECT')
   for c in group:c.select_set(True)
   bpy.context.view_layer.objects.active=group[0]
   if len(group)>1:bpy.ops.object.join()
   c=bpy.context.object;c.name=name+'_'+mat;bpy.ops.object.transform_apply(location=True,rotation=True,scale=True);copies.append(c)
 else:
  for o in objs:
   c=o.copy();c.data=o.data.copy();tmp.objects.link(c);copies.append(c)
 bpy.ops.object.select_all(action='DESELECT')
 for c in copies:c.select_set(True)
 bpy.context.view_layer.objects.active=copies[0]
 bpy.ops.export_scene.fbx(filepath=str(OUT/(name+'.fbx')),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,add_leaf_bones=False,mesh_smooth_type='FACE',bake_anim=False)
 for c in copies:bpy.data.objects.remove(c,do_unlink=True)
 bpy.data.collections.remove(tmp)
 records.append({'name':name,'parts':len(objs),'polygons':sum(len(o.data.polygons) for o in objs)})
 current.hide_viewport=True;current.hide_render=True
 print('MODEL',name,len(objs),flush=True)

def papers(x,y,z,angle=0):
 for i in range(3):box('Folder leaf',(x+i*.035,y+i*.015,z+i*.012),(.5,.35,.012),'Paper',.006,(0,0,angle))
 box('Ledger binding',(x-.23,y,z+.027),(.055,.35,.025),'BookCover',.008,(0,0,angle))
 for i in range(3):box('Ink marks',(x+.04,y-.095+i*.065,z+.041),(.26,.012,.004),'DarkSteel',.002,(0,0,angle))
def table(w=3.2,d=1.7,h=1.5,top='Timber',frame='DarkSteel',planked=True):
 # Rounded laminated slab, darker lip and tapered steel frame.
 box('Rounded tabletop',(0,0,h-.095),(w,d,.19),top,.095)
 box('Rounded edge underside',(0,0,h-.20),(w-.10,d-.08,.075),frame,.034)
 for x in (-w*.41,w*.41):
  for y in (-d*.34,d*.34):
   box('Softly tapered iron leg',(x,y,(h-.2)/2),(.15,.15,h-.2),frame,.038,(y*.038,x*.018,0))
   cyl('Rubber foot',(x,y,.045),.105,.09,'Rubber',sides=16,b=.02)
 for y in (-d*.34,d*.34):box('Low stretcher',(0,y,.29),(w*.84,.085,.09),frame,.025)
 box('Rounded apron',(0,0,h-.30),(w*.88,d*.77,.14),frame,.04)
def cabinet(w=1.45,d=.9,h=2.65,mat='EnamelGreen',open_=False):
 box('Cabinet carcass',(0,0,h/2),(w,d,h),mat,.065)
 if open_:
  for i in range(3):box('Shelf',(0,-d*.05,.43+i*.67),(w-.16,d*.9,.075),'DarkSteel',.018)
 else:
  box('Inset door',(0,-d*.52,h*.50),(w-.12,.11,h-.17),mat,.035)
  box('Door recessed panel',(0,-d*.60,h*.52),(w-.25,.028,h-.39),'MachineOlive',.023)
  box('Handle',(w*.28,-d*.64,h*.50),(.09,.07,.28),'BareSteel',.021)
  for i in range(4):box('Vent slot',(0,-d*.64,h-.4-i*.07),(w*.49,.025,.025),'DarkSteel',.008)
 box('Top edge',(0,0,h),(w+.03,d+.03,.09),'DarkSteel',.024)
for variant in range(3):
 start('CanteenTable'+str(variant+1));table(3.2,1.7,1.45,'Laminate','DarkSteel')
 if variant==0:
  for x in (-.54,.62):cyl('Tin dish',(x,-.12,1.48),.26,.045,'BareSteel');cyl('Tea glass',(x,.28,1.57),.095,.20,'Ceramic')
 elif variant==1:
  box('Folded napkin',(-.45,.17,1.47),(.43,.35,.025),'Paper',.009);cyl('Sugar tin',(.46,.12,1.56),.13,.20,'SafetyOchre');cyl('Tea glass',(.08,-.29,1.55),.10,.16,'Ceramic')
 else:
  for x in (-.68,.55):cyl('Saucer',(x,.1,1.475),.19,.032,'BareSteel');cyl('Cup',(x,.1,1.56),.095,.16,'Ceramic')
 export('CanteenTable'+str(variant+1))
start('CanteenBench')
box('Rounded solid seat',(0,0,.67),(3.32,.69,.18),'Laminate',.085)
for x in (-1.18,1.18):
 box('Rounded steel pedestal',(x,0,.32),(.23,.57,.62),'Blue',.065)
 box('Rounded foot',(x,0,.045),(.35,.69,.09),'DarkSteel',.028)
box('Steel stretcher',(0,0,.27),(2.6,.12,.12),'DarkSteel',.035);export('CanteenBench')
start('EntryDesk');table(3.2,1.7,1.5,'LightTimber','EnamelGreen');papers(-.82,.08,1.51,.08);box('Punch-card tray',(.54,.15,1.63),(.75,.48,.23),'DarkSteel',.04);box('Stack of punch cards',(.54,.15,1.76),(.57,.32,.05),'Paper',.01);cyl('Desk stamp',(.9,-.28,1.61),.09,.22,'SafetyOchre');export('EntryDesk')
start('ControlDesk');table(3.2,1.7,1.5,'MachineOlive','DarkSteel',False);box('Retro terminal',(.55,.28,1.95),(.85,.64,.9),'DarkSteel',.095);box('Inset glass',(.55,-.06,1.98),(.66,.035,.58),'GlassBlue',.035);fori=0
for i in range(5):box('Bakélite key',(.18+i*.15,-.34,1.55),(.10,.12,.08),'SafetyOchre' if i%2==0 else 'DarkSteel',.02)
papers(-.88,-.1,1.51,-.12);export('ControlDesk')
start('ArchiveDesk');table(3.2,1.7,1.5,'DarkWood','DarkSteel');papers(-.6,-.2,1.51,.1)
for i in range(3):box('Thick dossier',(.52,.17,1.57+i*.085),(.75,.57,.08),'Paper' if i%2==0 else 'BookCover',.02)
box('Metal file tray',(-.94,.25,1.62),(.6,.48,.21),'EnamelGreen',.04);export('ArchiveDesk')
start('NurseDesk');table(2.85,1.45,1.42,'PaintedCream','EnamelGreen',False);box('Desk side drawers',(.91,.2,.83),(.66,.9,1.10),'EnamelGreen',.045)
for i in range(3):box('Drawer',(.91,-.29,.49+i*.31),(.58,.08,.24),'MachineOlive',.022);box('Drawer pull',(.91,-.36,.49+i*.31),(.21,.06,.045),'BareSteel',.014)
papers(-.72,-.19,1.43,-.12);cyl('Ink stamp',(.18,.17,1.53),.09,.2,'Red');box('Instrument tray',(.66,.24,1.46),(.48,.29,.04),'BareSteel',.019)
for i in range(2):cyl('Medicine bottle',(.55+i*.19,.25,1.59),.068,.22,'GlassBlue');cyl('Bottle cap',(.55+i*.19,.25,1.72),.065,.05,'PaintedCream')
export('NurseDesk')
start('LabDesk');table(3.2,1.7,1.55,'StainlessSteel','DarkSteel',False);box('Specimen tray',(-.82,.18,1.59),(.66,.41,.08),'BareSteel',.045)
for i in range(3):cyl('Sample vial',(-1.02+i*.18,.18,1.72),.06,.19,'GlassBlue');cyl('Vial cap',(-1.02+i*.18,.18,1.84),.063,.05,'Red')
box('Instrument base',(.59,.20,1.73),(.78,.52,.35),'EnamelGreen',.045);cyl('Analyzer dial',(.59,-.08,1.76),.14,.05,'SafetyOchre','Y');papers(.15,-.28,1.56);export('LabDesk')
start('ShippingDesk');table(3.2,1.7,1.48,'Timber','EnamelGreen');papers(-.83,-.1,1.49,-.1);box('Ledger box',(.4,.21,1.65),(.73,.51,.34),'Timber',.05);box('Packing tape roll',(.88,-.12,1.58),(.24,.24,.18),'SafetyOchre',.04);export('ShippingDesk')
start('WorkshopBench')
box('Rounded laminated worktop',(0,0,1.35),(3.25,1.72,.22),'Timber',.09)
for x in (-1.28,1.28):
 for y in (-.62,.62):box('Heavy tubular leg',(x,y,.64),(.20,.20,1.28),'Blue',.045)
box('Tool drawers',(-.91,.08,.87),(.87,1.15,.68),'EnamelGreen',.065)
for z in (.69,.99):
 box('Drawer front',(-.91,-.54,z),(.77,.10,.25),'DarkWood',.035);box('Drawer pull',(-.91,-.625,z),(.37,.08,.07),'BareSteel',.025)
box('Vise pedestal',(.98,.18,1.53),(.64,.42,.16),'DarkSteel',.06);box('Rounded vise',(.98,.18,1.71),(.54,.35,.26),'EnamelGreen',.055);cyl('Vise screw',(.98,.02,1.72),.05,.58,'BareSteel','Y');export('WorkshopBench')
start('OrderDesk')
table(3.2,1.7,1.46,'LightTimber','Blue');papers(-.72,.12,1.48,.08);box('Ledger rack',(.89,.25,1.58),(.57,.46,.21),'EnamelGreen',.06);export('OrderDesk')
start('CanteenCounter')
box('Rounded enamel cabinet',(0,0,.74),(1.5,6.65,1.48),'EnamelGreen',.09)
box('Rounded serving top',(0,0,1.52),(1.65,6.78,.19),'Laminate',.09)
for y in (-2.22,0,2.22):
 box('Panelled counter door',(.77,y,.75),(.11,2.05,1.20),'Blue',.06);box('Counter pull',(.87,y,.94),(.09,.38,.065),'BareSteel',.025)
export('CanteenCounter')
start('Samovar')
cyl('Rounded pedestal',(0,0,.07),.42,.14,'BareSteel',sides=28,b=.035)
cyl('Enamel kettle body',(0,0,.49),.40,.68,'EnamelGreen',sides=24,b=.095);ring('Kettle shoulder',(0,0,.76),.36,.045,'BareSteel')
cyl('Domed lid',(0,0,.86),.33,.12,'DarkSteel',sides=24,b=.035);cyl('Lid knob',(0,0,1.0),.095,.13,'SafetyOchre',b=.035)
for x in (-.44,.44):ring('Handle',(x,0,.60),.15,.035,'DarkSteel','Y')
cyl('Spout',(0,-.43,.41),.07,.24,'BareSteel','Y');box('Spout lever',(0,-.53,.46),(.11,.16,.07),'SafetyOchre',.02)
export('Samovar')
start('Turnstile')
box('Rounded enamel column',(0,0,.64),(.65,.58,1.28),'EnamelGreen',.08)
box('Rounded cap',(0,0,1.26),(.70,.62,.14),'Blue',.05)
cyl('Hub',(0,-.34,.99),.17,.19,'DarkSteel','Y')
for angle in (0,120,240):
 a=math.radians(angle);beam('Gate bar',(0,-.40,.99),(.55*math.cos(a),-.43,.99+.55*math.sin(a)),.075,'BareSteel')
box('Reader card',(0,0,1.35),(.26,.31,.05),'Rubber',.025);export('Turnstile')
start('OfficeDesk');box('Rounded executive surface',(0,0,1.46),(3.4,1.78,.22),'OfficeVeneer',.10);box('Desk edge band',(0,0,1.33),(3.30,1.69,.07),'Blue',.035)
for x in (-1.13,1.13):
 box('Pedestal cabinet',(x,.04,.70),(.88,1.34,1.24),'Timber',.06)
 for j in range(3):box('Drawer front',(x,-.67,.38+j*.34),(.74,.11,.27),'DarkWood',.03);box('Brass drawer pull',(x,-.76,.38+j*.34),(.24,.07,.05),'BrassMetal',.016)
box('Rear desk modesty panel',(0,.62,.8),(1.65,.12,1.10),'Timber',.05);papers(-.77,-.13,1.58,-.09);box('Desk calendar',(.76,.22,1.65),(.31,.21,.15),'Paper',.025);cyl('Ink bottle',(.36,-.32,1.64),.085,.18,'GlassBlue');box('Telephone',(.92,.24,1.59),(.48,.31,.13),'DarkSteel',.045);box('Handset',(.92,.24,1.70),(.42,.11,.11),'Rubber',.042);export('OfficeDesk')
start('OfficeChair')
box('Padded leather seat',(0,0,.70),(.90,.82,.19),'Leather',.09)
box('Sculpted back',(0,.32,1.21),(.85,.19,.98),'Leather',.091,(-.10,0,0))
cyl('Gas lift',(0,0,.34),.075,.54,'BareSteel')
for k in range(5):
 ang=2*math.pi*k/5;xx=.42*math.cos(ang);yy=.42*math.sin(ang)
 beam('Five star leg',(0,0,.18),(xx,yy,.11),.09,'DarkSteel');cyl('Caster',(xx,yy,.085),.075,.10,'Rubber','Y')
for x in (-.47,.47):
 beam('Arm support',(x,.02,.74),(x,.02,1.02),.075,'BareSteel');box('Padded armrest',(x,-.03,1.04),(.13,.55,.10),'Leather',.043)
export('OfficeChair')
start('NurseChair')
box('Rounded wipe clean seat',(0,0,.70),(.87,.76,.17),'VinylBlue',.078)
box('Rounded low back',(0,.28,1.16),(.78,.12,.50),'VinylBlue',.055)
for x in (-.32,.32):
 for y in (-.27,.27):cyl('Rounded frame leg',(x,y,.32),.061,.63,'BareSteel',sides=16)
export('NurseChair')
start('ExamBed');box('Bed rails',(0,0,.58),(2.15,3.50,.21),'BareSteel',.07);box('Soft mattress',(0,0,.82),(2.04,3.4,.31),'FabricCream',.075);box('Folded blanket',(0,-.40,1.02),(2.00,1.8,.09),'FabricBlue',.03);box('Pillow',(0,1.08,1.06),(1.3,.69,.22),'FabricCream',.065)
for x in (-.83,.83):
 for y in (-1.4,1.4):box('Bed leg',(x,y,.28),(.12,.12,.56),'DarkSteel',.02)
for y in (-1.64,1.64):box('Bed frame end',(0,y,1.10),(2.08,.11,.78),'BareSteel',.045)
export('ExamBed')
start('CompactBoiler');box('Base skid',(0,0,.16),(2.5,2.05,.32),'DarkSteel',.08);cyl('Boiler body',(0,0,1.33),.94,2.05,'EnamelGreen',sides=24,b=.08)
for z in (.50,1.95):ring('Reinforcing rim',(0,0,z),.95,.065,'BareSteel')
cyl('Top steam outlet',(.36,.1,2.45),.16,.41,'BareSteel');beam('Return pipe',(.36,.1,2.66),(.36,.72,2.66),.19,'BareSteel');beam('Pipe shoulder',(.36,.72,2.66),(.36,.72,2.16),.19,'BareSteel')
cyl('Inspection hatch',(0,-.96,.89),.41,.15,'DarkSteel','Y');ring('Bolted hatch rim',(0,-1.05,.89),.39,.035,'BareSteel','Y')
for ang in range(0,360,60):a=math.radians(ang);cyl('Rim bolt',(.32*math.cos(a),-1.08,.89+.32*math.sin(a)),.043,.045,'BareSteel','Y',8)
cyl('Pressure gauge shell',(-.43,-.93,1.87),.25,.15,'BrassMetal','Y');cyl('Ivory dial',(-.43,-1.02,1.87),.195,.025,'Paper','Y');beam('Gauge pointer',(-.43,-1.04,1.87),(-.35,-1.04,1.99),.015,'Red')
ring('Valve handwheel',(.45,-1.06,1.37),.25,.05,'Red','Y');beam('Valve spoke',(.22,-1.06,1.37),(.68,-1.06,1.37),.045,'Red');beam('Valve spoke',(.45,-1.06,1.13),(.45,-1.06,1.61),.045,'Red');export('CompactBoiler')
start('BoilerPanel');box('Control case',(0,0,.98),(2.65,.65,1.96),'DarkSteel',.07);box('Inset steel fascia',(0,-.36,1.12),(2.46,.08,1.62),'EnamelGreen',.045)
for i in range(3):
 x=-.76+i*.76;cyl('Gauge bezel',(x,-.44,1.57),.25,.10,'BrassMetal','Y');cyl('Dial',(x,-.50,1.57),.19,.028,'Paper','Y');beam('Pointer',(x,-.52,1.57),(x+.07,-.52,1.69),.016,'Red');ring('Valve wheel',(x,-.51,.67),.25,.045,'Red' if i==2 else 'SafetyOchre','Y');beam('Valve spoke',(x-.20,-.51,.67),(x+.20,-.51,.67),.035,'BareSteel')
export('BoilerPanel')
start('WarehouseRack')
for x in (-1.55,1.55):
 for y in (-.43,.43):box('Upright',(x,y,1.44),(.13,.13,2.88),'DarkSteel',.022)
for n,z in enumerate((.23,1.08,1.93)):
 box('Rounded shelf board',(0,0,z),(3.25,1.05,.12),'LightTimber',.04);box('Shelf edge',(0,-.53,z),(3.28,.08,.14),'Blue',.023)
 for x in (-1.03,-.18,.88):
  box('Stock bin',(x,.02,z+.29),(.72,.77,.46),'Timber' if (n+int(x*10))%2 else 'EnamelGreen',.035);box('Bin label',(x,-.39,z+.30),(.32,.015,.16),'Paper',.014)
beam('Rear diagonal',(-1.48,.45,.10),(1.48,.45,2.78),.072,'DarkSteel');export('WarehouseRack')
start('PackedPallet')
for i in range(4):box('Pallet deck',(0,-.64+i*.42,.14),(2.45,.37,.13),'Timber',.026)
for x in (-.94,0,.94):box('Pallet runner',(x,0,.05),(.19,1.78,.10),'DarkSteel',.02)
for x in (-.62,.62):
 box('Reinforced crate',(x,0,.60),(1.12,1.35,.83),'Timber',.055);box('Crate front batten',(x,-.70,.60),(1.11,.10,.12),'DarkWood',.025)
 for sx in (-.48,.48):box('Crate corner',(x+sx,-.70,.62),(.10,.10,.78),'DarkWood',.022)
 box('Shipping tag',(x,-.76,.78),(.26,.02,.18),'Paper',.01);box('Crate top batten',(x,0,1.02),(1.1,.15,.075),'DarkWood',.022)
box('Top parcel',(-.60,.05,1.23),(1.06,1.18,.44),'Cardboard',.042);box('Parcel strap',(-.6,.05,1.47),(.09,1.17,.023),'Rubber',.009);export('PackedPallet')
start('Locker')
box('Rounded locker shell',(0,0,1.34),(1.46,.92,2.68),'Blue',.075)
box('Recessed front',(0,-.467,1.34),(1.33,.10,2.50),'EnamelGreen',.045)
box('Door face',(0,-.528,1.34),(1.22,.092,2.42),'Blue',.055)
for z in (2.25,2.16,2.07,.38,.29):box('Vent',(0,-.579,z),(.57,.032,.036),'DarkSteel',.009)
box('Rounded handle',(.38,-.612,1.40),(.12,.09,.28),'BareSteel',.031)
box('Name plate',(-.10,-.589,1.90),(.35,.045,.14),'Paper',.017)
for x in (-.51,.51):box('Foot',(x,0,.045),(.17,.71,.09),'DarkSteel',.022)
export('Locker')
start('OfficeCabinet')
box('Rounded timber case',(0,0,1.22),(1.60,.90,2.44),'Timber',.065)
for z,h in ((.45,.69),(1.56,1.38)):
 for x in (-.37,.37):
  box('Inset door',(x,-.48,z),(.65,.11,h),'Blue',.045);cyl('Door knob',(x+(.22 if x<0 else -.22),-.565,z),.060,.075,'BareSteel','Y')
export('OfficeCabinet')
start('MedicineCabinet')
box('Rounded enamel body',(0,0,1.2),(1.48,.86,2.4),'PaintedCream',.067)
box('Upper cabinet fascia',(0,-.46,1.66),(1.25,.11,1.20),'Blue',.055)
for z in (1.39,1.88):
 box('Shelf glass',(0,-.53,z),(1.06,.042,.40),'GlassBlue',.035)
for x in (-.37,0,.37):cyl('Bottle silhouette',(x,-.57,1.52),.068,.22,'GlassBlue','Z',16)
box('Lower drawer',(0,-.49,.49),(1.26,.10,.58),'Blue',.04);box('Pull',(0,-.565,.52),(.31,.07,.07),'BareSteel',.023)
export('MedicineCabinet')
start('ToolRack')
for x in (-1.45,1.45):box('Frame upright',(x,0,1.42),(.17,1.0,2.84),'DarkSteel',.024)
for z in (.28,1.13,1.98):box('Heavy shelf',(0,0,z),(3.07,1.0,.15),'Timber',.027)
for x in (-.85,.15,.9):box('Spare-parts bin',(x,0,.57),(.65,.72,.42),'EnamelGreen',.047);box('Label',(x,-.38,.61),(.26,.018,.16),'Paper',.008)
for x in (-.8,.33):cyl('Gear stock',(x,0,1.36),.24,.19,'BareSteel');ring('Bearing',(x,0,2.18),.22,.065,'SafetyOchre')
export('ToolRack')
start('Noticeboard');box('Framed board',(0,0,2.25),(4.3,.17,1.80),'Timber',.065);box('Board inset',(0,-.105,2.25),(4.06,.036,1.54),'Cork',.032)
for i in range(5):
 x=-1.52+i*.77;box('Pinned paper',(x,-.14,2.27+(.09 if i%2==0 else -.12)),(.58,.021,.95),'Paper',.013,(0,.06*(i-2),0));cyl('Pin',(x,-.165,2.67),.035,.025,'Red','Y',12);box('Handwritten line',(x,-.167,2.33),(.39,.009,.027),'DarkSteel',.004)
export('Noticeboard')
start('SinkStation');box('Wash cabinet',(0,0,.74),(2.75,1.0,1.48),'EnamelGreen',.07);box('Enamel basin top',(0,0,1.5),(2.86,1.04,.14),'Ceramic',.055)
for x in (-.70,.70):
 cyl('Basin rim',(x,-.08,1.61),.38,.08,'BareSteel');cyl('Basin hollow',(x,-.08,1.66),.29,.024,'WaterDark');cyl('Faucet stem',(x,.28,1.76),.07,.31,'BareSteel');beam('Faucet spout',(x,.28,1.91),(x,.08,1.91),.09,'BareSteel')
box('Rounded mirror frame',(0,.52,2.38),(2.32,.10,.97),'DarkSteel',.055);box('Mirror glass',(0,.45,2.38),(2.15,.04,.82),'GlassBlue',.025);export('SinkStation')
start('Toilet');cyl('Ceramic base',(0,-.05,.40),.38,.72,'Ceramic',sides=20,b=.06);ring('Bowl rim',(0,-.14,.80),.36,.075,'Ceramic');cyl('Bowl hollow',(0,-.14,.78),.29,.06,'WaterDark');box('Cistern',(0,.44,1.08),(.65,.49,.63),'Ceramic',.07);box('Flush lever',(.26,.17,1.26),(.12,.10,.075),'BareSteel',.015);export('Toilet')
start('ShowerFrame');box('Shower tray',(0,0,.08),(2.5,2.5,.16),'Ceramic',.06);box('Privacy panel',(-1.21,0,.95),(.14,2.45,1.85),'Blue',.035);cyl('Copper shower pipe',(0,1.03,1.25),.065,2.36,'BareSteel');beam('Shower arm',(0,1.03,2.42),(0,.70,2.42),.09,'BareSteel');cyl('Shower rose',(0,.70,2.37),.22,.07,'BareSteel');export('ShowerFrame')
# Memorial costume and stage: original organic forms with fitted horn clearance.
def tapered(name,a,b,r1,r2,mat,sides=9):
 a,b=Vector(a),Vector(b);v=b-a
 bpy.ops.mesh.primitive_cone_add(vertices=sides,radius1=r1,radius2=r2,depth=v.length,location=(a+b)/2)
 o=put(bpy.context.object,name,mat);o.rotation_euler=v.to_track_quat('Z','Y').to_euler();return o
def patch(name,p,scale,mat,sub=2):
 bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=sub,radius=1,location=p);o=put(bpy.context.object,name,mat);o.scale=scale;return o
def smooth(o):
 for face in o.data.polygons:face.use_smooth=True
 return o
def trunk_path(name,points,radii,mat,n=12):
 verts=[];faces=[]
 for k,(point,radius) in enumerate(zip(points,radii)):
  p=Vector(point);t=(Vector(points[min(k+1,len(points)-1)])-Vector(points[max(k-1,0)])).normalized()
  basis=t.cross(Vector((1,0,0)))
  if basis.length<.1:basis=t.cross(Vector((0,1,0)))
  basis.normalize();other=t.cross(basis).normalized()
  for i in range(n):
   a=i*math.tau/n;rr=radius*(1+.065*math.sin(i*2.31+k*.4));v=p+rr*(math.cos(a)*basis+math.sin(a)*other);verts.append(tuple(v))
 for k in range(len(points)-1):
  for i in range(n):j=k*n+i;ln=k*n+(i+1)%n;faces.append((j,ln,ln+n,j+n))
 faces.extend([tuple(reversed(range(n))),tuple(range((len(points)-1)*n,len(points)*n))])
 return smooth(mesh(name,verts,faces,mat))
def unite(name,objects,voxel,ratio):
 bpy.ops.object.select_all(action='DESELECT')
 for o in objects:o.select_set(True)
 bpy.context.view_layer.objects.active=objects[0];bpy.ops.object.join();o=bpy.context.object;o.name=name
 bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
 o.data.remesh_voxel_size=voxel
 try:bpy.ops.object.voxel_remesh()
 except RuntimeError:pass
 m=o.modifiers.new('Sculpted transitions','SMOOTH');m.factor=.6;m.iterations=3
 bpy.ops.object.modifier_apply(modifier=m.name)
 d=o.modifiers.new('Game silhouette','DECIMATE');d.ratio=ratio;bpy.ops.object.modifier_apply(modifier=d.name)
 if not o.data.uv_layers:
  uv=o.data.uv_layers.new(name='Painted UVs')
  for poly in o.data.polygons:
   for i in poly.loop_indices:
    v=o.data.vertices[o.data.loops[i].vertex_index].co;uv.data[i].uv=(math.atan2(v.y,v.x)/math.tau+.5,v.z*.38)
 return smooth(o)
def arch_slab(name,w,h,thickness,y,z,mat):
 r=w*.5;spring=h-r
 outline=[(-r,0),(r,0),(r,spring)]+[(r*math.cos(i*math.pi/12),spring+r*math.sin(i*math.pi/12)) for i in range(1,13)]
 vertices=[(x,y+dy,z+hh) for dy in (-thickness/2,thickness/2) for x,hh in outline]
 count=len(outline);faces=[tuple(range(count)),tuple(reversed(range(count,count*2)))]
 for i in range(count):j=(i+1)%count;faces.append((j,i,i+count,j+count))
 o=mesh(name,vertices,faces,mat);return bevel(o,.032)
start('MemorialGrave')
box('Granite base',(0,0,.11),(1.13,.67,.22),'MemorialStone',.08)
arch_slab('Carved headstone',.93,1.34,.30,.025,.20,'MemorialStone')
arch_slab('Inset engraved slab',.72,.94,.035,-.145,.38,'MemorialStone')
width=.69;height=.91;bottom=.392;radius=width*.5;spring=height-radius
outline=[(-radius,0),(radius,0),(radius,spring)]+[(radius*math.cos(i*math.pi/18),spring+radius*math.sin(i*math.pi/18)) for i in range(1,19)]
engraving=mesh('Carved beaver and inscription inset',[(x,-.182,bottom+z) for x,z in outline],[tuple(range(len(outline)))],'MemorialEngraving')
uv=engraving.data.uv_layers.active
for poly in engraving.data.polygons:
 for i in poly.loop_indices:
  point=engraving.data.vertices[engraving.data.loops[i].vertex_index].co;uv.data[i].uv=(point.x/width+.5,(point.z-bottom)/height)
export('MemorialGrave')
start('MemorialEarth')
verts=[(0,0,.145)];faces=[]
for r in (.30,.64,1):
 for i in range(48):
  a=i*math.tau/48;shape=1+.025*math.sin(5*a)+.025*math.cos(9*a);z=.145*(1-r*r)+.006*math.sin(a*7)*r*(1-r)
  verts.append((.70*r*shape*math.cos(a),1.24*r*shape*math.sin(a),z))
for i in range(48):faces.append((0,i+1,(i+1)%48+1))
for k in range(2):
 for i in range(48):
  a=1+k*48+i;b=1+k*48+(i+1)%48;faces.append((a,a+48,b+48,b))
smooth(mesh('Earthen grave mound blended at its perimeter',verts,faces,'MemorialSoil'));export('MemorialEarth')
start('MemorialTree')
bark=[trunk_path('Continuous curved trunk',[(0,0,-.04),(-.045,.02,.45),(-.11,.06,1.20),(-.05,.035,1.92),(.06,.08,2.66),(.17,.11,3.58)],[.26,.205,.16,.125,.08,.023],'MemorialBark')]
crowns=[]
for k in range(7):
 a=.32+k*2.399;root=(-.02,.055,1.40+k*.215);tip=(math.cos(a)*(.78+k*.04),math.sin(a)*(.76+k*.05),2.60+k*.25)
 mid=(tip[0]*.47,tip[1]*.47,(root[2]+tip[2])*.5);bark.append(trunk_path('Integrated branch',[root,mid,tip],[.09,.057,.017],'MemorialBark',9))
 crowns.append(patch('Organic leaf mass',tip,(.69,.60,.47),'MemorialLeaves',2))
for k in range(5):
 a=k*1.256;bark.append(trunk_path('Integrated root',[(0,0,.28),(.23*math.cos(a),.23*math.sin(a),.12),(.59*math.cos(a),.59*math.sin(a),-.025)],[.12,.075,.014],'MemorialBark',8))
unite('Sculpted connected tree trunk and branches',bark,.036,.32)
crowns.append(patch('Central canopy',(.14,.08,3.55),(.83,.69,.57),'MemorialLeaves',2))
unite('Sculpted connected tree foliage',crowns,.075,.40)
export('MemorialTree')
start('MemorialGrass')
for i in range(9):
 a=i*2.399;dx=math.cos(a);dy=math.sin(a);px=-dy;py=dx;h=.16+(i%3)*.043;x=.08*dx;y=.08*dy
 verts=[(x-.018*px,y-.018*py,0),(x+.018*px,y+.018*py,0),
        (x+.04*dx-.035*px,y+.04*dy-.035*py,h*.56),(x+.04*dx+.035*px,y+.04*dy+.035*py,h*.56),
        (x+.10*dx-.019*px,y+.10*dy-.019*py,h*.85),(x+.10*dx+.019*px,y+.10*dy+.019*py,h*.85),
        (x+.17*dx,y+.17*dy,h)]
 smooth(mesh('Curved tapered wet grass',verts,[(0,1,3,2),(2,3,5,4),(4,5,6),(2,3,1,0),(4,5,3,2),(6,5,4)],'MemorialGrass'))
export('MemorialGrass')
start('MemorialFern')
for i in range(9):
 a=i*math.tau/9;dx=math.cos(a);dy=math.sin(a);px=-dy;py=dx
 trunk_path('Bent leaf stem',[(0,0,.025),(.17*dx,.17*dy,.19),(.35*dx,.35*dy,.25)],[.017,.011,.005],'MemorialGrass',6)
 for j in range(3):
  t=.11+j*.095;z=.11+j*.055;w=.09-j*.017
  for side in (-1,1):
   vs=[(dx*t,dy*t,z),(dx*(t+.06)+side*px*w,dy*(t+.06)+side*py*w,z+.026),(dx*(t+.17)+side*px*w*.74,dy*(t+.17)+side*py*w*.74,z+.002),(dx*(t+.10),dy*(t+.10),z+.012)]
   mesh('Wide folded leaflet',vs,[(0,1,2,3),(3,2,1,0)],'MemorialLeavesLit')
export('MemorialFern')
start('MemorialFlowers')
for i in range(5):
 x=(i-2)*.075;y=.06*math.sin(i);h=.18+.035*(i%3)
 tapered('Tapered flower stem',(x,y,0),(x+.015,y,h),.012,.009,'MemorialGrass',6)
 for j in range(5):
  a=j*math.tau/5;smooth(patch('Rounded petal',(x+.015+.028*math.cos(a),y+.028*math.sin(a),h),(.035,.022,.014),'MemorialPetal',1))
export('MemorialFlowers')
start('MemorialPuddle')
verts=[(0,0,0)];faces=[]
for i in range(48):
 a=i*math.tau/48;shape=1+.10*math.sin(3*a)+.055*math.cos(7*a);verts.append((.60*shape*math.cos(a),.40*shape*math.sin(a),0))
for i in range(48):faces.append((0,i+1,(i+1)%48+1))
mesh('Flush irregular water surface',verts,faces,'MemorialPuddle');export('MemorialPuddle')
start('MemorialGround')
verts=[];faces=[];n=25
for j in range(n):
 for i in range(n):
  x=-16+32*i/(n-1);y=-16+32*j/(n-1)
  fade=min(1,max(0,(math.hypot(x-1,y)-3.8)/4))
  z=(.09*math.sin(x*.76)+.075*math.cos(y*.85)+.035*math.sin((x+y)*1.6))*fade
  verts.append((x,y,z))
for j in range(n-1):
 for i in range(n-1):
  k=j*n+i;faces.append((k,k+1,k+n+1,k+n))
smooth(mesh('Unbroken lightly sculpted wet ground',verts,faces,'MemorialGround'));export('MemorialGround')
start('MemorialTrail')
verts=[];faces=[]
for i in range(36):
 y=-5.5+i*6.35/35;x=.10+1.34*(i/35)**1.8+.17*math.sin(i*.23);width=.70+.10*math.cos(i*.53)
 verts.extend([(x-width,y,.008),(x-width*.45,y,.015),(x+width*.45,y,.015),(x+width,y,.008)])
for i in range(35):
 for j in range(3):
  k=i*4+j;faces.append((k,k+1,k+5,k+4))
smooth(mesh('Soft worn path to the grave',verts,faces,'MemorialSoil'));export('MemorialTrail')
start('EntrancePortal')
for x in (-2.42,2.42):
 box('Rounded steel jamb',(x,0,1.52),(.34,.47,3.04),'EnamelGreen',.067)
 box('Reinforced post base',(x,0,.15),(.47,.58,.30),'DarkSteel',.06)
 box('Open door shell',(x,-1.03,1.41),(.17,2.10,2.82),'EnamelGreen',.05)
 box('Steel door inset top',(x,-1.08,1.92),(.21,1.83,1.40),'Blue',.045)
 box('Steel door inset base',(x,-1.08,.57),(.21,1.83,.96),'DarkSteel',.045)
 for z in (.49,2.40):cyl('Door hinge',(x,-.03,z),.078,.27,'BareSteel',sides=16)
 box('Rounded metal grip',(x,-1.83,1.42),(.25,.12,.24),'BareSteel',.042)
 box('Recessed door light',(x,-.28,2.74),(.28,.14,.15),'PaintedCream',.045)
box('Rounded entrance lintel',(0,0,3.10),(5.20,.53,.31),'DarkSteel',.07)
box('Inlaid lintel band',(0,-.285,3.11),(4.47,.08,.12),'EnamelGreen',.03)
box('Recessed threshold',(0,-.015,.034),(4.67,.43,.06),'BareSteel',.018)
export('EntrancePortal')
start('EntranceYard')
yard=box('Continuous asphalt surface',(0,-5.8,-.19),(18.0,11.6,.36),'EntranceAsphalt',.14)
# World-sized UVs: one tile represents two meters of paving.
for poly in yard.data.polygons:
 for i in poly.loop_indices:
  v=yard.data.vertices[yard.data.loops[i].vertex_index].co
  yard.data.uv_layers.active.data[i].uv=(v.x*.5,v.y*.5)
for x in (-7.0,7.0):
 box('Raised edge paving',(x,-5.6,.045),(3.50,10.6,.16),'Concrete',.08)
 box('Rounded curb',(x*.76,-5.60,.10),(.21,10.6,.25),'DarkSteel',.035)
 for y in (-2.6,-6.9):
  box('Industrial planter body',(x,y,.37),(2.34,2.60,.74),'Concrete',.095)
  box('Inset soil bed',(x,y,.75),(2.14,2.37,.08),'MemorialSoil',.04)
 for y in (-9.8,-6.6,-3.5):
  cyl('Rounded railing post',(x*.79,y,.63),.067,1.22,'DarkSteel',sides=14,b=.021)
 beam('Continuous side rail',(x*.79,-10.1,1.12),(x*.79,-3.25,1.12),.095,'DarkSteel')
export('EntranceYard')
start('MemorialHardHat')
# Site helmet silhouette: short rear flange, pronounced forward peak, high protective crown.
verts=[];faces=[];n=48
for z,rx,ry in [(0.04,.261,.238),(.09,.276,.25),(.16,.249,.234),(.23,.205,.200),(.285,.139,.14),(.307,.048,.053)]:
 for i in range(n):
  a=i*math.tau/n;verts.append((rx*math.cos(a),ry*math.sin(a),z))
for k in range(5):
 for i in range(n):j=k*n+i;q=k*n+(i+1)%n;faces.append((j,q,q+n,j+n))
faces.append(tuple(range(5*n,6*n)));smooth(mesh('Protective injection moulded crown',verts,faces,'HardHatShell'))
verts=[];faces=[]
for z,outer in [(.025,False),(.025,True),(.050,True),(.050,False)]:
 for i in range(n):
  a=i*math.tau/n
  r=.258 if not outer else .293
  front=max(0,-math.sin(a))**3*(.0 if not outer else .135)
  verts.append((r*math.cos(a),r*.88*math.sin(a)-front,z))
for k in range(4):
 for i in range(n):
  a=k*n+i;b=k*n+(i+1)%n;c=((k+1)%4)*n+(i+1)%n;d=((k+1)%4)*n+i;faces.append((a,b,c,d))
smooth(mesh('Distinct projecting work visor',verts,faces,'HardHatShell'))
for x in (-.075,0,.075):
 trunk_path('Raised load spreading crown ridge',[(x,-.235,.125),(x,-.18,.224),(x,-.045,.302),(x,.105,.274),(x,.205,.156)],[.020,.026,.026,.022,.013],'HardHatShell',10)
for x in (-.265,.265):
 box('Side harness mounting slot',(x,0,.083),(.035,.084,.055),'DarkSteel',.014)
box('Worker ID label',(0,-.254,.138),(.14,.018,.076),'PaintedCream',.014)
export('MemorialHardHat')
start('MemorialGrip')
palm=patch('Waterproof glove palm',(0,.010,0),(.077,.058,.074),'MemorialCloth',2)
fingers=patch('Curled joined fingers',(0,-.035,-.025),(.070,.041,.050),'MemorialCloth',2)
thumb=patch('Wrapped thumb',(-.048,-.027,.019),(.040,.033,.049),'MemorialCloth',2)
unite('Coherent closed gripping glove',[palm,fingers,thumb],.008,.56)
ring('Glove cuff seam',(0,.005,.064),.053,.007,'MemorialTrim')
export('MemorialGrip')
start('MemorialRestHand')
palm=patch('Relaxed glove palm',(0,0,-.026),(.059,.040,.061),'MemorialCloth',2)
pieces=[palm]
for index in range(3):
 x=(index-1)*.030
 pieces.append(patch('Softly curled fingers',(x,-.012,-.074),(.025,.029,.043),'MemorialCloth',2))
pieces.append(patch('Natural relaxed thumb',(.047,-.026,-.034),(.034,.027,.045),'MemorialCloth',2))
unite('Continuous relaxed waterproof glove',pieces,.006,.52)
export('MemorialRestHand')
start('MemorialCoat')
# Continuous quad garment control cage. Sleeves share the torso armhole vertices.
N=24
sections=[(.265,.273,.212),(.39,.27,.205),(.60,.249,.187),(.78,.222,.173),(.91,.217,.165),(1.02,.226,.166),(1.14,.237,.163),(1.24,.190,.143),(1.29,.116,.108)]
vertices=[];faces=[]
for k,(z,rx,ry) in enumerate(sections):
 for j in range(N):
  angle=j*math.tau/N
  fold=1+(.022*math.cos(6*angle)*(1-min(1,(z-.26)/.57)))
  vertices.append((rx*fold*math.cos(angle),.015+ry*fold*math.sin(angle),z))
def vid(k,j):return k*N+j%N
for k in range(len(sections)-1):
 for j in range(N):
  if k in (5,6) and j in (0,N-1,N//2-1,N//2):continue
  faces.append((vid(k,j),vid(k,j+1),vid(k+1,j+1),vid(k+1,j)))
for side,j0 in [(1,0),(-1,N//2)]:
 loop=[vid(5,j0-1),vid(5,j0),vid(5,j0+1),vid(6,j0+1),vid(7,j0+1),vid(7,j0),vid(7,j0-1),vid(6,j0-1)]
 base=[Vector(vertices[i]) for i in loop]
 center=sum(base,Vector((0,0,0)))/len(base)
 # Map the rectangular armhole perimeter to round eight-vertex sleeve rings.
 axis=Vector((side,0,0))
 profile=[(Vector((side*.25,.015,1.145)),.090),(Vector((side*.285,-.005,1.045)),.086),
          (Vector((side*.319,-.045,.92)),.071),(Vector((side*.346,-.074,.80)),.062),
          (Vector((side*.350,-.08,.756)),.061)]
 if side==1:
  profile=[(Vector((.255,.015,1.145)),.091),(Vector((.31,.012,1.04)),.083),
           (Vector((.355,-.034,.965)),.078),(Vector((.36,-.12,.972)),.073),
           (Vector((.35,-.211,1.002)),.065),(Vector((.34,-.276,1.035)),.062)]
 previous=loop
 for k,(point,radius) in enumerate(profile):
  tangent=(profile[min(k+1,len(profile)-1)][0]-profile[max(0,k-1)][0]).normalized()
  rotation=axis.rotation_difference(tangent)
  sleeve_ring=[]
  for v in base:
   offset=v-center;offset-=axis*offset.dot(axis)
   if offset.length<.0001:offset=Vector((0,0,1))
   sleeve_ring.append(len(vertices));vertices.append(tuple(point+rotation@(offset.normalized()*radius)))
  for j in range(len(loop)):
   n=(j+1)%len(loop);faces.append((previous[j],previous[n],sleeve_ring[n],sleeve_ring[j]))
  previous=sleeve_ring
garment=mesh('Continuous tailored raincoat quad cage',vertices,faces,'MemorialCloth')
import bmesh
bm=bmesh.new();bm.from_mesh(garment.data);loose=[v for v in bm.verts if not v.link_faces];bmesh.ops.delete(bm,geom=loose,context="VERTS");bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:]);bm.to_mesh(garment.data);bm.free()
bpy.context.view_layer.objects.active=garment
sub=garment.modifiers.new('Clean tailored quad subdivision','SUBSURF');sub.levels=1;sub.render_levels=1;bpy.ops.object.modifier_apply(modifier=sub.name)
thick=garment.modifiers.new('Integrated cloth lining','SOLIDIFY');thick.thickness=.012;thick.offset=-1;bpy.ops.object.modifier_apply(modifier=thick.name)
smooth(garment)
bm=bmesh.new();bm.from_mesh(garment.data)
assert all(e.is_manifold for e in bm.edges), 'Raincoat lining must be watertight'
assert all(len(f.verts)==4 for f in bm.faces), 'Raincoat must retain quad topology'
print('RAINCOAT AUDIT:',len(bm.verts),'vertices,',len(bm.faces),'quad faces, 0 non-manifold edges');bm.free()
# Collar folds remain near the garment surface, with stitched pocket and front seams.
for side in (-1,1):
 v=[(side*.018,-.164,.98),(side*.124,-.125,1.21),(side*.073,-.105,1.265),(side*.029,-.165,1.13)]
 o=mesh('Tailored folded lapel',v,[(0,1,2,3),(3,2,1,0)],'MemorialTrim');smooth(o)
 trunk_path('Stitched pocket welt',[(side*.075,-.158,.785),(side*.14,-.139,.80),(side*.186,-.108,.82)],[.009,.009,.007],'MemorialTrim',8)
trunk_path('Sewn front closing seam',[(0,-.196,.28),(0,-.192,.47),(0,-.169,.66),(0,-.158,.83),(0,-.151,1.02)],[.007,.007,.007,.006,.006],'MemorialTrim',8)
for z in (.84,.93,1.02):
 cyl('Raincoat button',(.028,-.162,z),.020,.014,'MemorialTrim','Y',12,b=.006)
export('MemorialCoat')
start('MemorialHat')
o=cyl('Continuous rounded felt brim',(0,-.015,.012),.285,.048,'MemorialCloth',sides=36,b=.019);o.scale.y=.80
o=cyl('Rounded fedora crown',(0,-.035,.093),.143,.17,'MemorialCloth',sides=32,b=.05);o.scale.y=1.25
o=ring('Integrated hat band',(0,-.035,.039),.145,.017,'MemorialTrim');o.scale.y=1.24
export('MemorialHat')
start('MemorialUmbrella')
cyl('Brushed shaft',(0,0,.68),.015,1.34,'BareSteel',sides=12)
cyl('Rubber grip',(0,0,.07),.034,.17,'MemorialTrim',sides=12,b=.018)
verts=[(0,0,1.38)]+[(.43*math.cos(k*math.tau/32),.43*math.sin(k*math.tau/32),1.29) for k in range(32)]+[(.80*math.cos(k*math.tau/32),.80*math.sin(k*math.tau/32),1.05) for k in range(32)]
for k in range(32):
 j=(k+1)%32;mesh('Taut canopy section',[verts[0],verts[k+1],verts[j+1],verts[k+33],verts[j+33]],[(0,1,2),(1,3,4,2),(2,4,3,1),(2,1,0)],'MemorialCloth' if k//4%2==0 else 'MemorialTrim')
for k in range(8):
 a=k*math.tau/8;tapered('Umbrella rib',(0,0,1.35),(.80*math.cos(a),.80*math.sin(a),1.045),.013,.007,'BareSteel',6)
cyl('Ferrule',(0,0,1.407),.035,.06,'DarkSteel',sides=12);export('MemorialUmbrella')
start('PuzzleGear');cyl('Gear wheel',(0,0,.075),.43,.15,'BareSteel');ring('Inner brass ring',(0,0,.157),.32,.045,'SafetyOchre');cyl('Hub',(0,0,.17),.12,.12,'DarkSteel');
for i in range(12):a=i*2*math.pi/12;box('Gear tooth',(.46*math.cos(a),.46*math.sin(a),.075),(.17,.13,.15),'BareSteel',.019,(0,0,a))
box('Alignment notch',(0,.35,.17),(.075,.16,.035),'SafetyOchre',.008);export('PuzzleGear')
start('PuzzleValve');ring('Cast brass wheel',(0,0,.085),.40,.065,'SafetyOchre');cyl('Central hub',(0,0,.085),.125,.17,'BareSteel');
for i in range(5):a=i*2*math.pi/5;beam('Spoke',(0,0,.085),(.37*math.cos(a),.37*math.sin(a),.085),.062,'SafetyOchre')
export('PuzzleValve')
start('PuzzleBreaker');box('Bakelite casing',(0,0,.14),(.52,.76,.28),'DarkSteel',.055);box('Inset fascia',(0,0,.30),(.44,.67,.04),'EnamelGreen',.025);box('Switch lever',(0,-.10,.44),(.25,.33,.22),'SafetyOchre',.045);box('Indicator',(0,.24,.33),(.18,.10,.03),'Red',.018);export('PuzzleBreaker')
# Restore collections for an editable source file.
for c in bpy.data.collections:
 c.hide_viewport=False;c.hide_render=False
for o in bpy.data.objects:o.hide_set(False)
bpy.ops.wm.save_as_mainfile(filepath=str(SRC/'ChapterOnePolish.blend'))
(SRC/'model-audit.json').write_text(json.dumps(records,indent=2),encoding='utf-8')
print('FINISHED',len(records),'models',flush=True)

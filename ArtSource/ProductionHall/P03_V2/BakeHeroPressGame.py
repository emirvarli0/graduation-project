import bpy, math, json
from pathlib import Path
from mathutils import Vector, Matrix

ROOT=Path(__file__).resolve().parents[3];SRC=ROOT/'ArtSource/ProductionHall/P03_V2';ASSET=ROOT/'Assets/Art/ProductionHall/P03Approved';MODEL=ASSET/'Models';TEX=ASSET/'Textures';OUT=ROOT/'Builds/ProductionArt/P03_Approved'
for p in (MODEL,TEX,OUT):p.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(SRC/'P03_HeroPress_V2.blend'))
collection=bpy.data.collections.get('P-03 / mechanical eccentric press')
source=[o for c in collection.children for o in c.objects if o.type=='MESH']
assert len(source)>100
review=bpy.data.collections.new('OPTIMIZED / P-03 game meshes');bpy.context.scene.collection.children.link(review)
# Linear color palette: restrained enamel, exposed metal, ochre drive wheel, graphite belts.
SURF={
 'enamel':((.085,.138,.104),(.10,.16,.12),(.34,.37,.30),.22,.54),
 'gear':((.075,.083,.079),(.095,.102,.09),(.30,.32,.28),.60,.46),
 'wheel':((.42,.23,.055),(.49,.30,.083),(.46,.43,.32),.28,.50),
 'wheelrim':((.27,.29,.26),(.33,.35,.30),(.47,.48,.42),.67,.37),
 'steel':((.39,.42,.41),(.46,.48,.45),(.55,.56,.51),.75,.32),
 'panel':((.115,.161,.144),(.14,.19,.16),(.31,.35,.30),.22,.53),
 'rubber':((.026,.030,.028),(.035,.040,.037),(.07,.07,.06),.02,.82),
 'red':((.45,.055,.037),(.50,.08,.05),(.42,.30,.24),.13,.43),
 'brass':((.38,.235,.091),(.42,.28,.12),(.48,.43,.31),.58,.42),
 'paper':((.66,.58,.40),(.70,.63,.46),(.77,.70,.56),.05,.67),
 'glass':((.65,.68,.58),(.70,.72,.63),(.72,.74,.67),.05,.30),
}
wheel_prefixes=('Flywheel /','Flywheel hub','Keyed shaft end','Hub retaining fastener')
def moving(o):return o.name.startswith(wheel_prefixes)
def surface(o):
 n=o.name.lower(); old=o.data.materials[0].name if o.data.materials else ''
 if 'mushroom stop' in n:return 'red'
 if 'flexible drive belt' in n or 'flexible conduit' in n or old=='Rubber':return 'rubber'
 if 'serial badge blank' in n or 'manufacturer plate' in n:return 'paper'
 if 'gauge dial' in n:return 'glass'
 if 'dial tick' in n or 'gauge needle' in n:return 'gear'
 if 'lubrication line' in n or 'gauge feed line' in n:return 'brass'
 if moving(o):
  if any(s in n for s in ['machined belt track','shaft end','hub collar','fastener']):return 'steel' if 'belt track' not in n else 'wheelrim'
  return 'wheel'
 if 'curved belt motor safety guard' in n:return 'wheel'
 if 'front service access' in n or 'lower side service panel' in n:return 'panel'
 if old=='Cast iron':return 'enamel'
 if old=='Machined steel':return 'steel'
 if old=='Drive and gear':return 'gear'
 if old=='Sheet metal':return 'panel'
 if old=='Glass':return 'glass'
 return 'gear'
M={}
for key,(base,variation,wear,metal,rough) in SURF.items():
 m=bpy.data.materials.new('P03_Bake_'+key);m.use_nodes=True;m.diffuse_color=(*base,1);nt=m.node_tree;nt.nodes.clear();n=nt.nodes;link=nt.links.new
 output=n.new('ShaderNodeOutputMaterial');em=n.new('ShaderNodeEmission');link(em.outputs[0],output.inputs['Surface'])
 # World-scale variations, intentionally restrained; no noisy stretched wood-grain effect.
 geom=n.new('ShaderNodeNewGeometry');noise=n.new('ShaderNodeTexNoise');noise.inputs['Scale'].default_value=4.6;noise.inputs['Detail'].default_value=2;noise.inputs['Roughness'].default_value=.62;link(geom.outputs['Position'],noise.inputs['Vector'])
 mix=n.new('ShaderNodeMixRGB');mix.inputs[1].default_value=(*base,1);mix.inputs[2].default_value=(*variation,1);link(noise.outputs['Fac'],mix.inputs[0])
 # Convex edges carry slightly worn paint. Curvature drives the mask, not uniform scratches.
 ramp=n.new('ShaderNodeValToRGB');ramp.color_ramp.elements[0].position=.503;ramp.color_ramp.elements[0].color=(0,0,0,1);ramp.color_ramp.elements[1].position=.565;ramp.color_ramp.elements[1].color=(.49,.49,.49,1);link(geom.outputs['Pointiness'],ramp.inputs[0])
 worn=n.new('ShaderNodeMixRGB');link(ramp.outputs['Color'],worn.inputs[0]);link(mix.outputs[0],worn.inputs[1]);worn.inputs[2].default_value=(*wear,1)
 # Settled dirt near floor. Masked and subtle; no texture hides the geometry.
 xyz=n.new('ShaderNodeSeparateXYZ');link(geom.outputs['Position'],xyz.inputs[0]);height=n.new('ShaderNodeMapRange');height.inputs['From Min'].default_value=0;height.inputs['From Max'].default_value=1.45;height.inputs['To Min'].default_value=.23;height.inputs['To Max'].default_value=0;link(xyz.outputs['Z'],height.inputs['Value'])
 dirt=n.new('ShaderNodeMixRGB');link(height.outputs[0],dirt.inputs[0]);link(worn.outputs[0],dirt.inputs[1]);dirt.inputs[2].default_value=(.075,.052,.033,1)
 ao=n.new('ShaderNodeAmbientOcclusion');ao.inputs['Distance'].default_value=.27;shade=n.new('ShaderNodeMixRGB');shade.blend_type='MIX';shade.inputs[1].default_value=(.70,.70,.70,1);shade.inputs[2].default_value=(1,1,1,1);link(ao.outputs['AO'],shade.inputs[0])
 mult=n.new('ShaderNodeMixRGB');mult.blend_type='MULTIPLY';mult.inputs[0].default_value=.75;link(dirt.outputs[0],mult.inputs[1]);link(shade.outputs[0],mult.inputs[2]);link(mult.outputs[0],em.inputs['Color'])
 M[key]=(m,em,mult,metal,rough)

def tris(o):o.data.calc_loop_triangles();return len(o.data.loop_triangles)
original=sum(tris(o) for o in source)
bygroup={'Static':[],'Flywheel':[]}; audit=[]
for o in source:
 c=o.copy();c.data=o.data.copy();review.objects.link(c);c.matrix_world=o.matrix_world.copy();c.name=o.name+' / game';key=surface(o);c.data.materials.clear();c.data.materials.append(M[key][0]);bygroup['Flywheel' if moving(o) else 'Static'].append(c)
 before=tris(c)
 bpy.ops.object.select_all(action='DESELECT');c.select_set(True);bpy.context.view_layer.objects.active=c
 # Dissolve planar geometry first, retain curved hull and bevel silhouette. Small hardware is simplified more aggressively.
 if before>120:
  d=c.modifiers.new('Planar cleanup','DECIMATE');d.decimate_type='DISSOLVE';d.angle_limit=math.radians(1.5)
  try:bpy.ops.object.modifier_apply(modifier=d.name)
  except RuntimeError:pass
 after=tris(c)
 if after>220 and not any(k in o.name for k in ('Main C-arch','Front cast reinforcement','Flywheel / outer','Flywheel / machined','Flywheel / tapered')):
  d=c.modifiers.new('Game mesh reduction','DECIMATE');d.ratio=.58 if after>550 else .72;d.use_collapse_triangulate=True
  try:bpy.ops.object.modifier_apply(modifier=d.name)
  except RuntimeError:pass
 audit.append((o.name,before,tris(c)))
# Prevent original high-poly meshes from occluding the atlas bake and render.
for c in collection.children:c.hide_render=True;c.hide_viewport=True
collection.hide_render=True
studio=bpy.data.collections.get('Studio');studio.hide_render=True
scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.samples=12
scene.render.bake.use_selected_to_active=False
results=[]; baked=[]
for group,objs in bygroup.items():
 bpy.ops.object.select_all(action='DESELECT')
 for c in objs:c.select_set(True)
 bpy.context.view_layer.objects.active=objs[0]
 bpy.ops.object.join();o=bpy.context.object;o.name='P03_'+group
 bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
 bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.uv.smart_project(angle_limit=math.radians(66),island_margin=.008);bpy.ops.object.mode_set(mode='OBJECT')
 # Separate physical parts retain their own atlas and moving pivot.
 resolution=2048 if group=='Static' else 1024
 baseimg=bpy.data.images.new('P03_'+group+'_Base',width=resolution,height=resolution,alpha=False);baseimg.filepath_raw=str(TEX/('P03_'+group+'_Base.png'));baseimg.file_format='PNG';baseimg.colorspace_settings.name='sRGB'
 maskimg=bpy.data.images.new('P03_'+group+'_Surface',width=resolution,height=resolution,alpha=False);maskimg.filepath_raw=str(TEX/('P03_'+group+'_Surface.png'));maskimg.file_format='PNG';maskimg.colorspace_settings.name='Non-Color'
 used=list(o.data.materials);active=[]
 for mat in used:
  nt=mat.node_tree;node=nt.nodes.new('ShaderNodeTexImage');node.image=baseimg;nt.nodes.active=node;active.append((mat,node))
 bpy.ops.object.bake(type='EMIT',margin=12,use_clear=True);baseimg.save()
 for mat,node in active:
  key=mat.name.removeprefix('P03_Bake_');_,em,_,metal,rough=M[key];nt=mat.node_tree
  for connection in list(em.inputs['Color'].links):nt.links.remove(connection)
  em.inputs['Color'].default_value=(metal,rough,0,1);node.image=maskimg;nt.nodes.active=node
 bpy.ops.object.bake(type='EMIT',margin=12,use_clear=True);maskimg.save()
 # Restore the original procedural source graph for the following assembly.
 for mat,node in active:
  _,em,mult,_,_=M[mat.name.removeprefix('P03_Bake_')];mat.node_tree.links.new(mult.outputs[0],em.inputs['Color']);mat.node_tree.nodes.remove(node)
 material=bpy.data.materials.new('P03_'+group+'_Atlas');material.use_nodes=True;nt=material.node_tree;bs=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED')
 b=nt.nodes.new('ShaderNodeTexImage');b.image=baseimg;nt.links.new(b.outputs['Color'],bs.inputs['Base Color'])
 m=nt.nodes.new('ShaderNodeTexImage');m.image=maskimg;sr=nt.nodes.new('ShaderNodeSeparateColor');nt.links.new(m.outputs['Color'],sr.inputs[0]);nt.links.new(sr.outputs['Red'],bs.inputs['Metallic']);nt.links.new(sr.outputs['Green'],bs.inputs['Roughness'])
 o.data.materials.clear();o.data.materials.append(material)
 for p in o.data.polygons:p.material_index=0
 # Export each mesh in correct Unity coordinates, wheel relative to its functional pivot.
 pivot=Vector((-2.01,.12,3.54)) if group=='Flywheel' else Vector((0,0,0))
 # Source model Blender front negative Y. With +Z forward FBX export the game front is negative Unity Z.
 if group=='Flywheel':o.data.transform(Matrix.Translation(-pivot));o.location=pivot
 old=o.location.copy();o.location=(0,0,0)
 bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o
 bpy.ops.export_scene.fbx(filepath=str(MODEL/('P03_'+group+'.fbx')),use_selection=True,object_types={'MESH'},axis_forward='Z',axis_up='Y',apply_unit_scale=True,add_leaf_bones=False,bake_anim=False,mesh_smooth_type='FACE')
 o.location=old;baked.append(o);results.append({'assembly':group,'triangles':tris(o),'atlas':resolution,'pivot_blender':tuple(pivot)})
 print('BAKED',group,tris(o),flush=True)
# Preserve source model and create the optimized editable assembly with packed atlas previews.
studio.hide_render=False;scene.cycles.samples=32;scene.cycles.use_denoising=True;cam=scene.camera
cam.location=(-8,-11,7);cam.rotation_euler=(Vector((0,0,2.42))-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=7.45
scene.render.resolution_x=1200;scene.render.resolution_y=1200;scene.render.resolution_percentage=100;scene.render.filepath=str(OUT/'01-material-review.png');bpy.ops.render.render(write_still=True)
for img in bpy.data.images:
 if img.name.startswith('P03_') and img.source=='FILE':
  try:img.pack()
  except:pass
bpy.ops.wm.save_as_mainfile(filepath=str(SRC/'P03_HeroPress_Game.blend'))
(SRC/'GameModelAudit.json').write_text(json.dumps({'source_triangles':original,'game_triangles':sum(v['triangles'] for v in results),'assemblies':results},indent=2),encoding='utf8')
print(json.dumps(results),flush=True)

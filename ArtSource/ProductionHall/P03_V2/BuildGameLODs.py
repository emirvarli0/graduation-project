import bpy,json
from pathlib import Path
ROOT=Path(__file__).resolve().parents[3];src=ROOT/'ArtSource/ProductionHall/P03_V2';out=ROOT/'Assets/Art/ProductionHall/P03Approved/Models'
bpy.ops.wm.open_mainfile(filepath=str(src/'P03_HeroPress_Game.blend'))
collection=bpy.data.collections['OPTIMIZED / P-03 game meshes']; originals={o.name:o for o in collection.objects if o.type=='MESH'}
review=bpy.data.collections.new('LOD / game camera and distance');bpy.context.scene.collection.children.link(review)
report=[]
for assembly in ('Static','Flywheel'):
 original=originals['P03_'+assembly]
 for lod,ratio in [(1,.45),(2,.17)]:
  c=original.copy();c.data=original.data.copy();review.objects.link(c);c.name=f'P03_{assembly}_LOD{lod}'
  bpy.ops.object.select_all(action='DESELECT');c.select_set(True);bpy.context.view_layer.objects.active=c
  mod=c.modifiers.new('Silhouette LOD','DECIMATE');mod.ratio=ratio;mod.use_collapse_triangulate=True;bpy.ops.object.modifier_apply(modifier=mod.name)
  c.data.calc_loop_triangles();old=c.location.copy();c.location=(0,0,0);bpy.ops.export_scene.fbx(filepath=str(out/(c.name+'.fbx')),use_selection=True,object_types={'MESH'},axis_forward='Z',axis_up='Y',apply_unit_scale=True,add_leaf_bones=False,bake_anim=False,mesh_smooth_type='FACE');c.location=old
  report.append({'assembly':assembly,'lod':lod,'triangles':len(c.data.loop_triangles)})
review.hide_render=True;review.hide_viewport=True;bpy.ops.wm.save_as_mainfile(filepath=str(src/'P03_HeroPress_LODs.blend'));(src/'LODAudit.json').write_text(json.dumps(report,indent=2),encoding='utf8');print(json.dumps(report))

"""Render transparent dialogue portraits from the polished Chapter One Blender characters."""
import bpy
import os
from mathutils import Vector

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUTPUT = os.path.join(ROOT, 'Assets', 'Resources', 'Portraits')

# The NPC portraits face towards the dialogue panel on the left.
PORTRAITS = (
    ('Rifat | Storybook', 'RifatPortrait', (-.025, -.08, 1.43), 1.45),
    ('Nermin | Storybook', 'NerminPortrait', (-.025, -.13, 1.77), 1.49),
    ('Ziya | Storybook', 'ZiyaPortrait', (-.025, -.08, 1.18), 1.28),
)


def render():
    os.makedirs(OUTPUT, exist_ok=True)
    original_scene = bpy.context.window.scene
    for scene_name, filename, center, scale in PORTRAITS:
        scene = bpy.data.scenes[scene_name]
        bpy.context.window.scene = scene
        camera = scene.camera
        stage = next(c for c in scene.collection.children if 'STAGE' in c.name)
        stage_visibility = [(obj, obj.hide_render) for obj in stage.objects if obj != camera]
        render_settings = scene.render
        old_resolution = (render_settings.resolution_x, render_settings.resolution_y, render_settings.resolution_percentage)
        old_transparent = render_settings.film_transparent
        old_path = render_settings.filepath
        old_location, old_rotation = camera.location.copy(), camera.rotation_euler.copy()
        old_scale = camera.data.ortho_scale
        old_file_format = render_settings.image_settings.file_format
        old_color_mode = render_settings.image_settings.color_mode
        try:
            for obj, _ in stage_visibility:
                obj.hide_render = True
            target = Vector(center)
            camera.location = target + Vector((3.0, -7.0, .35))
            camera.rotation_euler = (target-camera.location).to_track_quat('-Z', 'Y').to_euler()
            camera.data.ortho_scale = scale
            render_settings.resolution_x = 768
            render_settings.resolution_y = 896
            render_settings.resolution_percentage = 100
            render_settings.film_transparent = True
            render_settings.image_settings.file_format = 'PNG'
            render_settings.image_settings.color_mode = 'RGBA'
            render_settings.filepath = os.path.join(OUTPUT, filename + '.png')
            bpy.ops.render.render(write_still=True)
            print('Rendered dialogue portrait:', render_settings.filepath)
        finally:
            for obj, state in stage_visibility:
                obj.hide_render = state
            camera.location, camera.rotation_euler = old_location, old_rotation
            camera.data.ortho_scale = old_scale
            render_settings.resolution_x, render_settings.resolution_y, render_settings.resolution_percentage = old_resolution
            render_settings.film_transparent = old_transparent
            render_settings.image_settings.file_format = old_file_format
            render_settings.image_settings.color_mode = old_color_mode
            render_settings.filepath = old_path
    bpy.context.window.scene = original_scene


if __name__ == '__main__':
    render()

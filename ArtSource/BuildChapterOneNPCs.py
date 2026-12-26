"""Generate the three Chapter One characters with the goat's storybook modelling primitives."""
import bpy
import bmesh
import json
import math
import os
import re
import importlib.util
from mathutils import Matrix, Vector
from mathutils.geometry import tessellate_polygon
from mathutils.bvhtree import BVHTree
from mathutils.kdtree import KDTree

SOURCE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(SOURCE)
ASSETS = os.path.join(ROOT, 'Assets', 'Characters', 'ChapterOneNPCs')
spec = importlib.util.spec_from_file_location('storybook_primitives', os.path.join(SOURCE, 'BuildStorybookGoat.py'))
g = importlib.util.module_from_spec(spec)
spec.loader.exec_module(g)
sphere, tube, loft, stroke, box, patch, fuse, mesh = (
    g.sphere, g.tube, g.loft, g.stroke, g.box, g.patch, g.fuse, g.mesh
)
SURFACE_CACHE={}

COMMON = {
    'Ink': ('292B2B', '292B2B'), 'Seam': ('514A42', '514A42'),
    'Ivory': ('E9DFC8', 'BDAE99'), 'Leather': ('776054', '53443D'),
    'Sole': ('41413B', '2D302F'), 'Brass': ('BBA06A', '806C49'),
    'Steel': ('A6B2AB', '687D77'), 'Paper': ('E5DEC9', 'E5DEC9'),
    'GroundShadow': ('C6BEA9', 'C6BEA9'), 'EyeWhite': ('F1E8D0', 'C3B7A0'),
    'Nose': ('504B43', '393630'),
}

BADGER = {
    'Fur': ('C9C5B6', '96958B'), 'Mask': ('535553', '353C3B'),
    'Ear': ('9D8178', '72615B'), 'Iris': ('A68A55', '73603E'),
    'Coat': ('8C5553', '634342'), 'CoatEdge': ('714342', '523739'),
    'Shirt': ('D8D2BC', 'A7AA9D'), 'Tie': ('AA895B', '7A6341'),
    'Trouser': ('697579', '49595F'), 'Cuff': ('BDABA0', '887B70'),
}
STORK = {
    'Fur': ('E1DAC5', 'ABA99C'), 'DarkFeather': ('637678', '435557'),
    'Iris': ('A48952', '756238'), 'Beak': ('C28D61', '926448'),
    'BeakDark': ('A66B4E', '794B3A'), 'Coat': ('D7D8C6', 'A2B0A3'),
    'CoatEdge': ('B6C7BB', '82998F'), 'Teal': ('759B92', '526F69'),
    'Trouser': ('647B7E', '465C61'), 'Red': ('9F5A50', '743F38'),
}
TURTLE = {
    'Fur': ('93A381', '697E65'), 'Muzzle': ('AFAD8B', '82886A'),
    'Iris': ('B39C56', '786A3F'), 'Shell': ('8C8962', '616347'),
    'ShellRim': ('B19B66', '86754D'), 'ShellLine': ('535B43', '535B43'),
    'Overalls': ('74877A', '50685E'), 'OverallsEdge': ('596D63', '41584F'),
    'Shirt': ('AE8A59', '826B47'), 'Cuff': ('C3A574', '907847'),
    'Patch': ('9D9F7D', '737D61'),
}


def begin(slug, palette):
    SURFACE_CACHE.clear()
    scene = bpy.data.scenes.new(slug + ' | Storybook')
    bpy.context.window.scene = scene
    scene.render.resolution_x = 900
    scene.render.resolution_y = 1125
    scene.render.resolution_percentage = 100
    scene.view_settings.view_transform = 'Standard'
    g.enum(scene.unit_settings, 'system', 'METRIC')
    g.scene = scene
    g.OBJS, g.OUTLINES, g.M = [], [], {}
    for attr, label in [('modelcol', 'CHARACTER'), ('inkcol', 'INK'), ('stagecol', 'STAGE')]:
        collection = bpy.data.collections.new(slug + ' - ' + label)
        scene.collection.children.link(collection)
        setattr(g, attr, collection)
    for name, colors in {**COMMON, **palette}.items():
        material = g.mat(name, colors)
        material.name = slug + '_' + name
        g.M[name] = material
    scene['character_id'] = slug
    return scene


def seam(name, points, radius=.0028, color='Seam'):
    return stroke(name, points, radius, color)


def round_button(name, location, color='Brass', size=.015):
    return sphere(name, location, (size,.007,size), color, False, 20, 12)


def surface_hit(surface, origin, direction):
    if isinstance(surface,(tuple,list)):
        hits=[surface_hit(part,origin,direction) for part in surface]
        hits=[hit for hit in hits if hit is not None]
        return min(hits,key=lambda hit:(hit[0]-origin).length_squared) if hits else None
    data=surface.data
    key=(data.as_pointer(),len(data.vertices),len(data.polygons))
    if key not in SURFACE_CACHE:
        SURFACE_CACHE[key]=BVHTree.FromPolygons([v.co for v in data.vertices],
            [tuple(face.vertices) for face in data.polygons])
    inverse=surface.matrix_world.inverted()
    position,normal,_,_=SURFACE_CACHE[key].ray_cast(inverse@Vector(origin),inverse.to_3x3()@Vector(direction))
    if position is None:
        return None
    point=surface.matrix_world@position
    normal=surface.matrix_world.to_3x3()@normal
    return point,normal.normalized()


def front_point(surface, x, z, offset=.003):
    """Project a drawn detail onto the actual curved surface of a character."""
    hit=surface_hit(surface,Vector((x,-3,z)),Vector((0,1,0)))
    return hit[0]+hit[1]*offset if hit else None


def surface_health(obj):
    bm=bmesh.new();bm.from_mesh(obj.data)
    remaining=set(bm.verts);components=0
    while remaining:
        stack=[remaining.pop()];components+=1
        while stack:
            current=stack.pop()
            for edge in current.link_edges:
                other=edge.other_vert(current)
                if other in remaining:
                    remaining.remove(other);stack.append(other)
    result=(components,sum(not edge.is_manifold for edge in bm.edges))
    bm.free()
    return result


def continuous(name,objects,material,voxel=.006,ink=.0040):
    """Merge touching volumes and relax the welded transition before deriving its outline."""
    obj=fuse(name,objects,material,voxel)
    smooth=g.mod(obj,'Relax welded junctions','SMOOTH')
    smooth.factor=.62;smooth.iterations=12;g.apply(obj,smooth)
    g.normals(obj.data);obj['ink_width']=ink
    report=surface_health(obj)
    if report!=(1,0):
        raise RuntimeError(name+' is not a single closed surface: '+str(report))
    obj['continuous_surface']=True
    return obj


def split_pigment(obj,material,field,preserve=()):
    """Cut color-boundary triangles at the exact pigment boundary on the sculpt."""
    data=obj.data;data.calc_loop_triangles()
    vertices=[v.co.copy() for v in data.vertices]
    values=[field(obj.matrix_world@v) for v in vertices]
    faces=[];materials=[];intersections={}
    palette=[data.materials[0],g.M[material]]
    for existing in data.materials:
        if existing.name in preserve and existing not in palette:
            palette.append(existing)
    def crossing(a,b):
        key=tuple(sorted((a,b)))
        if key not in intersections:
            t=values[a]/(values[a]-values[b])
            if t<1e-7:return a
            if t>1-1e-7:return b
            intersections[key]=len(vertices)
            vertices.append(vertices[a].lerp(vertices[b],t))
        return intersections[key]
    for triangle in data.loop_triangles:
        corners=list(triangle.vertices)
        original=data.materials[data.polygons[triangle.polygon_index].material_index]
        retained=palette.index(original) if original.name in preserve else None
        for sign,material_index in [(-1,0),(1,1)]:
            polygon=[]
            for i,a in enumerate(corners):
                b=corners[(i+1)%3]
                a_inside=values[a]*sign>=0;b_inside=values[b]*sign>=0
                if a_inside:polygon.append(a)
                if a_inside!=b_inside:polygon.append(crossing(a,b))
            if len(set(polygon))>=3:
                faces.append(tuple(dict.fromkeys(polygon)));materials.append(material_index if retained is None else retained)
    new=bpy.data.meshes.new(data.name+' smooth pigment boundary')
    new.from_pydata(vertices,[],faces)
    for pigment in palette:new.materials.append(pigment)
    for polygon,index in zip(new.polygons,materials):
        polygon.material_index=index;polygon.use_smooth=True
    new.update()
    obj.data=new
    if data.users==0:bpy.data.meshes.remove(data)
    SURFACE_CACHE.clear()
    g.normals(new)


def badger_mask_field(p):
    """Sweep a tapered pigment band through the eyes and ears into the rear skull."""
    z=p.z;x=abs(p.x)
    stripe_center=.078+max(0,min(1,(z-1.54)/.44))*.153
    stripe_width=.061+max(0,min(1,(z-1.57)/.22))*.056
    front=min(stripe_width-abs(x-stripe_center),z-1.50)
    rear=.11*(1-((x-.219)/.115)**2-((z-1.865)/.287)**2)
    t=max(0,min(1,(p.y-.005)/.145));t=t*t*(3-2*t)
    return (1-t)*front+t*rear


def ink_transition(obj,distance=.025):
    """Reduce contour expansion at true material junctions, as on the goat's horn roots."""
    data=obj.data
    memberships=[set() for _ in data.vertices]
    for polygon in data.polygons:
        for index in polygon.vertices:memberships[index].add(polygon.material_index)
    seam=[v.index for v in data.vertices if len(memberships[v.index])>1]
    if not seam:return
    tree=KDTree(len(seam))
    for index in seam:tree.insert(data.vertices[index].co,index)
    tree.balance()
    attribute=data.color_attributes.get('InkWeight') or data.color_attributes.new(name='InkWeight',type='FLOAT_COLOR',domain='POINT')
    for v in data.vertices:
        _,_,d=tree.find(v.co)
        t=max(0,min(1,(d-.003)/distance))
        attribute.data[v.index].color=(1,1,1,.22+.78*t*t*(3-2*t))
    data.color_attributes.active_color=attribute
    data.color_attributes.render_color_index=list(data.color_attributes).index(attribute)


def weld_materials(base,operands,name):
    """Weld fitted anatomical pieces while retaining their actual surface pigments."""
    for operand in operands:
        modifier=g.mod(base,'Anatomical union '+operand.name,'BOOLEAN')
        g.enum(modifier,'operation','UNION');g.enum(modifier,'solver','EXACT')
        g.enum(modifier,'material_mode','TRANSFER')
        modifier.object=operand
        g.apply(base,modifier)
        g.OBJS.remove(operand)
        operand_data=operand.data;bpy.data.objects.remove(operand,do_unlink=True)
        if operand_data.users==0:bpy.data.meshes.remove(operand_data)
    base.name=name
    SURFACE_CACHE.clear()
    g.normals(base.data)
    report=surface_health(base)
    if report!=(1,0):
        raise RuntimeError(name+' union is not closed: '+str(report))
    ink_transition(base)
    base['continuous_surface']=True
    return base


def front_line(name,surface,coordinates,radius=.003,color='Ink'):
    points=[]
    for x,z in g.catmull(coordinates,5):
        point=front_point(surface,x,z,max(.0018,radius*.65))
        if point is not None:
            points.append(point)
    if len(points)>1:
        return seam(name,points,radius,color)


def front_panel(name,surface,coordinates,material,offset=.005,outline=True):
    """Drape a sewn panel across a curved garment rather than intersecting it."""
    bpy.context.view_layer.update()
    ring=[Vector((x,z,0)) for x,z in coordinates]
    triangles=tessellate_polygon([ring])
    vertices=[];faces=[]
    for triangle in triangles:
        a,b,c=(ring[index] for index in triangle)
        divisions=12
        indices={}
        for i in range(divisions+1):
            for j in range(divisions-i+1):
                p=a+(b-a)*i/divisions+(c-a)*j/divisions
                point=front_point(surface,p.x,p.y,offset)
                if point is not None:
                    indices[i,j]=len(vertices);vertices.append(point)
        for i in range(divisions):
            for j in range(divisions-i):
                for corners in [[(i,j),(i+1,j),(i,j+1)],[(i+1,j),(i+1,j+1),(i,j+1)]]:
                    if all(key in indices for key in corners):
                        face=tuple(indices[key] for key in corners)
                        if (vertices[face[1]]-vertices[face[0]]).cross(vertices[face[2]]-vertices[face[0]]).y>0:
                            face=tuple(reversed(face))
                        faces.append(face)
    panel=mesh(name,vertices,faces,material,outline)
    bm=bmesh.new();bm.from_mesh(panel.data)
    bmesh.ops.remove_doubles(bm,verts=list(bm.verts),dist=.0003)
    bm.to_mesh(panel.data);bm.free();panel.data.update()
    # Give the visible garment edge a real thickness for close-up and silhouette shots.
    solid=g.mod(panel,'Sewn panel thickness','SOLIDIFY')
    solid.thickness=.003
    g.apply(panel,solid)
    g.normals(panel.data)
    panel['ink_width']=.0026 if outline else 0
    return panel


def tag(x, y, z, color):
    box('Enamel identification badge', (x,y,z), (.09,.018,.055), color, .008)
    for dz, length in [(0.012,.055),(-.009,.037)]:
        seam('Badge lettering', [(x-length/2,y-.011,z+dz),(x+length/2,y-.011,z+dz)], .0028, 'Ivory')


def work_shoe(side,ankle,length,foot_size):
    """One rounded leather boot, including its sole and tucked-in ankle."""
    sx,sy,sz=foot_size
    shoe=loft('Continuous work shoe '+str(side),[
        (ankle,-.085,.011,sx*.95,sy*.96),
        (ankle,-.085,.026,sx*1.02,sy*1.02),
        (ankle,-.085,.043,sx*1.015,sy*1.01),
        (ankle,-.085,.058,sx*.98,sy*.99),
        (ankle,-.085,sz+.025,sx*.96,sy*.94),
        (ankle,-.060,sz*1.68,sx*.83,sy*.73),
        (ankle,.007,length+.025,sx*.65,min(.091,sy*.51)),
        (ankle,.016,length+.050,sx*.60,min(.082,sy*.46)),
    ],'Leather',sides=48,steps=4)
    # The smooth sole boundary is part of the actual boot mesh.
    split_pigment(shoe,'Sole',lambda p:.049-p.z)
    shoe['ink_width']=.0040
    bpy.context.view_layer.update()
    # Toe seam and laces are projected down on the actual shoe surface.
    def top_stroke(name,xy,radius):
        points=[]
        for x,y in g.catmull(xy,5):
            hit=surface_hit(shoe,Vector((x,y,1)),Vector((0,0,-1)))
            if hit:points.append(hit[0]+hit[1]*.002)
        if len(points)>1:seam(name,points,radius,'Nose')
    top_stroke('Toe cap seam '+str(side),[(ankle-sx*.73,-.085-sy*.58),
        (ankle,-.085-sy*.66),(ankle+sx*.73,-.085-sy*.58)],.0025)
    for j in range(2):
        y=-.06+j*.034
        top_stroke('Boot lace '+str(side)+str(j),[(ankle-sx*.31,y),(ankle,y-.007),(ankle+sx*.31,y)],.0028)
    return shoe


def trousers(hip, width, length, style, foot_size, y=0.0):
    # Each leg is a softly tapered, closed surface, with curved ankle and separate sole.
    seat = loft('Trouser seat', [(0,y,hip-.12,width*.91,.15),
        (0,y,hip,width,.17),(0,y,hip+.065,width*.95,.16)], style)
    legs=[]
    for s in (-1,1):
        x=s*width*.53
        ankle=s*(width*.66+.012)
        r=width*.48
        leg=loft('Trouser leg '+str(s), [(x,y,hip+.04,r,.145),
            (x,y,hip-.15,r*.94,.135),(ankle,-.025,hip*.51,r*.76,.10),
            (ankle,.015,length+.06,r*.67,.088),(ankle,.015,length-.018,r*.71,.086)], style)
        legs.append(leg)
        hem=loft('Rolled trouser hem '+str(s),[(ankle,.015,length+.015,r*.76,.094),
             (ankle,.015,length+.028,r*.79,.098),(ankle,.015,length+.063,r*.76,.095),
             (ankle,.015,length+.073,r*.70,.092)],'Cuff' if 'Cuff' in g.M else 'CoatEdge',steps=3)
        hem['ink_width']=.0025
        work_shoe(s,ankle,length,foot_size)
    fused=continuous('Continuous trousers',[seat,*legs],style,.0065,.0038)
    bpy.context.view_layer.update()
    for s in (-1,1):
        ankle=s*(width*.66+.012);r=width*.48
        front_line('Knee crease '+str(s),fused,[(ankle-r*.53,hip*.5+.016),
             (ankle,hip*.5),(ankle+r*.53,hip*.5+.009)],.0025,'Seam')
    return fused


def hand(name, wrist, side, radius, style='Fur'):
    x,y,z=wrist
    pieces=[sphere(name+' palm',(x,y-.012,z-radius*.63),(radius*.86,radius*.73,radius*1.1),style)]
    for i in range(3):
        dx=(i-1)*radius*.52
        pieces.append(tube(name+' finger '+str(i),[(x+dx,y-.014,z-radius*.60),
            (x+dx,y-.031,z-radius*1.37),(x+dx,y-.049,z-radius*1.56)],
            [radius*.32,radius*.29,radius*.19],style,12,3))
    pieces.append(tube(name+' thumb',[(x-side*radius*.50,y,z-radius*.3),
        (x-side*radius*.97,y-.04,z-radius*.55),(x-side*radius*.85,y-.055,z-radius*.96)],
        [radius*.44,radius*.35,radius*.22],style,14,3))
    return continuous(name,pieces,style,.0048,.0030)


def arms(torso, shoulder, elbow, wrist, sleeve_color, skin, size, cuff_color):
    sleeves=[torso]
    for s in (-1,1):
        sh=Vector((s*shoulder[0],*shoulder[1:]))
        el=Vector((s*elbow[0],*elbow[1:]))
        wr=Vector((s*wrist[0],*wrist[1:]))
        # Sleeve begins well inside the chest; its shoulder profile eases into the torso.
        inner=Vector((sh.x*.60,sh.y,sh.z-.025))
        ease=sh.lerp(el,.27)
        end=el.lerp(wr,.81)
        sleeves.append(tube('Sleeve '+str(s),[inner,sh,ease,el,end],
             [size*.57,size*.94,size*.89,size*.83,size*.62],sleeve_color,28,5))
        cuff_start=el.lerp(wr,.65);cuff_end=el.lerp(wr,.89)
        cuff=tube('Cuff '+str(s),[cuff_start,cuff_start.lerp(cuff_end,.23),cuff_end],
            [size*.65,size*.74,size*.63],cuff_color,28,4)
        cuff['ink_width']=.0026
        forearm=tube('Forearm '+str(s),[el.lerp(wr,.73),wr.lerp(el,.13),wr+Vector((0,0,-size*.24))],
                    [size*.48,size*.44,size*.43],skin,24,4)
        palm=hand('Relaxed hand '+str(s),wr,s,size*.66,skin)
        hand_mesh=continuous('Continuous hand and wrist '+str(s),[forearm,palm],skin,.0047,.0030)
        # Draw two small finger separations on the palm instead of outlining disconnected fingers.
        bpy.context.view_layer.update()
        for i in (-1,1):
            front_line('Finger crease '+str(s)+str(i),hand_mesh,
                [(wr.x+i*size*.14,wr.z-size*.55),(wr.x+i*size*.14,wr.z-size*.90)],.0018,'Seam')
    return continuous('Continuous garment and sleeves',sleeves,sleeve_color,.0065,.0040)


def eye(label, center, side, size, lid, iris='Iris', tilt=.35, angry=0, surface=None):
    """A single inset almond-shaped eye with nested pigment regions following the skull."""
    center=Vector(center);r=size
    result=surface_hit(surface,Vector((center.x,-3,center.z)),Vector((0,1,0)))
    if result is None:raise RuntimeError('Eye cannot be seated on head '+label)
    center,normal=result
    preferred=Vector((side*math.sin(tilt),-math.cos(tilt),0))
    normal=(normal*.72+preferred*.28).normalized()
    horizontal=Vector((-normal.y,normal.x,0)).normalized()
    up=normal.cross(horizontal).normalized()
    def sample(x,z,raised=.0028):
        origin=center+horizontal*x+up*z
        hit=surface_hit(surface,origin+normal*.3,-normal)
        return hit[0]+hit[1]*raised if hit else origin+normal*raised
    def edge(angle):
        x=r*math.cos(angle)
        z=r*(.38 if math.sin(angle)>=0 else .57)*math.sin(angle)
        return x,z+side*angry*x*.23
    def ring_point(angle,level):
        x,z=edge(angle)
        return x*level,z*level-r*.055*(1-level)
    segments=48
    vertices=[sample(0,-r*.055,.011)]
    faces=[];pigments=[]
    levels=(.23,.26,.43,.48,.70,1.0)
    for ring,level in enumerate(levels):
        for j in range(segments):
            x,z=ring_point(2*math.pi*j/segments,level)
            vertices.append(sample(x,z,.0028+.008*(1-level*level)))
        start=1+ring*segments
        for j in range(segments):
            k=(j+1)%segments
            if ring==0:
                faces.append((0,start+j,start+k))
            else:
                previous=start-segments
                faces.append((previous+j,start+j,start+k,previous+k))
            pigments.append(0 if ring<2 else (1 if ring==2 else (2 if ring==3 else 3)))
    eye_mesh=mesh('Inset eye '+label,vertices,faces,'Ink',False)
    for color in (iris,'Nose','EyeWhite'):
        eye_mesh.data.materials.append(g.M[color])
    for polygon,pigment in zip(eye_mesh.data.polygons,pigments):
        polygon.material_index=pigment
    # A small catchlight and the upper/lower outlines sit on the same fitted eye.
    catchlight=sample(-r*.11,r*.065,.013)
    glint=sphere('Small eye glint '+label,catchlight,(r*.053,r*.033,r*.053),'EyeWhite',False,16,10)
    for name,angles,thickness,color in [
        ('Upper eyelid',[math.pi*j/24 for j in range(25)],r*.068,'Ink'),
        ('Lower eyelid',[math.pi+math.pi*j/24 for j in range(25)],r*.038,'Seam')]:
        points=[sample(*edge(angle),.0034) for angle in angles]
        seam(name+' '+label,points,thickness,color)
    brow_points=[]
    for x,z in [(-r*.87,r*(.65-angry*side*.20)),(0,r*.78),(r*.85,r*(.65+angry*side*.20))]:
        brow_points.append(sample(x,z,.0028))
    tube('Expressive eyebrow '+label,brow_points,[r*.038,r*.095,r*.027],'Ink',12,5,False)
    return center,horizontal,up,normal


def collar(surface,x,z,spread,color):
    for s in (-1,1):
        front_panel('Tailored collar '+str(s),surface,[(s*x,z-.015),(s*spread,z-.052),
            (s*x*.66,z-.137),(s*.018,z-.045)],color,.009)


def fitted_strap(name,surface,side,width,material):
    """Drape a ribbon over the shoulder using continuous rays around its curved cross-section."""
    bpy.context.view_layer.update()
    vertices=[];faces=[];columns=9;rows=37
    for row in range(rows):
        t=row/(rows-1);theta=math.pi*t
        center=Vector((side*(.151+.037*math.sin(theta)),.038,1.105+.04*math.sin(theta)))
        direction=Vector((0,-math.cos(theta),math.sin(theta)))
        for i in range(columns):
            query=center+Vector((width*(i/(columns-1)-.5),0,0))
            result=surface_hit(surface,query+direction,-direction)
            if result is None:
                raise RuntimeError('Missing shoulder surface for '+name)
            p,normal=result
            vertices.append(p+normal*.005)
    for j in range(rows-1):
        for i in range(columns-1):
            a=j*columns+i;faces.append((a,a+1,a+columns+1,a+columns))
    strap=mesh(name,vertices,faces,material)
    thickness=g.mod(strap,'Soft folded strap thickness','SOLIDIFY')
    thickness.thickness=.0035;g.apply(strap,thickness);g.normals(strap.data)
    strap['ink_width']=.0020
    return strap


def build_badger():
    begin('Rifat',BADGER)
    trousers(.83,.30,.18,'Trouser',(.137,.207,.093),.015)
    torso=loft('Supervisor jacket body',[(0,.035,.82,.29,.185),(0,.03,.94,.315,.22),
        (0,.04,1.14,.34,.225),(0,.04,1.30,.335,.201),(0,.055,1.43,.225,.14),(0,.025,1.47,.14,.115)],'Coat')
    torso=arms(torso,(.25,.045,1.34),(.40,.015,1.15),(.46,-.055,.84),'Coat','Mask',.122,'Cuff')
    front_panel('Visible cream shirt',torso,[(-.115,1.44),(.112,1.44),(.083,1.14),
         (0,1.04),(-.083,1.14)],'Shirt',.005)
    front_panel('Tie blade',torso,[(0,1.375),(-.045,1.18),(0,1.107),(.045,1.18)],'Tie',.013)
    knot=front_point(torso,0,1.375,.018)
    if knot is not None:
        sphere('Tie knot',knot,(.038,.019,.034),'Tie')
    for s in (-1,1):
        front_panel('Notched jacket lapel '+str(s),torso,[(s*.16,1.435),(s*.25,1.335),
             (s*.18,1.28),(s*.205,1.25),(s*.025,1.07)],'CoatEdge',.011)
        front_panel('Jacket hip pocket '+str(s),torso,[(s*.12,.955),(s*.25,.946),
            (s*.25,.995),(s*.12,1.006)],'CoatEdge',.009)
        front_line('Coat tailoring '+str(s),torso,[(s*.26,1.19),(s*.26,1.08),(s*.24,.86)],.0023,'CoatEdge')
    for z in (1.055,.972,.894):
        button=front_point(torso,0,z,.012)
        if button is not None:round_button('Supervisor brass button',button,'Brass',.016)
    tag(-.195,-.165,1.277,'CoatEdge')
    # Folder with a visible page block and a tarnished clip, slung under the right arm.
    folder=box('Quota ledger',(.434,-.181,.978),(.033,.180,.270),'CoatEdge',.009)
    folder.rotation_euler.x=.12
    pages=box('Ledger pages',(.457,-.181,.980),(.016,.164,.246),'Ivory',.003)
    pages.rotation_euler.x=.12
    box('Ledger clip',(.469,-.181,1.074),(.012,.075,.045),'Brass',.005)

    pieces=[sphere('Badger cranium',(0,.015,1.737),(.285,.235,.275),'Fur'),
        sphere('Broad forehead',(0,-.08,1.796),(.244,.20,.214),'Fur'),
        sphere('Tapered muzzle',(0,-.231,1.611),(.17,.207,.139),'Fur'),
        sphere('Lower jaw',(0,-.188,1.533),(.188,.177,.091),'Fur'),
        tube('Neck',[(0,.025,1.37),(0,-.004,1.57)],[.135,.164],'Fur',28)]
    for s in (-1,1):
        pieces.append(sphere('Cheek '+str(s),(s*.18,-.03,1.626),(.129,.176,.17),'Fur'))
        pieces.append(sphere('Rounded outer ear '+str(s),(s*.239,.055,1.942),(.079,.059,.075),'Fur'))
    head=continuous('Badger head and neck',pieces,'Fur',.0055,.0042)
    # Two swept dark stripes, following the head surface from the ears to the nose.
    # The muzzle and central blaze remain light all the way to the forehead.
    bpy.context.view_layer.update()
    split_pigment(head,'Mask',badger_mask_field)
    nose=sphere('Badger black nose',(0,-.417,1.635),(.098,.039,.057),'Nose')
    head=weld_materials(head,[nose],'Continuous badger head, ears, neck and nose')
    bpy.context.view_layer.update()
    collar(torso,.090,1.445,.15,'Shirt')
    for s in (-1,1):
        front_panel('Folded ear inset '+str(s),head,
            [(s*.239+.040*math.cos(a),1.948+.043*math.sin(a)) for a in [2*math.pi*j/16 for j in range(16)]],
            'Ear',.0025,False)
        eye(str(s),(s*.17,-.211,1.785),s,.077,'Mask',tilt=.46,angry=.36,surface=head)
    for s in (-1,1):
        front_line('Nostril '+str(s),head,[(s*.036,1.642),(s*.048,1.648),(s*.063,1.642)],.0042,'Ink')
    front_line('Pinched mouth',head,[(-.121,1.54),(-.058,1.528),(0,1.541),(.068,1.53),(.121,1.542)],.004)
    for s in (-1,1):
        front_line('Cheek crease '+str(s),head,[(s*.198,1.65),(s*.185,1.613),(s*.151,1.59)],.0023,'Seam')
    tube('Badger short tail',[(0,.185,.85),(0,.30,.84),(.02,.375,.90)],[.055,.068,.005],'Mask',20,5)
    return finish('Rifat','Rifat_Badger', 'Şef Rıfat / Porsuk',2.03)


def build_stork():
    begin('Nermin',STORK)
    trousers(1.00,.198,.20,'Trouser',(.091,.205,.088),.02)
    torso=loft('Nurses long coat',[(0,.025,.76,.276,.191),(0,.02,.91,.253,.191),
        (0,.015,1.08,.231,.181),(0,.015,1.18,.208,.143),(0,.025,1.39,.222,.135),
        (0,.045,1.56,.211,.119),(0,.035,1.625,.11,.09)],'Coat')
    torso=arms(torso,(.17,.03,1.52),(.28,-.011,1.27),(.337,-.082,.98),'Coat','Fur',.080,'CoatEdge')
    front_panel('Teal uniform chest',torso,[(-.115,1.61),(.115,1.61),(.14,1.39),
        (.055,1.24),(.015,1.15),(-.065,1.24),(-.14,1.39)],'Teal')
    for s in (-1,1):
        front_panel('Coat lapel '+str(s),torso,[(s*.11,1.61),(s*.194,1.49),
            (s*.12,1.42),(s*.04,1.24)],'CoatEdge',.010)
        front_panel('Square coat pocket '+str(s),torso,[(s*.076,.956),(s*.196,.956),
            (s*.196,1.08),(s*.076,1.08)],'CoatEdge',.007)
        pocket_top=[front_point(torso,s*.076,1.08,.010),front_point(torso,s*.136,1.08,.010),
            front_point(torso,s*.196,1.08,.010)]
        if all(point is not None for point in pocket_top):
            seam('Pocket top '+str(s),pocket_top,.003,'Teal')
        front_line('Coat side dart '+str(s),torso,[(s*.165,1.38),(s*.16,1.21),(s*.19,.84)],.0022,'CoatEdge')
    front_line('Coat split',torso,[(0,1.20),(0,1.02),(.018,.78)],.0028,'CoatEdge')
    for z in (1.23,1.145,1.063,.977):
        button=front_point(torso,.026,z,.012)
        if button is not None:
            round_button('Coat button',button,'CoatEdge',.013)
    tag(-.139,-.15,1.342,'Teal')
    p=front_point(torso,.150,1.345,.022)
    if p:
        box('Medical emblem plate',p,(.071,.018,.071),'Ivory',.005)
        box('Cross vertical',p+Vector((0,-.013,0)),(.016,.006,.052),'Red',.002,False)
        box('Cross horizontal',p+Vector((0,-.013,0)),(.052,.006,.016),'Red',.002,False)
    # Long narrow forward neck and teardrop skull, sculpted into one uninterrupted surface.
    pieces=[tube('Long swanlike stork neck',[(0,.025,1.51),(0,.04,1.72),(0,.00,1.94),
             (0,-.075,2.11),(0,-.10,2.19)],[.094,.086,.071,.085,.106],'Fur',28,6),
        sphere('Stork cranium',(0,-.085,2.19),(.162,.173,.177),'Fur'),
        sphere('Soft front cheeks',(0,-.171,2.13),(.126,.125,.118),'Fur')]
    # Feather roots merge with the skull before the orange bill is attached.
    for i in range(3):
        pieces.append(tube('Swept crown feather '+str(i),[(.026*(i-1),-.025,2.294),
             (.043*(i-1),.035,2.365-i*.025),(.07*(i-1),.095,2.345-i*.023)],
             [.045,.027,.003],'Fur',20,5))
    head=continuous('Continuous stork head, neck and crown',pieces,'Fur',.0048,.0038)
    bill=tube('Continuous closed stork bill',[(0,-.135,2.122),(0,-.235,2.114),
         (0,-.329,2.107),(0,-.48,2.062),(0,-.661,2.015)],
         [(.102,.078),(.092,.073),(.073,.051),(.038,.028),(.002,.002)],'Beak',36,7)
    bpy.context.view_layer.update()
    split_pigment(bill,'BeakDark',lambda p:(2.121+(p.y+.23)*.245)-p.z)
    head=weld_materials(head,[bill],'Continuous stork head, crest, neck and bill')
    bpy.context.view_layer.update()
    collar(torso,.073,1.61,.143,'CoatEdge')
    inside={}
    for s in (-1,1):
        center,u,v,normal=eye(str(s),(s*.119,-.182,2.225),s,.060,'Fur',tilt=.62,angry=.11,surface=head)
        points=[]
        for a in [j*2*math.pi/32 for j in range(33)]:
            local=center+u*(.070*math.cos(a))+v*(.052*math.sin(a))
            hit=surface_hit(head,local+normal*.30,-normal)
            points.append(hit[0]+hit[1]*.015 if hit else local+normal*.015)
        seam('Fitted spectacle frame '+str(s),points,.0035,'Ink')
        inside[s]=points[16 if s==1 else 0]
        outside=points[0 if s==1 else 16]
        temple=surface_hit(head,Vector((s*2,.009,2.229)),Vector((-s,0,0)))
        if temple:
            seam('Fitted spectacle temple '+str(s),[outside,outside.lerp(temple[0],.53)+Vector((s*.006,0,.01)),
                 temple[0]+temple[1]*.003],.003,'Ink')
    bridge=front_point(head,0,2.244,.019)
    if bridge is not None:seam('Fitted spectacles bridge',[inside[-1],bridge,inside[1]],.0035,'Ink')
    for s in (-1,1):
        points=[]
        for y,z in g.catmull([(-.27,2.111),(-.38,2.084),(-.51,2.052),(-.645,2.021)],5):
            hit=surface_hit(head,Vector((s*2,y,z)),Vector((-s,0,0)))
            if hit:points.append(hit[0]+hit[1]*.0021)
        if len(points)>1:seam('Fitted bill crease '+str(s),points,.0027,'Seam')
        nostril=surface_hit(head,Vector((s*2,-.315,2.137)),Vector((-s,0,0)))
        if nostril:
            sphere('Bill nostril '+str(s),nostril[0]+nostril[1]*.001,
                   (.004,.014,.004),'BeakDark',False,20,12)
    # Dark tail feathers peek behind the coat, with their roots embedded in the garment.
    for i in range(3):
        tube('Dark tail feather '+str(i),[(.045*(i-1),.13,.91),(.055*(i-1),.26,.82),
            (.068*(i-1),.39,.72-i*.02)],[.047,.051,.002],'DarkFeather',18,5)
    # Medical clipboard tucked at the left hip.
    board=box('Medical clipboard',(-.337,-.035,1.07),(.026,.22,.30),'Leather',.012)
    board.rotation_euler.x=-.13
    paper=box('Clipped patient form',(-.354,-.040,1.075),(.007,.19,.26),'Ivory',.003)
    paper.rotation_euler.x=-.13
    box('Metal clipboard clip',(-.361,-.045,1.18),(.013,.085,.04),'Steel',.006)
    return finish('Nermin','Nermin_Stork','Hemşire Nermin / Leylek',2.36)


def build_turtle():
    begin('Ziya',TURTLE)
    pants=trousers(.72,.264,.16,'Overalls',(.135,.208,.091),.055)
    body=loft('Heavy work shirt',[(0,.035,.73,.251,.163),(0,.035,.92,.290,.183),
        (0,.058,1.10,.306,.18),(0,.048,1.23,.265,.151),(0,.02,1.31,.14,.115)],'Shirt')
    body=arms(body,(.24,.016,1.22),(.35,-.025,1.03),(.41,-.098,.73),'Shirt','Fur',.116,'Cuff')
    # Bib is shaped around the belly; two wide suspender straps wrap over the shoulders.
    waist=loft('Overall waist',[(0,.04,.66,.27,.17),(0,.035,.77,.286,.196),(0,.032,.86,.282,.191)],'Overalls',steps=3)
    pants=continuous('Continuous overall waist and legs',[pants,waist],'Overalls',.006,.0038)
    front_panel('Overall front bib',(body,pants),[(-.235,.79),(.235,.79),(.17,1.16),(-.17,1.16)],'Overalls',.006)
    for s in (-1,1):
        fitted_strap('Fitted suspender strap '+str(s),body,s,.078,'OverallsEdge')
        button=front_point(body,s*.153,1.11,.022)
        if button is not None:round_button('Suspender brass rivet '+str(s),button,'Brass',.016)
    front_panel('Bib tool pocket',body,[(-.10,.902),(.10,.902),(.105,1.045),(-.105,1.045)],'OverallsEdge',.014)
    for x in (-.082,.082):
        front_line('Pocket stitching',body,[(x,1.024),(x,.927)],.0028,'Patch')
    tag(.122,-.159,1.069,'OverallsEdge')
    for s in (-1,1):
        front_line('Mended sleeve seam '+str(s),body,[(s*.30,1.128),(s*.34,1.07),(s*.355,1.01)],.0023,'Seam')
    front_panel('Trouser mending patch',pants,[(-.245,.42),(-.167,.44),(-.141,.33),(-.224,.31)],'Patch',.005)
    for z in (.34,.37,.40):
        p1=front_point(pants,-.225,z,.008);p2=front_point(pants,-.212,z+.012,.008)
        if p1 is not None and p2 is not None:seam('Mending stitch',[p1,p2],.0022,'Cuff')
    # The carapace is an elliptical dome, with real shell seams following its curvature.
    center=Vector((0,.157,1.02));rx=.377;rz=.445;depth=.354
    def shell_point(theta,phi,offset=0):
        return center+Vector(((rx+offset)*math.sin(theta)*math.cos(phi),
             (depth+offset)*math.cos(theta),(rz+offset)*math.sin(theta)*math.sin(phi)))
    verts=[];faces=[];n=64;rings=24
    shell_profile=[]
    for i in range(rings+1):
        theta=.001+(1.465-.001)*i/rings
        shell_profile.append((math.sin(theta),depth*math.cos(theta)))
    # The rolled lip flows continuously from the dome into an embedded front plate.
    shell_profile.extend([(1.008,.030),(1.039,.010),(1.038,-.013),(1.015,-.033),(.958,-.047),(.86,-.060),(.55,-.075),(.002,-.081)])
    for radial,yy in shell_profile:
        for j in range(n):
            phi=2*math.pi*j/n
            verts.append(center+Vector((rx*radial*math.cos(phi),yy,rz*radial*math.sin(phi))))
    for i in range(len(shell_profile)-1):
        for j in range(n):
            a=i*n+j;b=i*n+(j+1)%n;faces.append((a,b,b+n,a+n))
    faces.extend([tuple(range(n-1,-1,-1)),tuple((len(shell_profile)-1)*n+j for j in range(n))])
    shell=mesh('Continuous carapace and rolled rim',verts,faces,'Shell')
    shell.data.materials.append(g.M['ShellRim'])
    for polygon in shell.data.polygons:
        if polygon.index>=rings*n and polygon.index<len(faces)-2:
            polygon.material_index=1
    shell['continuous_surface']=True
    shell['ink_width']=.0038
    # Hex-like central and outer plates, drawn with narrow sculpted dividing lines.
    for angle in (.48,1.00):
        ring=[]
        for j in range(49):
            phi=2*math.pi*j/48
            theta=angle+.045*math.cos(6*phi)
            ring.append(shell_point(theta,phi,.003))
        seam('Carapace scute ring '+str(angle),ring,.005,'ShellLine')
    for j in range(6):
        phi=j*2*math.pi/6
        seam('Shell central scute '+str(j),[shell_point(t,phi+.10*math.sin(t*3),.004) for t in (.48,.63,.78,.95,1.03)],.005,'ShellLine')
        phi+=math.pi/6
        seam('Outer scute '+str(j),[shell_point(t,phi,.004) for t in (1.00,1.15,1.35,math.pi/2)],.005,'ShellLine')
    for s in (-1,1):
        seam('Shell weathering '+str(s),[shell_point(t,(.6 if s==1 else 2.7)+.03*j,.006) for j,t in enumerate((1.16,1.19,1.23,1.25))],.0027,'ShellRim')
    # Elderly head with a broad, flattened beak and continuous wrinkled throat.
    pieces=[tube('Forward bent neck',[(0,.015,1.19),(0,-.065,1.35),(0,-.14,1.43)],
         [.128,.115,.139],'Fur',28,5),
        sphere('Turtle cranium',(0,-.145,1.517),(.234,.206,.206),'Fur'),
        sphere('Broad turtle muzzle',(0,-.303,1.453),(.189,.171,.121),'Fur'),
        sphere('Turtle lower jaw',(0,-.263,1.381),(.17,.15,.085),'Fur')]
    head=continuous('Continuous turtle head and throat',pieces,'Fur',.0052,.0040)
    bpy.context.view_layer.update()
    split_pigment(head,'Muzzle',lambda v:min(-.13-v.y,1.46+max(0,-v.y-.25)*.23-v.z))
    collar(body,.081,1.30,.145,'Cuff')
    for s in (-1,1):
        eye(str(s),(s*.158,-.277,1.568),s,.071,'Fur',tilt=.48,angry=-.10,surface=head)
        front_line('Turtle nostril '+str(s),head,[(s*.042,1.484),(s*.055,1.489),(s*.068,1.484)],.0036,'Nose')
        for i in range(2):
            front_line('Old eye wrinkle '+str(s)+str(i),head,[(s*.207,1.555-i*.032),
                 (s*.218,1.54-i*.031),(s*.229,1.545-i*.027)],.0025,'Seam')
    front_line('Wry beak mouth',head,[(-.148,1.428),(-.09,1.413),(0,1.408),(.085,1.419),(.151,1.438)],.0045)
    for i,z in enumerate((1.32,1.355,1.388)):
        front_line('Age throat fold '+str(i),head,[(-.076,z),(-.02,z-.012),(.055,z)],.0022,'Seam')
    # Worn wrench in the belt loop, and a small maintenance rag.
    box('Wrench handle',(.267,-.024,.81),(.029,.028,.25),'Steel',.008)
    tube('Open wrench jaw',[(.223,-.024,.956),(.223,-.024,.918),(.257,-.024,.90),
         (.292,-.024,.918),(.309,-.024,.952)],[.013]*5,'Steel',14,4)
    patch('Oil rag',[(-.245,-.018,.84),(-.335,-.036,.822),(-.328,-.061,.63),(-.247,-.06,.648)],'Cuff',.012)
    tube('Small turtle tail',[(0,.226,.69),(0,.323,.63),(.014,.381,.59)],[.051,.039,.002],'Fur',20,5)
    return finish('Ziya','Ziya_Turtle','Usta Ziya / Kaplumbağa',1.74)


def stage(scene, target, scale, resolution=(900,1125), shadow=True):
    collection=g.stagecol
    # Geometry is created independently so it cannot accidentally be included in a model export.
    floor_data=bpy.data.meshes.new('Paper stage')
    floor_data.from_pydata([(-100,-100,-.014),(100,-100,-.014),(100,100,-.014),(-100,100,-.014)],[],[(0,1,2,3)])
    floor=bpy.data.objects.new('Paper stage',floor_data);collection.objects.link(floor)
    floor.data.materials.append(g.M['Paper'])
    if shadow:
        shadow_object=sphere('Drawn contact shadow',(.055,.04,-.007),(.47,.27,.006),'GroundShadow',False,64,12)
        g.OBJS.remove(shadow_object)
        g.collect(shadow_object,'GroundShadow',False,collection)
    world=bpy.data.worlds.new(scene.name+' Paper')
    world.use_nodes=True
    next(node for node in world.node_tree.nodes if node.type=='BACKGROUND').inputs[0].default_value=(*g.linear('E5DEC9'),1)
    scene.world=world
    cam_data=bpy.data.cameras.new(scene.name+' Camera')
    cam=bpy.data.objects.new('Orthographic preview',cam_data);collection.objects.link(cam)
    cam.location=Vector(target)+Vector((3.35,-6.8,2.0))
    cam.rotation_euler=(Vector(target)-cam.location).to_track_quat('-Z','Y').to_euler()
    g.enum(cam_data,'type','ORTHO')
    cam_data.ortho_scale=scale
    scene.camera=cam
    scene.render.resolution_x,scene.render.resolution_y=resolution
    scene.render.resolution_percentage=100


def finish(slug, filename, title, height):
    scene=g.scene
    bpy.context.view_layer.update()
    continuous_report={}
    for obj in g.OBJS:
        if obj.get('continuous_surface'):
            report=surface_health(obj)
            if report!=(1,0):
                raise RuntimeError(obj.name+' failed final surface check: '+str(report))
            continuous_report[obj.name]={'components':report[0],'nonManifoldEdges':report[1]}
    bounds=[o.matrix_world@Vector(v) for o in g.OBJS for v in o.bound_box]
    low=min(v.z for v in bounds);high=max(v.z for v in bounds)
    factor=height/(high-low)
    for obj in g.OBJS:
        # Stable, FBX-safe renderer IDs also serve as the Unity outline lookup keys.
        obj.name=slug+'_'+re.sub(r'[^A-Za-z0-9_]+','_',obj.name).strip('_')
        obj.location.z-=low
        obj.location*=factor
        obj.data.transform(Matrix.Scale(factor,4))
        # Keep ink a consistent physical width with the goat, softer near fine details.
        obj['ink_width']=min(.0049,obj['ink_width']*factor*.72)
    bpy.context.view_layer.update()
    for obj in g.OBJS:
        width=obj.get('ink_width',0)
        if not width:
            continue
        data=obj.data.copy()
        weights=data.color_attributes.get('InkWeight')
        for vert in data.vertices:
            weight=weights.data[vert.index].color[3] if weights else 1.0
            vert.co+=vert.normal*width*weight
        bm=bmesh.new();bm.from_mesh(data)
        bmesh.ops.reverse_faces(bm,faces=list(bm.faces))
        bm.to_mesh(data);bm.free()
        data.materials.clear();data.materials.append(g.M['Ink'])
        for polygon in data.polygons:polygon.material_index=0
        ink=bpy.data.objects.new('Ink - '+obj.name,data)
        g.inkcol.objects.link(ink);ink.matrix_world=obj.matrix_world.copy()
        g.OUTLINES.append(ink)
    root=bpy.data.objects.new(filename,None);g.modelcol.objects.link(root)
    for obj in g.OBJS+g.OUTLINES:
        obj.parent=root
    stage(scene,(0,-.04,height*.51),height*1.23)
    scene['character_title']=title
    scene['height_metres']=height
    scene['design_to_metres']=factor
    scene['ground_offset']=low
    scene['junction_revision']=2
    scene['asset_description']='Editable static three-dimensional meshes with the goat storybook material and contour workflow.'
    modeldir=os.path.join(ASSETS,'Models')
    os.makedirs(modeldir,exist_ok=True)
    bpy.ops.object.select_all(action='DESELECT')
    for obj in g.OBJS:
        obj.select_set(True)
    root.select_set(True);bpy.context.view_layer.objects.active=root
    bpy.ops.export_scene.fbx(filepath=os.path.join(modeldir,filename+'.fbx'),use_selection=True,
         object_types={'MESH','EMPTY'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,
         bake_space_transform=False,mesh_smooth_type='FACE',use_custom_props=False,add_leaf_bones=False,bake_anim=False)
    definition={'height':height,'materials':[{'name':m.name,'baseHex':m['BaseHex'],'shadowHex':m['ShadowHex']}
         for m in g.M.values()],'parts':[{'name':o.name,'outlineWidth':o.get('ink_width',0)} for o in g.OBJS]}
    with open(os.path.join(ASSETS,filename+'.json'),'w',encoding='utf-8') as f:
        json.dump(definition,f,indent=2)
    bpy.ops.object.select_all(action='DESELECT')
    scene.render.filepath=os.path.join(SOURCE,'ChapterOneNPCs',filename+'.png')
    print('Continuous surface validation:',json.dumps(continuous_report))
    print(title,len(g.OBJS),'meshes,',sum(len(o.data.polygons) for o in g.OBJS),'faces, height',height)
    return (scene,g.modelcol,g.inkcol)


def build():
    output=os.path.join(SOURCE,'ChapterOneNPCs')
    os.makedirs(output,exist_ok=True)
    cast=[build_badger(),build_stork(),build_turtle()]
    # A single review scene instantiates the editable character collections at game scale.
    lineup=begin('ChapterOneCast',{})
    lineup.name='Chapter One | NPC lineup'
    scene=lineup
    for (_,body,ink),x in zip(cast,(-1.27,0,1.33)):
        container=bpy.data.collections.new(body.name+' assembled')
        container.children.link(body);container.children.link(ink)
        instance=bpy.data.objects.new(body.name+' instance',None)
        instance.instance_type='COLLECTION';instance.instance_collection=container
        g.modelcol.objects.link(instance);instance.location.x=x
        shadow=sphere('Contact shadow', (x+.07,.04,-.007),(.48,.24,.006),'GroundShadow',False,48,10)
        g.OBJS.remove(shadow);g.collect(shadow,'GroundShadow',False,g.stagecol)
    stage(scene,(0,-.04,1.20),4.45,(1500,1100),False)
    # Less oblique review angle keeps all three distinct at the same scale.
    scene.camera.location=Vector((1.15,-8.5,3.55))
    scene.camera.rotation_euler=(Vector((0,-.04,1.17))-scene.camera.location).to_track_quat('-Z','Y').to_euler()
    scene.render.filepath=os.path.join(output,'ChapterOneNPCs_Lineup.png')
    for window in bpy.context.window_manager.windows:
        if window.scene==scene:
            for area in window.screen.areas:
                if area.type=='VIEW_3D':
                    space=area.spaces.active
                    g.enum(space.shading,'type','MATERIAL')
                    space.overlay.show_overlays=False
                    space.region_3d.view_perspective='CAMERA'
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(output,'ChapterOneNPCs.blend'))
    print('Saved all three models and lineup.')
    return cast,lineup


def render_previews():
    for scene in bpy.data.scenes:
        if 'character_title' not in scene and scene.name!='Chapter One | NPC lineup':
            continue
        bpy.context.window.scene=scene
        g.enum(scene.render.image_settings,'file_format','PNG')
        bpy.ops.render.render(write_still=True)
    bpy.context.window.scene=bpy.data.scenes['Chapter One | NPC lineup']


if __name__=='__main__':
    build()
    render_previews()

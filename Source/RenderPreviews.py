"""Render preview pictures of the Project Pluto models with Blender.

Reads the built .mu files with io_object_mu's mu.py, so the pictures show what KSP loads (the shapes
and skin; KSP's own lighting and shaders will look different). Colliders are not drawn.

Usage: blender --background --factory-startup --python Source/RenderPreviews.py -- MU_DIR ASSET_DIR OUT_DIR
  MU_DIR     folder holding io_object_mu's mu.py (tools/io_object_mu)
  ASSET_DIR  folder holding the .mu files and PlutoSkin.png (GameData/ProjectPluto/Parts/Assets)
  OUT_DIR    where the PNG files go (docs/previews)
"""
import math
import struct
import sys
from pathlib import Path

import bpy
from mathutils import Matrix, Quaternion, Vector

# Blender axes, as in BuildPluto.py: Z is the missile's long axis (nose +Z), +Y the belly.
NOSE, BELLY = Vector((0, 0, 1)), Vector((0, 1, 0))
TOP, SIDE = -BELLY, Vector((1, 0, 0))

BACKGROUND = (0.16, 0.19, 0.24)
# The launcher's tower is 1 m long in the file; the plugin stretches it (4 m until it measures the ground).
TOWER_M = 4.0
# Text and time chunks: Blender puts the date and file paths in them.
PRIVATE_CHUNKS = {b"tEXt", b"zTXt", b"iTXt", b"tIME", b"eXIf"}


def skin_material(skin_path):
    material = bpy.data.materials.new("Pluto skin")
    material.use_nodes = True
    # KSP draws each face from one side only; so must the pictures, or inside-out parts go unnoticed.
    material.use_backface_culling = True
    nodes = material.node_tree.nodes
    shader = nodes["Principled BSDF"]
    shader.inputs["Roughness"].default_value = 0.55
    texture = nodes.new("ShaderNodeTexImage")
    texture.image = bpy.data.images.load(str(skin_path))
    material.node_tree.links.new(texture.outputs["Color"], shader.inputs["Base Color"])
    return material


def add_node(node, parent_matrix, material, group, made):
    """Adds the mesh of one .mu transform and its children. `group` is the top-level child's name."""
    t = node.transform
    matrix = parent_matrix @ Matrix.LocRotScale(
        Vector(t.localPosition), Quaternion(t.localRotation), Vector(t.localScale))
    mu_mesh = getattr(node, "shared_mesh", None)
    if mu_mesh is not None and hasattr(node, "renderer"):
        faces = [tuple(face) for submesh in mu_mesh.submeshes for face in submesh]
        mesh = bpy.data.meshes.new(t.name)
        mesh.from_pydata([matrix @ Vector(v) for v in mu_mesh.verts], [], faces)
        uvs = mesh.uv_layers.new()
        for loop in mesh.loops:
            uvs.data[loop.index].uv = mu_mesh.uvs[loop.vertex_index]
        mesh.materials.append(material)
        # Keep the model's own normals, so smooth and hard edges show as in the game.
        for polygon in mesh.polygons:
            polygon.use_smooth = True
        if len(mu_mesh.normals) == len(mu_mesh.verts):
            turn = matrix.to_3x3().inverted().transposed()
            mesh.normals_split_custom_set_from_vertices(
                [(turn @ Vector(n)).normalized() for n in mu_mesh.normals])
        obj = bpy.data.objects.new(t.name, mesh)
        bpy.context.scene.collection.objects.link(obj)
        made.append((group or t.name, obj))
    for child in node.children:
        add_node(child, matrix, material, group or child.transform.name, made)


def find(node, name):
    if node.transform.name == name:
        return node
    for child in node.children:
        found = find(child, name)
        if found is not None:
            return found
    return None


def load(Mu, path, material, stretch=()):
    mu = Mu.Mu()
    if not mu.read(str(path)):
        raise SystemExit(f"Could not read {path.name}")
    # The game stretches some pieces after loading them; `stretch` is (transform name, scale).
    for name, scale in stretch:
        find(mu.obj, name).transform.localScale = scale
    made = []
    add_node(mu.obj, Matrix.Identity(4), material, None, made)
    return made


def setup_scene():
    for obj in list(bpy.data.objects):
        bpy.data.objects.remove(obj)
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGB"
    scene.render.image_settings.compression = 95
    scene.view_settings.view_transform = "Standard"
    world = bpy.data.worlds.new("backdrop")
    world.use_nodes = True
    background = world.node_tree.nodes["Background"]
    background.inputs["Color"].default_value = (*BACKGROUND, 1)
    background.inputs["Strength"].default_value = 1.0
    scene.world = world
    camera = bpy.data.objects.new("camera", bpy.data.cameras.new("camera"))
    scene.collection.objects.link(camera)
    scene.camera = camera
    lights = []
    for name, energy in (("key", 3.0), ("fill", 1.2), ("rim", 1.5)):
        light = bpy.data.objects.new(name, bpy.data.lights.new(name, "SUN"))
        light.data.energy = energy
        light.data.use_shadow = False  # they come out jagged, which looks like a fault in the model
        scene.collection.objects.link(light)
        lights.append(light)
    return scene, camera, lights


def aim(obj, back, up):
    """Points a camera or sun along -back, with `up` toward the top of the picture."""
    back = back.normalized()
    right = up.cross(back).normalized()
    obj.rotation_euler = Matrix((right, back.cross(right), back)).transposed().to_euler()


def shoot(scene, camera, lights, objects, path, back, up, size):
    """Orthographic picture of `objects` seen from direction `back`, filling the frame."""
    back = back.normalized()
    right = up.cross(back).normalized()
    high = back.cross(right)
    points = [vertex.co for obj in objects for vertex in obj.data.vertices]
    spans = []
    for axis in (right, high, back):
        values = [p.dot(axis) for p in points]
        spans.append((min(values), max(values)))
    centre = right * sum(spans[0]) / 2 + high * sum(spans[1]) / 2 + back * sum(spans[2]) / 2
    width, height = spans[0][1] - spans[0][0], spans[1][1] - spans[1][0]
    scene.render.resolution_x, scene.render.resolution_y = size
    aspect = size[0] / size[1]
    camera.data.type = "ORTHO"
    camera.data.sensor_fit = "HORIZONTAL"
    camera.data.ortho_scale = max(width, height * aspect) * 1.08
    camera.location = centre + back * 200
    aim(camera, back, up)
    key, fill, rim = lights
    aim(key, back + high * 0.8 - right * 0.6, high)
    aim(fill, back - high * 0.3 + right * 0.9, high)
    aim(rim, high - back * 0.5, back)
    shown = set(objects)
    for obj in scene.collection.objects:
        if obj.type == "MESH":
            obj.hide_render = obj not in shown
    scene.render.filepath = str(path)
    bpy.ops.render.render(write_still=True)
    strip_private_chunks(path)
    print("PREVIEW", path.name)


def strip_private_chunks(path):
    data = path.read_bytes()
    kept, at = [data[:8]], 8
    while at < len(data):
        length = struct.unpack(">I", data[at:at + 4])[0]
        end = at + 12 + length
        if data[at + 4:at + 8] not in PRIVATE_CHUNKS:
            kept.append(data[at:end])
        at = end
    path.write_bytes(b"".join(kept))


def main():
    mu_dir, asset_dir, out_dir = (Path(a).resolve() for a in sys.argv[sys.argv.index("--") + 1:])
    sys.dont_write_bytecode = True
    sys.path.append(str(mu_dir))
    import mu as Mu

    out_dir.mkdir(parents=True, exist_ok=True)
    scene, camera, lights = setup_scene()
    material = skin_material(asset_dir / "PlutoSkin.png")
    missile = load(Mu, asset_dir / "PlutoExterior.mu", material)
    pad = load(Mu, asset_dir / "PlutoLaunchPad.mu", material, [("Tower", (1, 1, TOWER_M))])
    full = [obj for _, obj in missile]
    clean = [obj for group, obj in missile if not group.startswith("Booster")]
    launcher = [obj for _, obj in pad]

    wide, tall, squarish = (1800, 520), (1600, 1100), (1200, 1200)
    views = [
        ("side", full, SIDE, TOP, wide),
        ("top", full, TOP, SIDE, wide),
        ("belly", full, BELLY, -SIDE, wide),
        ("front-quarter", full, NOSE * 0.7 + SIDE + TOP * 0.55, TOP, tall),
        ("rear-quarter", full, -NOSE * 0.8 + SIDE * 0.9 + BELLY * 0.6, TOP, tall),
        ("no-boosters", clean, NOSE * 0.35 + SIDE + BELLY * 0.35, TOP, tall),
        # The launcher stands the other way: its cradle lies along Y and the tower hangs toward -Z.
        ("launcher", launcher, SIDE + TOP * 0.45 + NOSE * 0.4, NOSE, squarish),
    ]
    for name, objects, back, up, size in views:
        # In the side, top and belly views the long axis runs across the picture, nose to the left
        # or right according to the view.
        shoot(scene, camera, lights, objects, out_dir / f"{name}.png", back, up, size)


main()

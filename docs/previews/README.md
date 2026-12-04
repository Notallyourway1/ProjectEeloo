# Model previews

Rendered in Blender from the model files KSP loads, with the mod's own skin. KSP's lighting and
shaders will look different, and colliders are not shown.

## Missile

![Front quarter](front-quarter.png)

![Rear quarter](rear-quarter.png)

![Side](side.png)

![Top, with the warhead hatches](top.png)

![Belly, with the air intake](belly.png)

![After the boosters drop off](no-boosters.png)

## Launcher

Shown with its tower at the default 4 m; in flight it stretches to reach the ground.

![Launcher](launcher.png)

## Making them again

Run from the repo's root folder, with the `tools/io_object_mu` submodule checked out:

```
blender --background --factory-startup --python Source/RenderPreviews.py -- tools/io_object_mu GameData/ProjectPluto/Parts/Assets docs/previews
```

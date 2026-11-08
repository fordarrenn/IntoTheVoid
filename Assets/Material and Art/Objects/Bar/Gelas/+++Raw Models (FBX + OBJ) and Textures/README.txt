GLASSWARE FREE · RAW MODELS AND TEXTURES
================================================================
by Mark Peters

The plain source files of the 15 free glasses, with no Addon or plugin, for
any 3D engine or software (Unity, Unreal Engine, Godot, Maya, 3ds Max,
Cinema 4D, Houdini, Marmoset, etc.). In Blender, use the "Blender Addon"
folder instead. It sets everything up for you.

WHAT'S INSIDE
----------------------------------------------------------------
Models/FBX/Game Ready/     15 low-poly glasses (.fbx) with a normal map for
                           surface detail. Best for real-time use and games.
Models/FBX/Cinematic/      15 high-poly glasses (.fbx) with the detail
                           modeled in. Best for close-ups and offline renders.
Models/OBJ/                The same glasses as .obj with their .mtl files.
Textures/Normal Maps/      One tangent-space normal map (.png) per glass,
                           used by the Game Ready models only.

Units: centimeters, real-world scale.

SETTING UP THE GLASS MATERIAL
----------------------------------------------------------------
The glasses ship as geometry only, so assign a transparent glass material in
your engine. A physically plausible starting point:

  Base Color / Tint .... white (tint to taste)
  Metallic ............. 0
  Roughness ............ 0        (raise slightly for a frosted look)
  Transmission ......... 1        (or enable refraction / glass BSDF)
  IOR .................. 1.45     (typical for real glass)
  Normal ............... the matching normal map (Game Ready only), with
                         the texture set to Non-Color / Linear (not sRGB)

For real-time engines, enable screen-space or ray-traced refraction and
transparent shadows so the glass reads correctly.

LICENSE
----------------------------------------------------------------
See LICENSE.txt at the top of the GlassWare Free folder.

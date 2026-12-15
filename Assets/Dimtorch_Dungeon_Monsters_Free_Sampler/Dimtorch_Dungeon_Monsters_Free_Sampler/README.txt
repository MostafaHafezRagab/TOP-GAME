DIMTORCH DUNGEON MONSTERS - FREE SAMPLER
by dimtorch  -  https://dimtorch.itch.io

3 of the 14 monsters of Dimtorch Dungeon Monsters (Skeleton Warrior, Goblin and Giant Rat), free for personal
and commercial projects (LICENSE.txt): the same quality, two skins each, every clip, GLB + FBX and a small Godot
4 project. The full pack: https://dimtorch.itch.io/dimtorch-dungeon-monsters

THIS DOWNLOAD
  Monsters/<monster>/<monster>_<skin>.glb   mesh + armature + every clip, that skin inside (glTF 2.0)
  Monsters/<monster>/<monster>.fbx          the same as FBX 7.4 binary (first skin embedded)
  Monsters/<monster>/<monster>_<skin>.png   both skins as 256 x 256 PNG (same UV layout)
  Catalog/monsters.csv, monsters.json       every monster: size, triangles, joints, skins, clips with
                                            lengths and hit times, speeds
  Godot/                                    Godot 4 project (open Godot/project.godot)
  Guides/Unity_Import.txt, Unreal_Import.txt   step by step imports
  CONTENTS.txt                              every file with its size

THE FULL PACK ($2.99 or more)
Dimtorch Dungeon Monsters: 14 animated monsters, two skins each, 102 animations, GLB + FBX, and the Godot 4
project with the showcase and the dungeon hunt: https://dimtorch.itch.io/dimtorch-dungeon-monsters

CONTENTS (counted by the build)
  monster             tris  joints  clips  skins            size
  Skeleton Warrior    1703      23      8  bone, grave      1.83 m tall
  Goblin              1999      24      8  green, cave      1.15 m upright, 1.06 m in its Idle stance
  Giant Rat           1033      24      7  brown, plague    1.68 m long with the tail, 0.43 m high
  TOTAL               4735             23  6 skins

THE MONSTERS

SKELETON WARRIOR (skeleton_warrior): 1.83 m tall, 1,703 triangles, 23 joints
  Armored skeleton soldier from a forgotten crypt: ember-lit eye sockets, a dented iron cap, a notched short
  sword and a battered round shield. Slashes, shield-bashes, blocks and collapses into a heap of bones.
  Skins: bone: ivory bone, rusty iron, faded red-brown cloth; grave: earth-stained bone with moss, blackened
  iron, gray-green rags
  Clips (8): Idle 3.20 s loop, Walk 1.20 s loop, Run 0.70 s loop, Attack 1.00 s (hit 0.52 s), Attack2 0.90 s
  (hit 0.42 s), Hit 0.50 s, Death 2.00 s, Block 0.80 s
  Game data: walk 0.59 m/s, run 2.03 m/s; attack range 1.4 m

GOBLIN (goblin): 1.15 m upright, 1.06 m in its Idle stance, 1,999 triangles, 24 joints
  Hunched cave goblin with long notched ears, glowing eyes and a tusked underbite; hacks with a heavy cleaver,
  stabs with an off-hand dagger, cackles and waves its blade to taunt.
  Skins: green: olive skin, brown hide loincloth and shoulder guard, rusty iron, amber eyes; cave: pale
  gray-violet skin, black rags, blackened iron plate, pale cyan eyes
  Clips (8): Idle 2.80 s loop, Walk 1.00 s loop, Run 0.60 s loop, Attack 0.90 s (hit 0.42 s), Attack2 0.70 s
  (hit 0.30 s), Hit 0.50 s, Death 1.90 s, Taunt 2.20 s
  Game data: walk 0.53 m/s, run 1.84 m/s; attack range 1.1 m

GIANT RAT (giant_rat): 1.68 m long with the tail, 0.43 m high, 1,033 triangles, 24 joints
  Dog-sized cellar rat with a bristled arched back, chisel incisors, glowing eyes and a long scaly tail:
  scurries, bounds, lunges to bite and rears up to sniff the air.
  Skins: brown: dark brown fur, paler belly, pink-gray skin, red eyes; plague: sickly gray-ochre fur, bald
  diseased patches, weeping sores and boils, yellow eyes
  Clips (7): Idle 3.00 s loop, Walk 0.60 s loop, Run 0.87 s loop, Attack 1.00 s (hit 0.46 s), Hit 0.47 s, Death
  1.80 s, Sniff 2.80 s loop
  Game data: walk 0.47 m/s, run 1.87 m/s; attack range 1.52 m

UNITS, ORIENTATION, RIG
- 1 unit = 1 meter, real-world sizes. +Y is up and every monster faces +Z (the glTF convention); the origin is
  on the floor under the body, scale 1.
- Godot: a node's forward is -Z, so a monster looks along its node's +Z. The included MonsterBrain script
  already turns +Z toward where the monster goes; in your own code turn the model 180 degrees about Y if you
  move nodes along -Z.
- FBX: meters (unit scale factor 100 cm), Y up. Unity imports it at 1 unit = 1 m; Unreal converts it to
  centimeters (a 1.8 m monster is 180 units).
- Skinning: flesh, cloth, robes, wings and slime are soft skinned (up to 3 bones per vertex) so they bend
  smoothly; bones, armor, weapons and stone follow one bone; Skeleton Warrior is rigid by design (one bone per
  vertex).
- Skeleton Warrior and Goblin use the common humanoid bone names (Hips, Spine, Chest, Neck, Head, LeftUpperArm,
  LeftLowerArm, LeftHand, LeftUpperLeg, LeftLowerLeg, LeftFoot and the Right ones) plus extra bones (jaws,
  weapons, cloth flaps, spell joints); Giant Rat has its own skeleton.
- Rig type: use Generic (Unity) / a plain skeleton. The models are not set up or tested for Unity's Humanoid
  retargeting; the clips are made for these skeletons and play as they are.

ANIMATIONS
- 23 clips in all (7 to 8 per monster), every clip keyed at 30 fps and played IN PLACE: move the body yourself
  at the speeds listed per monster and the feet do not slide. A few clips move the root on purpose (a leap, a
  lunge, a fall) and end where they started.
- The core names are the same on every monster (Idle, Walk, Run, Attack, Hit, Death) so one controller drives
  all of them; flyers and floaters use Fly or Move instead of Walk / Run, and monsters without a run (the slow
  ones) simply have no Run clip.
- Extra clips (4 different ones): Attack2, Block, Taunt, Sniff.
- Loops (marked "loop") are seamless. Attack, Hit and most extras start and end on the Idle pose (the mimic's on
  its Awake pose); Death ends lying still on the floor.
- Hit times: the second into Attack / Attack2 / Cast where the blow lands or the spell leaves (deal the damage
  or spawn the projectile then). They are listed per monster and in Catalog/monsters.csv.

FORMATS
- GLB (glTF 2.0 binary): one file per skin, texture inside with a nearest sampler, every clip as an animation.
- FBX (binary 7.4): the same mesh, armature and clips, the first skin embedded, meters.
- PNG: 256 x 256 per skin, the same UV layout for both skins (swap the texture to swap the skin).

ENGINES
GODOT 4 (4.3 or newer)
- Godot/ in this download: a Godot 4 project with 3 ready monster scenes (MonsterBrain enemy script, collision,
  navigation, skins), a showcase hall, a playable dungeon hunt and the PSX shader. Open Godot/project.godot and
  press F5; Godot/README_GODOT.md explains everything. Its demo levels use the free Dimtorch Dungeon Textures
  sampler (textures, materials and PSX shader, free for commercial use).
- GLB only: drag a .glb into a scene; an AnimationPlayer holds every clip. Godot imports clips as play-once: set
  the looping clips to loop (Advanced Import Settings > Animation > Loop Mode, or anim.loop_mode =
  Animation.LOOP_LINEAR). The GLB textures are already set to nearest filtering; keep them lossless.

UNITY (2021 LTS or newer)
- Use the FBX: Model tab Scale Factor 1 and Convert Units on (1 unit = 1 m), tick Bake Axis Conversion; Rig tab
  Animation Type Generic; Animation tab: tick Loop Time on the looping clips. Step by step:
  Guides/Unity_Import.txt.
- Textures: Filter Mode Point (no filter), Compression None. The FBX has the first skin embedded; the second
  skin is the other PNG in the monster folder (same UVs): put it on the material to swap.

UNREAL ENGINE (5.x, 4.27)
- Import the FBX as a Skeletal Mesh with Import Animations on: every clip becomes an Animation Sequence.
  Textures: Filter Nearest, Compression UserInterface2D. Step by step: Guides/Unreal_Import.txt.

BLENDER
- File > Import > glTF 2.0 (.glb): mesh, armature, texture (already Closest, the pixel look) and one action per
  clip. FBX works too (set the Image Texture nodes to Closest); Blender's FBX importer names the actions
  "Armature|Idle" and so on.

ANY ENGINE
- Nearest (point) filtering and no texture compression keep the 256 x 256 skins crisp. Materials: "base"
  (opaque), "cutout" (alpha test at 0.5, both sides: cloth flaps, wing membranes, hair and bristle cards) and
  "glow" (the skin texture as emission: eyes, runes, spell light).

SAME WORLD, SAME SCALE
- The monsters match Dimtorch Dungeon Textures in style and scale (doors 1 x 2 m, 2 m grid cells, ceilings 2.5
  to 3 m): https://dimtorch.itch.io/dimtorch-dungeon-textures

CHANGELOG
- v1.0 (December 2026): first release.

RATE THIS PACK
If the monsters help your game, please leave a rating on the page:
https://dimtorch.itch.io/dimtorch-dungeon-monsters-free-sampler
Any score helps a small new store get found. Comments with requests and bug reports are welcome there too.

LICENSE
See LICENSE.txt. Use the monsters in any personal or commercial project, edit them freely, no credit needed; do
not resell or redistribute the models, animations or textures themselves.

MORE
All dimtorch packs: https://dimtorch.itch.io

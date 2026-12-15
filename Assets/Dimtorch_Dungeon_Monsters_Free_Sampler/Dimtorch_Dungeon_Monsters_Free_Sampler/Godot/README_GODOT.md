# Dimtorch Dungeon Monsters - Free Sampler - Godot 4 project

by dimtorch - https://dimtorch.itch.io

A free taste of Dimtorch Dungeon Monsters: 3 of the 14 monsters of the full pack, with both skins, all their
animations, the enemy script, a showcase and a small playable dungeon. The full pack has every monster (skeletons, a
ghoul, a cave spider, an ooze, a gaoler brute, a cultist, a wraith, a cave bat, a mimic, a stone golem and a crypt
lich boss), plus FBX, GLB and PNG files for other engines: https://dimtorch.itch.io

## Quick start

1. Open `project.godot` with Godot 4.3 or newer (tested on 4.5.1). The project uses the Compatibility renderer, so it
   runs on almost anything; Forward+ and Mobile work too.
2. Press **F5**: the showcase opens (`res://demo/showcase.tscn`).
3. Press **F2** in the showcase (or open `demo/hunt.tscn` and press **F6**) to fight the monsters.

## The demo scenes

**The showcase** (`demo/showcase.tscn`): every monster on a stone plinth in a torchlit crypt hall, with its name.
Each one plays all of its clips in turn, with the clip name on its label.

| key | what |
|---|---|
| **K** | switch every monster to its other skin |
| **Tab** / **Shift+Tab** | the next / previous monster alone, the camera swings around it |
| **O** | every monster again |
| **Space** | pause the clips |
| **1** - **6** | Idle, Walk, Run, Attack, Hit, Death on every monster (each monster's own names: Move, Fly...) |
| **7 8 9** | the monster's extra clips (Attack2, Cast, Aim, Block, Wake...) |
| **C** | back to every clip in turn |
| **P** | PSX shader on / off |
| **R** | turntable |
| **[ ]** | slower / faster |
| **L** / **H** | name labels / help |
| **WASD** + mouse, **Q E** | fly the camera (click into the window to capture the mouse, **Esc** frees it) |
| **F2** | the hunt |

**The hunt** (`demo/hunt.tscn`): The cell block, a short dungeon on a 2 m grid built from boxes, with 7 torches and 3
monsters. They wander and patrol, notice you when you come into view, follow you around the walls on the navigation
mesh (baked when the scene starts) and attack. Keys: **WASD** walk, **mouse** look, **Shift** sprint (a stamina bar),
**Space** jump, **left click** swing the sword, **F** hand torch, **P** PSX effects, **G** god mode, **N** every
monster hunts you, **R** restart, **H** help, **F1** showcase.

The demo levels use the free **Dimtorch Dungeon Textures** sampler (its textures, materials, decals and PSX shader
are in `textures/`, `materials/`, `materials_triplanar/`, `decals/`, `environments/` and `shaders/`, unchanged, free
for commercial use). The folder names are the same as in the texture pack, so you can copy both projects into one.

## What is inside

| folder | what |
|---|---|
| `monsters/<name>/` | `<name>.tscn` (the monster, ready to use), `<name>_<skin>.glb` (model, skeleton, animations; one per skin), `<name>_<skin>.png` (the skin textures) |
| `scripts/` | `monster_brain.gd` (class `MonsterBrain`, the enemy script), `player.gd` (the first-person player of the hunt) |
| `demo/` | `showcase.tscn`, `hunt.tscn` and their scripts, `hunt_player.tscn`, `free_camera.gd`, `flicker_light.gd` (torches) |
| `shaders/` | the PSX shader (`psx_lit.gdshader`), `apply_psx.gd` (puts it on a whole scene) and the animated texture shaders |
| `textures/`, `materials/`, `materials_triplanar/`, `decals/`, `environments/` | the free Dimtorch Dungeon Textures sampler |

## The monsters

| monster | skins | clips | walk / run m/s | attack range | health | notes |
|---|---|---|---|---|---|---|
| Skeleton Warrior | bone, grave | Idle, Walk, Run, Attack, Attack2, Hit, Death, Block | 0.59 / 2.03 | 1.4 m | 90 | Block 30% of frontal blows |
| Giant Rat | brown, plague | Idle, Walk, Run, Attack, Hit, Death, Sniff | 0.47 / 1.87 | 1.5 m | 30 | idle Sniff |
| Goblin | green, cave | Idle, Walk, Run, Attack, Attack2, Hit, Death, Taunt | 0.53 / 1.84 | 1.1 m | 50 | alert Taunt; idle Taunt |

Skins: Skeleton Warrior: bone, grave; Giant Rat: brown, plague; Goblin: green, cave.

The meshes are skinned with up to 3 bones per vertex: flesh, cloth and robes bend smoothly at the joints, bones,
armor, stone and weapons move rigidly. Skeleton Warrior is rigid by design. Every model faces +Z and stands on its
origin (floor at y = 0); sizes are real meters. Clips are made at 30 frames per second and play in place: the script
moves the body. Glowing parts (Skeleton Warrior, Giant Rat and Goblin) use the emission of the skin texture and fade
out on death.

## Drop a monster into your level

1. Copy `monsters/<name>/` and `scripts/monster_brain.gd` into your project (keep the paths, or open the scenes and fix
   the paths Godot asks for). Copy the `[importer_defaults]` block of this `project.godot` into yours first, so the
   textures stay sharp.
2. Instance `monsters/<name>/<name>.tscn` in your level (drag it into the scene).
3. Put your player in the group `player` (Node > Groups). The monster hunts the nodes of that group. When the player
   has `take_damage(amount: float, from_position: Vector3)` the blows hurt it; `is_dead() -> bool` makes the monster
   stop when the player is dead. Both are optional.
4. For paths around walls, add a `NavigationRegion3D` with a baked navigation mesh to the level (the hunt bakes its own
   from the level's collision shapes when it starts, see `demo/hunt.gd`). Without one the monster walks straight
   at its goal and slides along walls.
5. Hurt the monster from your weapon code: `monster.take_damage(25.0, player.global_position, player)`.

```gdscript
var monster := preload("res://monsters/skeleton_warrior/skeleton_warrior.tscn").instantiate() as MonsterBrain
monster.position = Vector3(4.0, 0.0, -6.0)
monster.skin = monster.skin_names()[1]  # the second skin
add_child(monster)
monster.died.connect(func() -> void: print("down"))
monster.hunt(player)                    # comes for the player at once, from any distance
```

Collision layers of the demo: 1 level, 2 player, 3 monsters (bit value 4). The monster scenes use layer 3 and collide
with 1, 2 and 3; change them in the scene to fit your project. The line of sight of the monsters (`sight_mask`) is
layer 1.

## MonsterBrain

`scripts/monster_brain.gd` (class `MonsterBrain`, a `CharacterBody3D`). Every monster scene sets it up for its
monster; the exports are documented in the script (hover them in the Inspector).

States: IDLE (stands, plays idle variations, then wanders or walks its patrol), WANDER, CHASE (runs at the target;
plays its alert clip first), ATTACK (the blow lands `attack_hit_time` seconds into the clip if the target is still in
reach and in front), HIT (flinch, then back to the hunt), DEAD (Death, no collision, the glow fades).

| group | exports |
|---|---|
| Target | `target_group`, `detect_range`, `lose_range`, `need_line_of_sight`, `sight_mask`, `eye_height`, `forget_time` |
| Movement | `walk_speed`, `run_speed`, `use_run`, `acceleration`, `turn_speed`, `turn_limit`, `stationary`, `gravity`, `walk_animation_speed`, `run_animation_speed` (the clips play faster or slower with the speed, so the feet do not slide) |
| Wander | `wander`, `wander_radius`, `idle_time`, `patrol_points` |
| Attack | `attack_range`, `reference_target_radius`, `attack_hit_time`, `attack_needs_sight`, `attack2_range`, `attack2_hit_time`, `attack2_needs_sight`, `attack2_close`, `attack2_chance`, `attack_cooldown`, `damage`, `hit_reach`, `hit_angle` |
| Crowd | `spread_around_target`, `blocked_time`, `max_attackers`, `turn_attacks` |
| Projectiles | `attack_projectile`, `attack2_projectile`, `projectile_bone`, `projectile_speed`, `projectile_color`, `projectile_colors` |
| Health | `max_health`, `flinch`, `flinch_cooldown`, `flinch_min_damage`, `anim_block`, `block_chance`, `block_damage_factor`, `remove_after`, `hitbox` |
| Animations | `anim_idle`, `anim_walk`, `anim_run`, `anim_attack`, `anim_attack2`, `anim_hit`, `anim_death`, `anim_alert`, `start_dormant`, `anim_wake`, `anim_dormant`, `wake_blend`, `dark_while_dormant`, `anim_ready`, `idle_variations`, `loop_animations`, `blend_time` |
| Skin | `skin_textures`, `skin` |
| Glow | `fade_glow_on_death`, `glow_fade_time` |

Signals: `state_changed(new_state, old_state)`, `target_spotted(target)`, `target_lost`, `attack_started(animation)`,
`attack_landed(victim, amount)`, `damaged(amount, health_left)`, `blocked(amount)`, `woke_up`, `died`.

Methods: `take_damage(amount, from_position, source)`, `kill()`, `revive()`, `reset()`, `hunt(target, forced)`,
`set_home(at, yaw)`, `play_animation(name, restart, blend)`, `has_animation(name)`, `next_skin()`, `skin_names()`,
`set_glow(amount)`, `fade_glow(amount, seconds)`, `is_dead()`, `is_dormant()`, `state_name()`.

**Blocks** (Skeleton Warrior): a blow from the front is blocked now and then (`block_chance`): the block clip plays
instead of Hit and only `block_damage_factor` of the damage counts.

## Skins

Each monster has two skins on the same model and UVs. The scene lists them in `skin_textures` (name -> texture); set
`skin` in the Inspector or from code (`monster.skin = "..."`, `monster.next_skin()`). Monsters with the same skin
share their materials. Each skin also has its own GLB (`<name>_<skin>.glb`) with that texture inside, for use without
the script.

## The PSX shader

`shaders/apply_psx.gd` puts the PSX look (vertex snapping, affine texture mapping, 15-bit color with dithering,
nearest filtering) on every mesh under a node and takes it off again:

```gdscript
const PSX := preload("res://shaders/apply_psx.gd")
PSX.apply(self)       # PSX look for everything under this node
PSX.restore(self)     # the original materials again
```

The demos call it on the whole scene (**P** toggles it). Skins can be switched while it is on.

## Renderer

The project uses the **Compatibility** renderer (OpenGL 3 / WebGL 2), which every platform supports, and it looks the
same in Forward+ and Mobile. The demo decals are flat quads (`decals/quad/`), which work in every renderer.

## Notes

- Reach: the attack ranges are measured as if the target had a 0.3 m collision radius (`reference_target_radius`);
  the monster reads the radius of the target's capsule (or cylinder, sphere, box) and reaches that much farther, so
  it attacks players of any radius from 0.3 to 0.6 m (Godot's default capsule has 0.5 m).
- Crowds: when other monsters already fight the target, a monster heads for a free spot of its own around it
  instead of queueing behind them; blocked for `blocked_time` seconds (a narrow corridor), it tries the next free
  spot, and when every way is blocked it waits its turn in place. They take turns: at most `max_attackers` (3)
  monsters fight one target at a time, the others wait a few steps back, spread around it, in the order they came;
  after `turn_attacks` attacks (every attack in a long line) a monster goes to the back of the line, so in a crowd
  of 6 or 8 around one player every monster gets its blows. Shooters do not wait in line.
- Looping extra clips (Sniff, Chant, Aim, Feed, Hang, Awake) are idle variations or holds that the script leaves and
  enters with a cross-fade (`blend_time`, 0.2 s); play them with a blend in your own code too.
- Some monsters are dark by design (the black Cave Spider, the shadow Wraith): in a very dark level use their lighter skin
  or a little more light near them.
- The hunt bakes its navigation mesh when it starts and updates the navigation region and map on the main thread, so
  the paths work at any frame rate (also with `--fixed-fps`).

- Animation import: the `[importer_defaults]` of this project import the GLB clips at 30 frames per second without
  LODs; the monster scenes set the loop mode of the looping clips at start (`loop_animations`).
- The hunt's player (`scripts/player.gd`) is a simple first-person controller for the demo: a sword (a short reach box
  in front of the player) and a hand torch. Use your own player in your game.
- Speeds, ranges and damage of each monster are set in its scene; tune them per placed monster in the Inspector.

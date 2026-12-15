extends Node3D
## Monster showcase of Dimtorch Dungeon Monsters (dimtorch - https://dimtorch.itch.io).
##
## The monsters stand on stone plinths in a torchlit crypt hall (built from boxes with the textures of the free
## sampler of Dimtorch Dungeon Textures). Every monster has two skins on the same model: K switches all of them at
## once, so you can compare the pairs. At the start each monster plays all of its clips one after the other, with
## the clip name on its label. The number keys play the same clip on every monster instead:
##   1 Idle   2 Walk (Move, Fly)   3 Run   4 Attack   5 Hit   6 Death   7 8 9 the monster's extra clips (Attack2,
##   Cast, Wake...)   C back to cycling every clip. One-shot clips repeat after a short pause; a monster without
##   that clip stands idle.
##   K switch every skin   P PSX shader on / off   R turntable   Space pause the clips   [ ] slower / faster
##   Tab the next monster alone, the camera swings around it (Shift+Tab: the previous one)
##   O every monster again, the camera looks along the stage
##   L name labels        H help         F2 the hunt
## The camera keys are in free_camera.gd (WASD + mouse, Q / E down / up, Shift faster).

const PSX := preload("res://shaders/apply_psx.gd")
const FreeCamera := preload("res://demo/free_camera.gd")
const SLOTS := 6                  # number keys 1-6: idle, move, run, attack, hit, death; 7-9: extra clips
## Extra clips are listed in this order (the others after them, by name).
const EXTRA_ORDER: Array[String] = ["Attack2", "Cast", "Aim", "Block", "Summon", "Taunt", "Roar", "Chant", "Feed",
		"Sniff", "Split", "Wake", "Awake", "Awaken", "Appear", "Hang", "Idle"]
const SLOT_NAMES: Array[String] = ["Idle", "Walk", "Run", "Attack", "Hit", "Death"]
const SPEEDS: Array[float] = [0.25, 0.5, 1.0, 1.5, 2.0]
const HELP := "C every clip in turn   1 Idle   2 Walk   3 Run   4 Attack   5 Hit   6 Death   7 8 9 extra clips\n" + \
		"K switch skins   P PSX shader   R turntable   Space pause   [ ] speed   Tab / Shift+Tab next / previous monster   O all\n" + \
		"WASD + mouse fly (click to capture the mouse)   Q E down / up   Shift faster   L labels   H help   Esc mouse\n" + \
		"F2 the hunt"

@export var psx_enabled := true
@export var title := "DIMTORCH DUNGEON MONSTERS"
## Show the frame rate in the status line.
@export var show_fps := true
## The demo scenes opened with F1, F2.
@export var scene_keys := PackedStringArray()
## Each monster plays all of its clips in turn (off: the number keys pick one clip for all).
@export var auto_cycle := true
## Seconds a looping clip plays while cycling (a full loop of a short clip, at most 4 s of a long one).
@export var cycle_loop_time := 2.6
## Center of the stage: the monsters stand on an arc around it, facing it (the O key looks around from there).
@export var stage_center := Vector3.ZERO
@export var stage_radius := 6.0
## Half the angle covered by the arc of monsters, in degrees.
@export var stage_half_angle := 70.0
## Where the O key's camera stands, from stage_center (it turns slowly from side to side there).
@export var sweep_from := Vector3(0.0, 1.7, 0.0)

## Clip slot playing now (0 = idle ... 5 = death, 6-8 = extras) when auto_cycle is off.
var slot := 0
var turntable := false
var paused := false
var speed_index := 2

var _monsters: Array[MonsterBrain] = []
var _labels: Array[Label3D] = []
var _extras: Array[PackedStringArray] = []
var _cycles: Array[PackedStringArray] = []
var _cycle_index: Array[int] = []
var _sizes: Array[Vector3] = []
var _wait: Array[float] = []
var _focus := -1
var _labels_visible := true
var _status_wait := 0.0

@onready var _camera: FreeCamera = $Camera
@onready var _help: Label = $HUD/Help
@onready var _status: Label = $HUD/Status


func _ready() -> void:
	for stand in $Stands.get_children():
		var monster := stand.get_node_or_null("Monster") as MonsterBrain
		if monster == null:
			continue
		monster.active = false
		_monsters.append(monster)
		_labels.append(stand.get_node_or_null("Label") as Label3D)
		_extras.append(_extra_clips(monster))
		_cycles.append(_cycle_clips(monster))
		_cycle_index.append(0)
		_sizes.append(stand.get_meta(&"idle_size", Vector3(0.8, 1.7, 0.8)))
		_wait.append(0.0)
	_help.text = title + "   -   " + str(_monsters.size()) + " monsters\n" + HELP
	if auto_cycle:
		set_auto_cycle(true)
	else:
		set_slot(0)
	set_psx(psx_enabled)


## The six base clips of a monster (its own names: Move for the Wraith, Fly for the Cave Bat...).
func _base_clips(monster: MonsterBrain) -> Array[StringName]:
	return [monster.anim_idle, monster.anim_walk, monster.anim_run, monster.anim_attack, monster.anim_hit,
			monster.anim_death]


## Clips of a monster that are not one of its six base clips (Attack2 and the spells first).
func _extra_clips(monster: MonsterBrain) -> PackedStringArray:
	var out := PackedStringArray()
	var ap := monster.get_animation_player()
	if ap == null:
		return out
	var base := _base_clips(monster)
	var names := Array(ap.get_animation_list())
	names.sort()
	var rest := PackedStringArray()
	for n in names:
		if base.has(StringName(n)) or n == "RESET":
			continue
		if EXTRA_ORDER.has(n):
			continue
		rest.append(n)
	for n in EXTRA_ORDER:
		if names.has(n) and not base.has(StringName(n)):
			out.append(n)
	out.append_array(rest)
	return out


## Every clip of a monster in showing order: the disguise and wake clips of a dormant one first, then idle, walk,
## run, attack, the other extra clips, hit, death.
func _cycle_clips(monster: MonsterBrain) -> PackedStringArray:
	var out := PackedStringArray()
	var first := PackedStringArray()
	for clip in [monster.anim_dormant, monster.anim_wake]:
		# (a disguise without a wake clip, the bat's Hang, comes after the idle: the show starts with the monster
		# in view)
		if clip != &"" and monster.has_animation(clip) and not first.has(String(clip)) \
				and monster.has_animation(monster.anim_wake):
			first.append(String(clip))
	out.append_array(first)
	for clip in [monster.anim_idle, monster.anim_walk, monster.anim_run, monster.anim_attack]:
		out.append(String(clip))
	for clip in _extra_clips(monster):
		if not first.has(clip):
			out.append(clip)
	out.append_array(PackedStringArray([String(monster.anim_hit), String(monster.anim_death)]))
	var have := PackedStringArray()
	for clip in out:
		if monster.has_animation(StringName(clip)) and not have.has(clip):
			have.append(clip)
	return have


## The clip monster i plays now (empty when it has no clip for the current slot).
func slot_clip(i: int) -> StringName:
	if auto_cycle:
		return StringName(_cycles[i][_cycle_index[i]]) if not _cycles[i].is_empty() else &""
	if slot < SLOTS:
		return _base_clips(_monsters[i])[slot]
	var k := slot - SLOTS
	return StringName(_extras[i][k]) if k < _extras[i].size() else &""


## Plays clip slot n (0-8) on every monster (and stops the cycling).
func set_slot(n: int) -> void:
	auto_cycle = false
	slot = clampi(n, 0, SLOTS + 2)
	for i in _monsters.size():
		_wait[i] = 0.0
		_play(i, true)
	_update_labels()
	_update_status()


## Every monster plays all of its clips in turn (on), or the clip of the current slot (off).
func set_auto_cycle(on: bool) -> void:
	auto_cycle = on
	for i in _monsters.size():
		_wait[i] = 0.0
		_cycle_index[i] = 0
		_play(i, true)
	_update_labels()
	_update_status()


func _play(i: int, restart: bool) -> void:
	var clip := slot_clip(i)
	var monster := _monsters[i]
	if clip == &"" or not monster.has_animation(clip):
		monster.play_animation(monster.anim_idle)
	else:
		monster.play_animation(clip, restart, 0.15)
	if clip == monster.anim_death and monster.fade_glow_on_death:
		if restart:
			monster.set_glow(1.0)
		monster.fade_glow(0.0, monster.glow_fade_time)    # glowing eyes, lures and lanterns go out as in the game
	elif monster.get_glow() < 1.0:
		monster.set_glow(1.0)
	var ap := monster.get_animation_player()
	if ap != null:
		ap.speed_scale = 0.0 if paused else SPEEDS[speed_index]


## Turns the PSX shader on or off for the whole showcase (the monsters and the room).
func set_psx(on: bool) -> void:
	psx_enabled = on
	if on:
		PSX.apply(self)
	else:
		PSX.restore(self)
	_update_status()


## Every monster switches to its next skin.
func next_skins() -> void:
	var was_on := psx_enabled
	if was_on:
		PSX.restore(self)
	for m in _monsters:
		m.next_skin()
	if was_on:
		PSX.apply(self)
	_update_labels()
	_update_status()


## Shows monster i alone and swings the camera around its front (-1: every monster again, the camera looks
## along the whole stage from its center).
func focus(i: int) -> void:
	_focus = i
	for k in _monsters.size():
		_monsters[k].visible = i < 0 or k == i
		if _labels[k] != null:
			_labels[k].visible = _labels_visible and i < 0       # alone: the name is in the status line
	if i < 0 or i >= _monsters.size():
		_camera.sweep(stage_center + sweep_from, 0.0, maxf(stage_half_angle - 25.0, 5.0))
		return
	var m := _monsters[i]
	var size := _sizes[i]           # width, height, depth of the Idle pose (meters)
	var reach := maxf(size.y, maxf(size.x, size.z) * 0.8)
	# the camera starts on the stage side of the monster (in front of it, or beside a long one turned side-on)
	var to_center := stage_center - m.global_position
	var start := m.global_rotation.y
	if Vector2(to_center.x, to_center.z).length() > 0.1:
		start = atan2(to_center.x, to_center.z)
	_camera.orbit(m.global_position + Vector3.UP * size.y * 0.5, clampf(reach * 1.2 + 0.5, 1.6, 6.0), 8.0, start, 55.0)


func _unhandled_input(event: InputEvent) -> void:
	var key := event as InputEventKey
	if key == null or not key.pressed or key.echo:
		return
	if key.keycode >= KEY_1 and key.keycode <= KEY_9:
		set_slot(key.keycode - KEY_1)
	else:
		match key.keycode:
			KEY_C:
				set_auto_cycle(true)
			KEY_K:
				next_skins()
			KEY_P:
				set_psx(not psx_enabled)
			KEY_R:
				turntable = not turntable
			KEY_SPACE:
				paused = not paused
				for i in _monsters.size():
					_play(i, false)
			KEY_BRACKETLEFT:
				speed_index = maxi(speed_index - 1, 0)
				for i in _monsters.size():
					_play(i, false)
			KEY_BRACKETRIGHT:
				speed_index = mini(speed_index + 1, SPEEDS.size() - 1)
				for i in _monsters.size():
					_play(i, false)
			KEY_TAB:
				if not _monsters.is_empty():
					var step := -1 if key.shift_pressed else 1
					focus(posmod(_focus + step, _monsters.size()) if _focus >= 0 else (0 if step > 0 else _monsters.size() - 1))
			KEY_O:
				focus(-1)
			KEY_L:
				_labels_visible = not _labels_visible
				for k in _labels.size():
					if _labels[k] != null:
						_labels[k].visible = _labels_visible and _focus < 0
			KEY_H:
				_help.visible = not _help.visible
			KEY_F1, KEY_F2:
				var k := int(key.keycode - KEY_F1)
				if k < scene_keys.size() and ResourceLoader.exists(scene_keys[k]):
					get_tree().change_scene_to_file(scene_keys[k])
					return
			_:
				return
	_update_status()
	get_viewport().set_input_as_handled()


func _process(delta: float) -> void:
	for i in _monsters.size():
		var m := _monsters[i]
		var model := m.get_node_or_null("Model") as Node3D
		if model != null:
			if turntable:
				model.rotation.y = wrapf(model.rotation.y + delta * 0.7 * (0.0 if paused else 1.0), -PI, PI)
			else:
				model.rotation.y = rotate_toward(model.rotation.y, 0.0, delta * 2.5)
		if paused:
			continue
		var clip := slot_clip(i)
		var ap := m.get_animation_player()
		if ap == null or clip == &"" or not ap.has_animation(clip):
			continue
		var looping := ap.get_animation(clip).loop_mode != Animation.LOOP_NONE
		if auto_cycle:
			_wait[i] += delta * SPEEDS[speed_index]
			var length := ap.get_animation(clip).length
			var hold := maxf(cycle_loop_time, minf(length, 4.0)) if looping else length + (1.2 if clip == m.anim_death else 0.5)
			if _wait[i] >= hold:
				_wait[i] = 0.0
				_cycle_index[i] = (_cycle_index[i] + 1) % maxi(_cycles[i].size(), 1)
				_play(i, true)
				_update_label(i)
			continue
		if looping or ap.is_playing():
			_wait[i] = 0.0
			continue
		_wait[i] += delta * SPEEDS[speed_index]
		if _wait[i] >= (1.4 if clip == m.anim_death else 0.6):
			_wait[i] = 0.0
			_play(i, true)
	_status_wait -= delta
	if _status_wait <= 0.0:
		_status_wait = 0.5
		_update_status()


func _update_labels() -> void:
	for i in _monsters.size():
		_update_label(i)


func _update_label(i: int) -> void:
	var label := _labels[i]
	if label == null:
		return
	var m := _monsters[i]
	var line := m.skin
	if auto_cycle or slot >= SLOTS:
		var clip := slot_clip(i)
		line = (String(clip) if clip != &"" and m.has_animation(clip) else "no extra clip %d" % (slot - SLOTS + 1)) + " - " + m.skin
	elif not m.has_animation(slot_clip(i)):
		line = "no clip (" + String(m.anim_idle) + ") - " + m.skin
	label.text = "%s\n%s" % [m.monster_name, line]


func _update_status() -> void:
	if not is_node_ready():
		return
	var clip := "every clip in turn" if auto_cycle else (SLOT_NAMES[slot] if slot < SLOTS else "extra clip %d" % (slot - SLOTS + 1))
	var who := ""
	if _focus >= 0 and _focus < _monsters.size():
		var m := _monsters[_focus]
		var shown := slot_clip(_focus)
		clip = String(shown) if shown != &"" and m.has_animation(shown) else clip + " (none: " + String(m.anim_idle) + ")"
		who = "%s (%s)    " % [m.monster_name, m.skin]
	_status.text = "%s%s: %s    speed x%s%s    PSX shader %s    turntable %s%s" % [
		who, "auto" if auto_cycle else "clip %d" % (slot + 1), clip, str(SPEEDS[speed_index]), "  (paused)" if paused else "",
		"ON" if psx_enabled else "OFF", "on" if turntable else "off",
		("    %d fps" % Engine.get_frames_per_second()) if show_fps else ""]

extends Node3D
## Hunt demo of Dimtorch Dungeon Monsters (dimtorch - https://dimtorch.itch.io).
##
## A short dungeon built from boxes with the textures of the free sampler of Dimtorch Dungeon Textures: torchlit
## corridors, cells, crypts and halls on a 2 m grid. The monsters wander and patrol, notice you when you come into
## view, follow you around the walls (NavigationAgent3D on the navigation mesh baked at start) and attack. Some wait
## in disguise (start_dormant): a chest that is not a chest, a statue that is not a statue, bats hanging from the
## ceiling. Fight them with the sword (left mouse button).
##   P PSX effects on / off    G god mode (monsters cannot hurt you)
##   N every monster hunts you: MonsterBrain.hunt() makes each one come from wherever it is
##   R restart                 H help        F1 showcase
## The player keys are in scripts/player.gd (WASD, mouse, Shift sprint, F hand torch, Esc frees the mouse).

const PSX := preload("res://shaders/apply_psx.gd")
const HELP := "WASD move   mouse look (click)   Shift sprint   Space jump   F hand torch   left click sword\n" + \
		"P PSX effects   G god mode   N every monster hunts you   R restart   H help   Esc free the mouse\n" + \
		"F1 showcase"

## Shown at the top of the screen.
@export var level_name := ""
@export var psx_enabled := true
## Bake the navigation mesh of the Navigation node when the scene starts (the level's boxes are its source).
@export var bake_navigation := true
## The demo scenes opened with F1, F2.
@export var scene_keys := PackedStringArray()

var _monsters: Array[MonsterBrain] = []
var _alive := 0
var _counter: Label
var _help: Label
var _message: Label

@onready var _player := $Player as CharacterBody3D
@onready var _navigation := $Navigation as NavigationRegion3D


func _ready() -> void:
	if bake_navigation and _navigation != null and _navigation.navigation_mesh != null:
		_bake()
	_pose_props()
	for node in $Monsters.get_children():
		var monster := node as MonsterBrain
		if monster == null:
			continue
		_monsters.append(monster)
		monster.died.connect(_on_monster_died)
	_alive = _monsters.size()
	_build_hud()
	set_psx(psx_enabled)
	_update_hud()


## Bakes the navigation mesh from the collision shapes of the level. The bake waits one frame, so every body is in
## the physics world (the monsters walk straight at their goals until the navigation mesh is there).
func _bake() -> void:
	# Godot 4.5 updates navigation regions and maps on worker threads by default; with a fixed frame rate
	# (--fixed-fps, recording tools) those updates never catch up, so this level updates its region and map on the
	# main thread (set before the first update; Godot 4.3 and 4.4 always work that way)
	var map := _navigation.get_navigation_map()
	if NavigationServer3D.has_method(&"region_set_use_async_iterations"):
		NavigationServer3D.call(&"region_set_use_async_iterations", _navigation.get_rid(), false)
	if NavigationServer3D.has_method(&"map_set_use_async_iterations"):
		NavigationServer3D.call(&"map_set_use_async_iterations", map, false)
	await get_tree().process_frame
	_navigation.bake_navigation_mesh(false)


## Holds the props of the group "posed_props" (the treasure chests: the Mimic's model) in the first frame of their
## Idle clip, a closed chest.
func _pose_props() -> void:
	for prop in get_tree().get_nodes_in_group(&"posed_props"):
		for node in (prop as Node).find_children("*", "AnimationPlayer", true, false):
			var ap := node as AnimationPlayer
			if ap.has_animation(&"Idle"):
				ap.play(&"Idle")
				ap.seek(0.0, true)
				ap.pause()


func _build_hud() -> void:
	var hud := CanvasLayer.new()
	hud.name = "HUD"
	add_child(hud)
	_counter = _label(hud, 24, Control.PRESET_TOP_RIGHT)
	_counter.horizontal_alignment = HORIZONTAL_ALIGNMENT_RIGHT
	_counter.grow_horizontal = Control.GROW_DIRECTION_BEGIN
	_help = _label(hud, 15, Control.PRESET_TOP_LEFT)
	_help.text = (level_name + "\n" if level_name != "" else "") + HELP
	_help.offset_top = 52.0
	_help.modulate = Color(1, 1, 1, 0.8)
	_message = _label(hud, 30, Control.PRESET_CENTER)
	_message.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	_message.grow_horizontal = Control.GROW_DIRECTION_BOTH
	_message.grow_vertical = Control.GROW_DIRECTION_BOTH
	_message.position.y += 60.0


func _label(parent: Node, size: int, preset: Control.LayoutPreset) -> Label:
	var label := Label.new()
	label.mouse_filter = Control.MOUSE_FILTER_IGNORE
	label.add_theme_font_size_override("font_size", size)
	label.add_theme_color_override("font_color", Color(0.92, 0.9, 0.84))
	label.add_theme_color_override("font_outline_color", Color(0, 0, 0))
	label.add_theme_constant_override("outline_size", 6)
	parent.add_child(label)
	label.set_anchors_and_offsets_preset(preset, Control.PRESET_MODE_MINSIZE, 16)
	return label


## Turns the PSX effects (apply_psx.gd: vertex snapping, affine textures, 15-bit color) on or off for the whole level.
func set_psx(on: bool) -> void:
	psx_enabled = on
	if on:
		PSX.apply(self)
	else:
		PSX.restore(self)
	_update_hud()


func _unhandled_input(event: InputEvent) -> void:
	var key := event as InputEventKey
	if key == null or not key.pressed or key.echo:
		return
	match key.keycode:
		KEY_P:
			set_psx(not psx_enabled)
		KEY_G:
			if _player != null:
				_player.set("invulnerable", not bool(_player.get("invulnerable")))
		KEY_N:
			hunt_player()
		KEY_R:
			get_tree().reload_current_scene()
			return
		KEY_H:
			_help.visible = not _help.visible
		KEY_F1, KEY_F2:
			var i := int(key.keycode - KEY_F1)
			if i < scene_keys.size() and ResourceLoader.exists(scene_keys[i]):
				get_tree().change_scene_to_file(scene_keys[i])
				return
		_:
			return
	_update_hud()
	get_viewport().set_input_as_handled()


## Every living monster hunts the player (the N key). hunt() is a forced hunt: the monsters keep coming however
## far away they are until they see the player close by or reach it (a dormant one wakes up first).
func hunt_player() -> void:
	if _player == null:
		return
	for monster in _monsters:
		if not monster.is_dead():
			monster.hunt(_player)


func _on_monster_died() -> void:
	_alive = 0
	for monster in _monsters:
		if not monster.is_dead():
			_alive += 1
	_update_hud()
	if _alive == 0:
		_message.text = "Every monster is down.\nPress R to play again."


func _update_hud() -> void:
	if _counter == null:
		return
	var god := _player != null and bool(_player.get("invulnerable"))
	_counter.text = "MONSTERS %d / %d%s\nPSX effects %s" % [_alive, _monsters.size(), "   GOD MODE" if god else "",
			"ON" if psx_enabled else "OFF"]

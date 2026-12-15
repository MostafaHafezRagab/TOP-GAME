extends CharacterBody3D
## First-person player of the Dimtorch Dungeon Monsters demos (dimtorch - https://dimtorch.itch.io).
##
## Put it on a CharacterBody3D (a capsule collision shape is added when there is none); the camera, the hand torch,
## the sword and the HUD are built when the scene starts. The input actions are added with their default keys
## when the project does not define them, so the script also works when you copy it into your own project.
##
##   W A S D / arrows  walk         mouse        look (click into the window to capture the mouse)
##   Shift             sprint (for sprint_time seconds; the SPRINT bar next to the health refills when you stop)
##   Space             jump
##   F                 hand torch   left click   swing the sword (it hits the monster in front of you: calls
##                     take_damage() on its body or hitbox)
##   Esc               free the mouse
##
## Monsters hurt the player through take_damage(amount, from_position). At 0 health the player falls over and,
## with reload_on_death, the scene starts again.

## A sword swing landed (victim is the node that took the damage, null when it hit nothing).
signal swung(victim: Node)
signal damaged(amount: float, health_left: float)
signal died

@export_group("Movement")
## Walking is slower than most monsters' run: sprint to get away.
@export var walk_speed := 1.8
@export var sprint_speed := 5.0
## Seconds of sprinting on a full stamina bar (0 = sprint without a limit). An empty bar has to refill to a quarter
## before the player can sprint again.
@export var sprint_time := 4.0
## Seconds an empty stamina bar takes to refill; it starts refilling half a second after the sprint ends.
@export var stamina_refill_time := 5.0
## How quickly the player reaches the wanted speed (higher = snappier).
@export var acceleration := 12.0
@export var jump_velocity := 4.0
@export var mouse_sensitivity := 0.0025
## Height of the camera above the feet.
@export var eye_height := 1.6
## Highest step the player walks up without jumping, in meters (0 = none).
@export var step_height := 0.3
## Off while a cut-scene or menu has control.
@export var input_enabled := true

@export_group("Health")
@export var max_health := 100.0
## Ignore all damage.
@export var invulnerable := false
## Start the scene again after death.
@export var reload_on_death := true
## Seconds between death and the restart.
@export var respawn_delay := 3.0

@export_group("Sword")
## Off: no sword, no attack.
@export var sword_enabled := true
@export var attack_damage := 34.0
## Seconds between two swings.
@export var attack_interval := 0.55
## Seconds from the click to the moment the blade lands.
@export var attack_hit_time := 0.14
## How far the blade reaches in front of the player (meters, from the player's center).
@export var attack_reach := 2.2
## Width of the swing (meters).
@export var attack_width := 1.5
## Physics layers the sword can hit (3 = monsters in the demo). The level (layer 1) blocks the blade.
@export_flags_3d_physics var attack_mask := 4

@export_group("Hand torch")
@export var torch_on := true
@export var torch_range := 9.0
@export var torch_energy := 1.4
@export var torch_color := Color(1.0, 0.62, 0.3)

@export_group("HUD")
@export var show_hud := true
## Off: no health on the HUD.
@export var show_health := true
## Controls shown at the bottom of the screen (an empty text hides them).
@export_multiline var controls_text := "WASD move   Shift sprint   Space jump   F hand torch   Left click sword   Esc free the mouse"

var health := 100.0
## Stamina for sprinting, 1 = full, 0 = empty.
var stamina := 1.0
var head: Node3D
var camera: Camera3D
## The light of the hand torch (it flickers like a flame).
var torch: OmniLight3D
## The sword in the right hand (swings with the attack).
var sword: Node3D

var _pitch := 0.0
var _dead := false
var _attack_wait := 0.0
var _want_attack := false
var _swing := -1.0                # seconds into the swing under way (-1: none)
var _swing_landed := false
var _flame := 1.0
var _flame_wait := 0.0
var _kick := 0.0
var _shake := 0.0
var _bob := 0.0
var _gravity: float = ProjectSettings.get_setting("physics/3d/default_gravity", 9.8)
var _health_label: Label
var _controls_label: Label
var _message: Label
var _crosshair: Label
var _flash: ColorRect
var _marker_time := 0.0
var _sprinting := false
var _winded := false              # the bar ran empty: no sprint until it is back to a quarter
var _rest := 0.0                  # seconds since the last sprint (the bar refills after STAMINA_DELAY)
var _stamina_back: ColorRect
var _stamina_fill: ColorRect
var _say: Label
var _say_time := 0.0

const FLAME_MATERIAL := "res://materials/07_Magic_Hazard/torch_flame.tres"
const SWORD_REST := Vector3(0.34, -0.46, -0.62)
const SWORD_REST_ROTATION := Vector3(-0.75, 0.1, -0.3)
const STAMINA_DELAY := 0.5
const STAMINA_RESUME := 0.25
const STAMINA_BAR := Vector2(150.0, 10.0)

const ACTIONS := {
	"move_forward": [KEY_W, KEY_UP],
	"move_back": [KEY_S, KEY_DOWN],
	"move_left": [KEY_A, KEY_LEFT],
	"move_right": [KEY_D, KEY_RIGHT],
	"sprint": [KEY_SHIFT],
	"jump": [KEY_SPACE],
	"torch": [KEY_F],
}


## Adds the player's input actions with their default keys unless the project already has them (physical keys,
## so WASD stays in place on every keyboard layout). The attack action is the left mouse button.
static func ensure_actions() -> void:
	for action in ACTIONS:
		if InputMap.has_action(action):
			continue
		InputMap.add_action(action)
		for key in ACTIONS[action]:
			var ev := InputEventKey.new()
			ev.physical_keycode = key
			InputMap.action_add_event(action, ev)
	if not InputMap.has_action("attack"):
		InputMap.add_action("attack")
		var click := InputEventMouseButton.new()
		click.button_index = MOUSE_BUTTON_LEFT
		InputMap.action_add_event("attack", click)


func _ready() -> void:
	ensure_actions()
	add_to_group(&"player")
	health = max_health
	_build_rig()
	_update_hud()


func _build_rig() -> void:
	if find_children("*", "CollisionShape3D", false).is_empty():
		var shape := CollisionShape3D.new()
		var capsule := CapsuleShape3D.new()
		capsule.radius = 0.3
		capsule.height = 1.75
		shape.shape = capsule
		shape.position.y = 0.875
		add_child(shape)
	head = Node3D.new()
	head.name = "Head"
	head.position.y = eye_height
	add_child(head)
	camera = Camera3D.new()
	camera.name = "Camera"
	camera.fov = 70.0
	camera.near = 0.05
	camera.far = 150.0
	head.add_child(camera)
	camera.make_current()
	_build_torch()
	_build_sword()
	var hud := CanvasLayer.new()
	hud.name = "HUD"
	hud.visible = show_hud
	add_child(hud)
	_flash = ColorRect.new()
	_flash.color = Color(0.55, 0.0, 0.0, 0.0)
	_flash.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_flash.set_anchors_preset(Control.PRESET_FULL_RECT)
	hud.add_child(_flash)
	_crosshair = _label(hud, "+", 22, Control.PRESET_CENTER)
	_crosshair.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	_crosshair.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
	_crosshair.modulate = Color(1, 1, 1, 0.75)
	_health_label = _label(hud, "HEALTH 100", 26, Control.PRESET_TOP_LEFT)
	_health_label.visible = show_health
	# the stamina bar, right of the health
	var caption := _label(hud, "SPRINT", 15, Control.PRESET_TOP_LEFT)
	caption.position = Vector2(192.0, 23.0)
	caption.modulate = Color(1, 1, 1, 0.8)
	caption.visible = sprint_time > 0.0
	_stamina_back = ColorRect.new()
	_stamina_back.color = Color(0.0, 0.0, 0.0, 0.6)
	_stamina_back.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_stamina_back.position = Vector2(252.0, 28.0)
	_stamina_back.size = STAMINA_BAR + Vector2(4.0, 4.0)
	_stamina_back.visible = sprint_time > 0.0
	hud.add_child(_stamina_back)
	_stamina_fill = ColorRect.new()
	_stamina_fill.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_stamina_fill.position = Vector2(2.0, 2.0)
	_stamina_fill.size = STAMINA_BAR
	_stamina_back.add_child(_stamina_fill)
	_update_stamina_bar()
	_controls_label = _label(hud, controls_text, 15, Control.PRESET_BOTTOM_LEFT)
	_controls_label.modulate = Color(1, 1, 1, 0.8)
	_controls_label.visible = controls_text != ""
	_message = _label(hud, "", 40, Control.PRESET_CENTER)
	_message.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	_message.add_theme_color_override("font_color", Color(0.75, 0.05, 0.05))
	_say = _label(hud, "", 20, Control.PRESET_CENTER)
	_say.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	_say.position.y -= 90.0
	_crosshair.visible = sword_enabled


## The hand torch: a wooden stick with a glowing head and a flame in the lower left of the view, and its light.
func _build_torch() -> void:
	var hold := Node3D.new()
	hold.name = "TorchHand"
	hold.position = Vector3(-0.36, -0.44, -0.62)
	hold.rotation = Vector3(deg_to_rad(14.0), 0.0, deg_to_rad(-10.0))
	camera.add_child(hold)
	var stick := MeshInstance3D.new()
	var stick_mesh := CylinderMesh.new()
	stick_mesh.top_radius = 0.018
	stick_mesh.bottom_radius = 0.013
	stick_mesh.height = 0.34
	stick_mesh.radial_segments = 6
	stick_mesh.rings = 0
	stick.mesh = stick_mesh
	stick.material_override = _plain(Color(0.2, 0.13, 0.08))
	stick.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	hold.add_child(stick)
	var top := MeshInstance3D.new()
	var top_mesh := CylinderMesh.new()
	top_mesh.top_radius = 0.026
	top_mesh.bottom_radius = 0.022
	top_mesh.height = 0.06
	top_mesh.radial_segments = 6
	top_mesh.rings = 0
	top.mesh = top_mesh
	var glow := _plain(Color(0.12, 0.07, 0.04))
	glow.emission_enabled = true
	glow.emission = Color(0.9, 0.4, 0.12)
	glow.emission_energy_multiplier = 0.35
	top.material_override = glow
	top.position.y = 0.19
	top.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	hold.add_child(top)
	# the animated flame of the Dimtorch Dungeon Textures (free sampler), when the project has it
	if ResourceLoader.exists(FLAME_MATERIAL):
		var flame_material := (load(FLAME_MATERIAL) as Material).duplicate() as ShaderMaterial
		if flame_material != null:
			flame_material.set_shader_parameter("billboard_y", true)
			var flame := MeshInstance3D.new()
			var quad := QuadMesh.new()
			quad.size = Vector2(0.11, 0.14)
			flame.mesh = quad
			flame.material_override = flame_material
			flame.position.y = 0.27
			flame.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
			hold.add_child(flame)
	torch = OmniLight3D.new()
	torch.name = "Torch"
	torch.light_color = torch_color
	torch.light_energy = torch_energy
	torch.light_specular = 0.0
	torch.omni_range = torch_range
	torch.omni_attenuation = 1.1
	torch.position = Vector3(-0.3, 0.0, -0.3)
	camera.add_child(torch)
	set_torch(torch_on)


## A short sword in the lower right of the view (a blade, a cross guard and a grip).
func _build_sword() -> void:
	sword = Node3D.new()
	sword.name = "Sword"
	sword.position = SWORD_REST
	sword.rotation = SWORD_REST_ROTATION
	camera.add_child(sword)
	var steel := _plain(Color(0.36, 0.36, 0.38))
	steel.metallic = 0.7
	steel.roughness = 0.4
	for part in [[Vector3(0.036, 0.46, 0.01), Vector3(0.0, 0.3, 0.0), steel],
			[Vector3(0.15, 0.025, 0.035), Vector3(0.0, 0.065, 0.0), _plain(Color(0.2, 0.17, 0.13))],
			[Vector3(0.028, 0.11, 0.028), Vector3(0.0, 0.0, 0.0), _plain(Color(0.12, 0.08, 0.05))]]:
		var mi := MeshInstance3D.new()
		var box := BoxMesh.new()
		box.size = part[0]
		mi.mesh = box
		mi.position = part[1]
		mi.material_override = part[2]
		mi.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
		sword.add_child(mi)
	sword.visible = sword_enabled


func _plain(c: Color) -> StandardMaterial3D:
	var m := StandardMaterial3D.new()
	m.albedo_color = c
	m.roughness = 0.9
	return m


## Lights (true) or puts out (false) the hand torch.
func set_torch(on: bool) -> void:
	torch_on = on
	if torch != null:
		torch.visible = on
		var hand := camera.get_node_or_null("TorchHand") as Node3D
		if hand != null:
			hand.visible = on


func _label(parent: Node, text: String, size: int, preset: Control.LayoutPreset) -> Label:
	var label := Label.new()
	label.text = text
	label.mouse_filter = Control.MOUSE_FILTER_IGNORE
	label.add_theme_font_size_override("font_size", size)
	label.add_theme_color_override("font_color", Color(0.93, 0.87, 0.78))
	label.add_theme_color_override("font_outline_color", Color(0, 0, 0))
	label.add_theme_constant_override("outline_size", 6)
	parent.add_child(label)
	label.set_anchors_and_offsets_preset(preset, Control.PRESET_MODE_MINSIZE, 16)
	if preset == Control.PRESET_CENTER:
		label.grow_horizontal = Control.GROW_DIRECTION_BOTH
		label.grow_vertical = Control.GROW_DIRECTION_BOTH
	elif preset == Control.PRESET_BOTTOM_LEFT:
		label.grow_vertical = Control.GROW_DIRECTION_BEGIN
	return label


func _unhandled_input(event: InputEvent) -> void:
	var button := event as InputEventMouseButton
	var motion := event as InputEventMouseMotion
	var key := event as InputEventKey
	if button != null and button.pressed and button.button_index == MOUSE_BUTTON_LEFT \
			and Input.mouse_mode != Input.MOUSE_MODE_CAPTURED:
		Input.mouse_mode = Input.MOUSE_MODE_CAPTURED     # the first click only captures the mouse
	elif motion != null:
		if Input.mouse_mode != Input.MOUSE_MODE_CAPTURED or not input_enabled or _dead:
			return
		look(motion.relative)
	elif key != null and key.pressed and not key.echo and key.keycode == KEY_ESCAPE:
		Input.mouse_mode = Input.MOUSE_MODE_VISIBLE
	elif event.is_action_pressed("torch"):
		set_torch(not torch_on)
	elif event.is_action_pressed("attack") and sword_enabled:
		_want_attack = true
	else:
		return
	get_viewport().set_input_as_handled()


## Turns the view by a mouse movement in pixels.
func look(relative: Vector2) -> void:
	rotate_y(-relative.x * mouse_sensitivity)
	_pitch = clampf(_pitch - relative.y * mouse_sensitivity, deg_to_rad(-88.0), deg_to_rad(88.0))


## Turns the view to a heading and pitch in degrees (heading 0 looks along -Z).
func face(yaw_degrees: float, pitch_degrees := 0.0) -> void:
	rotation.y = deg_to_rad(yaw_degrees)
	_pitch = deg_to_rad(pitch_degrees)


## Points the camera at a world position.
func aim_at(point: Vector3) -> void:
	var from := global_position + Vector3.UP * eye_height
	var dir := point - from
	if dir.length() < 0.01:
		return
	var parent_yaw := 0.0
	var parent := get_parent() as Node3D
	if parent != null:
		parent_yaw = parent.global_rotation.y
	rotation.y = atan2(-dir.x, -dir.z) - parent_yaw
	_pitch = atan2(dir.y, Vector2(dir.x, dir.z).length())
	if camera != null:
		camera.rotation.x = _pitch


func is_dead() -> bool:
	return _dead


## Damages the player (monsters call this). from_position is where the blow came from.
func take_damage(amount: float, from_position: Vector3 = Vector3.INF) -> void:
	if _dead or invulnerable or amount <= 0.0:
		return
	health = maxf(health - amount, 0.0)
	_flash.color.a = clampf(0.25 + amount / max_health, 0.25, 0.6)
	_shake = 0.25
	if from_position != Vector3.INF:
		var away := global_position - from_position
		away.y = 0.0
		if away.length() > 0.01:
			velocity += away.normalized() * 2.0
	damaged.emit(amount, health)
	_update_hud()
	if health <= 0.0:
		_die()


func heal(amount: float) -> void:
	if not _dead:
		health = minf(health + amount, max_health)
		_update_hud()


## Shows a short line of text in the middle of the screen for a few seconds ("" hides it).
func say(text: String, seconds := 3.0) -> void:
	if _say == null:
		return
	_say.text = text
	_say_time = seconds


## Swings the sword (also used by the left mouse button): the blade lands attack_hit_time seconds later and hits
## the monster in front of the player. Returns false while the last swing is still under way.
func attack() -> bool:
	if _dead or _attack_wait > 0.0 or not sword_enabled:
		return false
	_attack_wait = attack_interval
	_swing = 0.0
	_swing_landed = false
	return true


## The monster (body or hitbox) the blade hits now: the nearest damageable one inside a box attack_reach deep and
## attack_width wide in front of the player (from the floor to above the head, so rats and bats are hit too) with
## no wall between it and the eyes. Null when there is none.
func strike_target() -> Node:
	var fwd := -global_transform.basis.z
	fwd.y = 0.0
	if fwd.length() < 0.01:
		return null
	fwd = fwd.normalized()
	var box := BoxShape3D.new()
	box.size = Vector3(attack_width, 2.3, attack_reach)
	var query := PhysicsShapeQueryParameters3D.new()
	query.shape = box
	query.transform = Transform3D(Basis.looking_at(fwd, Vector3.UP), global_position + Vector3(0.0, 1.2, 0.0) + fwd * attack_reach * 0.5)
	query.collision_mask = attack_mask
	query.collide_with_areas = true
	query.exclude = [get_rid()]
	var space := get_world_3d().direct_space_state
	var eye := camera.global_position if camera != null else global_position + Vector3.UP * eye_height
	var best: Node = null
	var best_score := INF
	for hit in space.intersect_shape(query, 16):
		var collider := hit.get("collider") as Node3D
		var victim := _damageable(collider)
		if victim == null or (victim.has_method("is_dead") and bool(victim.call("is_dead"))):
			continue
		var at := collider.global_position
		var to := at - global_position
		to.y = 0.0
		var score := to.length() + (1.0 - fwd.dot(to.normalized())) * 2.0 if to.length() > 0.01 else 0.0
		var aim := Vector3(at.x, clampf(eye.y, at.y - 0.2, at.y + 1.6), at.z)
		var wall := space.intersect_ray(PhysicsRayQueryParameters3D.create(eye, aim, 1, [get_rid()]))
		if not wall.is_empty():
			continue
		if score < best_score:
			best_score = score
			best = victim
	return best


func _land_swing() -> void:
	var victim := strike_target()
	if victim != null:
		victim.call("take_damage", attack_damage, global_position)
		_marker_time = 0.15
		_kick = 0.03
	swung.emit(victim)


func _damageable(node: Node) -> Node:
	for i in 4:
		if node == null:
			return null
		if node.has_method("take_damage"):
			return node
		node = node.get_parent()
	return null


func _die() -> void:
	_dead = true
	velocity = Vector3.ZERO
	_message.text = "YOU DIED"
	var tween := create_tween()
	tween.tween_property(head, "position:y", 0.35, 0.8).set_trans(Tween.TRANS_QUAD).set_ease(Tween.EASE_IN)
	tween.parallel().tween_property(head, "rotation:z", deg_to_rad(70.0), 0.8)
	died.emit()
	if reload_on_death:
		get_tree().create_timer(respawn_delay).timeout.connect(_restart)


func _restart() -> void:
	if is_inside_tree():
		get_tree().reload_current_scene()


## The sword: wind up (raised to the right), slash across to the left, back to rest.
func _animate_sword(_delta: float) -> void:
	if sword == null:
		return
	if _swing < 0.0 or _dead:
		sword.position = SWORD_REST
		sword.rotation = SWORD_REST_ROTATION
		return
	var k := _swing / maxf(attack_hit_time, 0.01)
	var a: float
	if k < 1.0:
		a = -smoothstep(0.0, 1.0, k)                         # the cut: across the view
	else:
		a = -1.0 + smoothstep(0.0, 1.0, (_swing - attack_hit_time) / maxf(attack_interval - attack_hit_time, 0.01))
	sword.position = SWORD_REST + Vector3(a * 0.32, -a * 0.05, -absf(a) * 0.12)
	sword.rotation = SWORD_REST_ROTATION + Vector3(a * 0.9, a * 0.4, a * 1.5)


## The hand torch flickers like a flame.
func _flicker(delta: float) -> void:
	if torch == null or not torch.visible:
		return
	_flame_wait -= delta
	if _flame_wait <= 0.0:
		_flame_wait = randf_range(0.05, 0.12)
		_flame = randf_range(0.8, 1.06)
	torch.light_energy = lerpf(torch.light_energy, torch_energy * _flame, 1.0 - exp(-14.0 * delta))


func _update_hud() -> void:
	if _health_label != null:
		_health_label.text = "HEALTH %d" % int(ceilf(health))
		_health_label.add_theme_color_override("font_color", Color(0.93, 0.87, 0.78) if health > max_health * 0.3 else Color(0.9, 0.2, 0.15))


func _update_stamina_bar() -> void:
	if _stamina_fill != null:
		_stamina_fill.size.x = STAMINA_BAR.x * stamina
		_stamina_fill.color = Color(0.9, 0.2, 0.15, 0.9) if _winded else Color(0.93, 0.87, 0.78, 0.85)


## True while the player sprints (sprint key held, moving, stamina left).
func is_sprinting() -> bool:
	return _sprinting


## Uses up or refills the stamina for one physics step; returns true when the player may sprint in it.
func _use_stamina(wants: bool, delta: float) -> bool:
	if sprint_time <= 0.0:
		return wants
	var can := wants and not _winded and stamina > 0.0
	if can:
		stamina = maxf(stamina - delta / sprint_time, 0.0)
		_rest = 0.0
		if stamina <= 0.0:
			_winded = true
	else:
		_rest += delta
		if _rest >= STAMINA_DELAY:
			stamina = minf(stamina + delta / maxf(stamina_refill_time, 0.01), 1.0)
		if _winded and stamina >= STAMINA_RESUME:
			_winded = false
	return can


func _process(delta: float) -> void:
	_animate_sword(delta)
	_flicker(delta)
	if _marker_time > 0.0:
		_marker_time -= delta
		_crosshair.modulate = Color(1.0, 0.25, 0.2, 1.0) if _marker_time > 0.0 else Color(1, 1, 1, 0.75)
	_flash.color.a = move_toward(_flash.color.a, 0.0, delta * 0.9)
	if _say_time > 0.0:
		_say_time -= delta
		if _say_time <= 0.0:
			_say.text = ""
	_update_stamina_bar()
	_kick = move_toward(_kick, 0.0, delta * 0.25)
	_shake = maxf(_shake - delta, 0.0)
	if not _dead:
		camera.rotation.x = _pitch + _kick
		camera.rotation.z = sin(Time.get_ticks_msec() * 0.07) * _shake * 0.08
		camera.position.x = sin(Time.get_ticks_msec() * 0.11) * _shake * 0.05


func _physics_process(delta: float) -> void:
	_attack_wait = maxf(_attack_wait - delta, 0.0)
	if _want_attack:
		_want_attack = false
		if input_enabled:
			attack()
	if _swing >= 0.0:
		_swing += delta
		if not _swing_landed and _swing >= attack_hit_time:
			_swing_landed = true
			_land_swing()
		if _swing >= attack_interval:
			_swing = -1.0
	if not is_on_floor():
		velocity.y -= _gravity * delta
	var dir := Vector3.ZERO
	var speed := walk_speed
	var wants_sprint := false
	if input_enabled and not _dead:
		if is_on_floor() and Input.is_action_just_pressed("jump"):
			velocity.y = jump_velocity
		var input := Input.get_vector("move_left", "move_right", "move_forward", "move_back")
		dir = transform.basis * Vector3(input.x, 0.0, input.y)
		dir.y = 0.0
		if dir.length() > 1.0:
			dir = dir.normalized()
		wants_sprint = Input.is_action_pressed("sprint") and dir.length() > 0.1
	_sprinting = _use_stamina(wants_sprint, delta)
	if _sprinting:
		speed = sprint_speed
	var flat_velocity := Vector3(velocity.x, 0.0, velocity.z).lerp(dir * speed, 1.0 - exp(-acceleration * delta))
	velocity.x = flat_velocity.x
	velocity.z = flat_velocity.z
	if step_height > 0.0 and is_on_floor() and velocity.y <= 0.0:
		_step_up(delta)
	move_and_slide()
	if not _dead:
		var moving := Vector2(velocity.x, velocity.z).length()
		if is_on_floor() and moving > 0.3:
			_bob += delta * moving * 2.6
		head.position.y = lerpf(head.position.y, eye_height + sin(_bob) * 0.035 * minf(moving / walk_speed, 1.5), 1.0 - exp(-14.0 * delta))


## Climbs a step in front of the player: when the move of this frame is blocked by something steeper than
## floor_max_angle, the same move is tried step_height higher and the player is put down on top of the step.
func _step_up(delta: float) -> bool:
	var motion := Vector3(velocity.x, 0.0, velocity.z) * delta
	if motion.length() < 0.0005:
		return false
	var col := KinematicCollision3D.new()
	var from := global_transform
	if not test_move(from, motion, col, safe_margin, false, 4):
		return false
	var blocked := false
	for k in col.get_collision_count():
		blocked = blocked or col.get_normal(k).angle_to(Vector3.UP) > floor_max_angle
	if not blocked:
		return false
	var up := Vector3(0.0, step_height, 0.0)
	if test_move(from, up, col):
		up = col.get_travel()
	var raised := from.translated(up)
	var ahead := motion.normalized() * maxf(motion.length(), 0.06)
	if test_move(raised, ahead, col):
		return false
	var over := raised.translated(ahead)
	if not test_move(over, Vector3(0.0, -up.y - 0.06, 0.0), col):
		return false
	if col.get_normal().angle_to(Vector3.UP) > floor_max_angle:
		return false
	var landed := over.translated(col.get_travel())
	var rise := landed.origin.y - from.origin.y
	if rise < 0.01 or rise > step_height + 0.01:
		return false
	global_transform = landed
	velocity.y = 0.0
	return true

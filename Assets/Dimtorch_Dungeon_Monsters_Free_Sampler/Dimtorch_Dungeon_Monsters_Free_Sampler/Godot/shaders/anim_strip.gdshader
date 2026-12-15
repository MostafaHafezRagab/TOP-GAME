// anim_strip.gdshader - animated texture strip for Godot 4.3+ (Forward+, Mobile and Compatibility renderers): opaque and lit; optional cut-out (strips with alpha: the portal) and glow (lava).
// Dimtorch Dungeon Textures - dimtorch - https://dimtorch.itch.io
//
// The strip texture holds `frames` frames side by side (frame 0 at the left). The shader shows them in turn at
// `fps` frames per second; the last frame loops back to the first without a jump.
//   world_uv on:  the surface takes its UVs from its world position, 1 repeat every `meters_per_repeat` meters,
//                 projected along the main axis of the surface (floor / wall). Lava, water and slime continue across
//                 separate meshes without seams, at the texel density of the other textures.
//   world_uv off: the mesh's own UVs (quads, cards: flames, the portal), times uv_scale plus uv_offset.
//   tiling off:   the frame is shown once (non-tiling strips: flames, the portal), clamped at the edges.
// Nearest sampling without mipmaps keeps the pixels crisp and stops frames bleeding into each other.

shader_type spatial;
render_mode blend_mix, depth_draw_opaque, cull_back, diffuse_burley, specular_schlick_ggx;

uniform sampler2D strip_texture : source_color, filter_nearest, repeat_enable;
uniform int frames = 8;
uniform float fps = 8.0;
// Shift the animation in time (seconds), so neighboring pools do not move in step.
uniform float time_offset = 0.0;
uniform bool world_uv = true;
uniform float meters_per_repeat = 1.0;
uniform bool tiling = true;
uniform vec2 uv_scale = vec2(1.0);
uniform vec2 uv_offset = vec2(0.0);
// Turn the quad to face the camera around its Y axis (flames on a single quad), keeping its size.
uniform bool billboard_y = false;
// Glow strip (<name>_emit_strip.png, same frames): only its pixels glow. Without it, the frame color glows.
uniform sampler2D emission_texture : source_color, hint_default_black, filter_nearest, repeat_enable;
uniform bool use_emission_texture = false;
uniform float roughness : hint_range(0.0, 1.0) = 0.6;
uniform float specular : hint_range(0.0, 1.0) = 0.5;
// Glow: the frame color as light x emission_energy (lava, the portal). 0 = off.
uniform float emission_energy : hint_range(0.0, 16.0) = 0.0;
// Ignore lights: the frame shows its own color.
uniform bool unshaded = false;
// Cut-out: pixels with alpha below the threshold are not drawn (strips with alpha).
uniform bool alpha_cutout = false;
uniform float alpha_cutout_threshold : hint_range(0.0, 1.0) = 0.5;

varying vec3 strip_world_pos;
varying vec3 strip_world_normal;

vec3 frame_emission(vec2 strip_uv) {
	return texture(emission_texture, strip_uv).rgb;
}

void vertex() {
	mat4 model = MODEL_MATRIX;
	if (billboard_y) {
		vec3 side = normalize(cross(vec3(0.0, 1.0, 0.0), INV_VIEW_MATRIX[2].xyz));
		vec3 front = normalize(cross(side, vec3(0.0, 1.0, 0.0)));
		model = mat4(vec4(side * length(MODEL_MATRIX[0].xyz), 0.0), vec4(0.0, length(MODEL_MATRIX[1].xyz), 0.0, 0.0),
				vec4(front * length(MODEL_MATRIX[2].xyz), 0.0), MODEL_MATRIX[3]);
		MODELVIEW_MATRIX = VIEW_MATRIX * model;
		MODELVIEW_NORMAL_MATRIX = mat3(MODELVIEW_MATRIX);
	}
	strip_world_pos = (model * vec4(VERTEX, 1.0)).xyz;
	strip_world_normal = normalize((model * vec4(NORMAL, 0.0)).xyz);
}

void fragment() {
	vec2 uv = UV;
	if (world_uv) {
		vec3 n = abs(strip_world_normal);
		vec3 p = strip_world_pos / max(meters_per_repeat, 0.001);
		if (n.y >= n.x && n.y >= n.z) {
			uv = p.xz;
		} else if (n.x >= n.z) {
			uv = vec2(-p.z * sign(strip_world_normal.x), -p.y);
		} else {
			uv = vec2(p.x * sign(strip_world_normal.z), -p.y);
		}
	}
	uv = uv * uv_scale + uv_offset;
	uv = tiling ? fract(uv) : clamp(uv, vec2(0.0), vec2(1.0));
	int n_frames = max(frames, 1);
	int f = int(floor(max(TIME + time_offset, 0.0) * fps)) % n_frames;
	vec2 tex_size = vec2(textureSize(strip_texture, 0));
	float fw = tex_size.x / float(n_frames);
	// half a texel inside the frame: no texel of the neighboring frame shows at the edges
	float ux = clamp(uv.x * fw, 0.5, fw - 0.5);
	float vy = clamp(uv.y * tex_size.y, 0.5, tex_size.y - 0.5);
	vec2 strip_uv = vec2((float(f) * fw + ux) / tex_size.x, vy / tex_size.y);
	vec4 c = texture(strip_texture, strip_uv);
	if (alpha_cutout && c.a < alpha_cutout_threshold) {
		discard;
	}
	if (unshaded) {
		ALBEDO = vec3(0.0);
		SPECULAR = 0.0;
		EMISSION = c.rgb;
	} else {
		ALBEDO = c.rgb;
		SPECULAR = specular;
		EMISSION = (use_emission_texture ? frame_emission(strip_uv) : c.rgb) * emission_energy;
	}
	ROUGHNESS = roughness;
}

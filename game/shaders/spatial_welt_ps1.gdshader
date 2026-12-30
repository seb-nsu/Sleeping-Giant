shader_type spatial;
render_mode cull_back, depth_draw_opaque, specular_disabled;

// PS1-Look für alle Modelle (Forward+): Ecken rasten auf ein grobes Raster ein, die Oberfläche bekommt aus
// ihrer Lage im Modell grobe Farbkörner. Gemalte Modelle aus Blockbench bringen stattdessen eine Textur mit. Nach dem Shader aus Two behind the wheel.
// Aufwand: zwei Rauschabfragen je Bildpunkt.

uniform vec4 albedo : source_color = vec4(1.0);
/// Gemalte Textur. Ohne Textur weiß, dann zählt nur albedo.
uniform sampler2D painted : source_color, filter_nearest, repeat_disable, hint_default_white;
uniform float glow = 0.0;
/// Körner je Meter im Modell und Streckung je Achse (Holzmaserung läuft längs).
uniform vec3 grain_scale = vec3(9.0);
uniform float grain : hint_range(0.0, 1.0) = 0.25;
uniform float patches : hint_range(0.0, 1.0) = 0.2;
uniform float snap_height = 540.0;
/// Vergoldet das ganze Teil, für die gekaufte Pracht.
uniform float gilt : hint_range(0.0, 1.0) = 0.0;
/// Lässt Wege und Seile zurücktreten, solange man keinen braucht.
instance uniform float pale : hint_range(0.0, 1.0) = 0.0;

varying vec3 model_position;

float hash(vec3 p) {
	p = fract(p * vec3(0.1031, 0.1030, 0.0973));
	p += dot(p, p.yxz + 33.33);
	return fract((p.x + p.y) * p.z);
}

float value_noise(vec3 p) {
	vec3 i = floor(p);
	vec3 f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	return mix(
		mix(mix(hash(i), hash(i + vec3(1, 0, 0)), f.x), mix(hash(i + vec3(0, 1, 0)), hash(i + vec3(1, 1, 0)), f.x), f.y),
		mix(mix(hash(i + vec3(0, 0, 1)), hash(i + vec3(1, 0, 1)), f.x), mix(hash(i + vec3(0, 1, 1)), hash(i + vec3(1, 1, 1)), f.x), f.y), f.z);
}

void vertex() {
	model_position = VERTEX;
	vec4 clip = PROJECTION_MATRIX * (MODELVIEW_MATRIX * vec4(VERTEX, 1.0));
	vec2 grid = vec2(snap_height * VIEWPORT_SIZE.x / VIEWPORT_SIZE.y, snap_height) * 0.5;
	clip.xy = round(clip.xy / clip.w * grid) / grid * clip.w;
	POSITION = clip;
}

void fragment() {
	// Leicht verschoben, damit Flächen genau auf einer Rasterebene nicht flimmern.
	vec3 cell = floor(model_position * grain_scale + 0.013);
	float fine = hash(cell + 100.0) - 0.5;
	float broad = value_noise(cell * 0.13 + 50.0) - 0.5;
	vec3 base = albedo.rgb * texture(painted, UV).rgb;
	float light = dot(base, vec3(0.30, 0.59, 0.11));
	base = mix(base, vec3(1.0, 0.70, 0.16) * (0.22 + 1.5 * light), gilt);
	base = mix(base, vec3(0.085, 0.105, 0.15) + 0.22 * light, pale * 0.62);
	ALBEDO = base * (1.0 + fine * grain + broad * 2.0 * patches);
	ROUGHNESS = 1.0;
	EMISSION = base * glow;
}

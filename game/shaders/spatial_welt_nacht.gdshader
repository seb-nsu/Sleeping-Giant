shader_type spatial;
render_mode unshaded, shadows_disabled, fog_disabled;

// Nachthimmel als Kulisse hinter der Szene: Verlauf, Sterne und Mond. Ein echter Himmel wäre mit der
// orthografischen Kamera einfarbig. UV läuft von links oben nach rechts unten. Forward+, geringer Aufwand.

uniform vec3 top_color : source_color = vec3(0.018, 0.026, 0.075);
uniform vec3 low_color : source_color = vec3(0.13, 0.17, 0.31);
uniform vec3 moon_color : source_color = vec3(0.93, 0.92, 0.80);
/// Größe der Kulisse in Metern, Lage und Halbmesser des Monds ebenso, gemessen von links oben.
uniform vec2 size = vec2(120.0, 60.0);
uniform vec2 moon = vec2(70.0, 30.0);
uniform float moon_radius = 1.0;
/// Höhe des Horizonts in der Kulisse, von oben.
uniform float horizon = 40.0;

float hash(vec2 p) {
	vec3 q = fract(vec3(p.xyx) * 0.1031);
	q += dot(q, q.yzx + 33.33);
	return fract((q.x + q.y) * q.z);
}

void fragment() {
	vec2 at = UV * size;
	vec3 sky = mix(top_color, low_color, pow(clamp(at.y / horizon, 0.0, 1.0), 3.0));

	vec2 cell = floor(at / 0.7);
	vec2 star = (cell + 0.2 + 0.6 * vec2(hash(cell + 7.0), hash(cell + 19.0))) * 0.7;
	float bright = step(0.80, hash(cell)) * (0.35 + 0.65 * hash(cell + 3.0));
	float twinkle = 0.75 + 0.25 * sin(TIME * (1.0 + 2.0 * hash(cell + 5.0)) + 40.0 * hash(cell + 11.0));
	sky += vec3(0.8, 0.85, 1.0) * bright * twinkle * step(distance(at, star), 0.028 + 0.02 * bright);

	float away = distance(at, moon);
	float crater = step(distance(at, moon + vec2(-0.3, 0.2) * moon_radius), 0.22 * moon_radius)
		+ step(distance(at, moon + vec2(0.35, -0.3) * moon_radius), 0.15 * moon_radius);
	sky += moon_color * 0.16 * exp(-max(0.0, away - moon_radius) * 0.75);
	ALBEDO = mix(sky, moon_color * (1.0 - 0.13 * crater), step(away, moon_radius));
}

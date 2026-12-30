shader_type canvas_item;

// Grobe Bildpunkte und 15-Bit-Farben mit geordnetem Dithering über dem 3D-Bild, unter der Oberfläche.
// Nach ps1_post aus Two behind the wheel. Ein Texturzugriff je Bildpunkt.

uniform sampler2D screen : hint_screen_texture, filter_nearest;
/// Angestrebte Bildhöhe in groben Punkten. Der Faktor bleibt ganzzahlig, damit alle Punkte gleich groß sind.
uniform float target_height = 480.0;
uniform float levels = 31.0;

const float BAYER[16] = float[16](
	0.0 / 16.0, 8.0 / 16.0, 2.0 / 16.0, 10.0 / 16.0,
	12.0 / 16.0, 4.0 / 16.0, 14.0 / 16.0, 6.0 / 16.0,
	3.0 / 16.0, 11.0 / 16.0, 1.0 / 16.0, 9.0 / 16.0,
	15.0 / 16.0, 7.0 / 16.0, 13.0 / 16.0, 5.0 / 16.0);

void fragment() {
	// Dieselbe Rechnung steht in PixelLayer.cs, danach richtet sich die Auflösung der 3D-Szene.
	float size = max(1.0, roundEven(1.0 / SCREEN_PIXEL_SIZE.y / target_height));
	vec2 dot_index = floor(SCREEN_UV / SCREEN_PIXEL_SIZE / size);
	vec3 c = texture(screen, (dot_index + 0.5) * size * SCREEN_PIXEL_SIZE).rgb;
	ivec2 p = ivec2(dot_index) % 4;
	float d = (BAYER[p.y * 4 + p.x] - 0.5) / levels;
	COLOR = vec4(floor((c + d) * levels + 0.5) / levels, 1.0);
}

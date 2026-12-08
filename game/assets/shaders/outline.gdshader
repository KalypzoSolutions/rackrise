// Comic-Umriss (D-008, docs/MODELLE.md 2.3): Rückseiten leicht aufgeblasen und dunkel gezeichnet ("inverted hull").
// Wird als material_overlay auf jedes Modell-Mesh gelegt (siehe Models.cs).
shader_type spatial;
render_mode unshaded, cull_front, depth_draw_opaque;

// Farbe "tinte" aus der Palette in docs/MODELLE.md
uniform vec4 outline_color : source_color = vec4(0.118, 0.106, 0.180, 1.0);
// Breite in Metern
uniform float width = 0.006;

void vertex() {
	VERTEX += NORMAL * width;
}

void fragment() {
	ALBEDO = outline_color.rgb;
}

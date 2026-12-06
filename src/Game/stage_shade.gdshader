shader_type canvas_item;
void fragment() {
    float edge = 0.39 * pow(1.0 - UV.y, 5.0) + 0.28 * pow(UV.y, 6.0);
    COLOR = vec4(0.025, 0.03, 0.06, edge);
}

shader_type spatial;

const uint WATER_LAYER = 2u;

uniform sampler2D atlas : source_color, filter_linear, repeat_disable;
uniform float roughness : hint_range(0.0, 1.0) = 0.88;

varying float world_height;

void vertex() {
	world_height = (MODEL_MATRIX * vec4(VERTEX, 1.0)).y;
}

void fragment() {
	// 물을 그리지 않는 반사 카메라에서는 수면 아래를 버린다
	if ((CAMERA_VISIBLE_LAYERS & WATER_LAYER) == 0u && world_height < 0.0) discard;

	ALBEDO = texture(atlas, UV).rgb;
	ROUGHNESS = roughness;
	SPECULAR = 0.3;
}

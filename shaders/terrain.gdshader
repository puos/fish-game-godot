shader_type spatial;

const uint WATER_LAYER = 2u;

uniform vec3 sand_color : source_color = vec3(0.76, 0.66, 0.46);
uniform vec3 grass_color : source_color = vec3(0.28, 0.44, 0.17);
uniform float caustics_scale : hint_range(0.05, 3.0) = 0.7;
uniform float caustics_strength : hint_range(0.0, 5.0) = 1.0;
uniform float caustics_depth : hint_range(0.5, 20.0) = 5.0;

varying vec3 world_position;
varying vec3 world_normal;

vec2 cell_offset(vec2 cell) {
	vec2 h = fract(sin(vec2(dot(cell, vec2(127.1, 311.7)), dot(cell, vec2(269.5, 183.3)))) * 43758.5453);
	return 0.5 + 0.4 * sin(TIME * 0.9 + TAU * h);
}

// 셀 경계만 밝은 무늬로 물결 빛을 흉내 낸다
float caustics(vec2 p) {
	vec2 cell = floor(p);
	float nearest = 8.0;
	float second = 8.0;
	for (int y = -1; y <= 1; y++) {
		for (int x = -1; x <= 1; x++) {
			vec2 neighbor = cell + vec2(float(x), float(y));
			float d = distance(p, neighbor + cell_offset(neighbor));
			second = min(second, max(nearest, d));
			nearest = min(nearest, d);
		}
	}
	return exp(-(second - nearest) * 9.0);
}

void vertex() {
	world_position = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	world_normal = normalize(MODEL_NORMAL_MATRIX * NORMAL);
}

void fragment() {
	// 물을 그리지 않는 반사 카메라에서는 수면 아래를 버린다
	if ((CAMERA_VISIBLE_LAYERS & WATER_LAYER) == 0u && world_position.y < 0.0) discard;

	float grass = smoothstep(0.7, 1.4, world_position.y);
	vec3 color = mix(sand_color, grass_color, grass);

	float depth = -world_position.y;
	float light_reach = clamp(depth * 3.0, 0.0, 1.0) * exp(-max(depth, 0.0) / caustics_depth) * world_normal.y;
	color *= 1.0 + caustics(world_position.xz * caustics_scale) * caustics_strength * light_reach;

	ALBEDO = color;
	ROUGHNESS = 0.95;
	SPECULAR = 0.2;
}

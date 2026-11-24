shader_type canvas_item;

// Battle backdrop: chunky pixel-art sky, drifting clouds, hills and a grass floor.
// BattleController.cs fills in `blocks`, `horizon` and the two shadows so the
// ground lines up with where the fighters really stand.

uniform vec2 blocks = vec2(192.0, 108.0);   // how many chunky pixels fit across and down
uniform float horizon = 0.40;               // where the grass starts (0 = top, 1 = bottom)
uniform vec4 shadow_a = vec4(0.0);          // x, y, radius x, radius y (screen fractions); 0 = off
uniform vec4 shadow_b = vec4(0.0);

uniform vec4 sky_top : source_color = vec4(0.30, 0.60, 0.92, 1.0);
uniform vec4 sky_bottom : source_color = vec4(0.80, 0.94, 1.0, 1.0);
uniform vec4 hill_far : source_color = vec4(0.58, 0.78, 0.74, 1.0);
uniform vec4 hill_near : source_color = vec4(0.40, 0.66, 0.50, 1.0);
uniform vec4 grass_light : source_color = vec4(0.62, 0.86, 0.38, 1.0);
uniform vec4 grass_mid : source_color = vec4(0.40, 0.70, 0.30, 1.0);
uniform vec4 grass_dark : source_color = vec4(0.25, 0.52, 0.28, 1.0);

float hash21(vec2 p) {
	p = fract(p * vec2(123.34, 456.21));
	p += dot(p, p + 45.32);
	return fract(p.x * p.y);
}

float vnoise(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	float a = hash21(i);
	float b = hash21(i + vec2(1.0, 0.0));
	float c = hash21(i + vec2(0.0, 1.0));
	float d = hash21(i + vec2(1.0, 1.0));
	return mix(mix(a, b, f.x), mix(c, d, f.x), f.y);
}

float cloud_field(vec2 c) {
	return vnoise(vec2(c.x * 0.045, c.y * 0.16)) * 0.7 + vnoise(vec2(c.x * 0.10 + 9.0, c.y * 0.32)) * 0.3;
}

float shadow_mask(vec2 p, vec4 s) {
	if (s.z <= 0.0001) {
		return 0.0;
	}
	vec2 q = (p - s.xy) / s.zw;
	return step(length(q), 1.0);
}

void fragment() {
	// Everything is drawn per chunky pixel, so it matches the pixel-art sprites.
	vec2 cell = floor(UV * blocks);
	vec2 p = (cell + 0.5) / blocks;
	float aspect = blocks.x / blocks.y;

	// Sky, in a few visible bands.
	float sky_t = clamp(p.y / max(horizon, 0.01), 0.0, 1.0);
	sky_t = floor(sky_t * 8.0) / 8.0;
	vec3 col = mix(sky_top.rgb, sky_bottom.rgb, sky_t);

	// Sun with a soft ring around it.
	float sun_r = length((p - vec2(0.84, 0.16)) * vec2(aspect, 1.0));
	col += vec3(1.0, 0.9, 0.5) * 0.14 * step(sun_r, 0.09);
	col = mix(col, vec3(1.0, 0.96, 0.62), step(sun_r, 0.05));

	// Clouds drift one chunky pixel at a time. The underside is shaded.
	vec2 cp = vec2(cell.x - floor(TIME * 1.5), cell.y);
	float in_sky = step(p.y, horizon * 0.78);
	float cloud = step(0.60, cloud_field(cp)) * in_sky;
	float cloud_below = step(0.60, cloud_field(cp + vec2(0.0, 1.0)));
	vec3 cloud_col = mix(vec3(0.80, 0.88, 0.97), vec3(1.0), cloud_below);
	col = mix(col, cloud_col, cloud);

	// Two layers of hills behind the grass.
	float x = p.x * aspect;
	float far_top = horizon - (0.11 + 0.05 * sin(x * 2.3 + 1.0) + 0.03 * sin(x * 5.1 + 0.4));
	float near_top = horizon - (0.045 + 0.035 * sin(x * 3.7 + 2.2) + 0.02 * sin(x * 8.3));
	col = mix(col, hill_far.rgb, step(far_top, p.y));
	col = mix(col, hill_near.rgb, step(near_top, p.y));

	// Grass floor: a bright front edge, tufts, and darker bands toward the bottom.
	if (p.y >= horizon) {
		float depth = clamp((p.y - horizon) / max(1.0 - horizon, 0.01), 0.0, 1.0);
		vec3 g = grass_mid.rgb;
		g = mix(g, grass_light.rgb, step(p.y, horizon + 1.5 / blocks.y));
		g = mix(g, grass_dark.rgb, floor(depth * 4.0) / 4.0 * 0.55);
		float h = hash21(cell);
		g = mix(g, grass_light.rgb, step(0.965, h) * 0.7);
		g = mix(g, grass_dark.rgb, step(h, 0.03) * 0.6);
		col = g;

		// Soft shadows under the two fighters.
		float s = max(shadow_mask(p, shadow_a), shadow_mask(p, shadow_b));
		col = mix(col, col * 0.62, s);
	}

	COLOR = vec4(col, 1.0);
}

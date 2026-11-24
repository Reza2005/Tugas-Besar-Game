shader_type canvas_item;

// Animated title-screen backdrop: night sky, twinkling stars, drifting embers,
// dark hills and a slowly turning ring that chases its own tail.

uniform vec4 sky_top : source_color = vec4(0.03, 0.02, 0.12, 1.0);
uniform vec4 sky_mid : source_color = vec4(0.20, 0.08, 0.34, 1.0);
uniform vec4 sky_low : source_color = vec4(0.90, 0.40, 0.28, 1.0);
uniform vec4 ground_color : source_color = vec4(0.02, 0.01, 0.05, 1.0);
uniform vec4 ring_color : source_color = vec4(1.0, 0.78, 0.35, 1.0);
uniform vec4 ember_color : source_color = vec4(1.0, 0.62, 0.25, 1.0);
uniform float ring_radius = 0.40;
uniform float ring_speed = 0.12;

float hash21(vec2 p) {
	p = fract(p * vec2(123.34, 456.21));
	p += dot(p, p + 45.32);
	return fract(p.x * p.y);
}

void fragment() {
	vec2 uv = UV;
	float aspect = SCREEN_PIXEL_SIZE.y / SCREEN_PIXEL_SIZE.x;

	// Sky: dark at the top, a warm glow near the horizon.
	vec3 col = mix(sky_top.rgb, sky_mid.rgb, smoothstep(0.0, 0.65, uv.y));
	col = mix(col, sky_low.rgb, smoothstep(0.62, 1.0, uv.y) * 0.85);

	// Twinkling stars in the upper sky.
	vec2 sp = vec2(uv.x * aspect, uv.y) * 45.0;
	vec2 cell = floor(sp);
	vec2 f = fract(sp) - 0.5;
	float h = hash21(cell);
	vec2 jitter = (vec2(hash21(cell + 7.0), hash21(cell + 13.0)) - 0.5) * 0.6;
	float d = length(f - jitter);
	float star_size = 0.07 + 0.10 * fract(h * 17.0);
	float twinkle = 0.5 + 0.5 * sin(TIME * (1.0 + 3.0 * fract(h * 31.0)) + h * 40.0);
	float star = step(0.90, h) * smoothstep(star_size, 0.0, d) * twinkle;
	star *= 1.0 - smoothstep(0.0, 0.75, uv.y);
	col += vec3(star);

	// The ring: thin tail, thick head, turning slowly. Only the ring body
	// fades along its length; the glow stays even so it has no hard edge.
	vec2 p = (uv - vec2(0.5)) * vec2(aspect, 1.0);
	float r = length(p);
	float t = fract((atan(p.y, p.x) + TIME * ring_speed) / TAU);
	float body = 0.006 + 0.026 * t;
	float dist = abs(r - ring_radius);
	float ring = smoothstep(body, body * 0.3, dist);
	float glow = exp(-dist * 16.0) * 0.18;
	float fade = 0.15 + 0.85 * t;
	col += ring_color.rgb * (ring * 0.65 * fade + glow);

	// Dark rolling hills along the bottom.
	float x = uv.x * aspect;
	float hills = 0.88 + 0.028 * sin(x * 5.0 + 0.5) + 0.018 * sin(x * 11.0 + 1.3);
	col = mix(col, ground_color.rgb, step(hills, uv.y));

	// Embers drifting upward, in three layers.
	for (int i = 0; i < 3; i++) {
		float fi = float(i);
		vec2 g = vec2(x, uv.y) * (9.0 + fi * 6.0);
		g.y += TIME * (0.45 + 0.25 * fi);
		vec2 id = floor(g);
		vec2 gv = fract(g) - 0.5;
		float rnd = hash21(id + fi * 9.1);
		vec2 off = vec2(sin(TIME * (0.6 + rnd) + rnd * 20.0) * 0.22, 0.0);
		off += (vec2(hash21(id + 3.7), hash21(id + 8.3)) - 0.5) * 0.5;
		float spark = step(0.74, rnd) * smoothstep(0.10, 0.0, length(gv - off));
		float flicker = 0.6 + 0.4 * sin(TIME * 4.0 + rnd * 50.0);
		col += ember_color.rgb * spark * flicker * smoothstep(0.15, 1.0, uv.y) * 0.9;
	}

	// Soft vignette.
	float vig = smoothstep(1.15, 0.35, length((uv - 0.5) * vec2(aspect * 0.8, 1.0)));
	col *= mix(0.65, 1.0, vig);

	COLOR = vec4(col, 1.0);
}

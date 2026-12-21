/*{
	"DESCRIPTION": "LED tiles work as audio level meters. Link Level 1-8 to audio with Millumin's Audio interaction (one level or frequency band per meter).",
	"CREDIT": "BEAM Events",
	"ISFVSN": "2",
	"CATEGORIES": ["Generator", "Test Pattern"],
	"INPUTS": [
		{ "NAME": "level1",      "LABEL": "Level 1",               "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0 },
		{ "NAME": "level2",      "LABEL": "Level 2",               "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0 },
		{ "NAME": "level3",      "LABEL": "Level 3",               "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0 },
		{ "NAME": "level4",      "LABEL": "Level 4",               "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0 },
		{ "NAME": "level5",      "LABEL": "Level 5",               "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0 },
		{ "NAME": "level6",      "LABEL": "Level 6",               "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0 },
		{ "NAME": "level7",      "LABEL": "Level 7",               "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0 },
		{ "NAME": "level8",      "LABEL": "Level 8",               "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0 },
		{ "NAME": "demo",        "LABEL": "Demo (no audio needed)", "TYPE": "bool", "DEFAULT": false },
		{ "NAME": "meterCount",  "LABEL": "Meters",                "TYPE": "long",  "DEFAULT": 8, "VALUES": [1, 2, 3, 4, 5, 6, 7, 8], "LABELS": ["1", "2", "3", "4", "5", "6", "7", "8"] },
		{ "NAME": "direction",   "LABEL": "Meters Go",             "TYPE": "long",  "DEFAULT": 0, "VALUES": [0, 1, 2, 3], "LABELS": ["Up", "Down", "Left To Right", "Right To Left"] },
		{ "NAME": "gain",        "LABEL": "Gain",                  "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 8.0 },
		{ "NAME": "scale",       "LABEL": "Scale",                 "TYPE": "long",  "DEFAULT": 0, "VALUES": [0, 1, 2, 3], "LABELS": ["Linear", "Decibels (bottom = -36 dB)", "Decibels (bottom = -48 dB)", "Decibels (bottom = -60 dB)"] },
		{ "NAME": "fallTime",    "LABEL": "Fall Time (s)",         "TYPE": "float", "DEFAULT": 0.5, "MIN": 0.0, "MAX": 5.0 },
		{ "NAME": "showPeak",    "LABEL": "Peak Hold",             "TYPE": "bool",  "DEFAULT": true },
		{ "NAME": "peakHold",    "LABEL": "Peak Hold Time (s)",    "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 10.0 },
		{ "NAME": "segsPerTile", "LABEL": "Steps Per Tile",        "TYPE": "long",  "DEFAULT": 1, "VALUES": [1, 2, 3, 4, 6, 8, 12, 16], "LABELS": ["1", "2", "3", "4", "6", "8", "12", "16"] },
		{ "NAME": "fadeTop",     "LABEL": "Fade Top Step",         "TYPE": "bool",  "DEFAULT": true },
		{ "NAME": "yellowAt",    "LABEL": "Yellow From (0-1)",     "TYPE": "float", "DEFAULT": 0.6,  "MIN": 0.0, "MAX": 1.0 },
		{ "NAME": "redAt",       "LABEL": "Red From (0-1)",        "TYPE": "float", "DEFAULT": 0.82, "MIN": 0.0, "MAX": 1.0 },
		{ "NAME": "colorLow",    "LABEL": "Low Colour",            "TYPE": "color", "DEFAULT": [0.0, 1.0, 0.1, 1.0] },
		{ "NAME": "colorMid",    "LABEL": "Middle Colour",         "TYPE": "color", "DEFAULT": [1.0, 0.85, 0.0, 1.0] },
		{ "NAME": "colorHigh",   "LABEL": "High Colour",           "TYPE": "color", "DEFAULT": [1.0, 0.05, 0.0, 1.0] },
		{ "NAME": "unlit",       "LABEL": "Unlit Tile Brightness", "TYPE": "float", "DEFAULT": 0.1,  "MIN": 0.0, "MAX": 1.0 },
		{ "NAME": "gridMode",    "LABEL": "Grid Size From",        "TYPE": "long",  "DEFAULT": 0, "VALUES": [0, 1], "LABELS": ["Tile Resolution (px)", "Columns & Rows"] },
		{ "NAME": "tileWidth",   "LABEL": "Tile Width (px)",       "TYPE": "float", "DEFAULT": 192.0, "MIN": 8.0, "MAX": 2048.0 },
		{ "NAME": "tileHeight",  "LABEL": "Tile Height (px)",      "TYPE": "float", "DEFAULT": 192.0, "MIN": 8.0, "MAX": 2048.0 },
		{ "NAME": "columns",     "LABEL": "Columns",               "TYPE": "float", "DEFAULT": 10.0, "MIN": 1.0, "MAX": 64.0 },
		{ "NAME": "rows",        "LABEL": "Rows",                  "TYPE": "float", "DEFAULT": 6.0,  "MIN": 1.0, "MAX": 64.0 },
		{ "NAME": "showLabels",  "LABEL": "Tile Numbers",          "TYPE": "bool",  "DEFAULT": true },
		{ "NAME": "showBorders", "LABEL": "Tile Borders",          "TYPE": "bool",  "DEFAULT": true },
		{ "NAME": "ledTexture",  "LABEL": "LED Pixel Texture",     "TYPE": "float", "DEFAULT": 0.25, "MIN": 0.0, "MAX": 1.0 },
		{ "NAME": "ledPitch",    "LABEL": "LEDs Per Tile Side",    "TYPE": "float", "DEFAULT": 16.0, "MIN": 2.0, "MAX": 128.0 }
	],
	"PASSES": [
		{ "TARGET": "meterState", "PERSISTENT": true, "FLOAT": true },
		{ }
	]
}*/

// How it works
//   Pass 0 keeps a memory picture split into 9 upright bands: band 0-7 = one meter each
//   (r = level now, g = peak, b = seconds the peak has been held), band 8 = the clock.
//   Wide bands read at their middle, not single pixels: in Millumin a 9x1 picture read
//   pixel by pixel bled the clock into the meters and they lit up with no audio.
//   Pass 1 draws the tiles. If the memory picture is ever empty the meters still follow
//   the levels directly, just without fall time and peak hold.

#define STATE_W 9.0

// ---------- levels ----------
float rawLevel(float i) {
	if (i < 0.5) return level1;
	if (i < 1.5) return level2;
	if (i < 2.5) return level3;
	if (i < 3.5) return level4;
	if (i < 4.5) return level5;
	if (i < 5.5) return level6;
	if (i < 6.5) return level7;
	return level8;
}

float hash1(float n) { return fract(sin(n * 127.1) * 43758.5453); }

// made-up music so the pattern can be checked with no audio connected
float demoLevel(float i) {
	float t = TIME;
	float beat = pow(1.0 - fract(t * 2.0), 3.0);            // 120 bpm kick
	float snare = pow(1.0 - fract(t + 0.5), 4.0);           // back beat
	float n = floor(t * 9.0), f = fract(t * 9.0);
	float sparkle = mix(hash1(n + i * 17.0), hash1(n + 1.0 + i * 17.0), f * f * (3.0 - 2.0 * f));
	float low = 1.0 - i / 7.0;
	float swell = 0.5 + 0.5 * sin(t * 0.7 + i * 0.9);
	float v = 0.12 + 0.6 * beat * low + 0.45 * snare * (1.0 - abs(i - 4.0) / 4.0) + 0.38 * sparkle * (0.4 + 0.6 * swell);
	return clamp(v, 0.0, 1.0);
}

// 0-1 position on the meter for meter i
float meterLevel(float i) {
	float v = demo ? max(demoLevel(i), rawLevel(i)) : rawLevel(i);
	v = max(v * gain, 0.0);
	float sc = float(scale);
	if (sc > 0.5) {
		float range = sc < 1.5 ? 36.0 : (sc < 2.5 ? 48.0 : 60.0);
		float db = 20.0 * log(max(v, 0.000001)) / log(10.0);
		v = 1.0 + db / range;
	}
	return clamp(v, 0.0, 1.0);
}

vec4 readState(float i) {
	vec4 s = IMG_NORM_PIXEL(meterState, vec2((i + 0.5) / STATE_W, 0.5));
	// a new memory picture can hold rubbish: anything that is not a sane number counts as empty
	if (!(s.r >= 0.0 && s.r <= 1.0)) s.r = 0.0;
	if (!(s.g >= 0.0 && s.g <= 1.0)) s.g = 0.0;
	if (!(s.b >= 0.0 && s.b <= 60.0)) s.b = 60.0;
	return s;
}

// ---------- 3x5 pixel font ----------
float digitCode(float d) {
	if (d < 0.5) return 31599.0;
	if (d < 1.5) return 11415.0;
	if (d < 2.5) return 29671.0;
	if (d < 3.5) return 29647.0;
	if (d < 4.5) return 23497.0;
	if (d < 5.5) return 31183.0;
	if (d < 6.5) return 31215.0;
	if (d < 7.5) return 29257.0;
	if (d < 8.5) return 31727.0;
	return 31695.0;
}

// g: glyph cell coords, x 0..3 left to right, y 0..5 top to bottom
float glyph(float code, vec2 g) {
	if (g.x < 0.0 || g.x >= 3.0 || g.y < 0.0 || g.y >= 5.0) return 0.0;
	float bit = (4.0 - floor(g.y)) * 3.0 + (2.0 - floor(g.x));
	return mod(floor(code / pow(2.0, bit)), 2.0);
}

float numDigits(float n) { return n >= 10.0 ? 2.0 : 1.0; }

float digitAt(float n, float k) {
	if (n >= 10.0) return k < 0.5 ? floor(n / 10.0) : mod(n, 10.0);
	return n;
}

// draws "a,b"
float label(vec2 p, float a, float b) {
	if (p.x < 0.0) return 0.0;
	float ci = floor(p.x / 4.0);
	vec2 g = vec2(p.x - ci * 4.0, p.y);
	float aD = numDigits(a);
	float bD = numDigits(b);
	float code;
	if (ci < aD) {
		code = digitCode(digitAt(a, ci));
	} else if (ci < aD + 0.5) {
		code = 20.0; // comma
	} else {
		float k = ci - aD - 1.0;
		if (k >= bD) return 0.0;
		code = digitCode(digitAt(b, k));
	}
	return glyph(code, g);
}

// ---------- pass 0: meter memory ----------
vec4 updateState() {
	float i = min(floor(isf_FragNormCoord.x * STATE_W), STATE_W - 1.0);
	float now = fract(TIME);
	if (i > 7.5) return vec4(now, 0.0, 0.0, 1.0);

	// time since the last frame, from our own stored clock
	float dt = fract(now - readState(8.0).r + 1.0);
	if (dt > 0.25) dt = 0.25;

	vec4 prev = readState(i);
	float target = meterLevel(i);

	// rises at once, falls over Fall Time (full scale to zero)
	float fall = fallTime > 0.001 ? dt / fallTime : 1.0;
	float lev = max(target, prev.r - fall);

	float peak = prev.g, held = prev.b + dt;
	if (lev >= peak) { peak = lev; held = 0.0; }
	else if (held > peakHold) peak = max(lev, peak - dt * 1.2);

	return vec4(clamp(lev, 0.0, 1.0), clamp(peak, 0.0, 1.0), min(held, 60.0), 1.0);
}

// ---------- pass 1: the wall ----------
vec3 drawWall() {
	vec2 px = gl_FragCoord.xy;
	vec2 R = RENDERSIZE;
	vec2 tilePx;
	float cols, rws;
	if (float(gridMode) < 0.5) {
		tilePx = max(vec2(tileWidth, tileHeight), vec2(4.0));
		cols = clamp(ceil(R.x / tilePx.x - 0.001), 1.0, 64.0);
		rws  = clamp(ceil(R.y / tilePx.y - 0.001), 1.0, 64.0);
	} else {
		cols = clamp(floor(columns + 0.5), 1.0, 64.0);
		rws  = clamp(floor(rows + 0.5), 1.0, 64.0);
		tilePx = R / vec2(cols, rws);
	}
	// the grid starts at the top-left like an LED processor map
	vec2 origin = vec2(0.0, R.y - rws * tilePx.y);
	vec2 q = px - origin;
	vec2 cell = clamp(floor(q / tilePx), vec2(0.0), vec2(cols, rws) - 1.0);
	vec2 l = q / tilePx - cell;              // 0..1 inside the tile, y up
	float c = cell.x;
	float rowTop = rws - 1.0 - cell.y;       // 0 = top row

	// which meter this tile belongs to, and how far along it sits
	float d = float(direction);
	float across, acrossN, along, alongN, la;
	if (d < 0.5)      { across = c;      acrossN = cols; along = cell.y;         alongN = rws;  la = l.y; }
	else if (d < 1.5) { across = c;      acrossN = cols; along = rowTop;         alongN = rws;  la = 1.0 - l.y; }
	else if (d < 2.5) { across = rowTop; acrossN = rws;  along = c;              alongN = cols; la = l.x; }
	else              { across = rowTop; acrossN = rws;  along = cols - 1.0 - c; alongN = cols; la = 1.0 - l.x; }

	float meters = min(clamp(float(meterCount), 1.0, 8.0), acrossN);
	float m = min(floor(across * meters / acrossN), meters - 1.0);

	float S = clamp(float(segsPerTile), 1.0, 16.0);
	float sInTile = min(floor(la * S), S - 1.0);
	float seg = along * S + sInTile;         // 0 = first step of the meter
	float total = alongN * S;

	vec4 st = readState(m);
	float lev = max(st.r, meterLevel(m));
	float peak = max(st.g, lev);

	float lit = fadeTop ? clamp(lev * total - seg, 0.0, 1.0) : step(seg + 0.5, lev * total);
	float peakSeg = ceil(peak * total - 0.5) - 1.0;   // nearest whole step, so it does not hide the fading top step
	if (showPeak && peak > 0.004 && abs(peakSeg - seg) < 0.5) lit = 1.0;

	float f = (seg + 0.5) / total;
	vec3 zone = f < yellowAt ? colorLow.rgb : (f < redAt ? colorMid.rgb : colorHigh.rgb);

	vec3 col = zone * mix(clamp(unlit, 0.0, 1.0), 1.0, lit);

	// LED dots
	vec2 dotf = fract(l * ledPitch) - 0.5;
	float dotm = smoothstep(0.5, 0.25, length(dotf));
	col *= mix(1.0, 0.55 + 0.6 * dotm, ledTexture);

	vec2 lp = l * tilePx;
	float tmin = min(tilePx.x, tilePx.y);

	// dark gap between the steps inside a tile
	if (S > 1.5) {
		float alongPx = (d < 1.5 ? tilePx.y : tilePx.x) / S;
		float sl = fract(la * S) * alongPx;
		float gap = max(1.0, alongPx * 0.06);
		if (min(sl, alongPx - sl) < gap) col = vec3(0.0);
	}

	if (showLabels) {
		float g = tmin * 0.034;
		vec2 tp = vec2(lp.x - g * 0.8, (tilePx.y - lp.y) - g * 0.8) / g;
		vec3 ink = mix(vec3(0.75), vec3(0.0), lit);
		col = mix(col, ink, label(tp, rowTop + 1.0, c + 1.0));
	}

	if (showBorders) {
		vec2 e = min(lp, tilePx - lp);
		float bw = max(1.0, tmin * 0.006);
		if (min(e.x, e.y) < bw) col = mix(vec3(0.22), mix(zone, vec3(1.0), 0.6), lit);
	}
	return col;
}

void main() {
	if (PASSINDEX == 0) gl_FragColor = updateState();
	else gl_FragColor = vec4(drawWall(), 1.0);
}

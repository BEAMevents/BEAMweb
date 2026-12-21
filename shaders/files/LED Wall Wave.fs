/*{
	"DESCRIPTION": "LED tiles crash onto the wall in a wave sweeping left to right, hold, then wash away the same way.",
	"CREDIT": "BEAM Events",
	"ISFVSN": "2",
	"CATEGORIES": ["Generator", "Test Pattern"],
	"INPUTS": [
		{ "NAME": "inStyle",        "LABEL": "Crash In Style",       "TYPE": "long",  "DEFAULT": 0, "VALUES": [0, 1, 2, 3], "LABELS": ["Drop (bounce)", "Fly In (slam)", "Flip", "Pop"] },
		{ "NAME": "outStyle",       "LABEL": "Wash Out Style",       "TYPE": "long",  "DEFAULT": 0, "VALUES": [0, 1, 2, 3], "LABELS": ["Fall Away", "Fly Out", "Flip", "Shrink"] },
		{ "NAME": "reverseDir",     "LABEL": "Right To Left",        "TYPE": "bool",  "DEFAULT": false },
		{ "NAME": "gridMode",       "LABEL": "Grid Size From",       "TYPE": "long",  "DEFAULT": 0, "VALUES": [0, 1], "LABELS": ["Tile Resolution (px)", "Columns & Rows"] },
		{ "NAME": "tileWidth",      "LABEL": "Tile Width (px)",      "TYPE": "float", "DEFAULT": 192.0, "MIN": 8.0, "MAX": 2048.0 },
		{ "NAME": "tileHeight",     "LABEL": "Tile Height (px)",     "TYPE": "float", "DEFAULT": 192.0, "MIN": 8.0, "MAX": 2048.0 },
		{ "NAME": "columns",        "LABEL": "Columns",              "TYPE": "float", "DEFAULT": 10.0, "MIN": 1.0, "MAX": 64.0 },
		{ "NAME": "rows",           "LABEL": "Rows",                 "TYPE": "float", "DEFAULT": 6.0,  "MIN": 1.0, "MAX": 64.0 },
		{ "NAME": "speed",          "LABEL": "Overall Speed",        "TYPE": "float", "DEFAULT": 1.0,  "MIN": 0.0, "MAX": 10.0 },
		{ "NAME": "waveTime",       "LABEL": "Wave Crossing (s)",    "TYPE": "float", "DEFAULT": 3.0,  "MIN": 0.1, "MAX": 60.0 },
		{ "NAME": "tileTime",       "LABEL": "Tile Motion (s)",      "TYPE": "float", "DEFAULT": 1.2,  "MIN": 0.1, "MAX": 10.0 },
		{ "NAME": "waveCurve",      "LABEL": "Wave Curl (columns)",  "TYPE": "float", "DEFAULT": 3.0,  "MIN": -10.0, "MAX": 10.0 },
		{ "NAME": "waveFreq",       "LABEL": "Wave Ripples",         "TYPE": "float", "DEFAULT": 1.0,  "MIN": 0.0, "MAX": 6.0 },
		{ "NAME": "randomness",     "LABEL": "Randomness",           "TYPE": "float", "DEFAULT": 0.6,  "MIN": 0.0, "MAX": 5.0 },
		{ "NAME": "holdFull",       "LABEL": "Hold When Full (s)",   "TYPE": "float", "DEFAULT": 3.0,  "MIN": 0.0, "MAX": 60.0 },
		{ "NAME": "holdEmpty",      "LABEL": "Hold When Empty (s)",  "TYPE": "float", "DEFAULT": 1.0,  "MIN": 0.0, "MAX": 60.0 },
		{ "NAME": "useManual",      "LABEL": "Manual Progress",      "TYPE": "bool",  "DEFAULT": false },
		{ "NAME": "manualProgress", "LABEL": "Progress (0-1)",       "TYPE": "float", "DEFAULT": 0.0,  "MIN": 0.0, "MAX": 1.0 },
		{ "NAME": "lightUp",        "LABEL": "Light Up On Impact",   "TYPE": "bool",  "DEFAULT": true },
		{ "NAME": "showLabels",     "LABEL": "Tile Numbers",         "TYPE": "bool",  "DEFAULT": true },
		{ "NAME": "showOverlay",    "LABEL": "Circles & Diagonals",  "TYPE": "bool",  "DEFAULT": true },
		{ "NAME": "showSlots",      "LABEL": "Empty Slot Outlines",  "TYPE": "bool",  "DEFAULT": true },
		{ "NAME": "ledTexture",     "LABEL": "LED Pixel Texture",    "TYPE": "float", "DEFAULT": 0.25, "MIN": 0.0, "MAX": 1.0 },
		{ "NAME": "ledPitch",       "LABEL": "LEDs Per Tile Side",   "TYPE": "float", "DEFAULT": 16.0, "MIN": 2.0, "MAX": 128.0 },
		{ "NAME": "bgColor",        "LABEL": "Background",           "TYPE": "color", "DEFAULT": [0.0, 0.0, 0.0, 1.0] }
	]
}*/

// Timeline (repeats forever):
//   crash in : a wave front sweeps across; each tile crashes into its slot as it passes
//   hold     : wall full
//   wash out : the same wave sweeps across again and each tile leaves
//   hold     : wall empty

#define PI  3.14159265
#define TAU 6.28318531

float gRows, gCols;
vec2  gOrigin;
float gPhase;   // 0 crash in, 1 full, 2 wash out, 3 empty
float gT;       // seconds into the current phase

// ---------- colours ----------
vec3 palDark(float i) {
	i = mod(i, 6.0);
	if (i < 0.5) return vec3(0.25, 0.0, 0.25);
	if (i < 1.5) return vec3(0.0, 0.25, 0.25);
	if (i < 2.5) return vec3(0.25, 0.25, 0.0);
	if (i < 3.5) return vec3(0.0, 0.0, 0.27);
	if (i < 4.5) return vec3(0.0, 0.25, 0.0);
	return vec3(0.27, 0.0, 0.0);
}

vec3 palBright(float i) {
	i = mod(i, 6.0);
	if (i < 0.5) return vec3(0.0, 1.0, 1.0);
	if (i < 1.5) return vec3(1.0, 1.0, 0.0);
	if (i < 2.5) return vec3(0.0, 1.0, 0.0);
	if (i < 3.5) return vec3(1.0, 0.0, 0.0);
	if (i < 4.5) return vec3(1.0, 0.0, 1.0);
	return vec3(0.1, 0.2, 1.0);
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

// ---------- looks ----------
vec3 overlay(vec3 col, vec2 p) {
	vec2 R = RENDERSIZE;
	float lw = max(1.0, R.y / 1100.0);
	float L = length(R);
	float d1 = abs(R.y * p.x - R.x * p.y) / L;
	float d2 = abs(R.y * p.x + R.x * p.y - R.x * R.y) / L;
	col = mix(col, vec3(0.0, 1.0, 1.0), 1.0 - smoothstep(0.0, lw, min(d1, d2)));
	float dc = abs(length(p - R * 0.5) - R.y * 0.5);
	col = mix(col, vec3(1.0), 1.0 - smoothstep(0.0, lw, dc));
	float rr = min(R.x, R.y) / 6.0;
	col = mix(col, vec3(0.1, 0.2, 1.0), 1.0 - smoothstep(0.0, lw, abs(length(p - vec2(rr, rr)) - rr)));
	col = mix(col, vec3(1.0, 1.0, 0.0), 1.0 - smoothstep(0.0, lw, abs(length(p - vec2(R.x - rr, rr)) - rr)));
	col = mix(col, vec3(1.0, 0.0, 0.0), 1.0 - smoothstep(0.0, lw, abs(length(p - vec2(rr, R.y - rr)) - rr)));
	col = mix(col, vec3(0.0, 1.0, 0.0), 1.0 - smoothstep(0.0, lw, abs(length(p - vec2(R.x - rr, R.y - rr)) - rr)));
	return col;
}

// l: 0..1 inside the tile (y up). homePx: where this pixel sits on the finished wall.
vec3 tileLook(vec2 l, float r, float c, vec2 homePx, vec2 tilePx, float power, float flash) {
	float rowTop = gRows - 1.0 - r;
	vec2 lp = l * tilePx;
	vec2 e = min(lp, tilePx - lp);
	float edgeD = min(e.x, e.y);
	float tmin = min(tilePx.x, tilePx.y);

	vec2 f = fract(l * ledPitch) - 0.5;
	float dotm = smoothstep(0.5, 0.25, length(f));

	// powered: test-grid tile
	vec3 on = palDark(rowTop + c);
	if (showOverlay) on = overlay(on, homePx);
	if (showLabels) {
		float g = tmin * 0.034;
		vec2 tp = vec2(lp.x - g * 0.8, (tilePx.y - lp.y) - g * 0.8) / g;
		on = mix(on, vec3(1.0), label(tp, rowTop + 1.0, c + 1.0));
	}
	float bw = max(1.0, tmin * 0.006);
	if (edgeD < bw) on = palBright(rowTop * 5.0 + c * 2.0);
	on *= mix(1.0, 0.55 + 0.6 * dotm, ledTexture);

	// unpowered: dark panel, module seams, metal frame
	vec3 off = vec3(0.055, 0.06, 0.065) + vec3(0.035) * dotm;
	vec2 seam = abs(l - 0.5) * tilePx;
	if (min(seam.x, seam.y) < max(1.0, tmin * 0.004)) off = vec3(0.02);
	if (edgeD < max(2.0, tmin * 0.02)) off = vec3(0.24, 0.25, 0.27);

	vec3 col = mix(off, on, power);
	return mix(col, vec3(1.0), clamp(flash, 0.0, 1.0));
}

vec3 emptyLook(vec2 l, vec2 tilePx) {
	vec3 col = bgColor.rgb;
	if (showSlots) {
		vec2 lp = l * tilePx;
		vec2 e = min(lp, tilePx - lp);
		float line = 1.0 - smoothstep(0.5, 1.5, min(e.x, e.y));
		vec2 cn = min(l, 1.0 - l);
		float corner = step(max(cn.x, cn.y), 0.1);
		col += vec3(0.07) * line + vec3(0.2) * line * corner;
	}
	return col;
}

// ---------- easing ----------
float easeOutBounce(float x) {
	float n1 = 7.5625, d1 = 2.75;
	if (x < 1.0 / d1) return n1 * x * x;
	if (x < 2.0 / d1) { x -= 1.5 / d1;   return n1 * x * x + 0.75; }
	if (x < 2.5 / d1) { x -= 2.25 / d1;  return n1 * x * x + 0.9375; }
	x -= 2.625 / d1; return n1 * x * x + 0.984375;
}
float easeOutBack(float x) { float c1 = 1.70158; float c3 = c1 + 1.0; return 1.0 + c3 * pow(x - 1.0, 3.0) + c1 * pow(x - 1.0, 2.0); }
float easeInBack(float x)  { float c1 = 1.70158; float c3 = c1 + 1.0; return c3 * x * x * x - c1 * x * x; }
float easeOutElastic(float x) {
	if (x <= 0.0) return 0.0;
	if (x >= 1.0) return 1.0;
	return pow(2.0, -10.0 * x) * sin((x * 10.0 - 0.75) * TAU / 3.0) + 1.0;
}
float hash2(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }

// when this tile's motion starts, in seconds from the start of the phase
float startTime(float c, float r) {
	float cc = reverseDir ? gCols - 1.0 - c : c;
	float rowTop = gRows - 1.0 - r;
	float rn = gRows > 1.5 ? rowTop / (gRows - 1.0) : 0.0;
	// top of the wave leads, lower rows trail behind it (negative curl flips that)
	float off = waveCurve * (0.5 - 0.5 * cos(rn * PI * max(waveFreq, 0.0001)));
	float offMin = min(0.0, waveCurve), offMax = max(0.0, waveCurve);
	float j = max(randomness, 0.0) * hash2(vec2(c, r));
	float span = gCols - 1.0 + (offMax - offMin) + max(randomness, 0.0);
	return max(waveTime, 0.0) * (cc + off - offMin + j) / max(span, 0.0001);
}

// where/how a tile is right now
// off: offset in tiles, scl: scale (negative x = showing the back), anchorBottom: squash from the floor
void tileAnim(float c, float r, out vec2 off, out vec2 scl, out float power, out float flash,
              out float vis, out float moving, out float anchorBottom) {
	off = vec2(0.0); scl = vec2(1.0); power = 1.0; flash = 0.0; vis = 1.0; moving = 0.0; anchorBottom = 0.0;
	if (gPhase > 2.5) { vis = 0.0; return; }
	if (gPhase > 0.5 && gPhase < 1.5) return;
	float p = clamp((gT - startTime(c, r)) / max(0.05, tileTime), 0.0, 1.0);
	float dirX = reverseDir ? 1.0 : -1.0; // side the wave comes from

	if (gPhase < 0.5) {
		// ----- crash in -----
		if (p <= 0.0) { vis = 0.0; return; }
		moving = p < 1.0 ? 1.0 : 0.0;
		float st = float(inStyle);
		float hit;
		if (st < 0.5) {
			// drop from above the wall and bounce
			hit = 1.0 / 2.75;
			off.y = (1.0 - easeOutBounce(p)) * (gRows - r + 0.3);
			anchorBottom = 1.0;
			scl.y = 1.0 - (p > hit ? exp(-(p - hit) * 14.0) * 0.14 : 0.0);
		} else if (st < 1.5) {
			// fly in with the wave and slam (overshoot then settle)
			hit = 0.42;
			float dist = reverseDir ? gCols - c + 0.5 : c + 1.5;
			off.x = (1.0 - easeOutBack(p)) * dist * dirX;
		} else if (st < 2.5) {
			// flip over from the dark back to the lit front
			hit = 0.22;
			float ang = (1.0 - easeOutBack(p)) * PI;
			scl.x = cos(ang);
		} else {
			// pop out of nothing
			hit = 0.08;
			scl = vec2(easeOutElastic(p));
		}
		power = lightUp ? step(hit, p) : 1.0;
		flash = p > hit ? exp(-(p - hit) * 9.0) * 0.9 : 0.0;
		if (scl.x < 0.0) power = 0.0;
	} else {
		// ----- wash out -----
		if (p >= 1.0) { vis = 0.0; return; }
		moving = p > 0.0 ? 1.0 : 0.0;
		float st = float(outStyle);
		float q = clamp((p - 0.12) / 0.88, 0.0, 1.0); // short flash before it moves
		if (st < 0.5) {
			off.y = -q * q * (r + 1.5);
		} else if (st < 1.5) {
			float dist = reverseDir ? c + 1.5 : gCols - c + 0.5;
			off.x = easeInBack(q) * dist * -dirX;
		} else if (st < 2.5) {
			scl.x = cos(clamp(easeInBack(q), 0.0, 1.0) * PI * 0.5);
			if (scl.x < 0.02) vis = 0.0;
		} else {
			scl = vec2(max(1.0 - easeInBack(q), 0.0));
			if (scl.x < 0.01) vis = 0.0;
		}
		flash = p < 0.12 ? sin(p / 0.12 * PI) * 0.8 : 0.0;
		power = lightUp ? 1.0 - step(0.12, p) : 1.0;
	}
}

// does tile (c, r) cover this pixel? returns local tile coords in .xy, hit in .z, priority in .w
vec4 hitTile(vec2 px, vec2 tilePx, float c, float r, out float power, out float flash, out float back) {
	vec2 off, scl; float vis, moving, anchorBottom;
	tileAnim(c, r, off, scl, power, flash, vis, moving, anchorBottom);
	back = scl.x < 0.0 ? 1.0 : 0.0;
	if (vis < 0.5 || abs(scl.x) < 0.001 || abs(scl.y) < 0.001) return vec4(0.0);
	vec2 origin = gOrigin + (vec2(c, r) + off) * tilePx;
	vec2 l = (px - origin) / tilePx;
	vec2 anchor = vec2(0.5, anchorBottom > 0.5 ? 0.0 : 0.5);
	l = anchor + (l - anchor) / abs(scl);
	if (back > 0.5) l.x = 1.0 - l.x;
	if (l.x < 0.0 || l.x >= 1.0 || l.y < 0.0 || l.y >= 1.0) return vec4(0.0);
	return vec4(l, 1.0, moving);
}

void main() {
	vec2 px = gl_FragCoord.xy;
	vec2 R = RENDERSIZE;
	vec2 tilePx;
	if (float(gridMode) < 0.5) {
		tilePx = max(vec2(tileWidth, tileHeight), vec2(4.0));
		gCols = clamp(ceil(R.x / tilePx.x - 0.001), 1.0, 64.0);
		gRows = clamp(ceil(R.y / tilePx.y - 0.001), 1.0, 64.0);
	} else {
		gCols = clamp(floor(columns + 0.5), 1.0, 64.0);
		gRows = clamp(floor(rows + 0.5), 1.0, 64.0);
		tilePx = R / vec2(gCols, gRows);
	}
	gOrigin = vec2(0.0, R.y - gRows * tilePx.y);

	// timeline
	float phaseLen = max(waveTime, 0.0) + max(0.05, tileTime);
	float hf = max(0.0, holdFull), he = max(0.0, holdEmpty);
	float cycle = 2.0 * phaseLen + hf + he;
	float t = useManual ? clamp(manualProgress, 0.0, 1.0) * cycle * 0.99999 : mod(TIME * speed, cycle);
	if (t < phaseLen)                { gPhase = 0.0; gT = t; }
	else if (t < phaseLen + hf)      { gPhase = 1.0; gT = 0.0; }
	else if (t < 2.0 * phaseLen + hf){ gPhase = 2.0; gT = t - phaseLen - hf; }
	else                             { gPhase = 3.0; gT = 0.0; }

	vec2 q = px - gOrigin;
	vec2 cell = clamp(floor(q / tilePx), vec2(0.0), vec2(gCols, gRows) - 1.0);
	vec3 col = emptyLook(q / tilePx - cell, tilePx);

	// which tiles could be over this pixel depends on how they move
	float st = gPhase < 1.5 ? float(inStyle) : float(outStyle);
	bool vertical = st < 0.5;
	bool horizontal = st > 0.5 && st < 1.5;

	vec4 best = vec4(0.0);
	float bc = 0.0, br = 0.0, bPow = 1.0, bFlash = 0.0, bBack = 0.0;
	for (int k = 0; k < 64; k++) {
		float fk = float(k);
		float c = cell.x, r = cell.y;
		if (vertical)   { if (fk >= gRows) break; r = fk; }
		else if (horizontal) { if (fk >= gCols) break; c = fk; }
		else if (k > 0) break;
		float pw, fl, bk;
		vec4 h = hitTile(px, tilePx, c, r, pw, fl, bk);
		// moving tiles draw in front of settled ones
		if (h.z > 0.5 && (best.z < 0.5 || h.w >= best.w)) {
			best = h; bc = c; br = r; bPow = pw; bFlash = fl; bBack = bk;
		}
	}
	if (best.z > 0.5) {
		vec2 home = gOrigin + (vec2(bc, br) + best.xy) * tilePx;
		col = tileLook(best.xy, br, bc, home, tilePx, bPow, bFlash);
	}
	gl_FragColor = vec4(col, 1.0);
}

/*{
	"DESCRIPTION": "Projector alignment grid whose lines wobble, hop and jiggle up and down. Set Wobble Style to Straight (or Wobble Amount to 0) for a real alignment grid.",
	"CREDIT": "BEAM Events",
	"ISFVSN": "2",
	"CATEGORIES": ["Generator", "Test Pattern"],
	"INPUTS": [
		{ "NAME": "wobbleStyle",  "LABEL": "Wobble Style",           "TYPE": "long",  "DEFAULT": 5, "VALUES": [0, 1, 2, 3, 4, 5, 6], "LABELS": ["Wave", "Bounce", "Jelly", "Noodle", "Stadium Wave", "Mix (cycle all)", "Straight (alignment)"] },
		{ "NAME": "wobbleAmount", "LABEL": "Wobble Amount (px)",     "TYPE": "float", "DEFAULT": 30.0, "MIN": 0.0,  "MAX": 300.0 },
		{ "NAME": "speed",        "LABEL": "Overall Speed",          "TYPE": "float", "DEFAULT": 1.0,  "MIN": 0.0,  "MAX": 5.0 },
		{ "NAME": "waveLength",   "LABEL": "Wave Length (cells)",    "TYPE": "float", "DEFAULT": 4.0,  "MIN": 0.5,  "MAX": 32.0 },
		{ "NAME": "sideWiggle",   "LABEL": "Side-to-Side Wiggle",    "TYPE": "float", "DEFAULT": 0.25, "MIN": 0.0,  "MAX": 1.0 },
		{ "NAME": "silliness",    "LABEL": "Silliness (per-line)",   "TYPE": "float", "DEFAULT": 0.6,  "MIN": 0.0,  "MAX": 1.0 },
		{ "NAME": "cycleTime",    "LABEL": "Mix: Seconds Per Style", "TYPE": "float", "DEFAULT": 8.0,  "MIN": 2.0,  "MAX": 60.0 },
		{ "NAME": "gridMode",     "LABEL": "Grid Size From",         "TYPE": "long",  "DEFAULT": 0, "VALUES": [0, 1], "LABELS": ["Cell Size (px)", "Columns & Rows"] },
		{ "NAME": "cellSize",     "LABEL": "Cell Size (px)",         "TYPE": "float", "DEFAULT": 120.0, "MIN": 8.0, "MAX": 1024.0 },
		{ "NAME": "columns",      "LABEL": "Columns",                "TYPE": "float", "DEFAULT": 16.0, "MIN": 1.0,  "MAX": 128.0 },
		{ "NAME": "rows",         "LABEL": "Rows",                   "TYPE": "float", "DEFAULT": 9.0,  "MIN": 1.0,  "MAX": 128.0 },
		{ "NAME": "lineWidth",    "LABEL": "Line Width (px)",        "TYPE": "float", "DEFAULT": 2.0,  "MIN": 0.5,  "MAX": 20.0 },
		{ "NAME": "subDivisions", "LABEL": "Minor Lines Per Cell",   "TYPE": "float", "DEFAULT": 2.0,  "MIN": 1.0,  "MAX": 10.0 },
		{ "NAME": "showCircles",  "LABEL": "Circles",                "TYPE": "bool",  "DEFAULT": true },
		{ "NAME": "showDiagonals","LABEL": "Diagonals",              "TYPE": "bool",  "DEFAULT": true },
		{ "NAME": "showCross",    "LABEL": "Centre Cross",           "TYPE": "bool",  "DEFAULT": true },
		{ "NAME": "showFrame",    "LABEL": "Edge Frame (never wobbles)", "TYPE": "bool", "DEFAULT": true },
		{ "NAME": "colourEdges",  "LABEL": "Colour-Coded Edges",     "TYPE": "bool",  "DEFAULT": true },
		{ "NAME": "rainbowLines", "LABEL": "Rainbow Lines",          "TYPE": "bool",  "DEFAULT": false },
		{ "NAME": "lineColor",    "LABEL": "Grid Lines",             "TYPE": "color", "DEFAULT": [1.0, 1.0, 1.0, 1.0] },
		{ "NAME": "accentColor",  "LABEL": "Cross & Circles",        "TYPE": "color", "DEFAULT": [1.0, 0.42, 0.1, 1.0] },
		{ "NAME": "bgColor",      "LABEL": "Background",             "TYPE": "color", "DEFAULT": [0.0, 0.0, 0.0, 1.0] }
	]
}*/

// How it works: every pixel is pushed by a smooth "wobble field" and the grid is drawn in the
// pushed space, so horizontal lines ripple up and down and vertical lines sway side to side.
// Each grid line has its own offset curve (and its own personality), blended smoothly between
// neighbouring lines. The edge frame is drawn unwarped so the true screen edges stay visible.

#define PI  3.14159265
#define TAU 6.28318531

float hash1(float n) { return fract(sin(n * 127.1 + 31.7) * 43758.5453); }

float noise1(float x) {
	float i = floor(x);
	float f = fract(x);
	return mix(hash1(i), hash1(i + 1.0), f * f * (3.0 - 2.0 * f));
}

vec3 hue(float h) {
	return clamp(abs(fract(h + vec3(0.0, 2.0 / 3.0, 1.0 / 3.0)) * 6.0 - 3.0) - 1.0, 0.0, 1.0);
}

// Offset (in units of wobbleAmount) of line number i at position x (px) along it.
float styleOff(float s, float i, float x, float t, float lam, float span) {
	float pers = mix(1.0, 0.45 + 1.1 * hash1(i * 7.31 + 2.0), silliness);   // some lines are keener than others
	float ph   = hash1(i * 3.17 + 9.0) * 2.2 * silliness;                  // and out of step
	float k = TAU / lam;
	if (s < 0.5) {
		// Wave: a ripple travelling along each line
		return pers * sin(k * x - t * 2.2 + i * 0.6 + ph);
	} else if (s < 1.5) {
		// Bounce: whole lines hop like they're on a trampoline, with a little wiggle in the air
		float hop = abs(sin(t * 2.4 + i * 0.55 + ph));
		return pers * (hop * 1.6 - 0.8) + 0.25 * sin(k * 0.5 * x + t * 4.0 + i);
	} else if (s < 2.5) {
		// Jelly: gets poked, jiggles, settles down, gets poked again
		float p = mod(t * 0.8 + hash1(i * 1.9) * 0.7 * silliness, 2.4);
		float env = exp(-p * 2.2);
		return 1.6 * pers * env * sin(p * 22.0) * sin(k * 0.6 * x + i * 1.3 + 1.0)
		     + 0.12 * sin(k * x - t * 1.5 + i);
	} else if (s < 3.5) {
		// Noodle: lazy, wandering, overcooked spaghetti
		float n = noise1(x / lam * 1.6 + i * 0.45 + t * 0.7) * 2.0 - 1.0;
		n += 0.5 * (noise1(x / lam * 3.3 - t * 1.3 + i * 0.3 + 40.0) * 2.0 - 1.0);
		return 1.3 * pers * n;
	} else {
		// Stadium Wave: a bump sweeps across and each line jumps up as it passes, row by row
		float run = span * 1.8;
		float cx = mod(t * span * 0.3 - i * lam * 0.12, run) - run * 0.5;
		float d = (x - cx) / (lam * 0.45);
		float bump = exp(-d * d);
		return pers * 2.0 * bump * (0.8 + 0.2 * sin(t * 12.0 + i)) - 0.1 * bump;
	}
}

float lineOff(float i, float x, float t, float lam, float span) {
	float s = float(wobbleStyle);
	if (s > 5.5) return 0.0;
	if (s > 4.5) {
		// Mix: run each style for a while, cross-fading over the last second
		float c = max(cycleTime, 0.5);
		float n = floor(t / c);
		float f = smoothstep(c - 1.0, c, mod(t, c));
		float a = mod(n, 5.0), b = mod(n + 1.0, 5.0);
		return mix(styleOff(a, i, x, t, lam, span), styleOff(b, i, x, t, lam, span), f);
	}
	return styleOff(s, i, x, t, lam, span);
}

// Smooth offset field: interpolate between the offsets of the two nearest lines.
float field(float across, float along, float cell, float t, float lam, float span, float seed) {
	float g = across / cell;
	float i0 = floor(g);
	float f = g - i0;
	f = f * f * (3.0 - 2.0 * f);
	return mix(lineOff(i0 + seed, along, t, lam, span), lineOff(i0 + 1.0 + seed, along, t, lam, span), f);
}

vec2 gCell;
vec2 gOrigin;
float gT;

// Pixel position (relative to grid origin) -> wobbled grid space.
vec2 warp(vec2 r) {
	float lamX = waveLength * gCell.x, lamY = waveLength * gCell.y;
	float A = wobbleAmount;
	// Two passes so the line index is taken from (roughly) where the line actually is.
	float dy = A * field(r.y, r.x, gCell.y, gT, lamX, RENDERSIZE.x, 0.0);
	dy = A * field(r.y - dy, r.x, gCell.y, gT, lamX, RENDERSIZE.x, 0.0);
	float dx = A * sideWiggle * field(r.x, r.y, gCell.x, gT * 0.9, lamY, RENDERSIZE.y, 100.0);
	dx = A * sideWiggle * field(r.x - dx, r.y, gCell.x, gT * 0.9, lamY, RENDERSIZE.y, 100.0);
	return r - vec2(dx, dy);
}

// Coverage of a line of width w (px) at distance d (px).
float stroke(float d, float w) {
	return 1.0 - smoothstep(w * 0.5 - 0.6, w * 0.5 + 0.6, d);
}

float distToMultiple(float v, float step) {
	return abs(v - step * floor(v / step + 0.5));
}

void main() {
	vec2 R = RENDERSIZE;
	vec2 p = gl_FragCoord.xy;
	gT = TIME * speed;

	if (float(gridMode) < 0.5) {
		gCell = vec2(max(cellSize, 1.0));
		gOrigin = R * 0.5;                              // lines run through the centre
	} else {
		gCell = R / vec2(max(columns, 1.0), max(rows, 1.0));
		gOrigin = vec2(0.0);                            // lines land on the edges
	}

	vec2 r = p - gOrigin;
	vec2 q = warp(r);
	// Stretch of the warp around this pixel, to keep line widths even in pixels.
	vec2 qx = warp(r + vec2(1.0, 0.0)) - q;
	vec2 qy = warp(r + vec2(0.0, 1.0)) - q;
	float sY = max(length(vec2(qx.y, qy.y)), 0.2);    // how fast q.y changes per pixel
	float sX = max(length(vec2(qx.x, qy.x)), 0.2);
	float sAvg = 0.5 * (sX + sY);

	vec3 col = bgColor.rgb;
	float w = lineWidth;

	// Grid line colour (optionally a rainbow, one hue per line).
	float rowIdx = floor(q.y / gCell.y + 0.5);
	float colIdx = floor(q.x / gCell.x + 0.5);
	vec3 hCol = rainbowLines ? hue(rowIdx * 0.13 + gT * 0.05) : lineColor.rgb;
	vec3 vCol = rainbowLines ? hue(colIdx * 0.13 + 0.5 + gT * 0.05) : lineColor.rgb;

	// Minor lines (dim)
	float sub = max(floor(subDivisions + 0.5), 1.0);
	if (sub > 1.0) {
		vec2 mc = gCell / sub;
		float mh = stroke(distToMultiple(q.y, mc.y) / sY, max(w * 0.5, 0.75));
		float mv = stroke(distToMultiple(q.x, mc.x) / sX, max(w * 0.5, 0.75));
		col = mix(col, mix(vCol, hCol, step(mv, mh)), max(mh, mv) * 0.35 * lineColor.a);
	}

	// Major lines
	float h = stroke(distToMultiple(q.y, gCell.y) / sY, w);
	float v = stroke(distToMultiple(q.x, gCell.x) / sX, w);
	col = mix(col, vCol, v * lineColor.a);
	col = mix(col, hCol, h * lineColor.a);

	// Centre of the screen in wobbled space
	vec2 c = R * 0.5 - gOrigin;
	vec2 qc = q - c;

	if (showDiagonals) {
		vec2 dA = normalize(R);
		vec2 dB = vec2(-dA.x, dA.y);
		float d1 = abs(qc.x * dA.y - qc.y * dA.x) / sAvg;
		float d2 = abs(qc.x * dB.y - qc.y * dB.x) / sAvg;
		col = mix(col, lineColor.rgb, max(stroke(d1, w), stroke(d2, w)) * 0.7 * lineColor.a);
	}

	if (showCircles) {
		float big = min(R.x, R.y) * 0.45;
		float small = min(R.x, R.y) * 0.18;
		float ring = stroke(abs(length(qc) - big) / sAvg, w * 1.5);
		// corner circles, one in each quarter
		vec2 cc = vec2(R.x * 0.5 - small * 1.25, R.y * 0.5 - small * 1.25);
		vec2 a = abs(qc) - cc;
		ring = max(ring, stroke(abs(length(a) - small) / sAvg, w * 1.5));
		col = mix(col, accentColor.rgb, ring * accentColor.a);
	}

	if (showCross) {
		float arm = min(R.x, R.y) * 0.06;
		float cx = stroke(abs(qc.x) / sX, w * 2.0) * step(abs(qc.y), arm);
		float cy = stroke(abs(qc.y) / sY, w * 2.0) * step(abs(qc.x), arm);
		float hub = 1.0 - smoothstep(w * 2.5, w * 2.5 + 1.0, length(qc) / sAvg);
		col = mix(col, accentColor.rgb, max(max(cx, cy), hub) * accentColor.a);
	}

	// Edge frame: drawn in real screen pixels, so the screen edges never move.
	if (showFrame) {
		float fw = max(w * 2.0, 3.0);
		vec3 left   = colourEdges ? vec3(1.0, 0.15, 0.15) : lineColor.rgb;   // red
		vec3 right  = colourEdges ? vec3(0.2, 1.0, 0.25)  : lineColor.rgb;   // green
		vec3 top    = colourEdges ? vec3(0.25, 0.5, 1.0)  : lineColor.rgb;   // blue
		vec3 bottom = colourEdges ? vec3(1.0, 0.9, 0.15)  : lineColor.rgb;   // yellow
		if (p.x < fw)        col = left;
		if (p.x > R.x - fw)  col = right;
		if (p.y > R.y - fw)  col = top;
		if (p.y < fw)        col = bottom;
	}

	gl_FragColor = vec4(col, 1.0);
}

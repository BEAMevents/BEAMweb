/*{
	"DESCRIPTION": "Falling-block pieces made of LED tiles stack up until the wall is full, then the whole wall explodes. Loops forever.",
	"CREDIT": "BEAM Events",
	"ISFVSN": "2",
	"CATEGORIES": ["Generator", "Test Pattern"],
	"INPUTS": [
		{ "NAME": "gridMode",       "LABEL": "Grid Size From",       "TYPE": "long",  "DEFAULT": 0, "VALUES": [0, 1], "LABELS": ["Tile Resolution (px)", "Columns & Rows"] },
		{ "NAME": "tileWidth",      "LABEL": "Tile Width (px)",      "TYPE": "float", "DEFAULT": 192.0, "MIN": 8.0, "MAX": 2048.0 },
		{ "NAME": "tileHeight",     "LABEL": "Tile Height (px)",     "TYPE": "float", "DEFAULT": 192.0, "MIN": 8.0, "MAX": 2048.0 },
		{ "NAME": "columns",        "LABEL": "Columns",              "TYPE": "float", "DEFAULT": 10.0, "MIN": 1.0, "MAX": 64.0 },
		{ "NAME": "rows",           "LABEL": "Rows",                 "TYPE": "float", "DEFAULT": 6.0,  "MIN": 1.0, "MAX": 64.0 },
		{ "NAME": "speed",          "LABEL": "Overall Speed",        "TYPE": "float", "DEFAULT": 1.0,  "MIN": 0.0, "MAX": 10.0 },
		{ "NAME": "pieceTime",      "LABEL": "Seconds Per Piece",    "TYPE": "float", "DEFAULT": 1.0,  "MIN": 0.2, "MAX": 10.0 },
		{ "NAME": "holdFull",       "LABEL": "Hold When Full (s)",   "TYPE": "float", "DEFAULT": 2.0,  "MIN": 0.0, "MAX": 60.0 },
		{ "NAME": "explodeTime",    "LABEL": "Explosion Length (s)", "TYPE": "float", "DEFAULT": 3.0,  "MIN": 0.5, "MAX": 20.0 },
		{ "NAME": "holdEmpty",      "LABEL": "Hold When Empty (s)",  "TYPE": "float", "DEFAULT": 1.0,  "MIN": 0.0, "MAX": 60.0 },
		{ "NAME": "explodePower",   "LABEL": "Explosion Power",      "TYPE": "float", "DEFAULT": 1.0,  "MIN": 0.1, "MAX": 4.0 },
		{ "NAME": "gravity",        "LABEL": "Gravity",              "TYPE": "float", "DEFAULT": 1.0,  "MIN": 0.0, "MAX": 4.0 },
		{ "NAME": "randomCenter",   "LABEL": "Random Blast Point",   "TYPE": "bool",  "DEFAULT": true },
		{ "NAME": "centerX",        "LABEL": "Blast X (0-1)",        "TYPE": "float", "DEFAULT": 0.5,  "MIN": 0.0, "MAX": 1.0 },
		{ "NAME": "centerY",        "LABEL": "Blast Y (0-1)",        "TYPE": "float", "DEFAULT": 0.5,  "MIN": 0.0, "MAX": 1.0 },
		{ "NAME": "colouredPieces", "LABEL": "Coloured Falling Pieces", "TYPE": "bool", "DEFAULT": true },
		{ "NAME": "useManual",      "LABEL": "Manual Progress",      "TYPE": "bool",  "DEFAULT": false },
		{ "NAME": "manualProgress", "LABEL": "Progress (0-1)",       "TYPE": "float", "DEFAULT": 0.0,  "MIN": 0.0, "MAX": 1.0 },
		{ "NAME": "showLabels",     "LABEL": "Tile Numbers",         "TYPE": "bool",  "DEFAULT": true },
		{ "NAME": "showOverlay",    "LABEL": "Circles & Diagonals",  "TYPE": "bool",  "DEFAULT": true },
		{ "NAME": "showSlots",      "LABEL": "Empty Slot Outlines",  "TYPE": "bool",  "DEFAULT": true },
		{ "NAME": "ledTexture",     "LABEL": "LED Pixel Texture",    "TYPE": "float", "DEFAULT": 0.25, "MIN": 0.0, "MAX": 1.0 },
		{ "NAME": "ledPitch",       "LABEL": "LEDs Per Tile Side",   "TYPE": "float", "DEFAULT": 16.0, "MIN": 2.0, "MAX": 128.0 },
		{ "NAME": "bgColor",        "LABEL": "Background",           "TYPE": "color", "DEFAULT": [0.0, 0.0, 0.0, 1.0] }
	]
}*/

// How the wall fills:
//   The wall is split into 2-row bands, filled bottom band first (an odd top row is a 1-row band).
//   Each band is cut into pieces that stack cleanly: O blocks, L+J pairs, I pairs
//   (and a 2-tile filler if the width is odd). Bands alternate direction at random.
//   Each piece falls in from above, steps down, slides over, rotates, then hard-drops.
// When full: hold, then explode from a blast point, then hold empty and start again.

#define PI  3.14159265
#define TAU 6.28318531

float gRows, gCols;
vec2  gOrigin;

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


float hash2(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }

// ---------- pieces ----------
// segment types: 0 O, 1 L+J, 2 J+L (mirror), 3 I+I, 4 vertical 2-tile filler, 5 single-row I (width w)
float segWidth(float type, float w) {
	if (type < 0.5) return 2.0;
	if (type < 3.5) return 4.0;
	if (type < 4.5) return 1.0;
	return w;
}
float segPieces(float type) { return (type > 0.5 && type < 3.5) ? 2.0 : 1.0; }

bool cellIn(float type, float part, float w, vec2 c) {
	float x = c.x, y = c.y;
	if (x < 0.0 || y < 0.0) return false;
	if (type < 0.5) return x <= 1.0 && y <= 1.0;
	if (type < 1.5) return part < 0.5 ? ((y < 0.5 && x <= 2.0) || (y > 0.5 && y < 1.5 && x < 0.5))
	                                  : ((y > 0.5 && y < 1.5 && x >= 1.0 && x <= 3.0) || (y < 0.5 && x > 2.5 && x < 3.5));
	if (type < 2.5) return part < 0.5 ? ((y < 0.5 && x >= 1.0 && x <= 3.0) || (y > 0.5 && y < 1.5 && x > 2.5 && x < 3.5))
	                                  : ((y > 0.5 && y < 1.5 && x <= 2.0) || (y < 0.5 && x < 0.5));
	if (type < 3.5) return x <= 3.0 && abs(y - part) < 0.5;
	if (type < 4.5) return x < 0.5 && y <= 1.0;
	return y < 0.5 && x < w - 0.5;
}

// bounding box (minX, minY, maxX, maxY) of a piece, in its segment's cells
vec4 pieceBox(float type, float part, float w) {
	if (type < 0.5) return vec4(0.0, 0.0, 1.0, 1.0);
	if (type < 1.5) return part < 0.5 ? vec4(0.0, 0.0, 2.0, 1.0) : vec4(1.0, 0.0, 3.0, 1.0);
	if (type < 2.5) return part < 0.5 ? vec4(1.0, 0.0, 3.0, 1.0) : vec4(0.0, 0.0, 2.0, 1.0);
	if (type < 3.5) return vec4(0.0, part, 3.0, part);
	if (type < 4.5) return vec4(0.0, 0.0, 0.0, 1.0);
	return vec4(0.0, 0.0, w - 1.0, 0.0);
}

vec3 pieceColor(float type, float part) {
	if (type < 0.5) return vec3(1.0, 0.85, 0.1);                       // O yellow
	if (type < 1.5) return part < 0.5 ? vec3(1.0, 0.55, 0.1) : vec3(0.2, 0.4, 1.0);
	if (type < 2.5) return part < 0.5 ? vec3(0.2, 0.4, 1.0) : vec3(1.0, 0.55, 0.1);
	if (type < 3.5) return vec3(0.1, 0.9, 1.0);                        // I cyan
	if (type < 4.5) return vec3(0.75, 0.3, 1.0);
	return vec3(0.2, 1.0, 0.4);
}

float bandCount() { return floor(gRows / 2.0) + mod(gRows, 2.0); }
bool  bandSingle(float b) { return mod(gRows, 2.0) > 0.5 && b > bandCount() - 1.5; }
float bandPieces(float b) { return bandSingle(b) ? ceil(gCols / 4.0) : ceil(gCols / 2.0); }
float bandRow(float b) { return b * 2.0; }
bool  bandReversed(float b) { return hash2(vec2(b, 7.7)) < 0.5; }

// walk a band's layout. Finds the segment holding column xq (if xq >= 0) or holding piece k (if xq < 0).
// returns segment start, type, width-param and the piece's index inside the band / part
void walkBand(float b, float xq, float kq, out float x0, out float type, out float w, out float k, out float part) {
	bool single = bandSingle(b);
	float x = 0.0, kk = 0.0;
	x0 = 0.0; type = 0.0; w = 2.0; k = 0.0; part = 0.0;
	for (int i = 0; i < 64; i++) {
		float R = gCols - x;
		if (R < 0.5) break;
		float t, ww = 0.0;
		if (single) { t = 5.0; ww = min(4.0, R); }
		else if (R < 1.5) t = 4.0;
		else if (R < 3.5) t = 0.0;
		else {
			float h = hash2(vec2(b * 13.1 + x, 3.3));
			t = h < 0.25 ? 0.0 : (h < 0.5 ? 1.0 : (h < 0.75 ? 2.0 : 3.0));
		}
		float sw = segWidth(t, ww);
		float np = segPieces(t);
		bool hit = xq >= 0.0 ? (xq < x + sw) : (kq < kk + np);
		if (hit) {
			x0 = x; type = t; w = ww;
			if (xq >= 0.0) {
				// which part covers this column? check both rows later; pick by cell test outside
				k = kk; part = 0.0;
			} else {
				k = kq; part = kq - kk;
			}
			return;
		}
		x += sw; kk += np;
	}
}

// ---------- block look for a falling piece ----------
vec3 blockLook(vec2 l, vec3 c) {
	// bevelled block: light top/left, dark bottom/right, flat centre
	float top = 1.0 - l.y, left = l.x, bot = l.y, right = 1.0 - l.x;
	float m = min(min(top, left), min(bot, right));
	vec3 col = c * 0.9;
	if (m < 0.13) {
		if (m == top) col = c * 1.3;
		else if (m == left) col = c * 1.12;
		else if (m == bot) col = c * 0.55;
		else col = c * 0.7;
	}
	if (m < 0.015) col = c * 0.25;
	return min(col, vec3(1.0));
}

// ---------- explosion ----------
vec2 blastOffset(float te, float H) { return vec2(0.0, (explodePower * 0.5 * te - gravity * 0.45 * te * te) * H); }
float blastScale(float te) { return 1.0 + explodePower * (2.2 * (1.0 - exp(-te * 2.5)) + 0.4 * te); }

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

	// ----- timeline -----
	float T = max(0.2, pieceTime);
	float nb = bandCount();
	float N = floor(gRows / 2.0) * ceil(gCols / 2.0) + mod(gRows, 2.0) * ceil(gCols / 4.0);
	float build = N * T;
	float hf = max(0.0, holdFull), ex = max(0.5, explodeTime), he = max(0.0, holdEmpty);
	float cycle = build + hf + ex + he;
	float tAbs = useManual ? clamp(manualProgress, 0.0, 1.0) * cycle * 0.99999 : TIME * speed;
	float cycleNum = floor(tAbs / cycle);
	float t = tAbs - cycleNum * cycle;

	vec2 q = px - gOrigin;
	vec2 cellF = q / tilePx;
	vec2 cell = clamp(floor(cellF), vec2(0.0), vec2(gCols, gRows) - 1.0);
	vec3 col = emptyLook(cellF - cell, tilePx);

	if (t < build + hf) {
		// ===== stacking =====
		float n = t < build ? floor(t / T) : N;
		float f = t < build ? fract(t / T) : 1.0;

		// this pixel's own tile: placed already?
		float b = floor(cell.y / 2.0);
		bool rev = bandReversed(b);
		float xr = rev ? gCols - 1.0 - cell.x : cell.x;
		float x0, type, w, k, part;
		walkBand(b, xr, -1.0, x0, type, w, k, part);
		vec2 lc = vec2(xr - x0, cell.y - bandRow(b));
		// the column may belong to the second piece of a pair
		if (segPieces(type) > 1.5 && !cellIn(type, 0.0, w, lc)) { part = 1.0; k += 1.0; }
		float before = 0.0;
		for (int i = 0; i < 64; i++) { if (float(i) >= b) break; before += bandPieces(float(i)); }
		float gi = before + k;
		if (gi < n - 0.5) col = tileLook(cellF - cell, cell.y, cell.x, px, tilePx, 1.0, 0.0);

		// the piece in play
		if (n < N - 0.5) {
			float ab = 0.0, acc = 0.0;
			for (int i = 0; i < 64; i++) {
				float bp = bandPieces(float(i));
				if (n < acc + bp - 0.5 || float(i) >= nb - 1.0) { ab = float(i); break; }
				acc += bp;
			}
			float ak = n - acc;
			bool arev = bandReversed(ab);
			float ax0, atype, aw, akk, apart;
			walkBand(ab, -1.0, ak, ax0, atype, aw, akk, apart);
			vec4 box = pieceBox(atype, apart, aw);
			vec2 pivot = vec2((box.x + box.z + 1.0) * 0.5, (box.y + box.w + 1.0) * 0.5);
			float row0 = bandRow(ab);

			// motion: step down + slide + rotate, then hard drop, then land
			float startDy = gRows - row0 - box.y + 1.0;
			float dropAt = 0.68, landAt = 0.8;
			float dy;
			if (f < dropAt) dy = 2.0 + floor((startDy - 2.0) * (1.0 - f / dropAt) + 0.999);
			else if (f < landAt) { float u = (f - dropAt) / (landAt - dropAt); dy = 2.0 * (1.0 - u * u); }
			else dy = 0.0;
			dy = max(dy, 0.0);
			float pw = box.z - box.x + 1.0;
			float spawnX = floor((gCols - pw) * 0.5) - box.x;
			float slide = 1.0 - smoothstep(0.08, 0.5, f);
			float dx = floor((spawnX - ax0) * slide + 0.5);
			float r0 = startDy > 5.0 ? floor(hash2(vec2(n, cycleNum + 1.0)) * 4.0) : 0.0;
			float rr = r0 * (1.0 - clamp((f - 0.1) / 0.35, 0.0, 1.0));
			float ang = (floor(rr) + smoothstep(0.0, 1.0, fract(rr))) * PI * 0.5;

			// pixel into this piece's own cell space
			float cx = cellF.x;
			float xs = arev ? gCols - cx : cx;
			vec2 lp = vec2(xs - (ax0 + dx), cellF.y - (row0 + dy)) - pivot;
			lp = vec2(cos(ang) * lp.x - sin(ang) * lp.y, sin(ang) * lp.x + cos(ang) * lp.y) + pivot;
			vec2 pc = floor(lp);
			if (cellIn(atype, apart, aw, pc)) {
				vec2 l = lp - pc;
				float hc = ax0 + pc.x;                 // column in band order
				float homeC = arev ? gCols - 1.0 - hc : hc;
				float homeR = row0 + pc.y;
				vec2 lt = arev ? vec2(1.0 - l.x, l.y) : l;
				if (f >= landAt) {
					float fl = exp(-(f - landAt) * 25.0);
					col = tileLook(lt, homeR, homeC, gOrigin + (vec2(homeC, homeR) + lt) * tilePx, tilePx, 1.0, fl);
				} else if (colouredPieces) {
					col = blockLook(l, pieceColor(atype, apart));
				} else {
					col = tileLook(lt, homeR, homeC, gOrigin + (vec2(homeC, homeR) + lt) * tilePx, tilePx, 0.0, 0.0);
				}
			}
		}
	} else if (t < build + hf + ex) {
		// ===== explosion =====
		float tE = t - build - hf;
		vec2 C = randomCenter
			? vec2(0.2 + 0.6 * hash2(vec2(cycleNum, 1.3)), 0.25 + 0.5 * hash2(vec2(cycleNum, 9.1))) * R
			: vec2(centerX, centerY) * R;
		float delayK = 0.35 / max(explodePower, 0.1);
		float fade = 1.0 - smoothstep(0.55, 1.0, tE / ex);

		// guess which tile lands on this pixel, then search around it
		vec2 g = px;
		for (int i = 0; i < 3; i++) {
			float te = max(0.0, tE - length(g - C) / R.y * delayK);
			g = C + (px - C - blastOffset(te, R.y)) / blastScale(te);
		}
		vec2 gc = floor((g - gOrigin) / tilePx);
		bool found = false;
		for (int j = -2; j <= 2; j++) {
			for (int i = -2; i <= 2; i++) {
				vec2 cc = gc + vec2(float(i), float(j));
				if (cc.x < 0.0 || cc.y < 0.0 || cc.x >= gCols || cc.y >= gRows) continue;
				vec2 home = gOrigin + (cc + 0.5) * tilePx;
				float te = max(0.0, tE - length(home - C) / R.y * delayK);
				float h1 = hash2(cc + cycleNum * 3.1), h2 = hash2(cc.yx + 5.7);
				vec2 pos = C + (home - C) * blastScale(te) * (1.0 + 0.1 * (h1 - 0.5)) + blastOffset(te, R.y);
				float ang = (h2 - 0.5) * 9.0 * explodePower * te;
				float scl = 1.0 + 0.25 * te * explodePower;
				vec2 d = (px - pos) / scl;
				d = vec2(cos(ang) * d.x + sin(ang) * d.y, -sin(ang) * d.x + cos(ang) * d.y);
				vec2 l = d / tilePx + 0.5;
				if (l.x >= 0.0 && l.x < 1.0 && l.y >= 0.0 && l.y < 1.0) {
					vec3 tc = tileLook(l, cc.y, cc.x, gOrigin + (cc + l) * tilePx, tilePx, 1.0, exp(-te * 6.0) * step(0.0001, te) * 0.9);
					col = tc * fade + col * (1.0 - fade);
					found = true;
				}
			}
		}
		// shockwave ring + flash
		float rr = tE * 1.6 * R.y * explodePower;
		float ring = exp(-abs(length(px - C) - rr) / (0.025 * R.y)) * exp(-tE * 1.8);
		col += vec3(1.0, 0.75, 0.4) * ring * 0.9;
		col += vec3(1.0, 0.9, 0.8) * exp(-tE * 9.0) * 0.7 * exp(-length(px - C) / (0.6 * R.y));
	}

	gl_FragColor = vec4(col, 1.0);
}

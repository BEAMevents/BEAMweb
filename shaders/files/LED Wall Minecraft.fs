/*{
	"DESCRIPTION": "A blocky voxel miner excavates the LED test pattern tile by tile, then rebuilds it. Loops forever.",
	"CREDIT": "BEAM Events",
	"ISFVSN": "2",
	"CATEGORIES": ["Generator", "Test Pattern"],
	"INPUTS": [
		{ "NAME": "minerLook",      "LABEL": "Miner",                "TYPE": "long",  "DEFAULT": 0, "VALUES": [0, 1, 2, 3], "LABELS": ["Steve", "Alex", "Hard Hat", "Creeper"] },
		{ "NAME": "gridMode",       "LABEL": "Grid Size From",       "TYPE": "long",  "DEFAULT": 0, "VALUES": [0, 1], "LABELS": ["Tile Resolution (px)", "Columns & Rows"] },
		{ "NAME": "tileWidth",      "LABEL": "Tile Width (px)",      "TYPE": "float", "DEFAULT": 192.0, "MIN": 8.0, "MAX": 2048.0 },
		{ "NAME": "tileHeight",     "LABEL": "Tile Height (px)",     "TYPE": "float", "DEFAULT": 192.0, "MIN": 8.0, "MAX": 2048.0 },
		{ "NAME": "columns",        "LABEL": "Columns",              "TYPE": "float", "DEFAULT": 10.0, "MIN": 1.0, "MAX": 64.0 },
		{ "NAME": "rows",           "LABEL": "Rows",                 "TYPE": "float", "DEFAULT": 6.0,  "MIN": 1.0, "MAX": 64.0 },
		{ "NAME": "speed",          "LABEL": "Overall Speed",        "TYPE": "float", "DEFAULT": 1.0,  "MIN": 0.0, "MAX": 10.0 },
		{ "NAME": "walkSpeed",      "LABEL": "Walk Speed (tiles/s)", "TYPE": "float", "DEFAULT": 7.0,  "MIN": 0.5, "MAX": 40.0 },
		{ "NAME": "mineTime",       "LABEL": "Mine Time (s)",        "TYPE": "float", "DEFAULT": 0.45, "MIN": 0.1, "MAX": 3.0 },
		{ "NAME": "placeTime",      "LABEL": "Place Time (s)",       "TYPE": "float", "DEFAULT": 0.28, "MIN": 0.1, "MAX": 3.0 },
		{ "NAME": "holdFull",       "LABEL": "Hold When Full (s)",   "TYPE": "float", "DEFAULT": 3.0,  "MIN": 0.0, "MAX": 60.0 },
		{ "NAME": "holdEmpty",      "LABEL": "Hold When Empty (s)",  "TYPE": "float", "DEFAULT": 1.2,  "MIN": 0.0, "MAX": 60.0 },
		{ "NAME": "useManual",      "LABEL": "Manual Progress",      "TYPE": "bool",  "DEFAULT": false },
		{ "NAME": "manualProgress", "LABEL": "Progress (0-1)",       "TYPE": "float", "DEFAULT": 0.0,  "MIN": 0.0, "MAX": 1.0 },
		{ "NAME": "personScale",    "LABEL": "Miner Size",           "TYPE": "float", "DEFAULT": 1.75, "MIN": 0.4, "MAX": 3.0 },
		{ "NAME": "showLabels",     "LABEL": "Tile Numbers",         "TYPE": "bool",  "DEFAULT": true },
		{ "NAME": "showOverlay",    "LABEL": "Circles & Diagonals",  "TYPE": "bool",  "DEFAULT": true },
		{ "NAME": "showSlots",      "LABEL": "Empty Slot Outlines",  "TYPE": "bool",  "DEFAULT": true },
		{ "NAME": "showTarget",     "LABEL": "Target Outline",       "TYPE": "bool",  "DEFAULT": true },
		{ "NAME": "showParticles",  "LABEL": "Break Particles",      "TYPE": "bool",  "DEFAULT": true },
		{ "NAME": "ledTexture",     "LABEL": "LED Pixel Texture",    "TYPE": "float", "DEFAULT": 0.25, "MIN": 0.0, "MAX": 1.0 },
		{ "NAME": "ledPitch",       "LABEL": "LEDs Per Tile Side",   "TYPE": "float", "DEFAULT": 16.0, "MIN": 2.0, "MAX": 128.0 },
		{ "NAME": "bgColor",        "LABEL": "Background",           "TYPE": "color", "DEFAULT": [0.0, 0.0, 0.0, 1.0] }
	]
}*/

// Timeline (repeats forever):
//   hold    : full test pattern, miner off screen
//   excavate: lawnmower from the top row, left to right then back.
//             The miner walks to each tile, swings a pickaxe, cracks it, and it bursts into cubes.
//   hold    : wall empty
//   rebuild : lawnmower from the bottom row. He carries a dark panel, places it, and it powers on.
//   then the full wall holds again at the start of the next loop.

#define PI  3.14159265
#define TAU 6.28318531

float gRows, gCols;
vec2  gOrigin, gTile;
float gPhase;          // 0 full, 1 excavate, 2 empty, 3 rebuild
float gT;              // seconds into the current phase
float gCycleT;         // seconds into the whole loop
float personVis, personX, personRow, personFacing, personWalking;
float personMining, personPlacing, personCarry, walkDist;
float curCol, curRow, curIdx, mineP, placeP, doneCount;
float digStep, bldStep, walkDur;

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
		code = 20.0;
	} else {
		float k = ci - aD - 1.0;
		if (k >= bD) return 0.0;
		code = digitCode(digitAt(b, k));
	}
	return glyph(code, g);
}

float hash1(float n) { return fract(sin(n * 12.9898 + 78.233) * 43758.5453); }
float hash2(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }

// ---------- shapes ----------
float sdBox(vec2 p, vec2 h) {
	vec2 d = abs(p) - h;
	return length(max(d, 0.0)) + min(max(d.x, d.y), 0.0);
}

vec4 paint(vec4 acc, float sd, vec3 col, float edge, float aa) {
	float a = clamp(0.5 - sd / aa, 0.0, 1.0);
	float inner = clamp(0.5 - (sd + edge) / aa, 0.0, 1.0);
	vec3 c = mix(vec3(0.05, 0.04, 0.04), col, inner);
	return vec4(acc.rgb * (1.0 - a) + c * a, acc.a * (1.0 - a) + a);
}

vec4 limb(vec4 acc, vec2 p, vec2 pivot, float ang, float len, float w,
          vec3 c1, vec3 c2, float tipLen, float edge, float aa) {
	vec2 q = p - pivot;
	float cs = cos(ang), sn = sin(ang);
	q = vec2(cs * q.x + sn * q.y, -sn * q.x + cs * q.y);
	float sd = sdBox(q - vec2(0.0, -len * 0.5), vec2(w * 0.5, len * 0.5));
	vec3 col = q.y < -(len - tipLen) ? c2 : c1;
	return paint(acc, sd, col, edge, aa);
}

vec2 rotP(vec2 p, float a) { return vec2(cos(a) * p.x + sin(a) * p.y, -sin(a) * p.x + cos(a) * p.y); }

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

vec3 tileLook(vec2 l, float r, float c, vec2 homePx, vec2 tilePx, float power, float flash) {
	float rowTop = gRows - 1.0 - r;
	vec2 lp = l * tilePx;
	vec2 e = min(lp, tilePx - lp);
	float edgeD = min(e.x, e.y);
	float tmin = min(tilePx.x, tilePx.y);

	vec2 f = fract(l * ledPitch) - 0.5;
	float dotm = smoothstep(0.5, 0.25, length(f));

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

float crackSeg(vec2 p, vec2 a, vec2 b, float w) {
	vec2 pa = p - a, ba = b - a;
	float h = clamp(dot(pa, ba) / max(dot(ba, ba), 0.0001), 0.0, 1.0);
	return 1.0 - smoothstep(w, w * 2.2, length(pa - ba * h));
}

// Minecraft-style destroy cracks that grow with stage 0..1
float crackMask(vec2 l, float stage, vec2 id) {
	if (stage < 0.02) return 0.0;
	float m = 0.0;
	for (int i = 0; i < 9; i++) {
		float fi = float(i);
		float appear = fi / 9.0;
		if (appear > stage) break;
		vec2 a = vec2(hash2(id + fi * 1.7), hash2(id + fi * 2.3 + 4.1));
		vec2 b = clamp(a + (vec2(hash2(id + fi + 8.0), hash2(id + fi + 11.0)) - 0.5) * 0.85, 0.02, 0.98);
		float w = 0.016 + 0.010 * stage;
		m = max(m, crackSeg(l, a, b, w));
		vec2 mid = mix(a, b, 0.45 + 0.2 * hash2(id + fi + 15.0));
		vec2 br = clamp(mid + (vec2(hash2(id + fi + 19.0), hash2(id + fi + 23.0)) - 0.5) * 0.38, 0.02, 0.98);
		m = max(m, crackSeg(l, mid, br, w * 0.8));
	}
	return m;
}

float easeOutBack(float x) { float c1 = 1.70158; float c3 = c1 + 1.0; return 1.0 + c3 * pow(x - 1.0, 3.0) + c1 * pow(x - 1.0, 2.0); }

// ---------- order ----------
// excavate: top row first, lawnmower starting left
float digOrder(float c, float r) {
	float s = gRows - 1.0 - r;
	float k = mod(s, 2.0) < 0.5 ? c : (gCols - 1.0 - c);
	return s * gCols + k;
}
void decodeDig(float idx, out float c, out float r, out float face) {
	float s = floor(idx / gCols);
	float k = mod(idx, gCols);
	r = gRows - 1.0 - s;
	bool left = mod(s, 2.0) < 0.5;
	c = left ? k : (gCols - 1.0 - k);
	face = left ? 1.0 : -1.0;
}
// rebuild: bottom row first, lawnmower starting left
float bldOrder(float c, float r) {
	float s = r;
	float k = mod(s, 2.0) < 0.5 ? c : (gCols - 1.0 - c);
	return s * gCols + k;
}
void decodeBld(float idx, out float c, out float r, out float face) {
	float s = floor(idx / gCols);
	float k = mod(idx, gCols);
	r = s;
	bool left = mod(s, 2.0) < 0.5;
	c = left ? k : (gCols - 1.0 - k);
	face = left ? 1.0 : -1.0;
}

float standX(float c, float face) {
	return clamp(c + 0.5 - face * 0.58, 0.34, gCols - 0.34);
}

// ---------- miner ----------
// Original voxel miner in Minecraft proportions: 8-pixel head, 8x12 body, 4x12 arms and legs.
// Drawn in 3/4 view so the cube faces read as blocks, not a flat cartoon.

float lookId() { return float(minerLook); }
bool isAlex() { return lookId() > 0.5 && lookId() < 1.5; }
bool isHardHat() { return lookId() > 1.5 && lookId() < 2.5; }
bool isCreeper() { return lookId() > 2.5; }

vec3 skinCol() {
	if (isAlex()) return vec3(0.90, 0.72, 0.55);
	return vec3(0.78, 0.58, 0.42);
}
vec3 shirtCol() {
	if (isHardHat()) return vec3(0.95, 0.48, 0.08);
	if (isAlex()) return vec3(0.45, 0.68, 0.28);
	return vec3(0.00, 0.68, 0.68);
}
vec3 pantsCol() {
	if (isAlex()) return vec3(0.45, 0.28, 0.16);
	return vec3(0.22, 0.18, 0.62);
}
vec3 hairCol() {
	if (isAlex()) return vec3(0.86, 0.42, 0.12);
	return vec3(0.28, 0.16, 0.08);
}
vec3 shoeCol() {
	if (isAlex()) return vec3(0.38, 0.38, 0.40);
	return vec3(0.28, 0.28, 0.30);
}

vec4 voxBox(vec4 acc, vec2 p, vec2 c, vec2 h, vec3 col, float aa) {
	return paint(acc, sdBox(p - c, h), col, 0.0, aa);
}

// 3/4 cube: darker left/side face, lighter front, small top
vec4 cube34(vec4 acc, vec2 p, vec2 c, vec2 h, float depth, vec3 front, float aa) {
	vec3 side = front * 0.72;
	vec3 top  = min(front * 1.18, vec3(1.0));
	acc = voxBox(acc, p, c + vec2(-h.x - depth * 0.5, 0.0), vec2(depth * 0.5, h.y), side, aa);
	acc = voxBox(acc, p, c + vec2(-depth * 0.22, h.y + depth * 0.28), vec2(h.x + depth * 0.22, depth * 0.28), top, aa);
	return voxBox(acc, p, c, h, front, aa);
}

vec4 voxelLimb(vec4 acc, vec2 p, vec2 pivot, float ang, float len, float w,
               vec3 shaft, vec3 tip, float tipLen, float aa) {
	vec2 q = p - pivot;
	float cs = cos(ang), sn = sin(ang);
	q = vec2(cs * q.x + sn * q.y, -sn * q.x + cs * q.y);
	// side thickness
	acc = voxBox(acc, q, vec2(-w * 0.55, -len * 0.5), vec2(w * 0.18, len * 0.5), shaft * 0.7, aa);
	float sd = sdBox(q - vec2(0.0, -len * 0.5), vec2(w * 0.5, len * 0.5));
	vec3 col = q.y < -(len - tipLen) ? tip : shaft;
	return paint(acc, sd, col, 0.0, aa);
}

vec3 facePixel(vec2 hp) {
	// hp: 0..1 across the front of the head, y up. Original 8x8 face, not a copied skin.
	vec2 g = floor(clamp(hp, 0.0, 0.999) * 8.0);
	vec3 skin = skinCol();
	vec3 hair = hairCol();
	vec3 beard = hair * 0.85;
	vec3 eyeW = vec3(0.95);
	vec3 eyeP = isAlex() ? vec3(0.28, 0.42, 0.18) : vec3(0.32, 0.22, 0.62);
	if (g.y >= 6.0) return hair;
	if (g.x < 0.5 || g.x > 6.5) return hair;
	if (g.y > 3.5 && g.y < 4.5) {
		if (g.x > 1.5 && g.x < 2.5) return eyeW;
		if (g.x > 2.5 && g.x < 3.5) return eyeP;
		if (g.x > 4.5 && g.x < 5.5) return eyeW;
		if (g.x > 5.5 && g.x < 6.5) return eyeP;
	}
	if (!isAlex()) {
		if (g.y > 2.5 && g.y < 3.5 && g.x > 3.0 && g.x < 5.0) return beard;
		if (g.y > 0.5 && g.y < 2.5 && g.x > 1.5 && g.x < 6.5) return beard;
	} else if (g.y > 1.5 && g.y < 2.5 && g.x > 3.0 && g.x < 5.0) {
		return vec3(0.72, 0.38, 0.32);
	}
	return skin;
}

vec4 pickaxe(vec4 acc, vec2 u, vec2 hand, float ang, float aa) {
	vec2 q = rotP(u - hand, ang);
	vec3 wood = vec3(0.55, 0.35, 0.16);
	vec3 diamond = vec3(0.28, 0.88, 0.84);
	vec3 diamondD = vec3(0.12, 0.55, 0.58);
	// pixel diamond pickaxe: handle, cross head, two prongs
	acc = voxBox(acc, q, vec2(0.0, 0.16), vec2(0.028, 0.18), wood, aa);
	acc = voxBox(acc, q, vec2(0.0, 0.34), vec2(0.16, 0.038), diamond, aa);
	acc = voxBox(acc, q, vec2(-0.14, 0.29), vec2(0.038, 0.08), diamondD, aa);
	acc = voxBox(acc, q, vec2( 0.14, 0.29), vec2(0.038, 0.08), diamondD, aa);
	acc = voxBox(acc, q, vec2(0.0, 0.355), vec2(0.16, 0.012), min(diamond * 1.18, vec3(1.0)), aa);
	return acc;
}

vec3 creeperGreen(vec2 cell, float shade) {
	float h = hash2(cell);
	vec3 col = vec3(0.30, 0.70, 0.22);
	if (h < 0.22) col = vec3(0.16, 0.48, 0.14);
	else if (h < 0.48) col = vec3(0.24, 0.60, 0.18);
	else if (h < 0.74) col = vec3(0.38, 0.78, 0.26);
	else col = vec3(0.50, 0.86, 0.34);
	return col * shade;
}

vec4 creeperMottle(vec4 acc, vec2 u, vec2 c, vec2 h, vec2 cells, vec2 seed, float shade, float aa) {
	vec2 p0 = c - h;
	vec2 hp = (u - p0) / max(h * 2.0, vec2(0.0001));
	if (hp.x >= 0.0 && hp.x < 1.0 && hp.y >= 0.0 && hp.y < 1.0) {
		vec2 g = floor(hp * cells);
		vec2 cellC = p0 + (g + 0.5) / cells * h * 2.0;
		acc = voxBox(acc, u, cellC, h / cells, creeperGreen(g + seed, shade), aa);
	}
	return acc;
}

vec3 creeperFace(vec2 hp) {
	vec2 g = floor(clamp(hp, 0.0, 0.999) * 8.0);
	vec3 green = creeperGreen(g, 1.0);
	vec3 ink = vec3(0.04, 0.05, 0.04);
	// square eyes and the hanging frown
	if (g.y > 3.5 && g.y < 5.5 && ((g.x > 0.5 && g.x < 2.5) || (g.x > 4.5 && g.x < 6.5))) return ink;
	if (g.y > 2.5 && g.y < 3.5 && g.x > 2.5 && g.x < 4.5) return ink;
	if (g.y > 1.5 && g.y < 2.5 && g.x > 1.5 && g.x < 5.5) return ink;
	if (g.y < 1.5 && (g.x > 1.5 && g.x < 2.5 || g.x > 4.5 && g.x < 5.5)) return ink;
	return green;
}

vec4 creeperLeg(vec4 acc, vec2 u, vec2 hip, float swing, vec2 seed, float shade, float aa) {
	vec2 c = hip + vec2(swing, -0.085);
	vec2 h = vec2(0.052, 0.085);
	acc = cube34(acc, u, c, h, 0.028, creeperGreen(seed, shade), aa);
	acc = creeperMottle(acc, u, c, h, vec2(4.0, 4.0), seed, shade, aa);
	return voxBox(acc, u, c + vec2(0.0, -0.068), vec2(0.052, 0.022), vec3(0.08, 0.16, 0.07) * shade, aa);
}

vec4 creeperSprite(vec2 u, float aa) {
	vec4 acc = vec4(0.0);
	float amp = personWalking;
	float ph = walkDist * TAU / 0.70;
	u.y -= abs(sin(ph)) * 0.016 * amp;
	float swell = personMining > 0.5 ? 1.0 + 0.05 * mineP : 1.0;
	u /= swell;

	float swing = sin(ph) * 0.04 * amp;
	// four stubby legs, diagonal pairs
	acc = creeperLeg(acc, u, vec2(-0.09, 0.20),  swing, vec2(1.0, 2.0), 0.78, aa);
	acc = creeperLeg(acc, u, vec2( 0.04, 0.20), -swing, vec2(3.0, 2.0), 0.78, aa);

	// tall narrow body
	vec2 bc = vec2(0.02, 0.44);
	vec2 bh = vec2(0.115, 0.24);
	acc = cube34(acc, u, bc, bh, 0.045, creeperGreen(vec2(4.0, 1.0), 1.0), aa);
	acc = creeperMottle(acc, u, bc, bh, vec2(8.0, 12.0), vec2(4.0, 8.0), 1.0, aa);
	vec2 bs = bc + vec2(-0.138, 0.0);
	vec2 bsh = vec2(0.023, 0.24);
	acc = voxBox(acc, u, bs, bsh, creeperGreen(vec2(2.0, 6.0), 0.70), aa);
	acc = creeperMottle(acc, u, bs, bsh, vec2(2.0, 12.0), vec2(2.0, 6.0), 0.70, aa);

	acc = creeperLeg(acc, u, vec2(-0.03, 0.20), -swing, vec2(5.0, 1.0), 1.0, aa);
	acc = creeperLeg(acc, u, vec2( 0.11, 0.20),  swing, vec2(7.0, 1.0), 1.0, aa);

	// cube head
	vec2 hc = vec2(0.03, 0.82);
	vec2 hh = vec2(0.145, 0.145);
	acc = cube34(acc, u, hc, hh, 0.07, creeperGreen(vec2(0.0, 3.0), 1.0), aa);
	vec2 ht = hc + vec2(-0.015, 0.168);
	vec2 hth = vec2(0.16, 0.024);
	acc = voxBox(acc, u, ht, hth, creeperGreen(vec2(1.0, 9.0), 1.08), aa);
	acc = creeperMottle(acc, u, ht, hth, vec2(8.0, 2.0), vec2(1.0, 9.0), 1.08, aa);
	vec2 hs = hc + vec2(-0.18, 0.0);
	vec2 hsh = vec2(0.035, 0.145);
	acc = voxBox(acc, u, hs, hsh, creeperGreen(vec2(8.0, 3.0), 0.70), aa);
	acc = creeperMottle(acc, u, hs, hsh, vec2(2.0, 8.0), vec2(8.0, 3.0), 0.70, aa);
	acc = creeperMottle(acc, u, hc, hh, vec2(8.0, 8.0), vec2(0.0, 0.0), 1.0, aa);
	vec2 hp = (u - (hc - hh)) / (hh * 2.0);
	if (hp.x >= 0.0 && hp.x < 1.0 && hp.y >= 0.0 && hp.y < 1.0) {
		acc = voxBox(acc, u, hc - hh + (floor(hp * 8.0) + 0.5) / 8.0 * hh * 2.0, hh / 8.0, creeperFace(hp), aa);
	}

	// fuse flash while cracking a tile
	if (personMining > 0.5 && acc.a > 0.01) {
		float fuse = mineP * (0.45 + 0.55 * abs(sin(gCycleT * 36.0)));
		acc.rgb = mix(acc.rgb, vec3(0.95, 1.0, 0.92), fuse * 0.72);
	}
	return acc;
}

// Strike pose aimed at the tile being mined. Top tiles get an overhand chop
// with the head above the hand and the prongs down. Lower tiles bring the head
// onto the face and stop before the head flips and the prongs point up.
void mineStrike(out float strikeArm, out float strikePang) {
	float P = personScale * gTile.y;
	vec2 R = RENDERSIZE;
	float feetY = gOrigin.y + personRow * gTile.y;
	feetY = min(feetY, max(R.y - P * 1.38, 0.0));
	feetY = max(feetY, 0.0);
	float feetX = gOrigin.x + personX * gTile.x;
	if (personX > -0.15) feetX = clamp(feetX, P * 0.30, R.x - P * 0.30);

	vec2 aim = (gOrigin + (vec2(curCol, curRow) + 0.5) * gTile - vec2(feetX, feetY)) / P;
	aim.x *= personFacing;
	float xA = (gOrigin.x + curCol * gTile.x - feetX) / P * personFacing;
	float xB = (gOrigin.x + (curCol + 1.0) * gTile.x - feetX) / P * personFacing;
	float tileL = min(xA, xB);
	float tileR = max(xA, xB);
	float tileB = (gOrigin.y + curRow * gTile.y - feetY) / P;
	float tileT = (gOrigin.y + (curRow + 1.0) * gTile.y - feetY) / P;

	vec2 pivot = vec2(0.12, 0.745);
	float reach = 0.355;
	float headLen = 0.34;
	// edge columns stand the miner on the tile, so aim at the part of the tile in front of him
	float aimX = max(aim.x, min(0.30, tileR - 0.07));
	vec2 headT;
	float pang;
	if (aim.y > 0.85 && tileT > 0.95) {
		// overhand: raised arm, handle upright, head on the tile, prongs down
		pang = 0.08;
		headT = vec2(clamp(aimX, tileL + 0.06, tileR - 0.06), clamp(aim.y, tileB + 0.18, tileT - 0.10));
	} else {
		// lower tile: head comes down onto the face without flipping the prongs up
		pang = -1.35;
		headT = vec2(clamp(aimX, tileL + 0.06, tileR - 0.06), clamp(aim.y, tileB + 0.12, tileT - 0.10));
	}

	vec2 hand = headT - vec2(-sin(pang), cos(pang)) * headLen;
	vec2 d = hand - pivot;
	float dist = length(d);
	if (dist > reach) {
		hand = pivot + d * (reach / max(dist, 0.0001));
		vec2 v = headT - hand;
		if (dot(v, v) > 0.0004) pang = atan(-v.x, v.y);
	}
	// keep the whole pickaxe head on screen at the edge columns
	float headScreen = feetX + personFacing * headT.x * P;
	float inset = 0.34 * P;
	headScreen = clamp(headScreen, inset, R.x - inset);
	headT.x = (headScreen - feetX) / P * personFacing;
	hand = headT - vec2(-sin(pang), cos(pang)) * headLen;
	d = hand - pivot;
	dist = length(d);
	if (dist > reach) {
		hand = pivot + d * (reach / max(dist, 0.0001));
		vec2 v = headT - hand;
		if (dot(v, v) > 0.0004) pang = atan(-v.x, v.y);
	}
	strikeArm = atan(hand.x - pivot.x, -(hand.y - pivot.y));
	strikePang = pang;
}

vec4 minerSprite(vec2 u, float aa) {
	if (isCreeper()) return creeperSprite(u, aa);
	vec4 acc = vec4(0.0);
	float amp = personWalking;
	float ph = walkDist * TAU / 0.85;
	u.y -= abs(sin(ph)) * 0.018 * amp;

	vec3 skin  = skinCol();
	vec3 shirt = shirtCol();
	vec3 pants = pantsCol();
	vec3 shoe  = shoeCol();
	vec3 hair  = hairCol();

	float armMine = 0.20;
	float minePang = -0.55;
	if (personMining > 0.5) {
		float hit = fract(mineP * 3.0);
		float wind = smoothstep(0.0, 0.32, hit);
		float armStrike = smoothstep(0.32, 0.50, hit);
		float pangStrike = smoothstep(0.38, 0.58, hit);
		float rec = smoothstep(0.66, 1.0, hit);
		float strikeArm, strikePang;
		mineStrike(strikeArm, strikePang);
		// overhand: raise the pickaxe overhead, then chop down onto the tile
		armMine = mix(mix(mix(0.75, -2.55, wind), strikeArm, armStrike), 0.75, rec);
		minePang = mix(mix(mix(-0.55, -1.15, wind), strikePang, pangStrike), -0.55, rec);
	}
	float legA = sin(ph) * 0.55 * amp;
	float armBack  = -sin(ph) * 0.55 * amp;
	float armFront =  sin(ph) * 0.55 * amp;
	if (personMining > 0.5) {
		armBack  = 0.12;
		armFront = armMine;
	} else if (personCarry > 0.5) {
		armBack  = PI - 0.22;
		armFront = PI - 0.34;
	} else if (personPlacing > 0.5) {
		armBack  = mix(PI - 0.22, 0.50, placeP);
		armFront = mix(PI - 0.34, 0.30, placeP);
	}

	vec2 hip = vec2(0.02, 0.375);
	vec2 shoulder = vec2(0.02, 0.745);

	// back arm + back leg
	acc = voxelLimb(acc, u, shoulder + vec2(-0.10, 0.0), armBack, 0.36, 0.12, shirt * 0.78, skin * 0.78, 0.12, aa);
	acc = voxelLimb(acc, u, hip + vec2(-0.07, 0.0), -legA, 0.375, 0.12, pants * 0.75, shoe * 0.75, 0.07, aa);

	// body: side then front, Minecraft 8x12
	acc = cube34(acc, u, vec2(0.03, 0.555), vec2(0.125, 0.185), 0.07, shirt, aa);
	if (isHardHat()) {
		acc = voxBox(acc, u, vec2(0.03, 0.50), vec2(0.12, 0.018), vec3(0.92, 0.92, 0.86), aa);
	}
	if (isAlex()) {
		acc = voxBox(acc, u, vec2(0.03, 0.70), vec2(0.08, 0.03), vec3(0.90, 0.72, 0.55), aa);
	}

	// front leg
	acc = voxelLimb(acc, u, hip + vec2(0.05, 0.0), legA, 0.375, 0.12, pants, shoe, 0.07, aa);

	// cube head in 3/4
	vec2 hc = vec2(0.05, 0.875);
	vec2 hh = vec2(0.125, 0.125);
	// Alex hair hangs beside the head, stopping at the jaw
	if (isAlex()) {
		acc = voxBox(acc, u, hc + vec2(-0.155, -0.02), vec2(0.04, 0.13), hair * 0.76, aa);
		acc = voxBox(acc, u, hc + vec2(-0.145, -0.12), vec2(0.035, 0.055), hair * 0.70, aa);
	}
	acc = cube34(acc, u, hc, hh, 0.07, skin, aa);
	// hair on the cube top and the back/side face
	acc = voxBox(acc, u, hc + vec2(-0.015, 0.145), vec2(0.14, 0.022), hair, aa);
	acc = voxBox(acc, u, hc + vec2(-0.16, 0.0), vec2(0.035, 0.125), hair * 0.72, aa);
	// pixel face on the front
	vec2 hp = (u - (hc - hh)) / (hh * 2.0);
	if (hp.x >= 0.0 && hp.x < 1.0 && hp.y >= 0.0 && hp.y < 1.0) {
		acc = voxBox(acc, u, hc - hh + (floor(hp * 8.0) + 0.5) / 8.0 * hh * 2.0, hh / 8.0, facePixel(hp), aa);
	}
	// hair cap on the front of the cube; side hair stays off the face
	acc = voxBox(acc, u, hc + vec2(0.0, 0.095), vec2(0.128, 0.032), hair, aa);
	acc = voxBox(acc, u, hc + vec2(-0.125, 0.02), vec2(0.03, 0.09), hair * 0.75, aa);
	if (isAlex()) {
		acc = voxBox(acc, u, hc + vec2(-0.145, -0.08), vec2(0.03, 0.07), hair * 0.78, aa);
	}

	if (isHardHat()) {
		acc = voxBox(acc, u, hc + vec2(0.0, 0.145), vec2(0.15, 0.04), vec3(1.0, 0.82, 0.12), aa);
		acc = voxBox(acc, u, hc + vec2(0.08, 0.105), vec2(0.14, 0.016), vec3(1.0, 0.82, 0.12), aa);
	}

	// front arm
	acc = voxelLimb(acc, u, shoulder + vec2(0.10, 0.0), armFront, 0.36, 0.12, shirt, skin, 0.12, aa);

	// pickaxe only while excavating; rebuild uses empty hands / a carried panel
	if (personCarry < 0.5 && gPhase < 2.5) {
		vec2 hand = shoulder + vec2(0.10, 0.0) + vec2(sin(armFront), -cos(armFront)) * 0.36;
		float pang = personMining > 0.5 ? minePang : (0.85 + sin(ph) * 0.06 * amp) + PI;
		acc = pickaxe(acc, u, hand, pang, aa);
	}
	return acc;
}

// ---------- timeline ----------
void computeState(float t) {
	float N = gCols * gRows;
	walkDur = 1.0 / max(walkSpeed, 0.05);
	digStep = walkDur + max(mineTime, 0.05);
	bldStep = walkDur + max(placeTime, 0.05);
	float hf = max(holdFull, 0.0);
	float he = max(holdEmpty, 0.0);
	float digLen = N * digStep;
	float bldLen = N * bldStep;

	gCycleT = t;
	personVis = 0.0; personX = 0.0; personRow = 0.0; personFacing = 1.0;
	personWalking = 0.0; personMining = 0.0; personPlacing = 0.0; personCarry = 0.0;
	walkDist = 0.0; curCol = 0.0; curRow = 0.0; curIdx = 0.0;
	mineP = 0.0; placeP = 0.0; doneCount = 0.0;
	gPhase = 0.0; gT = t;

	if (t < hf) {
		gPhase = 0.0; gT = t;
		return;
	}
	if (t < hf + digLen) {
		gPhase = 1.0; gT = t - hf;
		float idx = min(floor(gT / digStep), N - 1.0);
		float u = gT - idx * digStep;
		float c, r, face;
		decodeDig(idx, c, r, face);
		curIdx = idx; curCol = c; curRow = r; personFacing = face;
		personVis = 1.0; personRow = r;
		float sx = standX(c, face);
		float px, pr;
		if (idx < 0.5) { px = -0.85; pr = r; }
		else {
			float pc, prr, pf;
			decodeDig(idx - 1.0, pc, prr, pf);
			px = standX(pc, pf); pr = prr;
		}
		if (u < walkDur) {
			float w = clamp(u / walkDur, 0.0, 1.0);
			personX = mix(px, sx, w);
			personRow = mix(pr, r, w);
			personWalking = 1.0;
			walkDist = mix(0.0, abs(sx - px) + abs(r - pr), w) + idx;
			doneCount = idx;
			mineP = 0.0;
		} else {
			personX = sx;
			personMining = 1.0;
			mineP = clamp((u - walkDur) / max(mineTime, 0.05), 0.0, 1.0);
			doneCount = idx;
			walkDist = idx + 1.0;
		}
		return;
	}
	if (t < hf + digLen + he) {
		gPhase = 2.0; gT = t - hf - digLen;
		doneCount = N;
		return;
	}
	// rebuild
	gPhase = 3.0; gT = t - hf - digLen - he;
	float idx = min(floor(gT / bldStep), N - 1.0);
	float u = gT - idx * bldStep;
	float c, r, face;
	decodeBld(idx, c, r, face);
	curIdx = idx; curCol = c; curRow = r; personFacing = face;
	personVis = 1.0; personRow = r;
	float sx = standX(c, face);
	float px, pr;
	if (idx < 0.5) { px = -0.85; pr = r; }
	else {
		float pc, prr, pf;
		decodeBld(idx - 1.0, pc, prr, pf);
		px = standX(pc, pf); pr = prr;
	}
	if (u < walkDur) {
		float w = clamp(u / walkDur, 0.0, 1.0);
		personX = mix(px, sx, w);
		personRow = mix(pr, r, w);
		personWalking = 1.0;
		personCarry = 1.0;
		walkDist = mix(0.0, abs(sx - px) + abs(r - pr), w) + idx;
		doneCount = idx;
		placeP = 0.0;
	} else {
		personX = sx;
		personPlacing = 1.0;
		placeP = clamp((u - walkDur) / max(placeTime, 0.05), 0.0, 1.0);
		personCarry = placeP < 0.45 ? 1.0 : 0.0;
		doneCount = idx;
		walkDist = idx + 1.0;
	}
}

vec3 drawParticles(vec3 col, vec2 px) {
	if (!showParticles) return col;
	float hf = max(holdFull, 0.0);
	float life = 0.85;
	// last few tiles that finished breaking
	float last = -1.0;
	if (gPhase > 0.5 && gPhase < 1.5) last = (personMining > 0.5 && mineP > 0.92) ? curIdx : curIdx - 1.0;
	else if (gPhase > 1.5 && gPhase < 2.5) last = gCols * gRows - 1.0;
	if (last < -0.5) return col;

	for (int k = 0; k < 7; k++) {
		float idx = last - float(k);
		if (idx < -0.5) break;
		float c, r, face;
		decodeDig(idx, c, r, face);
		float breakAt = hf + (idx + 1.0) * digStep - max(mineTime, 0.05) * 0.08;
		float age = gCycleT - breakAt;
		if (age < 0.0 || age > life) continue;
		vec2 home = gOrigin + (vec2(c, r) + 0.5) * gTile;
		vec3 base = palBright((gRows - 1.0 - r) * 5.0 + c * 2.0);
		vec3 dark = palDark((gRows - 1.0 - r) + c);
		for (int p = 0; p < 8; p++) {
			float fp = float(p);
			float h1 = hash2(vec2(idx, fp));
			float h2 = hash2(vec2(fp, idx + 3.1));
			float h3 = hash2(vec2(idx + 9.0, fp + 2.0));
			vec2 vel = vec2((h1 - 0.5) * 2.4, 0.6 + h2 * 1.8) * gTile.x;
			vec2 pos = home + vel * age + vec2(0.0, -1.8 * gTile.y * age * age);
			float sz = gTile.x * (0.07 + 0.04 * h3) * (1.0 - age / life);
			vec2 d = abs(px - pos);
			if (d.x < sz && d.y < sz) {
				vec3 pc = mix(dark, base, h3);
				float fade = 1.0 - smoothstep(life * 0.55, life, age);
				col = mix(col, pc, fade);
			}
		}
	}
	return col;
}

void main() {
	vec2 px = gl_FragCoord.xy;
	vec2 R = RENDERSIZE;
	if (float(gridMode) < 0.5) {
		gTile = max(vec2(tileWidth, tileHeight), vec2(4.0));
		gCols = clamp(ceil(R.x / gTile.x - 0.001), 1.0, 64.0);
		gRows = clamp(ceil(R.y / gTile.y - 0.001), 1.0, 64.0);
	} else {
		gCols = clamp(floor(columns + 0.5), 1.0, 64.0);
		gRows = clamp(floor(rows + 0.5), 1.0, 64.0);
		gTile = R / vec2(gCols, gRows);
	}
	gOrigin = vec2(0.0, R.y - gRows * gTile.y);

	float N = gCols * gRows;
	float wd = 1.0 / max(walkSpeed, 0.05);
	float dStep = wd + max(mineTime, 0.05);
	float bStep = wd + max(placeTime, 0.05);
	float hf = max(holdFull, 0.0);
	float he = max(holdEmpty, 0.0);
	float cycle = hf + N * dStep + he + N * bStep;
	float t = useManual ? clamp(manualProgress, 0.0, 1.0) * cycle * 0.99999 : mod(TIME * speed, cycle);
	computeState(t);

	vec2 q = px - gOrigin;
	vec2 cell = clamp(floor(q / gTile), vec2(0.0), vec2(gCols, gRows) - 1.0);
	vec2 l = q / gTile - cell;
	vec3 col = emptyLook(l, gTile);

	float dOrd = digOrder(cell.x, cell.y);
	float bOrd = bldOrder(cell.x, cell.y);
	bool present = false;
	float crack = 0.0;
	float shake = 0.0;
	float power = 1.0;
	float flash = 0.0;
	float placeScale = 1.0;

	if (gPhase < 0.5) {
		present = true;
	} else if (gPhase < 1.5) {
		if (dOrd < curIdx - 0.5) present = false;
		else {
			present = true;
			if (abs(dOrd - curIdx) < 0.5 && personMining > 0.5) {
				crack = mineP;
				shake = mineP * 0.012;
				if (mineP > 0.94) present = false;
			}
		}
	} else if (gPhase < 2.5) {
		present = false;
	} else {
		if (bOrd < curIdx - 0.5) present = true;
		else if (abs(bOrd - curIdx) < 0.5 && personPlacing > 0.5) {
			present = true;
			placeScale = max(easeOutBack(clamp(placeP / 0.7, 0.0, 1.0)), 0.02);
			power = step(0.55, placeP);
			flash = placeP > 0.55 ? exp(-(placeP - 0.55) * 10.0) : 0.0;
		}
	}

	if (present) {
		vec2 ll = l;
		if (shake > 0.0) {
			ll += vec2(sin(TIME * 55.0 + cell.x), cos(TIME * 47.0 + cell.y)) * shake;
		}
		if (placeScale < 0.999) {
			ll = (ll - 0.5) / placeScale + 0.5;
		}
		if (ll.x >= 0.0 && ll.x < 1.0 && ll.y >= 0.0 && ll.y < 1.0) {
			vec2 home = gOrigin + (cell + ll) * gTile;
			col = tileLook(ll, cell.y, cell.x, home, gTile, power, flash);
			if (crack > 0.0) {
				float ck = crackMask(ll, crack, cell + 0.5);
				col = mix(col, vec3(0.02), ck * 0.92);
			}
		}
	}

	// Minecraft-style selection box on the tile in play
	if (showTarget && personVis > 0.5 && (personMining > 0.5 || personPlacing > 0.5 || personWalking > 0.5)) {
		if (abs(cell.x - curCol) < 0.5 && abs(cell.y - curRow) < 0.5) {
			vec2 lp = l * gTile;
			vec2 e = min(lp, gTile - lp);
			float line = 1.0 - smoothstep(1.0, 3.0, min(e.x, e.y));
			col = mix(col, vec3(0.02), line * 0.85);
		}
	}

	col = drawParticles(col, px);

	float P = personScale * gTile.y;
	float feetY = gOrigin.y + personRow * gTile.y;
	// keep the whole miner, including a raised pickaxe, on screen
	feetY = min(feetY, max(R.y - P * 1.38, 0.0));
	feetY = max(feetY, 0.0);
	float feetX = gOrigin.x + personX * gTile.x;
	// walk-in from off the left edge; otherwise keep him on screen
	if (personX > -0.15) {
		feetX = clamp(feetX, P * 0.30, R.x - P * 0.30);
	}
	vec2 feet = vec2(feetX, feetY);

	if (personVis > 0.5) {
		vec2 u = (px - feet) / P;
		u.x *= personFacing;
		vec4 pc = minerSprite(u, 1.4 / P);
		col = col * (1.0 - pc.a) + pc.rgb;
	}

	// carried panel sits in his hands, in front of the miner
	if (personVis > 0.5 && personCarry > 0.5) {
		vec2 hold = feet + vec2(personFacing * P * 0.28, P * 0.70 + abs(sin(walkDist * TAU / 0.85)) * P * 0.02);
		vec2 hs = gTile * 0.46;
		vec2 hl = (px - (hold - hs * 0.5)) / hs;
		if (hl.x >= 0.0 && hl.x < 1.0 && hl.y >= 0.0 && hl.y < 1.0) {
			col = tileLook(hl, curRow, curCol, gOrigin + (vec2(curCol, curRow) + hl) * gTile, gTile, 0.0, 0.0);
		}
	}

	gl_FragColor = vec4(col, 1.0);
}

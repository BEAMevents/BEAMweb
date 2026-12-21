/*{
	"DESCRIPTION": "A block-person builds an LED wall one tile at a time, then takes it down again, tile by tile.",
	"CREDIT": "BEAM Events",
	"ISFVSN": "2",
	"CATEGORIES": ["Generator", "Test Pattern"],
	"INPUTS": [
		{ "NAME": "builder",        "LABEL": "Builder",              "TYPE": "long",  "DEFAULT": 0, "VALUES": [0, 1, 2, 3, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 4], "LABELS": ["Worker", "Dog", "Cat", "Duck", "Monster", "Bear", "Alien", "Turtle", "Robot", "Penguin", "Frog", "Luchador", "Mariachi", "Calavera", "Banana Suit", "Dome Droid", "Mix (random per tile)"] },
		{ "NAME": "skinTone",       "LABEL": "Skin Tone (people)",   "TYPE": "long",  "DEFAULT": 2, "VALUES": [0, 1, 2, 3, 4], "LABELS": ["Light", "Medium", "Medium Brown", "Dark Brown", "Varies per tile"] },
		{ "NAME": "gridMode",       "LABEL": "Grid Size From",       "TYPE": "long",  "DEFAULT": 0, "VALUES": [0, 1], "LABELS": ["Tile Resolution (px)", "Columns & Rows"] },
		{ "NAME": "tileWidth",      "LABEL": "Tile Width (px)",      "TYPE": "float", "DEFAULT": 192.0, "MIN": 8.0, "MAX": 2048.0 },
		{ "NAME": "tileHeight",     "LABEL": "Tile Height (px)",     "TYPE": "float", "DEFAULT": 192.0, "MIN": 8.0, "MAX": 2048.0 },
		{ "NAME": "columns",        "LABEL": "Columns",              "TYPE": "float", "DEFAULT": 10.0, "MIN": 1.0, "MAX": 64.0 },
		{ "NAME": "rows",           "LABEL": "Rows",                 "TYPE": "float", "DEFAULT": 6.0,  "MIN": 1.0, "MAX": 64.0 },
		{ "NAME": "speed",          "LABEL": "Overall Speed",        "TYPE": "float", "DEFAULT": 1.0,  "MIN": 0.0, "MAX": 10.0 },
		{ "NAME": "walkSpeed",      "LABEL": "Walk Speed (tiles/s)", "TYPE": "float", "DEFAULT": 6.0,  "MIN": 0.5, "MAX": 40.0 },
		{ "NAME": "placeTime",      "LABEL": "Place Time (s)",       "TYPE": "float", "DEFAULT": 0.6,  "MIN": 0.1, "MAX": 3.0 },
		{ "NAME": "holdFull",       "LABEL": "Hold When Full (s)",   "TYPE": "float", "DEFAULT": 4.0,  "MIN": 0.0, "MAX": 60.0 },
		{ "NAME": "holdEmpty",      "LABEL": "Hold When Empty (s)",  "TYPE": "float", "DEFAULT": 1.5,  "MIN": 0.0, "MAX": 60.0 },
		{ "NAME": "useManual",      "LABEL": "Manual Progress",      "TYPE": "bool",  "DEFAULT": false },
		{ "NAME": "manualProgress", "LABEL": "Progress (0-1)",       "TYPE": "float", "DEFAULT": 0.0,  "MIN": 0.0, "MAX": 1.0 },
		{ "NAME": "personScale",    "LABEL": "Builder Size",         "TYPE": "float", "DEFAULT": 0.75, "MIN": 0.2, "MAX": 1.5 },
		{ "NAME": "showLabels",     "LABEL": "Tile Numbers",         "TYPE": "bool",  "DEFAULT": true },
		{ "NAME": "showOverlay",    "LABEL": "Circles & Diagonals",  "TYPE": "bool",  "DEFAULT": true },
		{ "NAME": "showSlots",      "LABEL": "Empty Slot Outlines",  "TYPE": "bool",  "DEFAULT": true },
		{ "NAME": "ledTexture",     "LABEL": "LED Pixel Texture",    "TYPE": "float", "DEFAULT": 0.25, "MIN": 0.0, "MAX": 1.0 },
		{ "NAME": "ledPitch",       "LABEL": "LEDs Per Tile Side",   "TYPE": "float", "DEFAULT": 16.0, "MIN": 2.0, "MAX": 128.0 },
		{ "NAME": "bgColor",        "LABEL": "Background",           "TYPE": "color", "DEFAULT": [0.0, 0.0, 0.0, 1.0] }
	]
}*/

// Timeline (repeats forever):
//   build  : tiles go in bottom row first, far right first, so the builder
//            always walks through empty space from the left edge.
//   hold   : wall full
//   remove : exact reverse order - the builder always takes the nearest tile.
//   hold   : wall empty

#define PI  3.14159265
#define TAU 6.28318531

// ---------- animation state (filled in by computeState) ----------
float gRows;
vec2  gOrigin;       // bottom-left of the grid in pixels (grid is pinned to the top-left)
float activeIdx;     // build-order index of the tile in play
float placedCount;   // build-order indices below this are on the wall
float activeVis, activeX, activeRow, activeCol, activePower, activeFlash, activeLift;
float personVis, personX, personRow, personFacing, personCarry, personMoving, walkDist;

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

// ---------- shapes ----------
float sdBox(vec2 p, vec2 h) {
	vec2 d = abs(p) - h;
	return length(max(d, 0.0)) + min(max(d.x, d.y), 0.0);
}

// premultiplied "over" with a dark outline
vec4 paint(vec4 acc, float sd, vec3 col, float edge, float aa) {
	float a = clamp(0.5 - sd / aa, 0.0, 1.0);
	float inner = clamp(0.5 - (sd + edge) / aa, 0.0, 1.0);
	vec3 c = mix(vec3(0.05, 0.04, 0.04), col, inner);
	return vec4(acc.rgb * (1.0 - a) + c * a, acc.a * (1.0 - a) + a);
}

// limb hanging from a pivot, rotated by ang (positive swings the end forward)
vec4 limb(vec4 acc, vec2 p, vec2 pivot, float ang, float len, float w,
          vec3 c1, vec3 c2, float tipLen, float edge, float aa) {
	vec2 q = p - pivot;
	float cs = cos(ang), sn = sin(ang);
	q = vec2(cs * q.x + sn * q.y, -sn * q.x + cs * q.y);
	float sd = sdBox(q - vec2(0.0, -len * 0.5), vec2(w * 0.5, len * 0.5));
	vec3 col = q.y < -(len - tipLen) ? c2 : c1;
	return paint(acc, sd, col, edge, aa);
}

// ---------- the builder ----------
float hash1(float n) { return fract(sin(n * 12.9898 + 78.233) * 43758.5453); }

vec3 skinColor() {
	float t = float(skinTone);
	if (t > 3.5) t = floor(hash1(activeIdx + 3.7) * 4.0);
	if (t < 0.5) return vec3(0.96, 0.80, 0.66);
	if (t < 1.5) return vec3(0.87, 0.66, 0.48);
	if (t < 2.5) return vec3(0.68, 0.46, 0.30);
	return vec3(0.42, 0.27, 0.17);
}

// u: person space, x forward (already flipped by facing), y up from the feet, 1.0 = person height
vec4 worker(vec2 u, float aa) {
	vec4 acc = vec4(0.0);
	float edge = 0.02;
	float amp = personMoving;
	float ph = walkDist * TAU / max(0.2, personScale * 1.1);
	u.y -= abs(sin(ph)) * 0.03 * amp;

	vec3 vest  = vec3(1.0, 0.45, 0.05);
	vec3 pants = vec3(0.16, 0.22, 0.48);
	vec3 boot  = vec3(0.30, 0.18, 0.08);
	vec3 skin  = skinColor();
	vec3 hat   = vec3(1.0, 0.82, 0.10);
	float shade = 0.72;

	float legA = sin(ph) * 0.55 * amp;
	float armA = -sin(ph) * 0.6 * amp;
	float armBack = armA, armFront = -armA;
	if (personCarry > 0.5) {
		armBack  = PI - 0.30;
		armFront = PI - 0.42;
	}

	vec2 hip = vec2(0.0, 0.40);
	vec2 shoulder = vec2(0.0, 0.69);

	// back arm + back leg (darker)
	acc = limb(acc, u, shoulder + vec2(-0.03, 0.0), armBack, 0.32, 0.09, vest * shade, skin * shade, 0.07, edge, aa);
	acc = limb(acc, u, hip, -legA, 0.40, 0.12, pants * shade, boot * shade, 0.08, edge, aa);
	// torso + reflective stripe
	acc = paint(acc, sdBox(u - vec2(0.0, 0.56), vec2(0.11, 0.17)), vest, edge, aa);
	acc = paint(acc, sdBox(u - vec2(0.0, 0.53), vec2(0.105, 0.022)), vec3(0.88, 0.9, 0.85), 0.0, aa);
	// front leg
	acc = limb(acc, u, hip, legA, 0.40, 0.12, pants, boot, 0.08, edge, aa);
	// head, eye, hard hat
	acc = paint(acc, sdBox(u - vec2(0.0, 0.835), vec2(0.115, 0.105)), skin, edge, aa);
	acc = paint(acc, sdBox(u - vec2(0.065, 0.85), vec2(0.02, 0.028)), vec3(0.08), 0.0, aa);
	acc = paint(acc, sdBox(u - vec2(-0.005, 0.965), vec2(0.125, 0.045)), hat, edge, aa);
	acc = paint(acc, sdBox(u - vec2(0.06, 0.928), vec2(0.13, 0.016)), hat, edge, aa);
	// front arm
	acc = limb(acc, u, shoulder + vec2(0.03, 0.0), armFront, 0.32, 0.09, vest, skin, 0.07, edge, aa);
	return acc;
}

vec2 rot45(vec2 d) { return vec2(d.x + d.y, d.y - d.x) * 0.70710678; }

float sdRoundBox(vec2 p, vec2 h, float r) { return sdBox(p, h - r) - r; }

// every builder gets a hard hat
vec4 hardHat(vec4 acc, vec2 u, vec2 c, float w, float edge, float aa) {
	vec3 hat = vec3(1.0, 0.82, 0.10);
	acc = paint(acc, sdRoundBox(u - c - vec2(0.0, w * 0.2), vec2(w * 0.95, w * 0.55), w * 0.45), hat, edge, aa);
	return paint(acc, sdBox(u - c - vec2(w * 0.35, -w * 0.3), vec2(w * 1.15, w * 0.14)), hat, edge, aa);
}

vec4 dog(vec2 u, float aa) {
	vec4 acc = vec4(0.0);
	float edge = 0.02;
	float amp = personMoving;
	float ph = walkDist * TAU / max(0.2, personScale * 0.7);
	u.y -= abs(sin(ph)) * 0.025 * amp;
	vec3 fur  = vec3(0.74, 0.46, 0.20);
	vec3 ear  = vec3(0.42, 0.24, 0.10);
	vec3 paw  = vec3(0.98, 0.93, 0.85);
	float s = sin(ph) * 0.5 * amp;
	float wag = sin(TIME * 16.0) * 0.35;
	float hy = personCarry > 0.5 ? 0.05 : 0.0;

	// short legs, long body, big head
	acc = limb(acc, u, vec2(-0.22, 0.22), -s, 0.22, 0.09, fur * 0.7, paw * 0.7, 0.05, edge, aa);
	acc = limb(acc, u, vec2( 0.18, 0.22),  s, 0.22, 0.09, fur * 0.7, paw * 0.7, 0.05, edge, aa);
	acc = limb(acc, u, vec2(-0.29, 0.36), PI + 0.8 + wag, 0.18, 0.07, fur, paw, 0.05, edge, aa);
	acc = paint(acc, sdRoundBox(u - vec2(-0.02, 0.30), vec2(0.31, 0.11), 0.07), fur, edge, aa);
	acc = paint(acc, sdRoundBox(u - vec2(0.0, 0.245), vec2(0.2, 0.045), 0.04), paw, 0.0, aa);
	acc = limb(acc, u, vec2(-0.22, 0.22),  s, 0.22, 0.09, fur, paw, 0.05, edge, aa);
	acc = limb(acc, u, vec2( 0.18, 0.22), -s, 0.22, 0.09, fur, paw, 0.05, edge, aa);
	// neck, collar, head
	vec2 hc = vec2(0.30, 0.52 + hy);
	acc = paint(acc, sdBox(u - vec2(0.22, 0.42 + hy * 0.5), vec2(0.08, 0.1)), fur, edge, aa);
	acc = paint(acc, sdBox(u - vec2(0.22, 0.38), vec2(0.09, 0.03)), vec3(0.85, 0.12, 0.12), edge, aa);
	acc = paint(acc, sdBox(u - vec2(0.24, 0.345), vec2(0.022)), vec3(1.0, 0.8, 0.2), 0.012, aa);
	acc = paint(acc, sdRoundBox(u - hc, vec2(0.13, 0.11), 0.05), fur, edge, aa);
	acc = paint(acc, sdRoundBox(u - hc - vec2(0.15, -0.04), vec2(0.09, 0.055), 0.04), paw, edge, aa);
	acc = paint(acc, sdRoundBox(u - hc - vec2(0.225, -0.01), vec2(0.03, 0.026), 0.015), vec3(0.05), 0.0, aa);
	acc = paint(acc, sdBox(u - hc - vec2(0.15, -0.085), vec2(0.05, 0.008)), vec3(0.25, 0.05, 0.05), 0.0, aa);
	acc = paint(acc, sdBox(u - hc - vec2(0.06, 0.03), vec2(0.02, 0.026)), vec3(0.05), 0.0, aa);
	acc = paint(acc, sdRoundBox(u - hc - vec2(-0.07, -0.01), vec2(0.05, 0.1), 0.04), ear, edge, aa);
	return hardHat(acc, u, hc + vec2(0.0, 0.12), 0.11, edge, aa);
}

vec4 cat(vec2 u, float aa) {
	vec4 acc = vec4(0.0);
	float edge = 0.02;
	float amp = personMoving;
	float ph = walkDist * TAU / max(0.2, personScale * 0.8);
	u.y -= abs(sin(ph)) * 0.02 * amp;
	vec3 fur = vec3(0.96, 0.62, 0.26);
	vec3 stripe = fur * 0.72;
	vec3 sock = vec3(0.98, 0.95, 0.9);
	float s = sin(ph) * 0.5 * amp;
	float sway = sin(TIME * 3.0) * 0.2;
	float hy = personCarry > 0.5 ? 0.05 : 0.0;

	acc = limb(acc, u, vec2(-0.20, 0.27), -s, 0.27, 0.075, fur * 0.7, sock * 0.7, 0.05, edge, aa);
	acc = limb(acc, u, vec2( 0.18, 0.27),  s, 0.27, 0.075, fur * 0.7, sock * 0.7, 0.05, edge, aa);
	// tail: base + curled tip
	float ta = PI + 0.45 + sway;
	vec2 tb = vec2(-0.27, 0.36);
	acc = limb(acc, u, tb, ta, 0.24, 0.055, fur, fur, 0.0, edge, aa);
	vec2 tEnd = tb + vec2(sin(ta), -cos(ta)) * 0.22;
	acc = limb(acc, u, tEnd, ta - 1.1, 0.11, 0.055, fur, stripe, 0.05, edge, aa);
	// striped body
	vec3 body = sin(u.x * 48.0) > 0.35 ? stripe : fur;
	acc = paint(acc, sdRoundBox(u - vec2(-0.02, 0.34), vec2(0.28, 0.085), 0.05), body, edge, aa);
	acc = limb(acc, u, vec2(-0.20, 0.27),  s, 0.27, 0.075, fur, sock, 0.05, edge, aa);
	acc = limb(acc, u, vec2( 0.18, 0.27), -s, 0.27, 0.075, fur, sock, 0.05, edge, aa);
	// ears (diamonds tucked behind the head), head, face
	vec2 hc = vec2(0.31, 0.50 + hy);
	acc = paint(acc, sdBox(rot45(u - hc - vec2(-0.07, 0.10)), vec2(0.05)), fur, edge, aa);
	acc = paint(acc, sdBox(rot45(u - hc - vec2( 0.075, 0.10)), vec2(0.05)), fur, edge, aa);
	acc = paint(acc, sdRoundBox(u - hc, vec2(0.105, 0.09), 0.035), fur, edge, aa);
	acc = paint(acc, sdBox(u - hc - vec2(0.045, 0.02), vec2(0.024, 0.03)), vec3(0.35, 0.85, 0.3), 0.0, aa);
	acc = paint(acc, sdBox(u - hc - vec2(0.05, 0.02), vec2(0.007, 0.026)), vec3(0.03), 0.0, aa);
	acc = paint(acc, sdBox(u - hc - vec2(0.105, -0.02), vec2(0.016, 0.013)), vec3(1.0, 0.5, 0.6), 0.0, aa);
	return hardHat(acc, u, hc + vec2(0.0, 0.10), 0.075, edge, aa);
}

vec4 duck(vec2 u, float aa) {
	vec4 acc = vec4(0.0);
	float edge = 0.02;
	float amp = personMoving;
	float ph = walkDist * TAU / max(0.2, personScale * 0.6);
	// waddle
	u.y -= abs(sin(ph)) * 0.03 * amp;
	u.x += sin(ph) * 0.015 * amp;
	vec3 yel = vec3(1.0, 0.86, 0.18);
	vec3 org = vec3(1.0, 0.52, 0.08);
	float s = sin(ph) * 0.6 * amp;

	// legs + flat feet
	for (int k = 0; k < 2; k++) {
		float side = k == 0 ? -1.0 : 1.0;
		vec2 hip = vec2(0.03 * side, 0.18);
		float a = s * side;
		vec3 lc = k == 0 ? org * 0.75 : org;
		acc = limb(acc, u, hip, a, 0.17, 0.06, lc, lc, 0.0, edge, aa);
		vec2 tip = hip + vec2(sin(a), -cos(a)) * 0.16;
		acc = paint(acc, sdRoundBox(u - tip - vec2(0.05, 0.0), vec2(0.08, 0.025), 0.02), lc, edge, aa);
	}
	// tail tuft, body
	acc = paint(acc, sdBox(rot45(u - vec2(-0.24, 0.40)), vec2(0.06)), yel, edge, aa);
	acc = paint(acc, sdRoundBox(u - vec2(-0.02, 0.32), vec2(0.23, 0.14), 0.11), yel, edge, aa);
	// neck, head, beak, eye
	acc = paint(acc, sdBox(u - vec2(0.12, 0.49), vec2(0.065, 0.11)), yel, edge, aa);
	acc = paint(acc, length(u - vec2(0.15, 0.64)) - 0.12, yel, edge, aa);
	acc = paint(acc, sdRoundBox(u - vec2(0.29, 0.605), vec2(0.09, 0.045), 0.03), org, edge, aa);
	acc = paint(acc, sdBox(u - vec2(0.19, 0.67), vec2(0.02, 0.025)), vec3(0.05), 0.0, aa);
	// wing: raised to hold the tile, otherwise folded and flapping a little
	if (personCarry > 0.5) {
		// wing raised up and forward, rounded
		vec2 wq = u - vec2(-0.06, 0.34);
		float wa = PI - 0.5;
		wq = vec2(cos(wa) * wq.x + sin(wa) * wq.y, -sin(wa) * wq.x + cos(wa) * wq.y);
		acc = paint(acc, sdRoundBox(wq - vec2(0.0, -0.14), vec2(0.075, 0.16), 0.07), yel * 0.85, edge, aa);
	} else {
		float flap = sin(TIME * 10.0) * 0.12 * amp;
		acc = paint(acc, sdRoundBox(u - vec2(-0.05, 0.34 + flap * 0.1), vec2(0.15, 0.075), 0.07), yel * 0.85, edge, aa);
	}
	return hardHat(acc, u, vec2(0.15, 0.76), 0.10, edge, aa);
}

float sdEllipse(vec2 p, vec2 r) { return (length(p / r) - 1.0) * min(r.x, r.y); }

vec4 monster(vec2 u, float aa) {
	vec4 acc = vec4(0.0);
	float edge = 0.02;
	float amp = personMoving;
	float ph = walkDist * TAU / max(0.2, personScale * 0.6);
	u.y -= abs(sin(ph)) * 0.04 * amp;
	vec3 fur  = vec3(0.55, 0.30, 0.88);
	vec3 horn = vec3(0.98, 0.92, 0.75);
	float s = sin(ph) * 0.6 * amp;
	float armA = personCarry > 0.5 ? PI - 0.35 : -sin(ph) * 0.5 * amp;

	// stubby legs, long dangly arms
	acc = limb(acc, u, vec2(-0.03, 0.2), -s, 0.2, 0.12, fur * 0.65, fur * 0.5, 0.05, edge, aa);
	acc = limb(acc, u, vec2(-0.2, 0.55), personCarry > 0.5 ? PI + 0.15 : -armA, 0.36, 0.09, fur * 0.7, fur * 0.55, 0.07, edge, aa);
	acc = paint(acc, sdBox(rot45(u - vec2(-0.13, 0.76)), vec2(0.045)), horn, edge, aa);
	acc = paint(acc, sdBox(rot45(u - vec2( 0.11, 0.76)), vec2(0.045)), horn, edge, aa);
	// shaggy round body (wavy outline = fur)
	vec2 bq = u - vec2(0.0, 0.46);
	float fuzz = sin(atan(bq.y, bq.x) * 22.0 + TIME * 4.0) * 0.012;
	vec3 bodyCol = mix(fur, fur * 0.8, step(0.6, fract(u.x * 9.0 + u.y * 7.0)) * step(0.6, fract(u.y * 11.0 - u.x * 3.0)));
	acc = paint(acc, sdRoundBox(bq, vec2(0.24, 0.29), 0.2) + fuzz, bodyCol, edge, aa);
	acc = limb(acc, u, vec2(0.03, 0.2), s, 0.2, 0.12, fur * 0.8, fur * 0.6, 0.05, edge, aa);
	// one big eye
	acc = paint(acc, length(u - vec2(0.09, 0.6)) - 0.1, vec3(1.0), edge, aa);
	float look = sin(TIME * 1.3) * 0.02;
	acc = paint(acc, length(u - vec2(0.12 + look, 0.6)) - 0.045, vec3(0.1, 0.6, 0.2), 0.0, aa);
	acc = paint(acc, length(u - vec2(0.13 + look, 0.6)) - 0.022, vec3(0.02), 0.0, aa);
	// toothy grin
	acc = paint(acc, sdRoundBox(u - vec2(0.12, 0.39), vec2(0.1, 0.045), 0.03), vec3(0.15, 0.02, 0.08), edge, aa);
	acc = paint(acc, sdBox(rot45(u - vec2(0.07, 0.425)), vec2(0.018)), vec3(1.0), 0.0, aa);
	acc = paint(acc, sdBox(rot45(u - vec2(0.15, 0.425)), vec2(0.018)), vec3(1.0), 0.0, aa);
	acc = paint(acc, sdBox(rot45(u - vec2(0.11, 0.355)), vec2(0.016)), vec3(1.0), 0.0, aa);
	acc = hardHat(acc, u, vec2(-0.01, 0.76), 0.12, edge, aa);
	acc = limb(acc, u, vec2(0.21, 0.55), personCarry > 0.5 ? PI - 0.15 : armA, 0.36, 0.09, fur * 0.9, fur * 0.7, 0.07, edge, aa);
	return acc;
}

vec4 bear(vec2 u, float aa) {
	vec4 acc = vec4(0.0);
	float edge = 0.02;
	float amp = personMoving;
	float ph = walkDist * TAU / max(0.2, personScale * 1.0);
	u.y -= abs(sin(ph)) * 0.03 * amp;
	vec3 fur   = vec3(0.50, 0.32, 0.18);
	vec3 light = vec3(0.82, 0.66, 0.46);
	float legA = sin(ph) * 0.45 * amp;
	float armA = personCarry > 0.5 ? PI - 0.2 : -sin(ph) * 0.5 * amp;
	float armB = personCarry > 0.5 ? PI + 0.2 : sin(ph) * 0.5 * amp;

	acc = limb(acc, u, vec2(-0.17, 0.62), armB, 0.3, 0.12, fur * 0.7, light * 0.7, 0.06, edge, aa);
	acc = limb(acc, u, vec2(-0.06, 0.32), -legA, 0.3, 0.15, fur * 0.7, fur * 0.55, 0.06, edge, aa);
	acc = paint(acc, sdRoundBox(u - vec2(0.0, 0.5), vec2(0.21, 0.23), 0.13), fur, edge, aa);
	acc = paint(acc, sdRoundBox(u - vec2(0.07, 0.47), vec2(0.12, 0.16), 0.1), light, 0.0, aa);
	acc = limb(acc, u, vec2(0.06, 0.32), legA, 0.3, 0.15, fur, fur * 0.8, 0.06, edge, aa);
	// head: ear, round head, muzzle, nose, eye
	vec2 hc = vec2(0.05, 0.82);
	acc = paint(acc, length(u - hc - vec2(-0.09, 0.11)) - 0.055, fur, edge, aa);
	acc = paint(acc, length(u - hc - vec2(-0.09, 0.11)) - 0.025, light, 0.0, aa);
	acc = paint(acc, length(u - hc) - 0.15, fur, edge, aa);
	acc = paint(acc, sdRoundBox(u - hc - vec2(0.13, -0.04), vec2(0.08, 0.055), 0.05), light, edge, aa);
	acc = paint(acc, sdRoundBox(u - hc - vec2(0.2, -0.02), vec2(0.03, 0.022), 0.02), vec3(0.05), 0.0, aa);
	acc = paint(acc, length(u - hc - vec2(0.07, 0.04)) - 0.02, vec3(0.05), 0.0, aa);
	acc = hardHat(acc, u, hc + vec2(0.0, 0.13), 0.12, edge, aa);
	acc = limb(acc, u, vec2(0.19, 0.62), armA, 0.3, 0.12, fur, light, 0.06, edge, aa);
	return acc;
}

vec4 alien(vec2 u, float aa) {
	vec4 acc = vec4(0.0);
	float edge = 0.02;
	// rides a little hover-saucer instead of walking
	u.y -= 0.06 + sin(TIME * 3.0) * 0.025;
	float tilt = personMoving * 0.08;
	u = vec2(cos(tilt) * u.x - sin(tilt) * u.y, sin(tilt) * u.x + cos(tilt) * u.y);
	vec3 skin  = vec3(0.45, 0.92, 0.40);
	vec3 suit  = vec3(0.70, 0.74, 0.82);
	vec3 metal = vec3(0.62, 0.66, 0.72);
	float armA = personCarry > 0.5 ? PI - 0.25 : -0.25 + sin(TIME * 2.0) * 0.1;

	// antennae with blinking tips
	vec2 aBase = vec2(0.02, 0.78);
	for (int k = 0; k < 2; k++) {
		float an = k == 0 ? PI + 0.35 : PI - 0.25;
		acc = limb(acc, u, aBase, an, 0.16, 0.025, skin * 0.8, skin * 0.8, 0.0, edge, aa);
		vec2 tip = aBase + vec2(sin(an), -cos(an)) * 0.16;
		float blink = 0.5 + 0.5 * sin(TIME * 6.0 + float(k) * 2.0);
		acc = paint(acc, length(u - tip) - 0.035, mix(vec3(0.9, 0.2, 0.3), vec3(1.0, 0.9, 0.3), blink), edge, aa);
	}
	acc = limb(acc, u, vec2(-0.1, 0.42), personCarry > 0.5 ? PI + 0.25 : 0.2, 0.26, 0.06, suit * 0.75, skin * 0.75, 0.06, edge, aa);
	// skinny body in a silver suit
	acc = paint(acc, sdRoundBox(u - vec2(0.0, 0.33), vec2(0.1, 0.15), 0.06), suit, edge, aa);
	acc = paint(acc, length(u - vec2(0.04, 0.38)) - 0.03, vec3(0.3, 0.8, 1.0), 0.0, aa);
	// big head and huge black eyes
	vec2 hc = vec2(0.03, 0.62);
	acc = paint(acc, sdEllipse(u - hc, vec2(0.16, 0.15)), skin, edge, aa);
	vec2 eq = u - hc - vec2(0.08, 0.0);
	eq = vec2(cos(0.5) * eq.x + sin(0.5) * eq.y, -sin(0.5) * eq.x + cos(0.5) * eq.y);
	acc = paint(acc, sdEllipse(eq, vec2(0.06, 0.035)), vec3(0.03), 0.0, aa);
	acc = paint(acc, length(u - hc - vec2(0.095, 0.012)) - 0.01, vec3(1.0), 0.0, aa);
	acc = paint(acc, sdBox(u - hc - vec2(0.1, -0.08), vec2(0.03, 0.006)), vec3(0.1, 0.35, 0.1), 0.0, aa);
	acc = limb(acc, u, vec2(0.11, 0.42), armA, 0.28, 0.06, suit, skin, 0.06, edge, aa);
	// saucer with running lights
	acc = paint(acc, sdEllipse(u - vec2(0.0, 0.17), vec2(0.15, 0.08)), vec3(0.55, 0.85, 1.0) * 0.8, edge, aa);
	acc = paint(acc, sdEllipse(u - vec2(0.0, 0.12), vec2(0.34, 0.07)), metal, edge, aa);
	for (int k = 0; k < 5; k++) {
		float fk = float(k);
		float on = step(0.5, fract(TIME * 2.0 - fk * 0.2));
		acc = paint(acc, length(u - vec2(-0.22 + fk * 0.11, 0.115)) - 0.022,
		            mix(vec3(0.3, 0.3, 0.1), vec3(1.0, 0.95, 0.4), on), 0.0, aa);
	}
	return acc;
}

vec2 rotP(vec2 p, float a) { return vec2(cos(a) * p.x + sin(a) * p.y, -sin(a) * p.x + cos(a) * p.y); }

vec4 turtle(vec2 u, float aa) {
	vec4 acc = vec4(0.0);
	float edge = 0.02;
	float amp = personMoving;
	float ph = walkDist * TAU / max(0.2, personScale * 0.5);
	u.y -= abs(sin(ph)) * 0.012 * amp;
	vec3 skin  = vec3(0.55, 0.80, 0.35);
	vec3 shell = vec3(0.25, 0.55, 0.22);
	vec3 rim   = vec3(0.80, 0.70, 0.35);
	float s = sin(ph) * 0.45 * amp;
	float hy = personCarry > 0.5 ? 0.06 : 0.0;

	acc = limb(acc, u, vec2(-0.18, 0.2), -s, 0.15, 0.1, skin * 0.7, skin * 0.6, 0.0, edge, aa);
	acc = limb(acc, u, vec2( 0.16, 0.2),  s, 0.15, 0.1, skin * 0.7, skin * 0.6, 0.0, edge, aa);
	acc = paint(acc, sdBox(rot45(u - vec2(-0.32, 0.19)), vec2(0.04)), skin, edge, aa);
	// neck + head poking out the front
	vec2 hc = vec2(0.40, 0.33 + hy);
	acc = paint(acc, sdRoundBox(u - vec2(0.31, 0.26 + hy * 0.5), vec2(0.07, 0.05 + hy * 0.5), 0.04), skin, edge, aa);
	acc = paint(acc, sdRoundBox(u - hc, vec2(0.09, 0.07), 0.06), skin, edge, aa);
	acc = paint(acc, length(u - hc - vec2(0.03, 0.025)) - 0.018, vec3(0.05), 0.0, aa);
	acc = paint(acc, sdBox(u - hc - vec2(0.05, -0.03), vec2(0.03, 0.006)), vec3(0.15, 0.3, 0.1), 0.0, aa);
	acc = hardHat(acc, u, hc + vec2(-0.01, 0.065), 0.08, edge, aa);
	// domed shell with a tiled pattern and a rim
	vec2 sq = u - vec2(-0.02, 0.2);
	float sd = max(sdEllipse(sq, vec2(0.3, 0.22)), -sq.y);
	vec2 cell = fract(vec2(sq.x * 8.0, sq.y * 8.0 + 0.5 * step(0.5, fract(sq.x * 4.0)))) - 0.5;
	vec3 sc = max(abs(cell.x), abs(cell.y)) > 0.42 ? shell * 0.6 : shell;
	acc = paint(acc, sd, sc, edge, aa);
	acc = paint(acc, sdRoundBox(u - vec2(-0.02, 0.2), vec2(0.33, 0.035), 0.03), rim, edge, aa);
	acc = limb(acc, u, vec2(-0.18, 0.2),  s, 0.15, 0.1, skin, skin * 0.85, 0.0, edge, aa);
	acc = limb(acc, u, vec2( 0.16, 0.2), -s, 0.15, 0.1, skin, skin * 0.85, 0.0, edge, aa);
	return acc;
}

vec4 robot(vec2 u, float aa) {
	vec4 acc = vec4(0.0);
	float edge = 0.02;
	float amp = personMoving;
	float ph = walkDist * TAU / max(0.2, personScale * 0.9);
	u.y -= abs(sin(ph)) * 0.02 * amp;
	vec3 metal = vec3(0.68, 0.72, 0.78);
	vec3 dark  = vec3(0.35, 0.38, 0.44);
	float legA = sin(ph) * 0.35 * amp;
	float armA = personCarry > 0.5 ? PI - 0.15 : -sin(ph) * 0.4 * amp;
	float armB = personCarry > 0.5 ? PI + 0.15 : sin(ph) * 0.4 * amp;

	acc = limb(acc, u, vec2(-0.2, 0.6), armB, 0.3, 0.08, dark, vec3(0.9, 0.6, 0.1), 0.06, edge, aa);
	acc = limb(acc, u, vec2(-0.06, 0.34), -legA, 0.33, 0.11, dark * 0.8, dark * 0.6, 0.06, edge, aa);
	acc = limb(acc, u, vec2( 0.06, 0.34),  legA, 0.33, 0.11, dark, dark * 0.75, 0.06, edge, aa);
	// body with a hazard stripe and blinking lights
	acc = paint(acc, sdRoundBox(u - vec2(0.0, 0.5), vec2(0.18, 0.17), 0.03), metal, edge, aa);
	vec2 hz = u - vec2(0.0, 0.39);
	if (abs(hz.y) < 0.03 && abs(hz.x) < 0.17) {
		vec3 hzc = fract((hz.x + hz.y) * 12.0) < 0.5 ? vec3(1.0, 0.8, 0.1) : vec3(0.08);
		acc = paint(acc, sdBox(hz, vec2(0.17, 0.03)), hzc, 0.0, aa);
	}
	for (int k = 0; k < 3; k++) {
		float fk = float(k);
		float on = step(0.5, fract(TIME * 1.5 + fk * 0.33));
		vec3 lc = k == 0 ? vec3(1.0, 0.2, 0.2) : (k == 1 ? vec3(0.2, 1.0, 0.3) : vec3(0.2, 0.6, 1.0));
		acc = paint(acc, length(u - vec2(-0.08 + fk * 0.08, 0.56)) - 0.025, lc * (0.35 + 0.65 * on), 0.008, aa);
	}
	// head: visor with glowing eyes, antenna
	vec2 hc = vec2(0.0, 0.8);
	acc = paint(acc, sdBox(u - vec2(0.0, 0.67), vec2(0.04, 0.03)), dark, edge, aa);
	acc = limb(acc, u, hc + vec2(-0.05, 0.1), PI, 0.13, 0.02, dark, dark, 0.0, edge, aa);
	acc = paint(acc, length(u - hc - vec2(-0.05, 0.24)) - 0.03, vec3(1.0, 0.2, 0.2) * (0.5 + 0.5 * step(0.5, fract(TIME))), edge, aa);
	acc = paint(acc, sdRoundBox(u - hc, vec2(0.14, 0.11), 0.03), metal, edge, aa);
	acc = paint(acc, sdRoundBox(u - hc - vec2(0.03, 0.0), vec2(0.1, 0.05), 0.03), vec3(0.05, 0.08, 0.12), 0.0, aa);
	float eyeOn = step(0.06, fract(TIME * 0.4));
	acc = paint(acc, sdBox(u - hc - vec2(0.0, 0.0), vec2(0.025, 0.025 * eyeOn + 0.004)), vec3(0.2, 0.95, 1.0), 0.0, aa);
	acc = paint(acc, sdBox(u - hc - vec2(0.08, 0.0), vec2(0.025, 0.025 * eyeOn + 0.004)), vec3(0.2, 0.95, 1.0), 0.0, aa);
	acc = hardHat(acc, u, hc + vec2(0.0, 0.13), 0.12, edge, aa);
	acc = limb(acc, u, vec2(0.2, 0.6), armA, 0.3, 0.08, metal * 0.9, vec3(0.9, 0.6, 0.1), 0.06, edge, aa);
	return acc;
}

vec4 penguin(vec2 u, float aa) {
	vec4 acc = vec4(0.0);
	float edge = 0.02;
	float amp = personMoving;
	float ph = walkDist * TAU / max(0.2, personScale * 0.45);
	// waddle side to side
	float rock = sin(ph) * 0.12 * amp;
	u = rotP(u, rock);
	vec3 blk = vec3(0.12, 0.13, 0.18);
	vec3 wht = vec3(0.97);
	vec3 org = vec3(1.0, 0.6, 0.1);
	float fA = personCarry > 0.5 ? PI - 0.2 : 0.35 + sin(TIME * 8.0) * 0.1 * amp;
	float fB = personCarry > 0.5 ? PI + 0.2 : -0.35;

	acc = paint(acc, sdRoundBox(u - vec2(-0.05, 0.02), vec2(0.08, 0.025), 0.02), org * 0.8, edge, aa);
	acc = limb(acc, u, vec2(-0.17, 0.55), fB, 0.28, 0.08, blk, blk, 0.0, edge, aa);
	acc = paint(acc, sdEllipse(u - vec2(0.0, 0.42), vec2(0.21, 0.36)), blk, edge, aa);
	acc = paint(acc, sdEllipse(u - vec2(0.07, 0.38), vec2(0.12, 0.27)), wht, 0.0, aa);
	acc = paint(acc, length(u - vec2(0.08, 0.66)) - 0.025, vec3(1.0), 0.0, aa);
	acc = paint(acc, length(u - vec2(0.09, 0.66)) - 0.014, vec3(0.02), 0.0, aa);
	acc = paint(acc, sdRoundBox(u - vec2(0.22, 0.6), vec2(0.07, 0.025), 0.02), org, edge, aa);
	acc = paint(acc, sdRoundBox(u - vec2(0.07, 0.02), vec2(0.08, 0.025), 0.02), org, edge, aa);
	acc = hardHat(acc, u, vec2(0.02, 0.8), 0.12, edge, aa);
	acc = limb(acc, u, vec2(0.17, 0.55), fA, 0.28, 0.08, blk * 1.3, blk * 1.3, 0.0, edge, aa);
	return acc;
}

vec4 frog(vec2 u, float aa) {
	vec4 acc = vec4(0.0);
	float edge = 0.02;
	float amp = personMoving;
	// hops instead of walking
	float hop = fract(walkDist / max(0.2, personScale * 0.8));
	float air = sin(hop * PI) * amp;
	u.y -= air * 0.22;
	vec3 grn = vec3(0.35, 0.80, 0.30);
	vec3 bel = vec3(0.85, 0.92, 0.55);
	float legStretch = air;
	float armA = personCarry > 0.5 ? PI - 0.8 : 0.4 + air * 0.6;

	// back leg: folded on the ground, stretched in the air
	acc = paint(acc, sdEllipse(rotP(u - vec2(-0.17, 0.14), -0.3 - legStretch * 0.5), vec2(0.12, 0.07)), grn * 0.8, edge, aa);
	acc = limb(acc, u, vec2(-0.2, 0.1), -0.9 - legStretch * 0.8, 0.14, 0.06, grn * 0.8, grn * 0.8, 0.0, edge, aa);
	acc = paint(acc, sdRoundBox(u - vec2(-0.12 - legStretch * 0.15, 0.02 - legStretch * 0.06), vec2(0.09, 0.022), 0.02), grn * 0.7, edge, aa);
	// body
	acc = paint(acc, sdEllipse(rotP(u - vec2(0.0, 0.24), 0.25), vec2(0.23, 0.15)), grn, edge, aa);
	acc = paint(acc, sdEllipse(rotP(u - vec2(0.06, 0.2), 0.25), vec2(0.14, 0.09)), bel, 0.0, aa);
	// front arm, reaching up and forward in front of the face
	acc = limb(acc, u, vec2(0.2, 0.2), armA, 0.2, 0.06, grn, grn * 0.85, 0.0, edge, aa);
	// big eyes on top
	for (int k = 0; k < 2; k++) {
		vec2 ec = k == 0 ? vec2(0.04, 0.43) : vec2(0.17, 0.41);
		acc = paint(acc, length(u - ec) - 0.075, grn, edge, aa);
		acc = paint(acc, length(u - ec - vec2(0.01, 0.0)) - 0.05, vec3(1.0), 0.0, aa);
		acc = paint(acc, sdBox(u - ec - vec2(0.025, 0.0), vec2(0.022, 0.012)), vec3(0.02), 0.0, aa);
	}
	acc = paint(acc, sdBox(rotP(u - vec2(0.17, 0.29), 0.3), vec2(0.07, 0.006)), vec3(0.15, 0.35, 0.1), 0.0, aa);
	acc = hardHat(acc, u, vec2(0.1, 0.5), 0.09, edge, aa);
	return acc;
}



// two-part arm: upper arm then forearm (used for the luchador's flex)
vec4 bentArm(vec4 acc, vec2 u, vec2 sh, float a1, float a2, float w, vec3 c1, vec3 c2, float edge, float aa) {
	acc = limb(acc, u, sh, a1, 0.16, w, c1, c1, 0.0, edge, aa);
	vec2 el = sh + vec2(sin(a1), -cos(a1)) * 0.15;
	return limb(acc, u, el, a2, 0.16, w, c2, c2, 0.0, edge, aa);
}

vec4 luchador(vec2 u, float aa) {
	vec4 acc = vec4(0.0);
	float edge = 0.02;
	float amp = personMoving;
	float ph = walkDist * TAU / max(0.2, personScale * 1.1);
	u.y -= abs(sin(ph)) * 0.03 * amp;
	vec3 skin  = skinColor();
	vec3 mask  = vec3(0.90, 0.10, 0.55);
	vec3 gold  = vec3(1.0, 0.80, 0.15);
	vec3 tights = vec3(0.10, 0.35, 0.90);
	vec3 cape  = vec3(0.85, 0.12, 0.12);
	float legA = sin(ph) * 0.55 * amp;
	bool flex = personCarry < 0.5 && personMoving < 0.5;

	// cape flowing behind
	float capeA = -0.25 - 0.25 * amp - sin(TIME * 5.0) * 0.06;
	acc = paint(acc, sdRoundBox(rotP(u - vec2(-0.06, 0.72), capeA) - vec2(0.0, -0.25), vec2(0.1, 0.26), 0.03), cape, edge, aa);
	// back arm
	if (personCarry > 0.5) acc = limb(acc, u, vec2(-0.03, 0.69), PI - 0.30, 0.32, 0.1, skin * 0.8, skin * 0.8, 0.0, edge, aa);
	else if (flex) acc = bentArm(acc, u, vec2(-0.03, 0.69), -PI * 0.5, PI + 0.2, 0.1, skin * 0.8, skin * 0.8, edge, aa);
	else acc = limb(acc, u, vec2(-0.03, 0.69), -sin(ph) * 0.6 * amp, 0.32, 0.1, skin * 0.8, skin * 0.8, 0.0, edge, aa);
	acc = limb(acc, u, vec2(0.0, 0.40), -legA, 0.40, 0.12, tights * 0.75, vec3(0.85), 0.12, edge, aa);
	// bare chest, trunks, championship belt
	acc = paint(acc, sdBox(u - vec2(0.0, 0.57), vec2(0.12, 0.17)), skin, edge, aa);
	acc = paint(acc, sdBox(u - vec2(0.0, 0.43), vec2(0.125, 0.06)), tights, edge, aa);
	acc = paint(acc, sdBox(u - vec2(0.0, 0.49), vec2(0.13, 0.022)), gold, edge, aa);
	acc = paint(acc, sdBox(u - vec2(0.06, 0.49), vec2(0.035, 0.03)), gold * 0.85, edge, aa);
	acc = limb(acc, u, vec2(0.0, 0.40), legA, 0.40, 0.12, tights, vec3(0.97), 0.12, edge, aa);
	// masked head: mask, white eye patch, gold trim, mouth opening
	vec2 hc = vec2(0.0, 0.835);
	acc = paint(acc, sdRoundBox(u - hc, vec2(0.12, 0.11), 0.04), mask, edge, aa);
	acc = paint(acc, sdBox(u - hc - vec2(0.0, 0.075), vec2(0.115, 0.014)), gold, 0.0, aa);
	acc = paint(acc, sdBox(rot45(u - hc - vec2(-0.06, 0.03)), vec2(0.03)), gold, 0.0, aa);
	acc = paint(acc, sdEllipse(u - hc - vec2(0.065, 0.015), vec2(0.045, 0.035)), vec3(1.0), 0.012, aa);
	acc = paint(acc, sdBox(u - hc - vec2(0.075, 0.015), vec2(0.018, 0.022)), vec3(0.05), 0.0, aa);
	acc = paint(acc, sdRoundBox(u - hc - vec2(0.08, -0.065), vec2(0.035, 0.02), 0.015), skin, 0.01, aa);
	// front arm
	if (personCarry > 0.5) acc = limb(acc, u, vec2(0.03, 0.69), PI - 0.42, 0.32, 0.1, skin, skin, 0.0, edge, aa);
	else if (flex) acc = bentArm(acc, u, vec2(0.03, 0.69), PI * 0.5, PI - 0.2, 0.1, skin, skin, edge, aa);
	else acc = limb(acc, u, vec2(0.03, 0.69), sin(ph) * 0.6 * amp, 0.32, 0.1, skin, skin, 0.0, edge, aa);
	return acc;
}

vec4 mariachi(vec2 u, float aa) {
	vec4 acc = vec4(0.0);
	float edge = 0.02;
	float amp = personMoving;
	float ph = walkDist * TAU / max(0.2, personScale * 1.1);
	u.y -= abs(sin(ph)) * 0.03 * amp;
	vec3 skin   = skinColor();
	vec3 suit   = vec3(0.10, 0.10, 0.13);
	vec3 silver = vec3(0.85, 0.87, 0.92);
	vec3 gold   = vec3(0.95, 0.75, 0.25);
	vec3 wood   = vec3(0.80, 0.50, 0.22);
	float legA = sin(ph) * 0.55 * amp;
	float armBack  = personCarry > 0.5 ? PI - 0.30 : -sin(ph) * 0.6 * amp;
	float armFront = personCarry > 0.5 ? PI - 0.42 :  sin(ph) * 0.6 * amp;

	// guitar slung on the back
	acc = limb(acc, u, vec2(-0.17, 0.6), PI + 0.35, 0.34, 0.04, vec3(0.3, 0.18, 0.08), vec3(0.3, 0.18, 0.08), 0.0, edge, aa);
	acc = paint(acc, sdEllipse(u - vec2(-0.16, 0.48), vec2(0.09, 0.12)), wood, edge, aa);
	acc = paint(acc, length(u - vec2(-0.16, 0.5)) - 0.03, vec3(0.15, 0.08, 0.03), 0.0, aa);
	acc = limb(acc, u, vec2(-0.03, 0.69), armBack, 0.32, 0.09, suit * 1.4, skin * 0.8, 0.07, edge, aa);
	acc = limb(acc, u, vec2(0.0, 0.40), -legA, 0.40, 0.12, suit * 1.3, suit * 0.6, 0.06, edge, aa);
	// charro jacket: white shirt, red bow, silver buttons
	acc = paint(acc, sdBox(u - vec2(0.0, 0.56), vec2(0.115, 0.17)), suit, edge, aa);
	acc = paint(acc, sdBox(u - vec2(0.075, 0.62), vec2(0.035, 0.09)), vec3(0.97), 0.0, aa);
	acc = paint(acc, sdBox(rot45(u - vec2(0.085, 0.69)), vec2(0.022)), vec3(0.85, 0.1, 0.15), 0.008, aa);
	for (int k = 0; k < 3; k++) {
		acc = paint(acc, length(u - vec2(0.03, 0.47 + float(k) * 0.06)) - 0.016, silver, 0.006, aa);
	}
	acc = paint(acc, sdBox(u - vec2(0.0, 0.42), vec2(0.115, 0.015)), silver, 0.0, aa);
	// front leg with silver buttons down the side seam
	acc = limb(acc, u, vec2(0.0, 0.40), legA, 0.40, 0.12, suit, suit * 0.6, 0.06, edge, aa);
	vec2 lq = rotP(u - vec2(0.0, 0.40), legA);
	if (abs(lq.x) < 0.012 && lq.y < -0.04 && lq.y > -0.32 && fract(lq.y * 14.0) < 0.35) {
		acc = paint(acc, -1.0, silver, 0.0, aa);
	}
	// head
	vec2 hc = vec2(0.0, 0.835);
	acc = paint(acc, sdBox(u - hc, vec2(0.115, 0.105)), skin, edge, aa);
	acc = paint(acc, sdBox(u - hc - vec2(0.065, 0.015), vec2(0.02, 0.028)), vec3(0.08), 0.0, aa);
	acc = paint(acc, sdBox(u - hc - vec2(-0.03, 0.08), vec2(0.09, 0.03)), vec3(0.12, 0.08, 0.05), 0.0, aa);
	// wide sombrero with a gold-trimmed brim and band
	acc = paint(acc, sdEllipse(u - vec2(0.0, 0.94), vec2(0.33, 0.045)), gold, edge, aa);
	acc = paint(acc, sdEllipse(u - vec2(0.0, 0.945), vec2(0.30, 0.03)), suit * 1.6, 0.0, aa);
	acc = paint(acc, sdRoundBox(u - vec2(0.0, 1.02), vec2(0.1, 0.08), 0.06), suit * 1.6, edge, aa);
	acc = paint(acc, sdBox(u - vec2(0.0, 0.975), vec2(0.098, 0.016)), gold, 0.0, aa);
	acc = limb(acc, u, vec2(0.03, 0.69), armFront, 0.32, 0.09, suit * 1.2, skin, 0.07, edge, aa);
	return acc;
}

vec4 calavera(vec2 u, float aa) {
	vec4 acc = vec4(0.0);
	float edge = 0.018;
	float amp = personMoving;
	float ph = walkDist * TAU / max(0.2, personScale * 1.1);
	u.y -= abs(sin(ph)) * 0.03 * amp;
	vec3 bone = vec3(0.96, 0.94, 0.88);
	float legA = sin(ph) * 0.55 * amp;
	float armBack  = personCarry > 0.5 ? PI - 0.30 : -sin(ph) * 0.6 * amp;
	float armFront = personCarry > 0.5 ? PI - 0.42 :  sin(ph) * 0.6 * amp;

	acc = limb(acc, u, vec2(-0.03, 0.68), armBack, 0.32, 0.05, bone * 0.8, bone * 0.8, 0.0, edge, aa);
	acc = limb(acc, u, vec2(-0.03, 0.38), -legA, 0.38, 0.06, bone * 0.8, bone * 0.8, 0.0, edge, aa);
	// spine, ribcage, pelvis
	acc = paint(acc, sdBox(u - vec2(-0.04, 0.53), vec2(0.018, 0.17)), bone, edge, aa);
	for (int k = 0; k < 4; k++) {
		float fy = 0.5 + float(k) * 0.055;
		acc = paint(acc, sdRoundBox(u - vec2(0.02, fy), vec2(0.09 - float(k) * 0.006, 0.022), 0.02), bone, 0.01, aa);
	}
	acc = paint(acc, sdRoundBox(u - vec2(0.0, 0.39), vec2(0.09, 0.04), 0.03), bone, edge, aa);
	acc = limb(acc, u, vec2(0.03, 0.38), legA, 0.38, 0.06, bone, bone, 0.0, edge, aa);
	acc = limb(acc, u, vec2(0.03, 0.68), armFront, 0.32, 0.05, bone, bone, 0.0, edge, aa);
	// sugar skull: jaw with teeth, decorated eye socket, little nose
	vec2 hc = vec2(0.02, 0.84);
	acc = paint(acc, sdRoundBox(u - hc - vec2(0.02, -0.1), vec2(0.075, 0.035), 0.02), bone, edge, aa);
	if (abs(u.y - hc.y + 0.1) < 0.025 && abs(u.x - hc.x - 0.02) < 0.06 && fract((u.x - hc.x) * 45.0) < 0.2) {
		acc = paint(acc, -1.0, vec3(0.15), 0.0, aa);
	}
	acc = paint(acc, sdRoundBox(u - hc, vec2(0.12, 0.1), 0.06), bone, edge, aa);
	vec2 ec = hc + vec2(0.06, 0.01);
	for (int k = 0; k < 6; k++) {
		float an = float(k) * TAU / 6.0 + 0.3;
		vec3 pc = k == 0 || k == 3 ? vec3(1.0, 0.25, 0.6) : (k == 1 || k == 4 ? vec3(0.1, 0.75, 0.75) : vec3(1.0, 0.75, 0.1));
		acc = paint(acc, length(u - ec - vec2(cos(an), sin(an)) * 0.055) - 0.016, pc, 0.0, aa);
	}
	acc = paint(acc, length(u - ec) - 0.036, vec3(0.06), 0.0, aa);
	acc = paint(acc, sdBox(rot45(u - hc - vec2(0.105, -0.035)), vec2(0.015)), vec3(0.06), 0.0, aa);
	acc = paint(acc, length(u - hc - vec2(-0.05, 0.05)) - 0.02, vec3(0.2, 0.5, 1.0), 0.0, aa);
	// crown of marigolds
	for (int k = 0; k < 3; k++) {
		vec2 fc = hc + vec2(-0.08 + float(k) * 0.08, 0.1 + (k == 1 ? 0.02 : 0.0));
		acc = paint(acc, length(u - fc) - 0.04, vec3(1.0, 0.55, 0.05), edge, aa);
		acc = paint(acc, length(u - fc) - 0.015, vec3(0.75, 0.25, 0.0), 0.0, aa);
	}
	return acc;
}

vec4 banana(vec2 u, float aa) {
	vec4 acc = vec4(0.0);
	float edge = 0.02;
	float amp = personMoving;
	float ph = walkDist * TAU / max(0.2, personScale * 1.0);
	u.y -= abs(sin(ph)) * 0.035 * amp;
	// the whole costume sways a little as he walks
	u = rotP(u - vec2(0.0, 0.1), sin(ph) * 0.05 * amp) + vec2(0.0, 0.1);
	vec3 skin  = skinColor();
	vec3 yel   = vec3(1.0, 0.86, 0.22);
	vec3 brown = vec3(0.35, 0.22, 0.08);
	float legA = sin(ph) * 0.5 * amp;
	float armBack  = personCarry > 0.5 ? PI - 0.25 : -sin(ph) * 0.6 * amp;
	float armFront = personCarry > 0.5 ? PI - 0.12 :  sin(ph) * 0.6 * amp;

	// legs in black tights poking out the bottom
	acc = limb(acc, u, vec2(-0.03, 0.32), -legA, 0.32, 0.08, vec3(0.12) * 0.8, brown * 0.8, 0.06, edge, aa);
	acc = limb(acc, u, vec2( 0.03, 0.32),  legA, 0.32, 0.08, vec3(0.12), brown, 0.06, edge, aa);
	acc = limb(acc, u, vec2(-0.08, 0.6), armBack, 0.3, 0.08, yel * 0.8, vec3(0.85), 0.07, edge, aa);
	// banana body: a thick curved arc, fattest in the middle, curving forward
	vec2 c = vec2(-0.9, 0.62);
	float rad = 1.0;
	float yy = (u.y - 0.62) / 0.52;
	float w = 0.165 * (1.0 - 0.6 * yy * yy);
	float ring = length(u - c) - rad;
	float sd = max(abs(ring) - w, abs(u.y - 0.62) - 0.52);
	sd = max(sd, -0.4 - u.x); // only the near side of the ring, or a ghost banana appears behind him
	// ridges running along the peel
	vec3 peel = abs(ring + 0.06) < 0.008 || abs(ring - 0.07) < 0.008 ? yel * 0.82 : yel;
	acc = paint(acc, sd, peel, edge, aa);
	// stem on top, dark tip at the bottom
	acc = limb(acc, u, vec2(-0.03, 1.12), PI + 0.45, 0.1, 0.05, vec3(0.45, 0.55, 0.15), brown, 0.03, edge, aa);
	acc = paint(acc, sdRoundBox(u - vec2(-0.03, 0.11), vec2(0.03, 0.02), 0.015), brown, edge, aa);
	// face opening
	vec2 fc = vec2(0.1, 0.8);
	acc = paint(acc, sdEllipse(u - fc, vec2(0.075, 0.095)), skin, edge, aa);
	acc = paint(acc, sdBox(u - fc - vec2(0.03, 0.025), vec2(0.016, 0.022)), vec3(0.06), 0.0, aa);
	vec2 mq = u - fc - vec2(0.025, -0.035);
	if (abs(length(mq - vec2(0.0, 0.03)) - 0.035) < 0.008 && mq.y < 0.015) acc = paint(acc, -1.0, vec3(0.3, 0.08, 0.05), 0.0, aa);
	vec2 shF = personCarry > 0.5 ? vec2(0.23, 0.55) : vec2(0.06, 0.6);
	acc = limb(acc, u, shF, armFront, 0.3, 0.08, yel * 0.95, vec3(0.97), 0.07, edge, aa);
	return acc;
}

vec4 droid(vec2 u, float aa) {
	vec4 acc = vec4(0.0);
	float edge = 0.02;
	float amp = personMoving;
	vec3 white  = vec3(0.94, 0.95, 0.97);
	vec3 silver = vec3(0.76, 0.79, 0.84);
	vec3 orange = vec3(1.0, 0.50, 0.10);
	vec3 dark   = vec3(0.25, 0.27, 0.32);
	// rolls on its feet, leaning back on the move, with a little rumble
	u.y -= sin(walkDist * 40.0) * 0.004 * amp;
	u = rotP(u, -0.12 * amp);

	// gripper arm reaching up to hold the tile
	if (personCarry > 0.5) {
		vec2 sh = vec2(0.1, 0.42);
		float ga = PI - 0.25;
		acc = limb(acc, u, sh, ga, 0.42, 0.035, silver, silver, 0.0, edge, aa);
		vec2 tip = sh + vec2(sin(ga), -cos(ga)) * 0.42;
		acc = paint(acc, sdBox(rot45(u - tip - vec2(-0.025, 0.02)), vec2(0.03, 0.01)), dark, 0.008, aa);
		acc = paint(acc, sdBox(rot45(u - tip - vec2(0.025, 0.02)).yx, vec2(0.03, 0.01)), dark, 0.008, aa);
	}
	// back leg and centre foot
	acc = paint(acc, sdRoundBox(u - vec2(-0.2, 0.33), vec2(0.045, 0.22), 0.02), white * 0.8, edge, aa);
	acc = paint(acc, sdRoundBox(u - vec2(-0.2, 0.05), vec2(0.075, 0.05), 0.02), silver * 0.8, edge, aa);
	acc = paint(acc, sdRoundBox(u - vec2(0.0, 0.05), vec2(0.06, 0.045), 0.02), silver * 0.85, edge, aa);
	// barrel body with panels and vents
	acc = paint(acc, sdRoundBox(u - vec2(0.0, 0.38), vec2(0.17, 0.22), 0.03), white, edge, aa);
	acc = paint(acc, sdBox(u - vec2(-0.08, 0.40), vec2(0.035, 0.12)), orange, 0.01, aa);
	acc = paint(acc, sdBox(u - vec2(0.07, 0.46), vec2(0.06, 0.05)), orange, 0.01, aa);
	for (int k = 0; k < 3; k++) {
		acc = paint(acc, sdBox(u - vec2(0.07, 0.34 - float(k) * 0.03), vec2(0.06, 0.007)), dark, 0.0, aa);
	}
	acc = paint(acc, sdBox(u - vec2(0.0, 0.2), vec2(0.17, 0.015)), silver, 0.0, aa);
	// dome head: silver half-ellipse with orange panels and a roving lens
	vec2 dq = u - vec2(0.0, 0.6);
	float dome = max(sdEllipse(dq, vec2(0.18, 0.16)), -dq.y);
	vec3 dcol = silver;
	if (dq.y > 0.03 && dq.y < 0.07 && fract(dq.x * 7.0) < 0.55) dcol = orange;
	acc = paint(acc, dome, dcol, edge, aa);
	acc = paint(acc, sdBox(dq - vec2(0.0, 0.005), vec2(0.18, 0.012)), dark, 0.0, aa);
	float look = sin(TIME * 0.9) * 0.05;
	acc = paint(acc, length(dq - vec2(0.05 + look, 0.1)) - 0.035, vec3(0.05), 0.01, aa);
	acc = paint(acc, length(dq - vec2(0.058 + look, 0.108)) - 0.014, vec3(0.2, 0.9, 0.95), 0.0, aa);
	float blink = step(0.5, fract(TIME * 1.7));
	acc = paint(acc, length(dq - vec2(-0.05 + look * 0.5, 0.11)) - 0.016, mix(vec3(0.4, 0.05, 0.05), vec3(1.0, 0.15, 0.1), blink), 0.0, aa);
	// front leg with shoulder hub and foot
	acc = paint(acc, sdRoundBox(u - vec2(0.2, 0.33), vec2(0.045, 0.22), 0.02), white, edge, aa);
	acc = paint(acc, length(u - vec2(0.2, 0.5)) - 0.04, silver, edge, aa);
	acc = paint(acc, sdBox(u - vec2(0.2, 0.33), vec2(0.02, 0.1)), orange, 0.0, aa);
	acc = paint(acc, sdRoundBox(u - vec2(0.2, 0.05), vec2(0.075, 0.05), 0.02), silver, edge, aa);
	return acc;
}

vec4 builderSprite(vec2 u, float aa) {
	float b = float(builder);
	if (b > 3.5 && b < 4.5) {
		// Mix: pick one of the 16 builders per tile (4 is Mix itself, so skip it)
		b = floor(hash1(activeIdx) * 16.0);
		if (b > 3.5) b += 1.0;
	}
	if (b < 0.5) return worker(u, aa);
	if (b < 1.5) return dog(u, aa);
	if (b < 2.5) return cat(u, aa);
	if (b < 3.5) return duck(u, aa);
	if (b < 5.5) return monster(u, aa);
	if (b < 6.5) return bear(u, aa);
	if (b < 7.5) return alien(u, aa);
	if (b < 8.5) return turtle(u, aa);
	if (b < 9.5) return robot(u, aa);
	if (b < 10.5) return penguin(u, aa);
	if (b < 11.5) return frog(u, aa);
	if (b < 12.5) return luchador(u, aa);
	if (b < 13.5) return mariachi(u, aa);
	if (b < 14.5) return calavera(u, aa);
	if (b < 15.5) return banana(u, aa);
	return droid(u, aa);
}

// ---------- timeline ----------
void computeState(float cols, float rowsN) {
	float v = max(0.1, walkSpeed);
	float pT = max(0.05, placeTime);
	float rowTime = cols * pT + cols * (cols + 1.0) / v; // every row costs the same
	float B = rowsN * rowTime;
	float hf = max(0.0, holdFull);
	float he = max(0.0, holdEmpty);
	float cycle = 2.0 * B + hf + he;
	float t = useManual ? clamp(manualProgress, 0.0, 1.0) * cycle * 0.99999 : mod(TIME * speed, cycle);
	float N = cols * rowsN;

	placedCount = 0.0; activeIdx = 0.0;
	activeVis = 0.0; activeX = 0.0; activeRow = 0.0; activeCol = 0.0;
	activePower = 0.0; activeFlash = 0.0; activeLift = 0.0;
	personVis = 0.0; personX = 0.0; personRow = 0.0; personFacing = 1.0;
	personCarry = 0.0; personMoving = 0.0; walkDist = 0.0;

	if (t < B) {
		// ----- building -----
		float r = min(floor(t / rowTime), rowsN - 1.0);
		float tr = t - r * rowTime;
		float i = 0.0, c = cols - 1.0, d = cols;
		for (int k = 0; k < 64; k++) {
			float fk = float(k);
			if (fk >= cols) break;
			i = fk; c = cols - 1.0 - fk; d = c + 1.0;
			float dur = 2.0 * d / v + pT;
			if (tr < dur || fk >= cols - 1.0) break;
			tr -= dur;
		}
		float a = r * cols + i;
		activeIdx = a;
		float wIn = d / v;
		activeRow = r; activeCol = c; personRow = r; personVis = 1.0;
		if (tr < wIn) {
			// carry the dark tile in
			walkDist = tr * v;
			activeVis = 1.0; activeX = -0.5 + walkDist;
			activeLift = 0.04 + abs(sin(walkDist * TAU / max(0.2, personScale * 1.1))) * 0.02;
			personX = activeX; personCarry = 1.0; personMoving = 1.0;
			placedCount = a;
		} else if (tr < wIn + pT) {
			// set it down and power it on
			float q = (tr - wIn) / pT;
			activeVis = 1.0; activeX = c + 0.5;
			activeLift = 0.04 * (1.0 - smoothstep(0.0, 0.35, q));
			activePower = step(0.35, q);
			activeFlash = q > 0.35 ? exp(-(q - 0.35) * 9.0) : 0.0;
			personX = activeX; personCarry = q < 0.6 ? 1.0 : 0.0;
			placedCount = a;
		} else {
			// walk back out for the next one
			walkDist = tr - wIn - pT;
			walkDist *= v;
			personX = c + 0.5 - walkDist; personFacing = -1.0; personMoving = 1.0;
			placedCount = a + 1.0;
		}
	} else if (t < B + hf) {
		placedCount = N;
	} else if (t < 2.0 * B + hf) {
		// ----- removing (reverse of build order) -----
		float t2 = t - B - hf;
		float k2 = min(floor(t2 / rowTime), rowsN - 1.0);
		float r = rowsN - 1.0 - k2;
		float tr = t2 - k2 * rowTime;
		float c = 0.0, d = 1.0;
		for (int k = 0; k < 64; k++) {
			float fk = float(k);
			if (fk >= cols) break;
			c = fk; d = c + 1.0;
			float dur = 2.0 * d / v + pT;
			if (tr < dur || fk >= cols - 1.0) break;
			tr -= dur;
		}
		float b = r * cols + (cols - 1.0 - c);
		float wIn = d / v;
		activeIdx = b;
		placedCount = b;
		activeRow = r; activeCol = c; personRow = r; personVis = 1.0; activeVis = 1.0;
		if (tr < wIn) {
			// walk in empty-handed
			walkDist = tr * v;
			activeX = c + 0.5; activePower = 1.0;
			personX = -0.5 + walkDist; personMoving = 1.0;
		} else if (tr < wIn + pT) {
			// power off and lift it out
			float q = (tr - wIn) / pT;
			activeX = c + 0.5;
			activePower = 1.0 - step(0.35, q);
			activeFlash = q < 0.35 ? smoothstep(0.1, 0.35, q) : 0.0;
			activeLift = 0.04 * smoothstep(0.35, 1.0, q);
			personX = activeX; personCarry = q > 0.4 ? 1.0 : 0.0;
		} else {
			// carry it away
			walkDist = (tr - wIn - pT) * v;
			activeX = c + 0.5 - walkDist;
			activeLift = 0.04 + abs(sin(walkDist * TAU / max(0.2, personScale * 1.1))) * 0.02;
			personX = activeX; personFacing = -1.0; personCarry = 1.0; personMoving = 1.0;
		}
	} else {
		placedCount = 0.0;
	}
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

void main() {
	vec2 px = gl_FragCoord.xy;
	vec2 R = RENDERSIZE;
	float cols;
	vec2 tilePx;
	if (float(gridMode) < 0.5) {
		// tile resolution in pixels; edge tiles get cut off if the canvas isn't an exact multiple
		tilePx = max(vec2(tileWidth, tileHeight), vec2(4.0));
		cols  = clamp(ceil(R.x / tilePx.x - 0.001), 1.0, 64.0);
		gRows = clamp(ceil(R.y / tilePx.y - 0.001), 1.0, 64.0);
	} else {
		cols  = clamp(floor(columns + 0.5), 1.0, 64.0);
		gRows = clamp(floor(rows + 0.5), 1.0, 64.0);
		tilePx = R / vec2(cols, gRows);
	}
	// pin the grid to the top-left like an LED processor map
	gOrigin = vec2(0.0, R.y - gRows * tilePx.y);

	computeState(cols, gRows);

	// the wall
	vec2 q = px - gOrigin;
	vec2 cell = clamp(floor(q / tilePx), vec2(0.0), vec2(cols, gRows) - 1.0);
	vec2 l = q / tilePx - cell;
	float idx = cell.y * cols + (cols - 1.0 - cell.x);
	vec3 col = idx < placedCount - 0.5
		? tileLook(l, cell.y, cell.x, px, tilePx, 1.0, 0.0)
		: emptyLook(l, tilePx);

	// the tile being carried / placed / removed
	if (activeVis > 0.5) {
		vec2 origin = gOrigin + vec2(activeX - 0.5, activeRow + activeLift) * tilePx;
		vec2 al = (px - origin) / tilePx;
		if (al.x >= 0.0 && al.x < 1.0 && al.y >= 0.0 && al.y < 1.0) {
			vec2 home = gOrigin + vec2(activeCol, activeRow) * tilePx + al * tilePx;
			col = tileLook(al, activeRow, activeCol, home, tilePx, activePower, activeFlash);
		} else if (activeLift > 0.001) {
			// soft shadow under a lifted tile
			vec2 sl = (px - origin - vec2(tilePx.x * 0.03, -tilePx.y * 0.03)) / tilePx;
			if (sl.x >= 0.0 && sl.x < 1.0 && sl.y >= 0.0 && sl.y < 1.0) col *= 0.55;
		}
	}

	// the builder (feet kept on screen if the bottom row is cut off)
	if (personVis > 0.5) {
		float P = personScale * tilePx.y;
		vec2 feet = vec2(personX * tilePx.x, max(gOrigin.y + personRow * tilePx.y, 0.0));
		vec2 u = (px - feet) / P;
		u.x *= personFacing;
		vec4 pc = builderSprite(u, 1.0 / P);
		col = col * (1.0 - pc.a) + pc.rgb;
	}

	gl_FragColor = vec4(col, 1.0);
}

/*{
	"DESCRIPTION": "A man with a vacuum cleaner goes back and forth across the LED wall, row by row, sucking up the tiles. When he reaches the end they all pop back up. The picture of the guy is LED Wall Vacuum.png, which must sit next to this file.",
	"CREDIT": "BEAM Events",
	"ISFVSN": "2",
	"CATEGORIES": ["Generator", "Test Pattern"],
	"INPUTS": [
		{ "NAME": "manSize",        "LABEL": "Guy Height (tiles)",   "TYPE": "float", "DEFAULT": 1.8,  "MIN": 0.5, "MAX": 6.0 },
		{ "NAME": "nozzlePos",      "LABEL": "Vacuum Head In Picture", "TYPE": "point2D", "DEFAULT": [0.86, 0.04], "MIN": [0.0, 0.0], "MAX": [1.0, 1.0] },
		{ "NAME": "facesRight",     "LABEL": "Picture Faces Right",  "TYPE": "bool",  "DEFAULT": true },
		{ "NAME": "startBottom",    "LABEL": "Start At Bottom Row",  "TYPE": "bool",  "DEFAULT": false },
		{ "NAME": "gridMode",       "LABEL": "Grid Size From",       "TYPE": "long",  "DEFAULT": 0, "VALUES": [0, 1], "LABELS": ["Tile Resolution (px)", "Columns & Rows"] },
		{ "NAME": "tileWidth",      "LABEL": "Tile Width (px)",      "TYPE": "float", "DEFAULT": 192.0, "MIN": 8.0, "MAX": 2048.0 },
		{ "NAME": "tileHeight",     "LABEL": "Tile Height (px)",     "TYPE": "float", "DEFAULT": 192.0, "MIN": 8.0, "MAX": 2048.0 },
		{ "NAME": "columns",        "LABEL": "Columns",              "TYPE": "float", "DEFAULT": 10.0, "MIN": 1.0, "MAX": 64.0 },
		{ "NAME": "rows",           "LABEL": "Rows",                 "TYPE": "float", "DEFAULT": 6.0,  "MIN": 1.0, "MAX": 64.0 },
		{ "NAME": "speed",          "LABEL": "Overall Speed",        "TYPE": "float", "DEFAULT": 1.0,  "MIN": 0.0, "MAX": 10.0 },
		{ "NAME": "walkSpeed",      "LABEL": "Walk Speed (tiles/s)", "TYPE": "float", "DEFAULT": 3.0,  "MIN": 0.2, "MAX": 40.0 },
		{ "NAME": "suckTime",       "LABEL": "Suck Time (s)",        "TYPE": "float", "DEFAULT": 0.5,  "MIN": 0.1, "MAX": 3.0 },
		{ "NAME": "turnTime",       "LABEL": "Turn Around (s)",      "TYPE": "float", "DEFAULT": 0.8,  "MIN": 0.1, "MAX": 5.0 },
		{ "NAME": "pushPull",       "LABEL": "Push-Pull Wiggle",     "TYPE": "float", "DEFAULT": 0.6,  "MIN": 0.0, "MAX": 1.0 },
		{ "NAME": "suction",        "LABEL": "Suction Dust",         "TYPE": "bool",  "DEFAULT": true },
		{ "NAME": "popSpread",      "LABEL": "Pop Back Spread (s)",  "TYPE": "float", "DEFAULT": 1.2,  "MIN": 0.0, "MAX": 10.0 },
		{ "NAME": "popTime",        "LABEL": "Pop Time (s)",         "TYPE": "float", "DEFAULT": 0.8,  "MIN": 0.1, "MAX": 5.0 },
		{ "NAME": "holdFull",       "LABEL": "Hold When Full (s)",   "TYPE": "float", "DEFAULT": 2.0,  "MIN": 0.0, "MAX": 60.0 },
		{ "NAME": "useManual",      "LABEL": "Manual Progress",      "TYPE": "bool",  "DEFAULT": false },
		{ "NAME": "manualProgress", "LABEL": "Progress (0-1)",       "TYPE": "float", "DEFAULT": 0.0,  "MIN": 0.0, "MAX": 1.0 },
		{ "NAME": "showLabels",     "LABEL": "Tile Numbers",         "TYPE": "bool",  "DEFAULT": true },
		{ "NAME": "showOverlay",    "LABEL": "Circles & Diagonals",  "TYPE": "bool",  "DEFAULT": true },
		{ "NAME": "showSlots",      "LABEL": "Empty Slot Outlines",  "TYPE": "bool",  "DEFAULT": true },
		{ "NAME": "ledTexture",     "LABEL": "LED Pixel Texture",    "TYPE": "float", "DEFAULT": 0.25, "MIN": 0.0, "MAX": 1.0 },
		{ "NAME": "ledPitch",       "LABEL": "LEDs Per Tile Side",   "TYPE": "float", "DEFAULT": 16.0, "MIN": 2.0, "MAX": 128.0 },
		{ "NAME": "bgColor",        "LABEL": "Background",           "TYPE": "color", "DEFAULT": [0.0, 0.0, 0.0, 1.0] }
	],
	"IMPORTED": {
		"manImage": { "PATH": "LED Wall Vacuum.png" }
	}
}*/

// Timeline (repeats forever), all in seconds x Overall Speed:
//   enter    : the guy walks in from the left on the first row
//   rows     : he crosses each row, sucking up tiles, then drops a row and turns around (lawnmower path)
//   pop      : after the last row every tile pops back up, staggered, with a flash
//   exit     : he walks off the way he was going
//   hold     : full wall, nobody there, then it starts again
// Tile drawing (colours, numbers, overlay, LED texture) is shared with LED Wall Wave.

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

// ---------- layout & timeline ----------
vec2  gTile;     // tile size in px
float gManH, gManW;
vec2  gNoz;      // nozzle position inside the picture (0-1, y up)
float gV;        // walk speed, px per second
float gPad, gReach;
float gEnterDist, gExitDist, gRowDist, gRowTime, gSegTime, gEnterTime, gExitTime, gPopLen;

// row s counted in the order he cleans them -> grid row from the bottom (r)
float gridRow(float s) { return startBottom ? s : gRows - 1.0 - s; }
// moving right on this pass?
float passDir(float s) { return mod(s, 2.0) < 0.5 ? 1.0 : -1.0; }

// Where his feet stand while cleaning row s (kept on screen when the row is near the top).
float feetY(float s) {
	float rowBottom = gOrigin.y + gridRow(s) * gTile.y;
	return clamp(rowBottom, 0.0, max(RENDERSIZE.y - gManH * 0.97, 0.0));
}

// Nozzle x along pass s after walking `d` px (before the push-pull wiggle).
float passX(float s, float d) {
	float W = RENDERSIZE.x;
	return passDir(s) > 0.0 ? -gPad + d : W + gPad - d;
}

// Time (within the rows section) when tile column c of pass s starts getting sucked up.
float suckStart(float s, float c) {
	float cx = (c + 0.5) * gTile.x;
	float d = passDir(s) > 0.0 ? (cx - gReach) - (-gPad) : (RENDERSIZE.x + gPad) - (cx + gReach);
	return s * gSegTime + max(d, 0.0) / gV;
}

// The guy at rows-section time tr: nozzle position, facing (+1 right), walking (0/1).
void guyAt(float tr, out vec2 noz, out float face, out float walking) {
	float s = clamp(floor(tr / gSegTime), 0.0, gRows - 1.0);
	float u = tr - s * gSegTime;
	walking = 0.0;
	if (u < gRowTime || s > gRows - 1.5) {
		float d = min(u, gRowTime) * gV;
		noz.x = passX(s, d);
		noz.y = feetY(s);
		face = passDir(s);
		walking = u < gRowTime ? 1.0 : 0.0;
	} else {
		// turning: hop down to the next row and swing round halfway through
		float k = clamp((u - gRowTime) / max(turnTime, 0.01), 0.0, 1.0);
		noz.x = passX(s, gRowDist);
		noz.y = mix(feetY(s), feetY(s + 1.0), smoothstep(0.15, 0.85, k)) + sin(k * PI) * gTile.y * 0.25;
		face = k < 0.5 ? passDir(s) : passDir(s + 1.0);
	}
	noz.y += gNoz.y * gManH;
}

// ---------- drawing ----------
// Composite the guy (picture, or a simple stand-in if no picture is set).
vec4 guyLook(vec2 px, vec2 noz, float face, float bob) {
	bool flip = (face > 0.0) != facesRight;
	float nu = flip ? 1.0 - gNoz.x : gNoz.x;
	vec2 org = vec2(noz.x - nu * gManW, noz.y - gNoz.y * gManH + bob);
	vec2 uv = (px - org) / vec2(gManW, gManH);
	if (uv.x < 0.0 || uv.x > 1.0 || uv.y < 0.0 || uv.y > 1.0) return vec4(0.0);
	if (flip) uv.x = 1.0 - uv.x;
	vec2 isz = IMG_SIZE(manImage);
	if (isz.x > 1.5) return IMG_NORM_PIXEL(manImage, uv);
	// stand-in: orange block person with a red vacuum
	vec2 p = uv;
	float a = 0.0; vec3 c = vec3(0.0);
	if (length((p - vec2(0.35, 0.86)) * vec2(1.0, 1.5)) < 0.09) { a = 1.0; c = vec3(0.95, 0.75, 0.6); }
	else if (abs(p.x - 0.35) < 0.13 && p.y > 0.42 && p.y < 0.78) { a = 1.0; c = vec3(1.0, 0.42, 0.1); }
	else if (abs(p.x - 0.35) < 0.11 && p.y > 0.02 && p.y < 0.42) { a = 1.0; c = vec3(0.15, 0.2, 0.35); }
	else if (abs((p.y - 0.06) - (0.86 - p.x) * 1.0) < 0.025 && p.x > 0.4 && p.x < 0.86) { a = 1.0; c = vec3(0.6); }
	else if (abs(p.x - 0.86) < 0.11 && p.y < 0.07) { a = 1.0; c = vec3(0.85, 0.1, 0.1); }
	return vec4(c, a);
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

	vec2 isz = IMG_SIZE(manImage);
	float aspect = isz.x > 1.5 ? isz.x / max(isz.y, 1.0) : 0.6;
	gManH = manSize * gTile.y;
	gManW = gManH * aspect;
	gNoz = clamp(nozzlePos, 0.0, 1.0);
	gV = max(walkSpeed, 0.05) * gTile.x;
	gPad = gTile.x * 0.4;
	gReach = gTile.x * 0.3;
	gRowDist = R.x + 2.0 * gPad;
	gRowTime = gRowDist / gV;
	gSegTime = gRowTime + max(turnTime, 0.01);
	// walk in until the nozzle reaches the start of the first pass; walk out until fully gone
	// (measured for him facing right; flipped pictures mirror the same numbers)
	float nuRight = facesRight ? gNoz.x : 1.0 - gNoz.x;
	float behind = nuRight * gManW, ahead = (1.0 - nuRight) * gManW;
	gEnterDist = max(ahead + 4.0 - gPad, 0.0);       // from just off-screen to the start of the first pass
	gEnterTime = gEnterDist / gV;
	gExitDist = max(behind - gPad, 0.0) + 4.0;
	gExitTime = gExitDist / gV;
	float rowsTime = (gRows - 1.0) * gSegTime + gRowTime + max(suckTime, 0.05);
	gPopLen = max(popSpread, 0.0) + max(popTime, 0.05);

	float cycle = gEnterTime + rowsTime + gPopLen + gExitTime + max(holdFull, 0.0);
	float t = useManual ? clamp(manualProgress, 0.0, 1.0) * cycle * 0.99999 : mod(TIME * speed, cycle);

	float tr = t - gEnterTime;                 // time in the rows section
	float tPop = tr - rowsTime;                // time since the last tile was sucked up
	bool cleaning = tr >= 0.0 && tPop < 0.0;

	// ----- the guy -----
	vec2 noz; float face, walking;
	float guyVis = 1.0;
	if (tr < 0.0) {
		noz = vec2(-gPad + tr * gV, feetY(0.0) + gNoz.y * gManH);
		face = 1.0; walking = 1.0;
	} else {
		guyAt(min(tr, (gRows - 1.0) * gSegTime + gRowTime), noz, face, walking);
		if (tPop >= 0.0) {
			float tx = tPop - gPopLen;               // exits after the pop
			walking = 0.0;
			if (tx >= 0.0) {
				noz.x += face * tx * gV;
				walking = 1.0;
				if (tx > gExitTime) guyVis = 0.0;
			}
		}
	}
	float wig = walking * pushPull * gTile.x * 0.16 * sin(TIME * speed * 7.0);
	float bob = walking * abs(sin(TIME * speed * 7.0)) * gManH * 0.012;
	vec2 nozDraw = noz + vec2(wig, 0.0);

	// ----- which tile slot is this pixel in -----
	vec2 q = px - gOrigin;
	vec2 cell = clamp(floor(q / gTile), vec2(0.0), vec2(gCols, gRows) - 1.0);
	vec2 l = q / gTile - cell;
	vec3 col = emptyLook(l, gTile);
	float sOfCell = startBottom ? cell.y : gRows - 1.0 - cell.y;   // pass that cleans this row

	// ----- settled tiles -----
	if (tPop < 0.0) {
		bool present = true;
		if (tr >= 0.0) present = tr < suckStart(sOfCell, cell.x);
		if (present) col = tileLook(l, cell.y, cell.x, px, gTile, 1.0, 0.0);
	} else {
		// pop back up: each tile springs out of its slot (overshooting into neighbours) with a flash
		bool hit = false;
		for (int j = -1; j <= 1; j++) {
			for (int i = -1; i <= 1; i++) {
				vec2 c2 = cell + vec2(float(i), float(j));
				if (c2.x < 0.0 || c2.y < 0.0 || c2.x > gCols - 1.0 || c2.y > gRows - 1.0) continue;
				float p = (tPop - hash2(c2 + 7.0) * max(popSpread, 0.0)) / max(popTime, 0.05);
				if (p <= 0.0) continue;
				float sc = easeOutElastic(clamp(p, 0.0, 1.0));
				float jump = sin(clamp(p * 2.0, 0.0, 1.0) * PI) * 0.18 * gTile.y;
				vec2 ctr = gOrigin + (c2 + 0.5) * gTile + vec2(0.0, jump);
				vec2 ll = (px - ctr) / (gTile * max(sc, 0.001)) + 0.5;
				if (ll.x < 0.0 || ll.x >= 1.0 || ll.y < 0.0 || ll.y >= 1.0) continue;
				// own slot wins once it is up; otherwise the biggest neighbour
				if (!hit || (i == 0 && j == 0)) {
					vec2 home = gOrigin + (c2 + ll) * gTile;
					col = tileLook(ll, c2.y, c2.x, home, gTile, 1.0, exp(-p * 5.0) * 0.9);
					hit = true;
				}
			}
		}
	}

	// ----- tiles flying into the vacuum -----
	if (cleaning) {
		float s = clamp(floor(tr / gSegTime), 0.0, gRows - 1.0);
		float r = gridRow(s);
		float dir = passDir(s);
		// newest column that has started flying on this pass
		float u = min(tr - s * gSegTime, gRowTime);
		float x = passX(s, u * gV);
		float cLast = dir > 0.0 ? floor((x + gReach) / gTile.x - 0.5) : ceil((x - gReach) / gTile.x - 0.5);
		for (int k = 0; k < 8; k++) {
			float c = cLast - dir * float(k);
			if (c < 0.0 || c > gCols - 1.0) continue;
			float p = (tr - suckStart(s, c)) / max(suckTime, 0.05);
			if (p < 0.0 || p >= 1.0) continue;
			float e = p * p;
			vec2 home = gOrigin + (vec2(c, r) + 0.5) * gTile;
			vec2 tgt = nozDraw + vec2(dir * gTile.x * 0.05, gTile.y * 0.02);
			vec2 pos = mix(home, tgt, e);
			pos.y += sin(p * PI) * gTile.y * 0.18;             // little arc on the way in
			float sc = max(1.0 - e, 0.0) * (1.0 - 0.15 * sin(p * PI));
			float ang = -dir * e * 7.0 + sin(p * 40.0) * 0.08 * (1.0 - p);   // shudder, then spin in
			vec2 d = px - pos;
			float cs = cos(ang), sn = sin(ang);
			d = vec2(cs * d.x + sn * d.y, -sn * d.x + cs * d.y);
			vec2 ll = d / (gTile * max(sc, 0.001)) + 0.5;
			if (ll.x >= 0.0 && ll.x < 1.0 && ll.y >= 0.0 && ll.y < 1.0) {
				vec2 hp = gOrigin + (vec2(c, r) + ll) * gTile;
				col = tileLook(ll, r, c, hp, gTile, 1.0, p * 0.35);
			}
		}
	}

	// ----- suction dust streaming into the nozzle -----
	if (suction && guyVis > 0.5 && walking > 0.5 && tPop < 0.0 && tr >= 0.0) {
		for (int k = 0; k < 14; k++) {
			float fk = float(k);
			float life = fract(TIME * speed * 1.6 + hash2(vec2(fk, 3.0)));
			float spread = (hash2(vec2(fk, 9.0)) - 0.5) * gTile.y * 0.9;
			vec2 start = nozDraw + vec2(face * gTile.x * (0.5 + hash2(vec2(fk, 5.0)) * 0.7), spread);
			vec2 pp = mix(start, nozDraw, life * life);
			float rr = max(1.5, gTile.x * 0.012) * (1.0 - life * 0.6);
			float m = 1.0 - smoothstep(rr * 0.6, rr, length(px - pp));
			col = mix(col, vec3(0.75, 0.72, 0.68), m * 0.8 * sin(life * PI));
		}
	}

	// ----- the guy, in front of everything -----
	if (guyVis > 0.5) {
		vec4 g = guyLook(px, nozDraw, face, bob);
		col = mix(col, g.rgb, g.a);
	}

	gl_FragColor = vec4(col, 1.0);
}

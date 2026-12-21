/*{
    "DESCRIPTION": "Bouncing logo, like the classic DVD screensaver. Optionally changes colour on every wall hit.",
    "CREDIT": "BEAM Events",
    "ISFVSN": "2",
    "CATEGORIES": [ "Generator" ],
    "INPUTS": [
        { "NAME": "logoImage",   "TYPE": "image",   "LABEL": "Logo" },
        { "NAME": "logoSize",    "TYPE": "float",   "LABEL": "Logo Size",  "DEFAULT": 0.25, "MIN": 0.02, "MAX": 1.0 },
        { "NAME": "speed",       "TYPE": "float",   "LABEL": "Speed",      "DEFAULT": 0.25, "MIN": 0.0,  "MAX": 2.0 },
        { "NAME": "startOffset", "TYPE": "point2D", "LABEL": "Start Offset", "DEFAULT": [ 0.3, 0.7 ], "MIN": [ 0.0, 0.0 ], "MAX": [ 1.0, 1.0 ] },
        { "NAME": "bgColor",     "TYPE": "color",   "LABEL": "Background", "DEFAULT": [ 0.0, 0.0, 0.0, 0.0 ] },
        { "NAME": "colorChange", "TYPE": "bool",    "LABEL": "Change Colour On Bounce", "DEFAULT": true },
        { "NAME": "tintAmount",  "TYPE": "float",   "LABEL": "Tint Amount", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 1.0 },
        { "NAME": "saturation",  "TYPE": "float",   "LABEL": "Tint Saturation", "DEFAULT": 0.8, "MIN": 0.0, "MAX": 1.0 }
    ]
}*/

// Position along one axis: bounces back and forth between 0 and range.
float bounce(float t, float range) {
    float m = mod(t, 2.0 * range);
    return range - abs(m - range);
}

vec3 hsv2rgb(vec3 c) {
    vec3 p = abs(fract(c.xxx + vec3(0.0, 2.0 / 3.0, 1.0 / 3.0)) * 6.0 - 3.0);
    return c.z * mix(vec3(1.0), clamp(p - 1.0, 0.0, 1.0), c.y);
}

void main() {
    vec2 res = RENDERSIZE;
    vec2 img = max(IMG_SIZE(logoImage), vec2(1.0));

    // Logo size in pixels, keeping the logo's own aspect ratio.
    vec2 logo = vec2(logoSize * res.x, logoSize * res.x * img.y / img.x);
    if (logo.y > res.y) logo *= res.y / logo.y;

    // How far the logo can travel before hitting a wall.
    vec2 range = max(res - logo, vec2(1.0));

    // Same speed on both axes gives the classic 45-degree path.
    float dist = TIME * speed * res.y;
    vec2 t = vec2(dist) + startOffset * range;

    vec2 pos = vec2(bounce(t.x, range.x), bounce(t.y, range.y));

    // Total wall hits so far, used to pick a new colour each bounce.
    float hits = floor(t.x / range.x) + floor(t.y / range.y);

    vec4 outColor = bgColor;
    vec2 uv = (gl_FragCoord.xy - pos) / logo;

    if (uv.x >= 0.0 && uv.x <= 1.0 && uv.y >= 0.0 && uv.y <= 1.0) {
        vec4 c = IMG_NORM_PIXEL(logoImage, uv);

        if (colorChange) {
            vec3 tint = hsv2rgb(vec3(fract(hits * 0.618034), saturation, 1.0));
            c.rgb = mix(c.rgb, c.rgb * tint, tintAmount);
        }

        // Layer the logo over the background, keeping transparency intact.
        float a = c.a + bgColor.a * (1.0 - c.a);
        vec3 rgb = c.rgb * c.a + bgColor.rgb * bgColor.a * (1.0 - c.a);
        outColor = vec4(a > 0.0 ? rgb / a : vec3(0.0), a);
    }

    gl_FragColor = outColor;
}

// ISF parsing and WebGL2 rendering, shared by the control preview and the output window.
// Supports ISF v1/v2 generators and filters: float, bool, long, color, point2D, event and image
// inputs, TIME / TIMEDELTA / FRAMEINDEX / DATE / RENDERSIZE / PASSINDEX, isf_FragNormCoord,
// IMG_* macros and multipass (PASSES with TARGET / PERSISTENT / FLOAT / WIDTH / HEIGHT).
(function (global) {
  'use strict';

  // ---------- parsing ----------

  function lineOf(src, index) {
    let n = 1;
    for (let i = 0; i < index; i++) if (src.charCodeAt(i) === 10) n++;
    return n;
  }

  function parseISF(src, name) {
    src = String(src).replace(/\r\n?/g, '\n');
    const m = src.match(/\/\*\s*(\{[\s\S]*?\})\s*\*\//);
    if (!m) throw new Error('No ISF header found. An ISF shader starts with a JSON block inside /*{ ... }*/.');
    let meta;
    try { meta = JSON.parse(m[1]); } catch (e) {
      try { meta = JSON.parse(m[1].replace(/,\s*([}\]])/g, '$1')); } // tolerate trailing commas
      catch (_) { throw new Error('The ISF header is not valid JSON: ' + e.message); }
    }
    const end = m.index + m[0].length;
    const body = src.slice(end);
    const warnings = [];
    const inputs = [];
    for (const raw of meta.INPUTS || []) {
      const inp = normInput(raw, warnings);
      if (inp) inputs.push(inp);
    }
    let passes = Array.isArray(meta.PASSES) && meta.PASSES.length ? meta.PASSES : [{}];
    passes = passes.map((p) => ({
      target: p.TARGET || null,
      persistent: !!(p.PERSISTENT || p.persistent),
      float: !!(p.FLOAT || p.float),
      width: p.WIDTH, height: p.HEIGHT
    }));
    // Pictures that load with the shader (PATH is relative to the .fs file).
    const IM = meta.IMPORTED;
    let importedFiles = [];
    if (Array.isArray(IM)) importedFiles = IM.filter((x) => x && x.NAME && x.PATH).map((x) => ({ name: x.NAME, path: String(x.PATH) }));
    else if (IM && typeof IM === 'object') importedFiles = Object.keys(IM).filter((k) => IM[k] && IM[k].PATH).map((k) => ({ name: k, path: String(IM[k].PATH) }));
    const imported = importedFiles.map((x) => x.name);
    return {
      name: name || 'Shader',
      meta, inputs, passes, imported, importedFiles, warnings,
      description: meta.DESCRIPTION || '',
      credit: meta.CREDIT || '',
      categories: meta.CATEGORIES || [],
      body, bodyStartLine: lineOf(src, end)
    };
  }

  function num(v, d) { return (typeof v === 'number' && isFinite(v)) ? v : d; }

  function normInput(i, warnings) {
    if (!i || !i.NAME) return null;
    const type = String(i.TYPE || '').toLowerCase();
    const base = { name: i.NAME, label: i.LABEL || i.NAME, type };
    switch (type) {
      case 'float': {
        let min = num(i.MIN, 0), max = num(i.MAX, 1);
        const def = num(i.DEFAULT, min);
        if (max <= min) max = min + 1;
        return Object.assign(base, { min, max, def: Math.min(max, Math.max(min, def)) });
      }
      case 'bool':
        return Object.assign(base, { def: !!i.DEFAULT });
      case 'event':
        return Object.assign(base, { def: false });
      case 'long': {
        let values = Array.isArray(i.VALUES) ? i.VALUES.map(Number) : null;
        if (!values) {
          const min = Math.round(num(i.MIN, 0)), max = Math.round(num(i.MAX, min + 10));
          values = [];
          for (let v = min; v <= max && values.length < 1000; v++) values.push(v);
        }
        const labels = values.map((v, k) => (Array.isArray(i.LABELS) && i.LABELS[k] != null) ? String(i.LABELS[k]) : String(v));
        const def = values.includes(num(i.DEFAULT, NaN)) ? i.DEFAULT : values[0];
        return Object.assign(base, { values, labels, def });
      }
      case 'color': {
        const d = Array.isArray(i.DEFAULT) ? i.DEFAULT.map(Number) : [0, 0, 0, 1];
        while (d.length < 4) d.push(d.length === 3 ? 1 : 0);
        return Object.assign(base, { def: d.slice(0, 4) });
      }
      case 'point2d': {
        const d = Array.isArray(i.DEFAULT) ? i.DEFAULT.map(Number) : [0, 0];
        return Object.assign(base, {
          type: 'point2D', def: [num(d[0], 0), num(d[1], 0)],
          min: Array.isArray(i.MIN) ? i.MIN.map(Number) : null,
          max: Array.isArray(i.MAX) ? i.MAX.map(Number) : null
        });
      }
      case 'image':
        return base;
      case 'audio': case 'audiofft':
        warnings.push('Audio input "' + i.NAME + '" is not supported; it reads as silence.');
        return Object.assign(base, { type: 'audio' });
      default:
        warnings.push('Input "' + i.NAME + '" has unknown type "' + i.TYPE + '" and is ignored.');
        return null;
    }
  }

  function defaultValues(parsed) {
    const v = {};
    for (const inp of parsed.inputs) {
      if (inp.def === undefined) continue;
      v[inp.name] = Array.isArray(inp.def) ? inp.def.slice() : inp.def;
    }
    return v;
  }

  // ---------- GLSL assembly ----------

  const VERT = `#version 300 es
in vec2 isf_position;
out vec2 isf_FragNormCoord;
void main() {
  isf_FragNormCoord = isf_position * 0.5 + 0.5;
  gl_Position = vec4(isf_position, 0.0, 1.0);
}`;

  function samplerNames(parsed) {
    const names = [];
    for (const inp of parsed.inputs) if (inp.type === 'image' || inp.type === 'audio') names.push(inp.name);
    for (const n of parsed.imported) names.push(n);
    for (const p of parsed.passes) if (p.target && !names.includes(p.target)) names.push(p.target);
    return names;
  }

  function buildFragment(parsed) {
    const lines = [
      '#version 300 es',
      'precision highp float;',
      'precision highp int;',
      'precision highp sampler2D;',
      'out vec4 isf_FragColorOut;',
      '#define gl_FragColor isf_FragColorOut',
      '#define texture2D texture',
      '#define texture2DRect texture',
      '#define varying in',
      'in vec2 isf_FragNormCoord;',
      '#define vv_FragNormCoord isf_FragNormCoord',
      'uniform int PASSINDEX;',
      'uniform vec2 RENDERSIZE;',
      'uniform float TIME;',
      'uniform float TIMEDELTA;',
      'uniform vec4 DATE;',
      'uniform int FRAMEINDEX;',
      '#define IMG_NORM_PIXEL(i, c) texture(i, c)',
      '#define IMG_PIXEL(i, c) texture(i, (c) / vec2(textureSize(i, 0)))',
      '#define IMG_THIS_PIXEL(i) texture(i, isf_FragNormCoord)',
      '#define IMG_THIS_NORM_PIXEL(i) texture(i, isf_FragNormCoord)',
      '#define IMG_SIZE(i) vec2(textureSize(i, 0))'
    ];
    for (const inp of parsed.inputs) {
      const t = { float: 'float', bool: 'bool', event: 'bool', long: 'int', color: 'vec4', point2D: 'vec2' }[inp.type];
      if (t) lines.push('uniform ' + t + ' ' + inp.name + ';');
    }
    for (const s of samplerNames(parsed)) lines.push('uniform sampler2D ' + s + ';');
    // Keep line numbers stable: blank out directives that must not appear after our prefix.
    const body = parsed.body.split('\n').map((l) => /^\s*#\s*(version|extension)\b/.test(l) ? '' : l).join('\n');
    return { source: lines.join('\n') + '\n' + body, prefixLines: lines.length };
  }

  // Turns "ERROR: 0:812: 'x' : undeclared identifier" into "Line 840: 'x' : undeclared identifier".
  function friendlyLog(log, prefixLines, bodyStartLine) {
    return String(log || '').split('\n').filter((l) => l.trim() && l.trim() !== '\0').map((l) => {
      const m = l.match(/^(?:ERROR|WARNING):\s*\d+:(\d+):\s*(.*)$/);
      if (!m) return l.trim();
      const n = parseInt(m[1], 10) - prefixLines;
      return n > 0 ? 'Line ' + (n + bodyStartLine - 1) + ': ' + m[2] : m[2];
    }).join('\n');
  }

  // Evaluates PASSES WIDTH/HEIGHT expressions like "floor($WIDTH/2.0)".
  function evalSize(expr, fallback, vars) {
    if (expr === undefined || expr === null || expr === '') return fallback;
    if (typeof expr === 'number') return expr;
    let s = String(expr).replace(/\$([A-Za-z_][A-Za-z0-9_]*)/g, (_, n) => {
      const v = vars[n];
      return '(' + (typeof v === 'boolean' ? (v ? 1 : 0) : Number(Array.isArray(v) ? v[0] : v) || 0) + ')';
    });
    if (!/^[\s0-9.+\-*/(),a-z]*$/.test(s)) return fallback;
    s = s.replace(/\b(max|min|floor|ceil|round|abs|pow|sqrt)\b/g, 'Math.$1');
    if (/[a-z]/.test(s.replace(/Math\.(max|min|floor|ceil|round|abs|pow|sqrt)/g, ''))) return fallback;
    try {
      const v = Function('"use strict"; return (' + s + ');')();
      return isFinite(v) && v > 0 ? v : fallback;
    } catch (_) { return fallback; }
  }

  // ---------- renderer ----------

  class ISFRenderer {
    constructor(canvas, opts) {
      this.canvas = canvas;
      this.opts = opts || {};
      this.parsed = null;          // last shader that compiled
      this.prog = null;
      this.values = {};
      this.images = {};            // name -> source (img / canvas)
      this.events = new Set();
      this.frame = 0;
      this.lastTime = null;
      this.lost = false;
      canvas.addEventListener('webglcontextlost', (e) => { e.preventDefault(); this.lost = true; });
      canvas.addEventListener('webglcontextrestored', () => { this.lost = false; this._initGL(); this._restore(); });
      this._initGL();
    }

    _initGL() {
      const gl = this.canvas.getContext('webgl2', {
        alpha: false, antialias: false, depth: false, stencil: false,
        premultipliedAlpha: false, preserveDrawingBuffer: false, powerPreference: 'high-performance'
      });
      if (!gl) throw new Error('WebGL2 is not available on this computer.');
      this.gl = gl;
      this.floatOK = !!gl.getExtension('EXT_color_buffer_float');
      this.vbo = gl.createBuffer();
      gl.bindBuffer(gl.ARRAY_BUFFER, this.vbo);
      gl.bufferData(gl.ARRAY_BUFFER, new Float32Array([-1, -1, 1, -1, -1, 1, -1, 1, 1, -1, 1, 1]), gl.STATIC_DRAW);
      this.blackTex = gl.createTexture();
      gl.bindTexture(gl.TEXTURE_2D, this.blackTex);
      gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA, 1, 1, 0, gl.RGBA, gl.UNSIGNED_BYTE, new Uint8Array([0, 0, 0, 0]));
      this.vs = this._shader(gl.VERTEX_SHADER, VERT);
      this.textures = {};
      this.targets = {};
    }

    _restore() {
      const p = this.parsed, values = this.values;
      this.parsed = null; this.prog = null;
      if (p) try { this.load(p); this.values = values; } catch (_) { /* ignore */ }
      for (const [n, src] of Object.entries(this.images)) this.setImage(n, src);
    }

    _shader(type, src) {
      const gl = this.gl;
      const sh = gl.createShader(type);
      gl.shaderSource(sh, src);
      gl.compileShader(sh);
      if (!gl.getShaderParameter(sh, gl.COMPILE_STATUS)) {
        const log = gl.getShaderInfoLog(sh);
        gl.deleteShader(sh);
        const err = new Error(log || 'Shader failed to compile.');
        err.rawLog = log;
        throw err;
      }
      return sh;
    }

    // Compiles a parsed shader. Throws on error and keeps the previous shader running.
    load(parsed) {
      const gl = this.gl;
      if (this.lost) throw new Error('The graphics context was lost; try again in a moment.');
      const frag = buildFragment(parsed);
      let fs;
      try { fs = this._shader(gl.FRAGMENT_SHADER, frag.source); } catch (e) {
        throw new Error(friendlyLog(e.rawLog || e.message, frag.prefixLines, parsed.bodyStartLine));
      }
      const prog = gl.createProgram();
      gl.attachShader(prog, this.vs);
      gl.attachShader(prog, fs);
      gl.bindAttribLocation(prog, 0, 'isf_position');
      gl.linkProgram(prog);
      gl.deleteShader(fs);
      if (!gl.getProgramParameter(prog, gl.LINK_STATUS)) {
        const log = gl.getProgramInfoLog(prog);
        gl.deleteProgram(prog);
        throw new Error(friendlyLog(log, frag.prefixLines, parsed.bodyStartLine) || 'Shader failed to link.');
      }
      // Success: swap in the new program.
      if (this.prog) gl.deleteProgram(this.prog);
      for (const t of Object.values(this.targets)) this._freeTarget(t);
      this.targets = {};
      this.prog = prog;
      this.parsed = parsed;
      this.frame = 0;
      gl.useProgram(prog);
      const loc = (n) => gl.getUniformLocation(prog, n);
      this.loc = {
        PASSINDEX: loc('PASSINDEX'), RENDERSIZE: loc('RENDERSIZE'), TIME: loc('TIME'),
        TIMEDELTA: loc('TIMEDELTA'), DATE: loc('DATE'), FRAMEINDEX: loc('FRAMEINDEX'), inputs: {}
      };
      for (const inp of parsed.inputs) this.loc.inputs[inp.name] = loc(inp.name);
      this.units = {};
      samplerNames(parsed).forEach((n, k) => { this.units[n] = k; const l = loc(n); if (l) gl.uniform1i(l, k); });
      this.values = defaultValues(parsed);
      return parsed.warnings;
    }

    setValues(v) { Object.assign(this.values, v); }
    fireEvent(name) { this.events.add(name); }

    setImage(name, source) {
      const gl = this.gl;
      this.images[name] = source;
      if (!source) { if (this.textures[name]) gl.deleteTexture(this.textures[name]); delete this.textures[name]; return; }
      const tex = this.textures[name] || gl.createTexture();
      gl.bindTexture(gl.TEXTURE_2D, tex);
      gl.pixelStorei(gl.UNPACK_FLIP_Y_WEBGL, true);
      gl.pixelStorei(gl.UNPACK_PREMULTIPLY_ALPHA_WEBGL, false);
      gl.pixelStorei(gl.UNPACK_COLORSPACE_CONVERSION_WEBGL, gl.NONE);
      gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA, gl.RGBA, gl.UNSIGNED_BYTE, source);
      gl.pixelStorei(gl.UNPACK_FLIP_Y_WEBGL, false);
      this._texParams();
      this.textures[name] = tex;
    }

    _texParams() {
      const gl = this.gl;
      gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, gl.LINEAR);
      gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MAG_FILTER, gl.LINEAR);
      gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_S, gl.CLAMP_TO_EDGE);
      gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_T, gl.CLAMP_TO_EDGE);
    }

    setSize(w, h) {
      w = Math.max(1, Math.round(w)); h = Math.max(1, Math.round(h));
      if (this.canvas.width !== w) this.canvas.width = w;
      if (this.canvas.height !== h) this.canvas.height = h;
    }

    _freeTarget(t) {
      const gl = this.gl;
      for (const x of t.tex) gl.deleteTexture(x);
      for (const x of t.fbo) gl.deleteFramebuffer(x);
    }

    // Ping-pong pair so a pass can read its own previous frame (persistent buffers / feedback).
    _target(pass, w, h) {
      const gl = this.gl;
      let t = this.targets[pass.target];
      const useFloat = pass.float && this.floatOK;
      if (t && t.w === w && t.h === h && t.float === useFloat) return t;
      if (t) this._freeTarget(t);
      t = { w, h, float: useFloat, cur: 0, tex: [], fbo: [] };
      for (let k = 0; k < 2; k++) {
        const tex = gl.createTexture();
        gl.bindTexture(gl.TEXTURE_2D, tex);
        if (useFloat) gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA16F, w, h, 0, gl.RGBA, gl.HALF_FLOAT, null);
        else gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA8, w, h, 0, gl.RGBA, gl.UNSIGNED_BYTE, null);
        this._texParams();
        const fbo = gl.createFramebuffer();
        gl.bindFramebuffer(gl.FRAMEBUFFER, fbo);
        gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.COLOR_ATTACHMENT0, gl.TEXTURE_2D, tex, 0);
        gl.clearColor(0, 0, 0, 0);
        gl.clear(gl.COLOR_BUFFER_BIT);
        t.tex.push(tex); t.fbo.push(fbo);
      }
      gl.bindFramebuffer(gl.FRAMEBUFFER, null);
      this.targets[pass.target] = t;
      return t;
    }

    clearBlack() {
      const gl = this.gl;
      if (this.lost) return;
      gl.bindFramebuffer(gl.FRAMEBUFFER, null);
      gl.viewport(0, 0, this.canvas.width, this.canvas.height);
      gl.clearColor(0, 0, 0, 1);
      gl.clear(gl.COLOR_BUFFER_BIT);
    }

    // Draws one frame at time t (seconds).
    render(t) {
      const gl = this.gl;
      if (this.lost) return;
      if (!this.prog) { this.clearBlack(); return; }
      const p = this.parsed;
      const W = this.canvas.width, H = this.canvas.height;
      const dt = this.lastTime === null ? 0 : Math.max(0, t - this.lastTime);
      this.lastTime = t;
      const now = new Date();
      gl.useProgram(this.prog);
      gl.bindBuffer(gl.ARRAY_BUFFER, this.vbo);
      gl.enableVertexAttribArray(0);
      gl.vertexAttribPointer(0, 2, gl.FLOAT, false, 0, 0);
      gl.disable(gl.BLEND);
      const L = this.loc;
      if (L.TIME) gl.uniform1f(L.TIME, t);
      if (L.TIMEDELTA) gl.uniform1f(L.TIMEDELTA, dt);
      if (L.FRAMEINDEX) gl.uniform1i(L.FRAMEINDEX, this.frame);
      if (L.DATE) gl.uniform4f(L.DATE, now.getFullYear(), now.getMonth() + 1, now.getDate(),
        now.getHours() * 3600 + now.getMinutes() * 60 + now.getSeconds() + now.getMilliseconds() / 1000);
      const vars = Object.assign({ WIDTH: W, HEIGHT: H }, this.values);
      for (const inp of p.inputs) {
        const l = L.inputs[inp.name];
        if (!l) continue;
        const v = this.values[inp.name];
        switch (inp.type) {
          case 'float': gl.uniform1f(l, Number(v) || 0); break;
          case 'bool': gl.uniform1i(l, v ? 1 : 0); break;
          case 'event': gl.uniform1i(l, this.events.has(inp.name) ? 1 : 0); break;
          case 'long': gl.uniform1i(l, Math.round(Number(v) || 0)); break;
          case 'color': gl.uniform4f(l, v[0], v[1], v[2], v[3]); break;
          case 'point2D': gl.uniform2f(l, v[0], v[1]); break;
        }
      }
      p.passes.forEach((pass, i) => {
        let w = W, h = H, t2 = null;
        if (pass.target) {
          w = Math.max(1, Math.round(evalSize(pass.width, W, vars)));
          h = Math.max(1, Math.round(evalSize(pass.height, H, vars)));
          t2 = this._target(pass, w, h);
        }
        // Bind samplers: inputs, then each target's most recent frame.
        for (const [n, unit] of Object.entries(this.units)) {
          gl.activeTexture(gl.TEXTURE0 + unit);
          const tg = this.targets[n];
          gl.bindTexture(gl.TEXTURE_2D, tg ? tg.tex[tg.cur] : (this.textures[n] || this.blackTex));
        }
        gl.bindFramebuffer(gl.FRAMEBUFFER, t2 ? t2.fbo[1 - t2.cur] : null);
        gl.viewport(0, 0, w, h);
        if (L.PASSINDEX) gl.uniform1i(L.PASSINDEX, i);
        if (L.RENDERSIZE) gl.uniform2f(L.RENDERSIZE, w, h);
        gl.drawArrays(gl.TRIANGLES, 0, 6);
        if (t2) t2.cur = 1 - t2.cur;
      });
      // A shader whose last pass renders to a buffer still needs to show something on screen.
      const last = p.passes[p.passes.length - 1];
      if (last.target) {
        const tg = this.targets[last.target];
        gl.bindFramebuffer(gl.READ_FRAMEBUFFER, tg.fbo[tg.cur]);
        gl.bindFramebuffer(gl.DRAW_FRAMEBUFFER, null);
        gl.blitFramebuffer(0, 0, tg.w, tg.h, 0, 0, W, H, gl.COLOR_BUFFER_BIT, gl.LINEAR);
        gl.bindFramebuffer(gl.FRAMEBUFFER, null);
      }
      this.events.clear();
      this.frame++;
    }
  }

  // Placeholder for image inputs nobody has picked yet (e.g. the DVD logo).
  function placeholderImage() {
    const c = document.createElement('canvas');
    c.width = 640; c.height = 300;
    const x = c.getContext('2d');
    x.fillStyle = '#ffffff';
    x.textAlign = 'center'; x.textBaseline = 'middle';
    x.font = 'bold 190px Helvetica, Arial, sans-serif';
    x.fillText('BEAM', 320, 140);
    x.fillRect(90, 250, 460, 16);
    return c;
  }

  global.ISF = { parseISF, defaultValues, ISFRenderer, placeholderImage, _evalSize: evalSize };
})(window);

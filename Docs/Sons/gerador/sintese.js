// Caixa de ferramentas de síntese de som (sem bibliotecas): osciladores, ruído, envelopes,
// filtros, eco/reverberação, corda dedilhada (guzheng) e gravação em .wav 16 bits mono.
// Usada pelo sons.js. Tudo em Float32Array a 44.100 Hz.
const fs = require('fs');
const SR = 44100;

// ---------- sorteio com semente (o mesmo som sai igual toda vez) ----------
let semente = 12345;
function semear(s) { semente = s >>> 0; }
function rnd() { semente = (semente + 0x6D2B79F5) >>> 0; let t = semente; t = Math.imul(t ^ (t >>> 15), t | 1); t ^= t + Math.imul(t ^ (t >>> 7), t | 61); return ((t ^ (t >>> 14)) >>> 0) / 4294967296; }
const entre = (a, b) => a + (b - a) * rnd();

// ---------- buffers ----------
const buf = seg => new Float32Array(Math.max(1, Math.ceil(seg * SR)));
function somar(dst, src, emSeg = 0, ganho = 1) {
  const o = Math.round(emSeg * SR);
  for (let i = 0; i < src.length && o + i < dst.length; i++) if (o + i >= 0) dst[o + i] += src[i] * ganho;
  return dst;
}
function mixar(seg, ...partes) { // partes = [buffer, emSeg, ganho]
  const d = buf(seg); for (const [b, em, g] of partes) somar(d, b, em || 0, g == null ? 1 : g); return d;
}
function ganho(b, g) { for (let i = 0; i < b.length; i++) b[i] *= g; return b; }

// ---------- geradores por amostra ----------
// f pode ser número ou função do tempo (s). Integra a fase para permitir varreduras.
function oscilador(seg, f, forma = 'sen', env = null) {
  const b = buf(seg); let fase = 0;
  for (let i = 0; i < b.length; i++) {
    const t = i / SR, fr = typeof f === 'function' ? f(t) : f;
    fase += fr / SR; fase -= Math.floor(fase);
    let v;
    if (forma === 'sen') v = Math.sin(2 * Math.PI * fase);
    else if (forma === 'tri') v = 1 - 4 * Math.abs(fase - 0.5);
    else if (forma === 'quad') v = fase < 0.5 ? 1 : -1;
    else v = 2 * fase - 1; // serra
    b[i] = v * (env ? env(t) : 1);
  }
  return b;
}
function ruido(seg, tipo = 'branco', env = null) {
  const b = buf(seg); let marrom = 0, r1 = 0, r2 = 0, r3 = 0;
  for (let i = 0; i < b.length; i++) {
    const w = rnd() * 2 - 1; let v = w;
    if (tipo === 'marrom') { marrom = (marrom + 0.02 * w) / 1.02; v = marrom * 3.5; }
    else if (tipo === 'rosa') { r1 = 0.997 * r1 + 0.029591 * w; r2 = 0.985 * r2 + 0.032534 * w; r3 = 0.95 * r3 + 0.048056 * w; v = (r1 + r2 + r3 + 0.05 * w) * 2.2; }
    b[i] = v * (env ? env(i / SR) : 1);
  }
  return b;
}
// sino FM: portadora f, moduladora f*razao, índice que cai com o tempo
function sinoFM(seg, f, razao = 3.5, indice = 4, queda = 3, quedaIndice = 6) {
  const b = buf(seg);
  for (let i = 0; i < b.length; i++) {
    const t = i / SR, idx = indice * Math.exp(-t * quedaIndice);
    b[i] = Math.sin(2 * Math.PI * f * t + idx * Math.sin(2 * Math.PI * f * razao * t)) * Math.exp(-t * queda);
  }
  return b;
}
// metal: parciais inarmônicos com quedas diferentes
function metal(seg, f, parciais = [1, 2.76, 5.4, 8.93], queda = 6, brilho = 0.6) {
  const b = buf(seg);
  parciais.forEach((p, k) => {
    const a = Math.pow(brilho, k), q = queda * (1 + k * 0.6), ph = rnd() * 6.28;
    for (let i = 0; i < b.length; i++) { const t = i / SR; b[i] += a * Math.sin(2 * Math.PI * f * p * t + ph) * Math.exp(-t * q); }
  });
  return b;
}
// baque: seno com o tom caindo (bumbo, pancada, taiko)
function baque(seg, f0, f1, queda = 12, quedaTom = 25) {
  return oscilador(seg, t => f1 + (f0 - f1) * Math.exp(-t * quedaTom), 'sen', t => Math.exp(-t * queda));
}
// bolha: tom que sobe rápido com queda exponencial (gotas, ploc)
function bolha(seg, f0, subida = 6, queda = 30) {
  return oscilador(seg, t => f0 * (1 + subida * t), 'sen', t => Math.min(1, t * 2000) * Math.exp(-t * queda));
}

// ---------- envelopes ----------
const expo = (q, a = 0.002) => t => Math.min(1, t / a) * Math.exp(-t * q);
function adsr(a, d, s, r, dur) { return t => t < a ? t / a : t < a + d ? 1 - (1 - s) * (t - a) / d : t < dur ? s : Math.max(0, s * (1 - (t - dur) / r)); }

// ---------- filtros ----------
// biquad (RBJ). tipo: 'lp' | 'hp' | 'bp' | 'pico'. f e q podem ser funções do tempo.
function biquad(b, tipo, f, q = 0.707, gdb = 0) {
  let x1 = 0, x2 = 0, y1 = 0, y2 = 0, c = null, ultF = -1, ultQ = -1;
  for (let i = 0; i < b.length; i++) {
    const t = i / SR, fr = Math.min(SR * 0.45, Math.max(20, typeof f === 'function' ? f(t) : f)), qq = typeof q === 'function' ? q(t) : q;
    if (fr !== ultF || qq !== ultQ) {
      ultF = fr; ultQ = qq;
      const w = 2 * Math.PI * fr / SR, cs = Math.cos(w), sn = Math.sin(w), al = sn / (2 * qq), A = Math.pow(10, gdb / 40);
      let b0, b1, b2, a0, a1, a2;
      if (tipo === 'lp') { b0 = (1 - cs) / 2; b1 = 1 - cs; b2 = b0; a0 = 1 + al; a1 = -2 * cs; a2 = 1 - al; }
      else if (tipo === 'hp') { b0 = (1 + cs) / 2; b1 = -(1 + cs); b2 = b0; a0 = 1 + al; a1 = -2 * cs; a2 = 1 - al; }
      else if (tipo === 'bp') { b0 = al; b1 = 0; b2 = -al; a0 = 1 + al; a1 = -2 * cs; a2 = 1 - al; }
      else { b0 = 1 + al * A; b1 = -2 * cs; b2 = 1 - al * A; a0 = 1 + al / A; a1 = -2 * cs; a2 = 1 - al / A; }
      c = [b0 / a0, b1 / a0, b2 / a0, a1 / a0, a2 / a0];
    }
    const x = b[i], y = c[0] * x + c[1] * x1 + c[2] * x2 - c[3] * y1 - c[4] * y2;
    x2 = x1; x1 = x; y2 = y1; y1 = y; b[i] = y;
  }
  return b;
}
const lp = (b, f, q) => biquad(b, 'lp', f, q), hp = (b, f, q) => biquad(b, 'hp', f, q), bp = (b, f, q) => biquad(b, 'bp', f, q);
function saturar(b, k = 2) { const n = Math.tanh(k); for (let i = 0; i < b.length; i++) b[i] = Math.tanh(b[i] * k) / n; return b; }

// ---------- reverberação (Freeverb simplificado, mono) ----------
function reverb(b, sala = 0.82, umido = 0.3, amort = 0.3, cauda = 1.5) {
  const out = new Float32Array(b.length + Math.round(cauda * SR));
  const combs = [1116, 1188, 1277, 1356, 1422, 1491, 1557, 1617].map(n => ({ d: new Float32Array(n), i: 0, f: 0 }));
  const alls = [556, 441, 341, 225].map(n => ({ d: new Float32Array(n), i: 0 }));
  for (let i = 0; i < out.length; i++) {
    const x = (i < b.length ? b[i] : 0) * 0.015; let s = 0;
    for (const c of combs) { const y = c.d[c.i]; c.f = y * (1 - amort) + c.f * amort; c.d[c.i] = x + c.f * sala; c.i = (c.i + 1) % c.d.length; s += y; }
    for (const a of alls) { const y = a.d[a.i]; const v = -s + y; a.d[a.i] = s + y * 0.5; a.i = (a.i + 1) % a.d.length; s = v; }
    out[i] = (i < b.length ? b[i] : 0) * (1 - umido * 0.5) + s * umido;
  }
  return out;
}
function eco(b, atrasoSeg, retorno = 0.35, vezes = 3) {
  const out = new Float32Array(b.length + Math.round(atrasoSeg * vezes * SR));
  for (let k = 0; k <= vezes; k++) somar(out, b, atrasoSeg * k, Math.pow(retorno, k));
  return out;
}

// ---------- corda dedilhada (Karplus-Strong): guzheng / pipa ----------
function corda(seg, f, brilho = 0.5, sustenta = 0.996, curvaTom = 0) {
  const b = buf(seg), n = Math.max(2, Math.round(SR / f));
  const d = new Float32Array(n);
  for (let i = 0; i < n; i++) d[i] = rnd() * 2 - 1;
  // ataque mais macio ou mais brilhante
  let prev = 0; for (let i = 0; i < n; i++) { prev = prev + (1 - brilho) * (d[i] - prev) * 0.9 + brilho * (d[i] - prev) * 0.1; d[i] = brilho > 0.7 ? d[i] : prev; }
  let p = 0;
  for (let i = 0; i < b.length; i++) {
    const a = d[p], c = d[(p + 1) % n];
    d[p] = (a + c) * 0.5 * sustenta;
    b[i] = a; p = (p + 1) % n;
  }
  // brilho do corpo do instrumento
  const corpo = bp(Float32Array.from(b), 900, 1.2);
  for (let i = 0; i < b.length; i++) b[i] = b[i] * 0.8 + corpo[i] * 0.6;
  return b;
}
// flauta (dizi): seno com harmônicos, vibrato e sopro
function flauta(seg, f, vol = 1, vibrato = 5.5) {
  const env = adsr(0.08, 0.1, 0.85, 0.15, seg - 0.15);
  const b = oscilador(seg, t => f * (1 + 0.006 * Math.sin(2 * Math.PI * vibrato * t) * Math.min(1, t * 3)), 'sen', env);
  const h2 = oscilador(seg, t => 2 * f * (1 + 0.006 * Math.sin(2 * Math.PI * vibrato * t) * Math.min(1, t * 3)), 'sen', env);
  const h3 = oscilador(seg, 3 * f, 'sen', env);
  const sopro = bp(ruido(seg, 'branco', env), f * 2, 2);
  for (let i = 0; i < b.length; i++) b[i] = (b[i] + 0.35 * h2[i] + 0.1 * h3[i] + 0.25 * sopro[i]) * vol;
  return b;
}

// ---------- acabamento ----------
function normalizar(b, picoDb = -1) {
  let m = 0; for (const v of b) m = Math.max(m, Math.abs(v));
  if (m > 0) ganho(b, Math.pow(10, picoDb / 20) / m);
  return b;
}
function bordas(b, ini = 0.003, fim = 0.02) {
  const ni = Math.round(ini * SR), nf = Math.round(fim * SR);
  for (let i = 0; i < ni && i < b.length; i++) b[i] *= i / ni;
  for (let i = 0; i < nf && i < b.length; i++) b[b.length - 1 - i] *= i / nf;
  return b;
}
// loop sem emenda: as últimas 'cruza' segundos voltam por cima do começo
function emLoop(b, cruza = 1.5) {
  const n = Math.round(cruza * SR), out = b.slice(0, b.length - n);
  for (let i = 0; i < n; i++) { const a = i / n; out[i] = out[i] * a + b[b.length - n + i] * (1 - a); }
  return out;
}
// corta o silêncio do fim
function aparar(b, limiar = 0.0008) { let k = b.length - 1; while (k > 0 && Math.abs(b[k]) < limiar) k--; return b.slice(0, Math.min(b.length, k + Math.round(0.02 * SR))); }

function gravarWav(arquivo, b) {
  const n = b.length, dados = Buffer.alloc(44 + n * 2);
  dados.write('RIFF', 0); dados.writeUInt32LE(36 + n * 2, 4); dados.write('WAVE', 8); dados.write('fmt ', 12);
  dados.writeUInt32LE(16, 16); dados.writeUInt16LE(1, 20); dados.writeUInt16LE(1, 22); dados.writeUInt32LE(SR, 24);
  dados.writeUInt32LE(SR * 2, 28); dados.writeUInt16LE(2, 32); dados.writeUInt16LE(16, 34); dados.write('data', 36); dados.writeUInt32LE(n * 2, 40);
  for (let i = 0; i < n; i++) dados.writeInt16LE(Math.round(Math.max(-1, Math.min(1, b[i])) * 32767), 44 + i * 2);
  fs.writeFileSync(arquivo, dados);
}

module.exports = { SR, semear, rnd, entre, buf, somar, mixar, ganho, oscilador, ruido, sinoFM, metal, baque, bolha, expo, adsr,
  biquad, lp, hp, bp, saturar, reverb, eco, corda, flauta, normalizar, bordas, emLoop, aparar, gravarWav };

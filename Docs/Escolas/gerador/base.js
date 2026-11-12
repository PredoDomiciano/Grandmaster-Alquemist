const fs = require('fs'), zlib = require('zlib'), path = require('path');
// Funções de desenho copiadas do gerador do bestiário (Docs/Bestiario/gerador/ataques.js).
// ---------- PNG (ler e gravar) ----------
function lerPNG(arq) {
  const b = fs.readFileSync(arq); let i = 8, w, h, ct, idat = [], plte = null, trns = null;
  while (i < b.length) { const len = b.readUInt32BE(i), t = b.toString('ascii', i + 4, i + 8), d = b.slice(i + 8, i + 8 + len); i += 12 + len;
    if (t === 'IHDR') { w = d.readUInt32BE(0); h = d.readUInt32BE(4); ct = d[9]; } else if (t === 'IDAT') idat.push(d); else if (t === 'PLTE') plte = d; else if (t === 'tRNS') trns = d; else if (t === 'IEND') break; }
  const raw = zlib.inflateSync(Buffer.concat(idat)), bpp = { 6: 4, 2: 3, 3: 1, 4: 2, 0: 1 }[ct], st = w * bpp, o = Buffer.alloc(h * st); let p = 0;
  for (let y = 0; y < h; y++) { const fl = raw[p++]; for (let x = 0; x < st; x++) {
    const a = x >= bpp ? o[y * st + x - bpp] : 0, u = y > 0 ? o[(y - 1) * st + x] : 0, c = x >= bpp && y > 0 ? o[(y - 1) * st + x - bpp] : 0; let v = raw[p++];
    if (fl === 1) v += a; else if (fl === 2) v += u; else if (fl === 3) v += (a + u) >> 1; else if (fl === 4) { const q = a + u - c, pa = Math.abs(q - a), pb = Math.abs(q - u), pc = Math.abs(q - c); v += pa <= pb && pa <= pc ? a : pb <= pc ? u : c; }
    o[y * st + x] = v & 255; } }
  const px = []; for (let k = 0; k < w * h; k++) { let c;
    if (ct === 6) c = [o[k * 4], o[k * 4 + 1], o[k * 4 + 2], o[k * 4 + 3]]; else if (ct === 2) c = [o[k * 3], o[k * 3 + 1], o[k * 3 + 2], 255];
    else if (ct === 3) { const ix = o[k]; c = [plte[ix * 3], plte[ix * 3 + 1], plte[ix * 3 + 2], trns && ix < trns.length ? trns[ix] : 255]; } else c = [o[k], o[k], o[k], 255];
    px.push(c[3] === 0 ? null : c); }
  return { w, h, p: px };
}
const crcT = (() => { const t = []; for (let n = 0; n < 256; n++) { let c = n; for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1; t[n] = c >>> 0; } return t; })();
function crc(b) { let c = 0xffffffff; for (const x of b) c = crcT[(c ^ x) & 255] ^ (c >>> 8); return (c ^ 0xffffffff) >>> 0; }
function chunk(t, data) { const l = Buffer.alloc(4); l.writeUInt32BE(data.length); const td = Buffer.concat([Buffer.from(t), data]); const c = Buffer.alloc(4); c.writeUInt32BE(crc(td)); return Buffer.concat([l, td, c]); }
function gravar(arq, d) {
  const raw = Buffer.alloc((d.w * 4 + 1) * d.h);
  for (let y = 0; y < d.h; y++) for (let x = 0; x < d.w; x++) { const c = d.p[y * d.w + x] || [0, 0, 0, 0]; raw.set([c[0], c[1], c[2], c[3] ?? 255], y * (d.w * 4 + 1) + 1 + x * 4); }
  const ih = Buffer.alloc(13); ih.writeUInt32BE(d.w, 0); ih.writeUInt32BE(d.h, 4); ih[8] = 8; ih[9] = 6;
  fs.writeFileSync(arq, Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', ih), chunk('IDAT', zlib.deflateSync(raw)), chunk('IEND', Buffer.alloc(0))]));
}

// ---------- desenho na cena ----------
function hash(x, y) { let h = (Math.imul(x, 73856093) ^ Math.imul(y, 19349663)) | 0; h ^= h >> 13; return h & 0x7fffffff; }
function mix(f, x, y, c, a = 1) {
  x = Math.floor(x); y = Math.floor(y); if (x < 0 || y < 0 || x >= f.w || y >= f.h) return;
  const b = f.p[y * f.w + x], k = Math.max(0, Math.min(1, a * (c[3] ?? 255) / 255));
  f.p[y * f.w + x] = [Math.round(b[0] + (c[0] - b[0]) * k), Math.round(b[1] + (c[1] - b[1]) * k), Math.round(b[2] + (c[2] - b[2]) * k), 255];
}
const CHAO = {
  jade: [[58, 80, 66], [68, 92, 76], [48, 66, 54]], obs: [[48, 42, 56], [58, 52, 66], [38, 33, 46]],
  pan: [[54, 64, 42], [64, 76, 50], [44, 52, 34]], ceu: [[30, 34, 62], [40, 44, 76], [23, 26, 50]],
};
function cena(w, h, bioma) {
  const P = CHAO[bioma], f = { w, h, p: new Array(w * h) };
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) {
    const r = hash(x, y) % 100; let c = r < 14 ? P[1] : r > 84 ? P[2] : P[0];
    if (y < 10) c = c.map(v => Math.round(v * .55)); if (y === 10) c = c.map(v => Math.round(v * .4));
    if (bioma === 'ceu' && y > 10 && hash(x * 7, y * 3) % 160 === 0) c = [210, 220, 255];
    f.p[y * w + x] = [...c, 255];
  }
  return f;
}
// Põe um desenho com a base em (fx, fy). o: flip, sx, sy, inclina, alfa, tinta [r,g,b,k], sobe (no ar), afunda (0–1 enterrado).
function por(f, s, fx, fy, o = {}) {
  const sx = o.sx || 1, sy = o.sy || 1, inc = o.inclina || 0, al = o.alfa ?? 1, sobe = o.sobe || 0, af = (o.afunda || 0) * s.h * sy;
  if (sobe > 0) sombraChao(f, fx, fy - 1, s.w * sx * .32, 2);
  const H = Math.ceil(s.h * sy), W = Math.ceil(s.w * sx / 2) + Math.ceil(Math.abs(inc) * H) + 2;
  for (let dy = 0; dy < H; dy++) {
    const ys = s.h - 1 - Math.floor(dy / sy); if (ys < 0) continue;
    const yd = fy - sobe - dy + af; if (af > 0 && yd > fy) continue;
    for (let dx = -W; dx <= W; dx++) {
      const xs0 = Math.floor((dx - inc * dy) / sx + s.w / 2); if (xs0 < 0 || xs0 >= s.w) continue;
      const xs = o.flip ? s.w - 1 - xs0 : xs0; let c = s.p[ys * s.w + xs]; if (!c) continue;
      if ((sobe > 0 || af > 0) && c[0] === 0 && c[1] === 0 && c[2] === 0 && c[3] < 255) continue;
      if (o.tinta) { const t = o.tinta; c = [c[0] + (t[0] - c[0]) * t[3], c[1] + (t[1] - c[1]) * t[3], c[2] + (t[2] - c[2]) * t[3], c[3]]; }
      mix(f, fx + dx, yd, c, al);
    }
  }
}
function sombraChao(f, cx, cy, rx, ry) { elipse(f, cx, cy, rx, ry, [0, 0, 0], .3); }
function elipse(f, cx, cy, rx, ry, c, a = 1) {
  for (let y = Math.floor(cy - ry); y <= cy + ry; y++) for (let x = Math.floor(cx - rx); x <= cx + rx; x++) {
    const nx = (x + .5 - cx) / rx, ny = (y + .5 - cy) / ry; if (nx * nx + ny * ny <= 1) mix(f, x, y, c, a); }
}
const VERM = [255, 70, 60];
function marca(f, cx, cy, rx, ry = rx * .55, c = VERM) {
  for (let y = Math.floor(cy - ry - 1); y <= cy + ry + 1; y++) for (let x = Math.floor(cx - rx - 1); x <= cx + rx + 1; x++) {
    const nx = (x + .5 - cx) / rx, ny = (y + .5 - cy) / ry, d = Math.sqrt(nx * nx + ny * ny);
    if (d <= 1) mix(f, x, y, c, d > 1 - 1.4 / Math.min(rx, ry * 1.6) ? .9 : .25); }
}
function faixa(f, x0, y0, x1, y1, larg, c = VERM) {
  const L = Math.hypot(x1 - x0, y1 - y0), ux = (x1 - x0) / L, uy = (y1 - y0) / L;
  for (let y = Math.floor(Math.min(y0, y1) - larg); y <= Math.max(y0, y1) + larg; y++) for (let x = Math.floor(Math.min(x0, x1) - larg); x <= Math.max(x0, x1) + larg; x++) {
    const px = x + .5 - x0, py = y + .5 - y0, t = px * ux + py * uy; if (t < 0 || t > L) continue;
    const dd = Math.abs(px * uy - py * ux); if (dd > larg / 2) continue;
    mix(f, x, y, c, dd > larg / 2 - 1 ? ((Math.floor(t / 3) % 2) ? .9 : .5) : .22); }
}
function anel(f, cx, cy, r, esp, c, a = .85, k = .55) {
  for (let y = Math.floor(cy - r * k - esp); y <= cy + r * k + esp; y++) for (let x = Math.floor(cx - r - esp); x <= cx + r + esp; x++) {
    const nx = (x + .5 - cx), ny = (y + .5 - cy) / k, d = Math.hypot(nx, ny); if (Math.abs(d - r) < esp) mix(f, x, y, c, a * (1 - Math.abs(d - r) / esp * .6)); }
}
function brilho(f, cx, cy, r, c, a = .6) {
  for (let y = Math.floor(cy - r); y <= cy + r; y++) for (let x = Math.floor(cx - r); x <= cx + r; x++) {
    const k = Math.hypot(x + .5 - cx, y + .5 - cy) / r; if (k < 1) mix(f, x, y, c, a * (1 - k) * (1 - k)); }
}
function linha(f, x0, y0, x1, y1, c, a = 1, g = 1) {
  const n = Math.max(1, Math.ceil(Math.hypot(x1 - x0, y1 - y0) * 2));
  for (let i = 0; i <= n; i++) { const x = x0 + (x1 - x0) * i / n, y = y0 + (y1 - y0) * i / n;
    for (let a2 = 0; a2 < g; a2++) for (let b = 0; b < g; b++) mix(f, x + a2 - (g >> 1), y + b - (g >> 1), c, a); }
}
function zigue(f, x0, y0, x1, y1, c, amp = 2, sem = 1, g = 1) {
  const n = Math.max(2, Math.round(Math.hypot(x1 - x0, y1 - y0) / 4)), L = Math.hypot(x1 - x0, y1 - y0), nx = -(y1 - y0) / L, ny = (x1 - x0) / L;
  let px = x0, py = y0;
  for (let i = 1; i <= n; i++) { const t = i / n, o = i === n ? 0 : ((hash(i, sem) % 100) / 50 - 1) * amp;
    const x = x0 + (x1 - x0) * t + nx * o, y = y0 + (y1 - y0) * t + ny * o; linha(f, px, py, x, y, c, 1, g); px = x; py = y; }
}
function raio(f, x, y0, y1, sem = 1) {
  brilho(f, x, (y0 + y1) / 2, (y1 - y0) * .5, [255, 240, 140], .45);
  zigue(f, x, y0, x, y1, [255, 245, 170], 3, sem, 2); zigue(f, x, y0, x, y1, [255, 255, 255], 3, sem, 1);
  anel(f, x, y1, 5, 1.5, [255, 240, 140], .8);
}
function bola(f, x, y, r, c, c2) { brilho(f, x, y, r * 3, c, .55); elipse(f, x, y, r, r, c); elipse(f, x - r * .25, y - r * .25, r * .5, r * .5, c2); }
function trajeto(f, x0, y0, x1, y1, alt, c = [255, 255, 255], a = .55) {
  for (let i = 1; i < 12; i++) { const t = i / 12; if (i % 2) continue; mix(f, x0 + (x1 - x0) * t, y0 + (y1 - y0) * t - alt * 4 * t * (1 - t), c, a); }
}
function noAr(t, x0, y0, x1, y1, alt) { return [x0 + (x1 - x0) * t, y0 + (y1 - y0) * t - alt * 4 * t * (1 - t)]; }
function poca(f, cx, cy, rx, ry, c, borda) {
  elipse(f, cx, cy, rx, ry, c, .75); contornoElipse(f, cx, cy, rx, ry, borda || c.map(v => Math.min(255, v + 50)));
  for (let i = 0; i < 4; i++) { const x = cx - rx * .6 + (hash(i, cx | 0) % (rx * 1.2 | 1)), y = cy - ry * .4 + (hash(cx | 0, i) % (ry | 1)); mix(f, x, y, [255, 255, 255], .6); }
}
function contornoElipse(f, cx, cy, rx, ry, c) {
  for (let y = Math.floor(cy - ry - 1); y <= cy + ry + 1; y++) for (let x = Math.floor(cx - rx - 1); x <= cx + rx + 1; x++) {
    const d = Math.hypot((x + .5 - cx) / rx, (y + .5 - cy) / ry); if (d <= 1 && d > 1 - 1.2 / Math.min(rx, ry)) mix(f, x, y, c, .8); }
}
function chamas(f, cx, cy, n, esp = 6) {
  for (let i = 0; i < n; i++) { const x = cx + (i - (n - 1) / 2) * esp + (hash(i, cy | 0) % 3) - 1, h = 3 + hash(i, cx | 0) % 3;
    brilho(f, x, cy - 1, 5, [255, 130, 40], .35);
    for (let k = 0; k < h; k++) { mix(f, x, cy - k, k < h - 1 ? [255, 150, 50] : [255, 230, 120]); if (k < h - 2) { mix(f, x - 1, cy - k, [230, 90, 30]); mix(f, x + 1, cy - k, [230, 90, 30]); } } }
}
function velocidade(f, x, y, alt, comp = 14, dir = -1, c = [255, 255, 255]) {
  for (let i = 0; i < 4; i++) { const yy = y - alt * (i + .5) / 4, l = comp * (.6 + .4 * ((i * 7) % 3) / 2); linha(f, x, yy, x + dir * l, yy, c, .45); }
}
function corte(f, cx, cy, r, a0, a1, c = [245, 255, 250]) {
  for (let i = 0; i <= 30; i++) { const a = a0 + (a1 - a0) * i / 30, g = Math.sin(Math.PI * i / 30);
    for (let k = 0; k < 1 + g * 2.2; k++) mix(f, cx + Math.cos(a) * (r - k), cy + Math.sin(a) * (r - k), c, .95 - k * .2); }
}
function garras(f, cx, cy, c = [245, 245, 255]) { for (let i = -1; i <= 1; i++) linha(f, cx - 6 + i * 3, cy - 7, cx + 4 + i * 3, cy + 5, c, .95, 1); }
function estrelas(f, cx, cy) { for (const [dx, dy] of [[-5, 0], [0, -3], [5, 0]]) { const x = cx + dx, y = cy + dy; for (const [a, b] of [[0, 0], [1, 0], [-1, 0], [0, 1], [0, -1]]) mix(f, x + a, y + b, [255, 235, 110]); } }
function dano(f, x, y) { for (const [dx, dy] of [[-4, -2], [3, -4], [5, 2], [-3, 4]]) linha(f, x, y, x + dx, y + dy, [255, 250, 210], .9); brilho(f, x, y, 6, [255, 250, 200], .5); }
function lasca(f, x, y, ang, c = [150, 245, 230]) { const dx = Math.cos(ang), dy = Math.sin(ang); linha(f, x - dx * 5, y - dy * 5, x, y, c, .5); linha(f, x - dx * 2, y - dy * 2, x + dx * 2, y + dy * 2, [235, 255, 250], 1, 1); brilho(f, x, y, 4, c, .4); }
function teia(f, cx, cy, r) {
  for (let i = 0; i < 8; i++) { const a = i * Math.PI / 4; linha(f, cx, cy, cx + Math.cos(a) * r, cy + Math.sin(a) * r * .8, [235, 240, 235], .75); }
  for (const k of [.45, .85]) for (let i = 0; i < 8; i++) { const a0 = i * Math.PI / 4, a1 = a0 + Math.PI / 4;
    linha(f, cx + Math.cos(a0) * r * k, cy + Math.sin(a0) * r * k * .8, cx + Math.cos(a1) * r * k, cy + Math.sin(a1) * r * k * .8, [235, 240, 235], .6); }
}
function vento(f, cx, cy, r, n = 3, c = [230, 245, 255]) { for (let i = 0; i < n; i++) corte(f, cx + i * 6, cy + (i - 1) * 4, r - i, -Math.PI * .35, Math.PI * .35, c); }
function cone(f, x0, y0, comp, abre, c, a = .35, dir = 1) {
  for (let y = Math.floor(y0 - comp * abre); y <= y0 + comp * abre; y++) for (let x = Math.floor(x0); dir > 0 ? x <= x0 + comp : x >= x0 - comp; x += dir) {
    const t = Math.abs(x - x0) / comp; if (Math.abs(y - y0) <= t * comp * abre * .6) mix(f, x, y, c, a * (1 - t * .5)); }
}
function pedra(f, x, y, r, c = [120, 116, 126]) { elipse(f, x, y, r, r * .85, c.map(v => v * .55)); elipse(f, x, y - .5, r - .7, r * .85 - .7, c); mix(f, x - r * .4, y - r * .4, c.map(v => Math.min(255, v + 60))); }
function bolhas(f, cx, cy, c) { for (const [dx, dy] of [[-3, -6], [2, -9], [4, -4]]) { elipse(f, cx + dx, cy + dy, 1.4, 1.4, c, .85); mix(f, cx + dx - .5, cy + dy - .5, [255, 255, 255], .7); } }
function feixe(f, x0, y0, x1, y1, c, larg = 2) { linha(f, x0, y0, x1, y1, c, .45, larg + 2); linha(f, x0, y0, x1, y1, c, .9, larg); linha(f, x0, y0, x1, y1, [255, 255, 255], .7, 1); }
function pena(f, x, y, ang, c = [255, 140, 50]) { const dx = Math.cos(ang), dy = Math.sin(ang); linha(f, x - dx * 6, y - dy * 6, x, y, c, 1); linha(f, x - dx * 4 + dy, y - dy * 4 - dx, x - dx, y - dy, [255, 220, 120], .8); brilho(f, x, y, 4, c, .4); }
function nuvem(f, x, y, s = 1, c = [225, 232, 250], a = .9) { for (const [dx, dy, r] of [[-6, 0, 4], [0, -2, 5], [6, 0, 4], [0, 1, 4]]) elipse(f, x + dx * s, y + dy * s, r * s, r * s * .6, c, a); }


module.exports = { lerPNG, gravar, hash, mix, CHAO, cena, por, sombraChao, elipse, VERM, marca, faixa, anel, brilho, linha, zigue, raio, bola, trajeto, noAr, poca, contornoElipse, chamas, velocidade, corte, garras, estrelas, dano, lasca, teia, vento, cone, pedra, bolhas, feixe, pena, nuvem };

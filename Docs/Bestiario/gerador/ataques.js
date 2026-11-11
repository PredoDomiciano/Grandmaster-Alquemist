// Prévia dos ataques do bestiário 21–100: cada ataque em 3 quadros (aviso → golpe → depois),
// com a jogadora na cena. Usa os desenhos de mobs.js (pasta png) e recorta a jogadora das folhas dela.
const fs = require('fs'), zlib = require('zlib'), path = require('path');
const AQUI = __dirname, SAIDA = path.join(AQUI, '..', 'ataques'); fs.mkdirSync(SAIDA, { recursive: true });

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

// ---------- painel: 3 quadros lado a lado ----------
const SP = n => lerPNG(path.join(AQUI, '..', 'sprites', n + '.png'));
const JOG = lerPNG(path.join(AQUI, 'jog_andar.png')), JOGD = JOG;
function jog(f, x, y, o = {}) { por(f, JOG, x + (o.dano ? (o.direita ? -2 : 2) : 0), y, { flip: !o.direita, ...o, inclina: o.dano ? (o.direita ? -.12 : .12) : 0, tinta: o.tinta || (o.dano ? [255, 60, 50, .45] : null) }); }
const lista = [];
function ataque(id, bicho, tam, bioma, titulo, desc, quadros) {
  const [w, h] = tam === 'g' ? [184, 112] : [116, 74], gy = h - 7;
  const fs_ = quadros.map(q => { const f = cena(w, h, bioma); q(f, gy, w); return f; });
  const gap = 4, P = { w: w * 3 + gap * 2, h, p: new Array((w * 3 + gap * 2) * h).fill([20, 17, 16, 255]) };
  fs_.forEach((f, i) => { for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) P.p[y * P.w + i * (w + gap) + x] = f.p[y * w + x]; });
  const arq = path.join(SAIDA, id + '.png'); gravar(arq, P); lista.push({ arq, bicho, titulo, desc, bioma });
}

// =====================================================================================
// MOBS COMUNS (2 ataques cada)
// =====================================================================================
const golem = SP('21_golem_jade'), lesma = SP('22_lesma_cristal'), louva = SP('31_louva_deus_jade'), vespa = SP('32_vespa_esmeralda');
const salam = SP('41_salamandra_lava'), rato = SP('42_rato_brasa'), carang = SP('51_caranguejo_obsidiana'), chama = SP('52_espirito_chama');
const sapo = SP('61_sapo_venenoso'), aranha = SP('62_aranha_pantano'), afog = SP('71_afogado'), fatuo = SP('72_fogo_fatuo');
const raposa = SP('81_raposa_ilusoria'), pardal = SP('82_pardal_trovao'), grou = SP('91_grou_celeste'), jiang = SP('92_jiangshi');
const JADE = [150, 255, 210], LAVA = [255, 130, 45], TOX = [150, 230, 70], ROXO = [190, 110, 255], AZ = [140, 200, 255];

ataque('21a', 'Golem de Jade', 'p', 'jade', 'Soco Rachador', '1) ergue o punho e marca uma faixa no chão · 2) soca o chão · 3) a rachadura de jade corre pela faixa (sair da faixa evita)', [
  (f, g) => { faixa(f, 44, g - 3, 100, g - 3, 9); por(f, golem, 30, g, { inclina: -.12 }); jog(f, 92, g); },
  (f, g) => { faixa(f, 44, g - 3, 100, g - 3, 9); por(f, golem, 32, g, { inclina: .14, sy: .94 }); anel(f, 50, g - 2, 7, 1.5, JADE); brilho(f, 50, g - 3, 8, JADE, .5); jog(f, 92, g); },
  (f, g) => { por(f, golem, 32, g); zigue(f, 46, g - 3, 98, g - 3, JADE, 2, 3, 2); brilho(f, 72, g - 3, 20, JADE, .25); for (const x of [60, 76, 90]) pedra(f, x, g - 8 - (x % 5), 1.5, [120, 200, 160]); jog(f, 92, g, { dano: 1 }); dano(f, 92, g - 16); },
]);
ataque('21b', 'Golem de Jade', 'p', 'jade', 'Arremesso de Rocha', '1) arranca uma rocha e marca onde vai cair · 2) a rocha voa em arco · 3) cai na marca; dá tempo de sair', [
  (f, g) => { marca(f, 90, g - 2, 9); por(f, golem, 30, g, { inclina: -.1 }); pedra(f, 32, g - 46, 5); jog(f, 90, g); },
  (f, g) => { marca(f, 90, g - 2, 9); por(f, golem, 30, g, { inclina: .1 }); trajeto(f, 34, g - 40, 90, g - 4, 26); const [x, y] = noAr(.55, 34, g - 40, 90, g - 4, 26); pedra(f, x, y, 5); jog(f, 102, g); velocidade(f, 106, g - 8, 20, 8, 1); },
  (f, g) => { por(f, golem, 30, g); anel(f, 90, g - 2, 10, 1.5, [210, 200, 190]); for (const [dx, dy] of [[-8, -6], [7, -8], [0, -12], [10, -2]]) pedra(f, 90 + dx, g - 4 + dy, 1.4); pedra(f, 90, g - 5, 5); jog(f, 106, g); },
]);
ataque('22a', 'Lesma de Cristal', 'p', 'jade', 'Lascas de Cristal', '1) encolhe e os cristais acendem · 2) dispara 3 lascas em leque · 3) as lascas acertam quem estiver no caminho', [
  (f, g) => { por(f, lesma, 34, g, { sy: .8, sx: 1.1 }); brilho(f, 32, g - 12, 10, JADE, .6); jog(f, 92, g); },
  (f, g) => { por(f, lesma, 34, g); for (const [x, y, a] of [[60, g - 16, -.25], [64, g - 10, 0], [60, g - 4, .25]]) lasca(f, x, y, a); jog(f, 92, g); },
  (f, g) => { por(f, lesma, 34, g); for (const [x, y, a] of [[86, g - 22, -.25], [88, g - 12, 0]]) lasca(f, x, y, a); lasca(f, 84, g + 2, .25); jog(f, 92, g, { dano: 1 }); dano(f, 90, g - 14); },
]);
ataque('22b', 'Lesma de Cristal', 'p', 'jade', 'Rastro Grudento', '1) a lesma anda deixando um rastro brilhante · 2) a jogadora pisa no rastro · 3) fica lenta enquanto estiver nele', [
  (f, g) => { poca(f, 30, g - 2, 22, 3, [120, 220, 210]); por(f, lesma, 60, g); jog(f, 98, g); },
  (f, g) => { poca(f, 50, g - 2, 40, 3.5, [120, 220, 210]); por(f, lesma, 96, g); jog(f, 40, g, { direita: 1 }); },
  (f, g) => { poca(f, 50, g - 2, 40, 3.5, [120, 220, 210]); por(f, lesma, 96, g); jog(f, 48, g, { direita: 1, tinta: [120, 220, 210, .35] }); for (const x of [42, 48, 54]) mix(f, x, g - 2, [255, 255, 255]); estrelas(f, 48, g - 40); },
]);
ataque('31a', 'Louva-a-deus de Jade', 'p', 'jade', 'Bote das Foices', '1) fica quase invisível, só os olhos brilham · 2) salta sobre a jogadora · 3) corta em X', [
  (f, g) => { por(f, louva, 30, g, { alfa: .3 }); brilho(f, 34, g - 33, 5, [255, 240, 120], .9); jog(f, 92, g); },
  (f, g) => { por(f, louva, 64, g, { sobe: 14 }); velocidade(f, 50, g - 20, 20, 14); jog(f, 92, g); },
  (f, g) => { por(f, louva, 80, g, { inclina: .1 }); linha(f, 84, g - 26, 100, g - 6, [235, 255, 235], 1, 2); linha(f, 100, g - 26, 84, g - 6, [235, 255, 235], 1, 2); jog(f, 94, g, { dano: 1 }); },
]);
ataque('31b', 'Louva-a-deus de Jade', 'p', 'jade', 'Corte Duplo', '1) de perto, recolhe as foices · 2) primeiro corte · 3) segundo corte, mais forte', [
  (f, g) => { por(f, louva, 60, g, { inclina: -.12 }); jog(f, 88, g); },
  (f, g) => { por(f, louva, 62, g, { inclina: .1 }); corte(f, 78, g - 16, 14, -1.6, .6); jog(f, 88, g, { dano: 1 }); },
  (f, g) => { por(f, louva, 64, g, { inclina: .16 }); corte(f, 80, g - 18, 16, 1.4, -.9, [180, 255, 200]); corte(f, 80, g - 18, 13, 1.4, -.9); jog(f, 92, g, { dano: 1 }); dano(f, 90, g - 18); },
]);
ataque('32a', 'Vespa Esmeralda', 'p', 'jade', 'Mergulho Ferroada', '1) o enxame voa em zigue-zague · 2) uma vespa mergulha · 3) a ferroada deixa veneno leve (dano aos poucos)', [
  (f, g) => { for (const [x, s] of [[24, 18], [42, 26], [58, 16]]) por(f, vespa, x, g - 6, { sobe: s }); zigue(f, 16, g - 30, 70, g - 26, [255, 255, 255], 4, 2); jog(f, 96, g); },
  (f, g) => { for (const [x, s] of [[24, 18], [42, 26]]) por(f, vespa, x, g - 6, { sobe: s }); por(f, vespa, 80, g - 6, { sobe: 14, inclina: .3 }); velocidade(f, 72, g - 24, 8, 16); jog(f, 96, g); },
  (f, g) => { for (const [x, s] of [[24, 18], [42, 26], [70, 22]]) por(f, vespa, x, g - 6, { sobe: s }); jog(f, 96, g, { dano: 1, tinta: [170, 90, 220, .3] }); bolhas(f, 98, g - 30, [190, 110, 255]); },
]);
ataque('32b', 'Vespa Esmeralda', 'p', 'jade', 'Roda do Enxame', '1) as vespas cercam a jogadora girando · 2) uma sai da roda · 3) e pica; a roda continua até a jogadora sair', [
  (f, g) => { anel(f, 60, g - 14, 30, .8, [255, 255, 255], .35); for (const a of [0, 1.6, 3.2, 4.7]) por(f, vespa, 60 + Math.cos(a) * 30, g - 14 + Math.sin(a) * 14 + 10, { sobe: 8 }); jog(f, 60, g); },
  (f, g) => { anel(f, 60, g - 14, 30, .8, [255, 255, 255], .35); for (const a of [1.6, 3.2, 4.7]) por(f, vespa, 60 + Math.cos(a) * 30, g - 14 + Math.sin(a) * 14 + 10, { sobe: 8 }); por(f, vespa, 76, g - 4, { sobe: 10 }); velocidade(f, 84, g - 18, 6, 10, 1); jog(f, 60, g); },
  (f, g) => { anel(f, 60, g - 14, 30, .8, [255, 255, 255], .35); for (const a of [0, 1.6, 3.2, 4.7]) por(f, vespa, 60 + Math.cos(a) * 30, g - 14 + Math.sin(a) * 14 + 10, { sobe: 8 }); jog(f, 60, g, { dano: 1 }); dano(f, 62, g - 16); },
]);
ataque('41a', 'Salamandra de Lava', 'p', 'obs', 'Bola de Fogo', '1) abre a boca e a garganta acende · 2) cospe a bola de fogo · 3) onde cai, o chão fica em brasa por uns segundos', [
  (f, g) => { por(f, salam, 30, g, { inclina: -.1 }); brilho(f, 48, g - 12, 8, LAVA, .8); jog(f, 92, g); },
  (f, g) => { por(f, salam, 30, g); bola(f, 70, g - 12, 3.5, LAVA, [255, 230, 140]); velocidade(f, 64, g - 9, 6, 14); jog(f, 92, g); },
  (f, g) => { por(f, salam, 30, g); elipse(f, 88, g - 2, 14, 4, [200, 70, 30], .6); chamas(f, 88, g - 1, 4, 6); jog(f, 102, g, { dano: 1 }); },
]);
ataque('41b', 'Salamandra de Lava', 'p', 'obs', 'Rastro de Brasa', '1) dispara correndo · 2) deixa um rastro de brasa atrás · 3) o rastro queima quem passar', [
  (f, g) => { por(f, salam, 30, g); velocidade(f, 12, g - 8, 8, 10); jog(f, 96, g); },
  (f, g) => { elipse(f, 30, g - 2, 26, 3, [200, 70, 30], .6); chamas(f, 30, g - 1, 6, 8); por(f, salam, 70, g); velocidade(f, 52, g - 8, 8, 10); jog(f, 100, g); },
  (f, g) => { elipse(f, 46, g - 2, 40, 3, [200, 70, 30], .6); chamas(f, 46, g - 1, 9, 9); por(f, salam, 100, g); jog(f, 40, g, { dano: 1, direita: 1 }); },
]);
ataque('42a', 'Rato de Brasa', 'p', 'obs', 'Mordida Veloz', '1) o bando corre rápido em fila · 2) um salta · 3) morde e volta para o bando', [
  (f, g) => { for (const x of [14, 34, 54]) { por(f, rato, x, g); velocidade(f, x - 10, g - 4, 6, 6); } jog(f, 96, g); },
  (f, g) => { for (const x of [24, 44]) por(f, rato, x, g); por(f, rato, 78, g, { sobe: 10 }); velocidade(f, 68, g - 14, 6, 10); jog(f, 96, g); },
  (f, g) => { for (const x of [24, 44]) por(f, rato, x, g); por(f, rato, 86, g); jog(f, 98, g, { dano: 1 }); dano(f, 94, g - 10); },
]);
ataque('42b', 'Rato de Brasa', 'p', 'obs', 'Estouro de Faíscas', '1) ao morrer, pisca e marca o chão em volta · 2) estoura em faíscas · 3) brasa no chão por um instante', [
  (f, g) => { marca(f, 58, g - 2, 16); por(f, rato, 58, g, { tinta: [255, 255, 255, .5], sy: .85 }); jog(f, 96, g); },
  (f, g) => { brilho(f, 58, g - 6, 18, LAVA, .7); anel(f, 58, g - 2, 15, 2, LAVA); for (let i = 0; i < 10; i++) { const a = i * .63; mix(f, 58 + Math.cos(a) * 12, g - 6 + Math.sin(a) * 7, [255, 230, 120]); } jog(f, 96, g); },
  (f, g) => { elipse(f, 58, g - 2, 14, 4, [190, 60, 25], .5); chamas(f, 58, g - 1, 3, 7); jog(f, 96, g); },
]);
ataque('51a', 'Caranguejo de Obsidiana', 'p', 'obs', 'Pinça Esmagadora', '1) anda de lado até perto · 2) ergue a pinça e marca o chão à frente · 3) esmaga', [
  (f, g) => { por(f, carang, 34, g); velocidade(f, 16, g - 8, 10, 8); jog(f, 92, g); },
  (f, g) => { marca(f, 84, g - 2, 11); por(f, carang, 62, g, { sy: 1.12, inclina: -.1 }); jog(f, 88, g); },
  (f, g) => { por(f, carang, 64, g, { inclina: .12 }); anel(f, 84, g - 2, 11, 1.5, [200, 180, 230]); jog(f, 90, g, { dano: 1 }); dano(f, 86, g - 8); },
]);
ataque('51b', 'Caranguejo de Obsidiana', 'p', 'obs', 'Carapaça', '1) a jogadora bate de frente · 2) a carapaça segura o golpe (não leva dano) · 3) batendo de lado ou por trás, ele leva dano', [
  (f, g) => { por(f, carang, 46, g); jog(f, 80, g); corte(f, 70, g - 18, 10, -2.2, -.6); },
  (f, g) => { por(f, carang, 46, g, { tinta: [210, 190, 255, .3] }); brilho(f, 60, g - 12, 10, [210, 190, 255], .7); estrelas(f, 62, g - 18); jog(f, 86, g); velocidade(f, 92, g - 8, 14, 6, 1); },
  (f, g) => { por(f, carang, 60, g, { tinta: [255, 255, 255, .25] }); jog(f, 24, g, { direita: 1 }); corte(f, 36, g - 18, 10, -1, .9); dano(f, 46, g - 12); },
]);
ataque('52a', 'Espírito de Chama', 'p', 'obs', 'Toque Ardente', '1) os espíritos flutuam atrás da jogadora · 2) encostam · 3) a jogadora pega fogo por um instante', [
  (f, g) => { for (const x of [26, 50]) { por(f, chama, x, g); brilho(f, x - 8, g - 8, 6, LAVA, .3); } jog(f, 96, g); },
  (f, g) => { por(f, chama, 40, g); por(f, chama, 82, g); jog(f, 96, g); },
  (f, g) => { por(f, chama, 40, g); por(f, chama, 78, g); jog(f, 98, g, { dano: 1 }); chamas(f, 98, g - 12, 3, 4); },
]);
ataque('52b', 'Espírito de Chama', 'p', 'obs', 'Explosão de Chama', '1) incha e marca um círculo · 2) explode num anel de fogo · 3) sobra brasa', [
  (f, g) => { marca(f, 60, g - 2, 20); por(f, chama, 60, g, { sx: 1.3, sy: 1.3 }); jog(f, 92, g); },
  (f, g) => { brilho(f, 60, g - 10, 24, LAVA, .7); anel(f, 60, g - 2, 18, 3, LAVA); chamas(f, 60, g - 1, 5, 8); jog(f, 92, g); },
  (f, g) => { elipse(f, 60, g - 2, 18, 5, [180, 60, 25], .4); chamas(f, 60, g - 1, 3, 10); jog(f, 92, g); },
]);
ataque('61a', 'Sapo Venenoso', 'p', 'pan', 'Língua Chicote', '1) mira e marca uma linha fina · 2) a língua estica pela linha · 3) puxa a jogadora para perto', [
  (f, g) => { faixa(f, 46, g - 9, 100, g - 9, 4); por(f, sapo, 30, g); jog(f, 96, g); },
  (f, g) => { por(f, sapo, 30, g); linha(f, 44, g - 10, 92, g - 12, [220, 110, 130], 1, 2); elipse(f, 92, g - 12, 2, 2, [240, 140, 160]); jog(f, 96, g, { dano: 1 }); },
  (f, g) => { por(f, sapo, 30, g); linha(f, 44, g - 10, 60, g - 12, [220, 110, 130], 1, 2); jog(f, 66, g, { dano: 1 }); velocidade(f, 76, g - 16, 14, 14, 1); },
]);
ataque('61b', 'Sapo Venenoso', 'p', 'pan', 'Cusparada Tóxica', '1) estufa a garganta e marca o chão · 2) cospe em arco · 3) vira uma poça tóxica que fica por alguns segundos', [
  (f, g) => { marca(f, 88, g - 2, 12, 5, TOX); por(f, sapo, 30, g, { sx: 1.08, sy: 1.08 }); jog(f, 88, g); },
  (f, g) => { marca(f, 88, g - 2, 12, 5, TOX); por(f, sapo, 30, g); trajeto(f, 42, g - 14, 88, g - 3, 20, TOX); const [x, y] = noAr(.6, 42, g - 14, 88, g - 3, 20); bola(f, x, y, 3, TOX, [220, 255, 160]); jog(f, 104, g); },
  (f, g) => { poca(f, 88, g - 2, 13, 4, [110, 190, 50]); bolhas(f, 88, g - 2, TOX); por(f, sapo, 30, g); jog(f, 106, g); },
]);
ataque('62a', 'Aranha do Pântano', 'p', 'pan', 'Teia', '1) ergue o corpo e mira · 2) atira a teia · 3) a jogadora fica presa um instante (sacudir para soltar)', [
  (f, g) => { por(f, aranha, 30, g, { inclina: -.15 }); jog(f, 92, g); },
  (f, g) => { por(f, aranha, 30, g); teia(f, 70, g - 14, 7); velocidade(f, 62, g - 10, 8, 14); jog(f, 92, g); },
  (f, g) => { por(f, aranha, 30, g); jog(f, 92, g, { tinta: [230, 235, 230, .35] }); teia(f, 92, g - 16, 12); },
]);
ataque('62b', 'Aranha do Pântano', 'p', 'pan', 'Salto Venenoso', '1) agacha · 2) salta em arco · 3) morde e envenena', [
  (f, g) => { por(f, aranha, 30, g, { sy: .8, sx: 1.1 }); trajeto(f, 34, g - 6, 86, g - 6, 18); jog(f, 92, g); },
  (f, g) => { const [x, y] = noAr(.5, 34, g, 84, g, 20); por(f, aranha, x, g, { sobe: g - y }); jog(f, 92, g); },
  (f, g) => { por(f, aranha, 80, g); jog(f, 96, g, { dano: 1, tinta: [150, 230, 70, .3] }); bolhas(f, 98, g - 30, TOX); },
]);
ataque('71a', 'Afogado do Pântano', 'p', 'pan', 'Mão da Lama', '1) afunda na lama · 2) bolhas e uma marca surgem sob a jogadora · 3) sai de baixo e agarra (prende um instante)', [
  (f, g) => { elipse(f, 30, g - 2, 16, 4, [60, 70, 44], .9); por(f, afog, 30, g, { afunda: .45 }); jog(f, 92, g); },
  (f, g) => { elipse(f, 30, g - 2, 12, 3, [60, 70, 44], .6); marca(f, 90, g - 2, 11, 5, [120, 170, 90]); bolhas(f, 90, g - 2, [140, 180, 120]); jog(f, 90, g); },
  (f, g) => { elipse(f, 84, g - 2, 16, 4, [60, 70, 44], .9); por(f, afog, 78, g, { afunda: .35 }); jog(f, 94, g, { dano: 1, tinta: [100, 140, 110, .35] }); },
]);
ataque('71b', 'Afogado do Pântano', 'p', 'pan', 'Unhas da Lama', '1) de perto, recolhe o braço · 2) arranha · 3) a lama gruda e deixa lenta', [
  (f, g) => { por(f, afog, 66, g, { inclina: -.12 }); jog(f, 92, g); },
  (f, g) => { por(f, afog, 68, g, { inclina: .1 }); garras(f, 90, g - 18, [200, 255, 220]); jog(f, 94, g, { dano: 1 }); },
  (f, g) => { por(f, afog, 66, g); jog(f, 96, g, { tinta: [80, 100, 60, .4] }); for (const x of [92, 96, 100]) mix(f, x, g - 3, [90, 110, 60]); },
]);
ataque('72a', 'Fogo-fátuo', 'p', 'pan', 'Piscar', '1) fogo-fátuo parado · 2) some num brilho · 3) reaparece colado na jogadora', [
  (f, g) => { por(f, fatuo, 30, g, { sobe: 8 }); jog(f, 92, g); },
  (f, g) => { por(f, fatuo, 30, g, { sobe: 8, alfa: .2 }); brilho(f, 30, g - 18, 10, [140, 255, 210], .7); brilho(f, 78, g - 18, 6, [140, 255, 210], .5); jog(f, 92, g); },
  (f, g) => { por(f, fatuo, 78, g, { sobe: 8 }); jog(f, 92, g); },
]);
ataque('72b', 'Fogo-fátuo', 'p', 'pan', 'Dreno de Qi', '1) encosta perto · 2) liga um fio de luz na jogadora · 3) suga o Qi de uso e fica mais forte', [
  (f, g) => { por(f, fatuo, 60, g, { sobe: 8 }); jog(f, 92, g); },
  (f, g) => { por(f, fatuo, 60, g, { sobe: 8 }); feixe(f, 64, g - 18, 90, g - 18, [120, 190, 255], 1); jog(f, 92, g, { tinta: [120, 190, 255, .25] }); },
  (f, g) => { por(f, fatuo, 60, g, { sobe: 8, sx: 1.25, sy: 1.25 }); brilho(f, 60, g - 20, 14, [120, 190, 255], .6); for (const x of [70, 78, 86]) mix(f, x, g - 18 + (x % 3), [180, 220, 255]); jog(f, 92, g, { tinta: [150, 150, 170, .3] }); },
]);
ataque('81a', 'Raposa Ilusória', 'p', 'ceu', 'Ilusões', '1) a raposa para · 2) cria 2 cópias falsas · 3) só a de olho brilhante é real; acertar a falsa a desfaz em fumaça', [
  (f, g) => { por(f, raposa, 34, g); jog(f, 96, g); },
  (f, g) => { por(f, raposa, 22, g - 10, { alfa: .55 }); por(f, raposa, 46, g + 0, { alfa: .55 }); por(f, raposa, 34, g - 20); brilho(f, 46, g - 37, 5, ROXO, .9); jog(f, 96, g); },
  (f, g) => { por(f, raposa, 34, g - 20); brilho(f, 46, g - 37, 5, ROXO, .9); brilho(f, 60, g - 8, 10, [200, 190, 230], .7); por(f, raposa, 22, g - 10, { alfa: .55 }); jog(f, 76, g); corte(f, 66, g - 14, 10, -2.4, -.6); },
]);
ataque('81b', 'Raposa Ilusória', 'p', 'ceu', 'Fogo-de-Raposa', '1) três chamas roxas giram em volta dela · 2) lança uma por uma · 3) a última persegue a jogadora', [
  (f, g) => { por(f, raposa, 34, g); for (const a of [0, 2.1, 4.2]) bola(f, 34 + Math.cos(a) * 18, g - 14 + Math.sin(a) * 9, 2.5, ROXO, [240, 220, 255]); jog(f, 96, g); },
  (f, g) => { por(f, raposa, 34, g); for (const a of [2.1, 4.2]) bola(f, 34 + Math.cos(a) * 18, g - 14 + Math.sin(a) * 9, 2.5, ROXO, [240, 220, 255]); bola(f, 72, g - 14, 2.5, ROXO, [240, 220, 255]); velocidade(f, 68, g - 12, 4, 10); jog(f, 96, g); },
  (f, g) => { por(f, raposa, 34, g); trajeto(f, 50, g - 30, 92, g - 16, -6, ROXO); bola(f, 90, g - 16, 2.5, ROXO, [240, 220, 255]); jog(f, 96, g, { dano: 1 }); },
]);
ataque('82a', 'Pardal do Trovão', 'p', 'ceu', 'Mergulho do Raio', '1) voa alto e marca o chão · 2) mergulha · 3) um raio cai na marca', [
  (f, g) => { marca(f, 88, g - 2, 9, 4.5, [255, 230, 110]); por(f, pardal, 40, g - 10, { sobe: 22 }); jog(f, 88, g); },
  (f, g) => { marca(f, 88, g - 2, 9, 4.5, [255, 230, 110]); por(f, pardal, 76, g - 6, { sobe: 10, inclina: .3 }); velocidade(f, 68, g - 22, 6, 14); jog(f, 100, g); },
  (f, g) => { raio(f, 88, 4, g - 2, 5); por(f, pardal, 66, g - 10, { sobe: 20 }); jog(f, 102, g); },
]);
ataque('82b', 'Pardal do Trovão', 'p', 'ceu', 'Corrente de Faíscas', '1) dois pardais pousam um de cada lado · 2) liga uma corrente elétrica entre eles · 3) quem cruzar a corrente leva choque', [
  (f, g) => { por(f, pardal, 20, g); por(f, pardal, 96, g - 30); jog(f, 60, g - 4); },
  (f, g) => { por(f, pardal, 20, g); por(f, pardal, 96, g - 30); zigue(f, 26, g - 10, 92, g - 40, [255, 240, 140], 2, 7, 1); jog(f, 76, g); },
  (f, g) => { por(f, pardal, 20, g); por(f, pardal, 96, g - 30); zigue(f, 26, g - 10, 92, g - 40, [255, 240, 140], 2, 8, 1); jog(f, 62, g - 6, { dano: 1, tinta: [255, 240, 140, .4] }); dano(f, 60, g - 26); },
]);
ataque('91a', 'Grou Celeste', 'p', 'ceu', 'Penas-Lâmina', '1) levanta voo e plana · 2) solta um leque de penas · 3) as penas cravam no chão', [
  (f, g) => { por(f, grou, 30, g - 8, { sobe: 16 }); jog(f, 92, g); },
  (f, g) => { por(f, grou, 30, g - 8, { sobe: 16 }); for (let i = 0; i < 5; i++) pena(f, 60 + i * 2, g - 34 + i * 8, .2 + i * .1, [230, 235, 255]); jog(f, 92, g); },
  (f, g) => { por(f, grou, 30, g - 8, { sobe: 16 }); for (let i = 0; i < 5; i++) pena(f, 84 + i * 3, g - 2 - (i % 2) * 3, 1.2, [230, 235, 255]); jog(f, 96, g, { dano: 1 }); },
]);
ataque('91b', 'Grou Celeste', 'p', 'ceu', 'Rajada de Asas', '1) abre as asas · 2) bate e solta uma rajada · 3) empurra a jogadora para longe', [
  (f, g) => { por(f, grou, 30, g, { sx: 1.12 }); jog(f, 80, g); },
  (f, g) => { por(f, grou, 30, g, { inclina: .08 }); vento(f, 52, g - 18, 12); jog(f, 80, g); },
  (f, g) => { por(f, grou, 30, g); vento(f, 70, g - 18, 10); jog(f, 102, g, { dano: 1 }); velocidade(f, 92, g - 8, 20, 14); },
]);
ataque('92a', 'Jiangshi', 'p', 'ceu', 'Saltos em Linha', '1) marca uma linha reta · 2) pula pela linha, pulo atrás de pulo · 3) cai em cima de quem ficar na linha', [
  (f, g) => { faixa(f, 30, g - 3, 104, g - 3, 9); por(f, jiang, 26, g); jog(f, 96, g); },
  (f, g) => { faixa(f, 30, g - 3, 104, g - 3, 9); por(f, jiang, 60, g, { sobe: 12 }); for (const x of [26, 43]) anel(f, x, g - 2, 5, 1, [220, 220, 220], .4); jog(f, 96, g); },
  (f, g) => { por(f, jiang, 88, g); anel(f, 88, g - 2, 8, 1.4, [220, 220, 220]); jog(f, 100, g, { dano: 1 }); },
]);
ataque('92b', 'Jiangshi', 'p', 'ceu', 'Talismã', '1) a jogadora acerta o rosto · 2) o talismã voa · 3) ele trava parado (a hora de bater) até colar o talismã de novo', [
  (f, g) => { por(f, jiang, 50, g); jog(f, 80, g); corte(f, 70, g - 26, 8, -2.2, -.8); },
  (f, g) => { por(f, jiang, 50, g); elipse(f, 62, g - 44, 2, 3.5, [240, 212, 92]); linha(f, 62, g - 46, 62, g - 42, [200, 40, 40]); velocidade(f, 58, g - 44, 4, 6); jog(f, 80, g); },
  (f, g) => { por(f, jiang, 50, g, { tinta: [150, 170, 210, .35] }); estrelas(f, 50, g - 42); elipse(f, 70, g - 2, 2, 3, [240, 212, 92]); jog(f, 76, g); corte(f, 66, g - 20, 9, -1.4, .6); },
]);

// =====================================================================================
// CHEFES (10 em 10) E GUARDIÕES (20 em 20) — 4 ataques cada, como o pangolim e o escorpião:
// golpe de perto, dois especiais com aviso e um a mais abaixo de 50% da vida.
// =====================================================================================
const tigre = SP('30_tigre_branco'), taotie = SP('50_taotie'), centop = SP('70_centopeia'), qilin = SP('90_qilin_trovao');
const tartaruga = SP('40_tartaruga_negra'), fenix = SP('60_passaro_vermelhao'), hidra = SP('80_serpente_nove_cabecas'), dragao = SP('100_dragao_azul');
const PX = 150;

ataque('30a', 'Tigre Branco (andar 30)', 'g', 'jade', 'Garrada Dupla (perto)', '1) de perto, recua o corpo · 2) primeira garrada · 3) segunda garrada', [
  (f, g) => { por(f, tigre, 100, g, { inclina: -.1 }); jog(f, PX, g); },
  (f, g) => { por(f, tigre, 104, g, { inclina: .08 }); garras(f, 146, g - 20); jog(f, PX, g, { dano: 1 }); },
  (f, g) => { por(f, tigre, 106, g, { inclina: .14 }); garras(f, 150, g - 16); garras(f, 144, g - 22, [200, 230, 255]); jog(f, PX + 4, g, { dano: 1 }); dano(f, 150, g - 18); },
]);
ataque('30b', 'Tigre Branco (andar 30)', 'g', 'jade', 'Rugido do Tigre', '1) ergue a cabeça e marca um cone à frente · 2) ruge · 3) quem estava no cone fica tonto 1 s', [
  (f, g) => { cone(f, 90, g - 12, 80, .6, VERM, .25); por(f, tigre, 56, g, { inclina: -.08 }); jog(f, PX, g); },
  (f, g) => { por(f, tigre, 56, g); for (const r of [14, 26, 38, 50]) corte(f, 84, g - 14, r, -.6, .6, [240, 248, 255]); jog(f, PX, g); },
  (f, g) => { por(f, tigre, 56, g); jog(f, PX, g, { tinta: [200, 200, 255, .25] }); estrelas(f, PX, g - 40); },
]);
ataque('30c', 'Tigre Branco (andar 30)', 'g', 'jade', 'Salto do Tigre', '1) agacha e marca onde vai cair · 2) salta alto · 3) cai com as garras; sair da marca evita', [
  (f, g) => { marca(f, 140, g - 3, 18); por(f, tigre, 56, g, { sy: .86, sx: 1.04 }); jog(f, 140, g); },
  (f, g) => { marca(f, 140, g - 3, 18); por(f, tigre, 104, g, { sobe: 34 }); velocidade(f, 76, g - 50, 16, 20); jog(f, 168, g); },
  (f, g) => { por(f, tigre, 140, g); anel(f, 140, g - 3, 22, 2, [230, 240, 255]); garras(f, 158, g - 8); jog(f, 172, g); },
]);
ataque('30d', 'Tigre Branco (andar 30)', 'g', 'jade', 'Fúria: Investida do Vento Branco (abaixo de 50%)', '1) o pelo brilha azul e marca 3 linhas · 2) atravessa a arena 3 vezes seguidas · 3) deixa lâminas de vento no rastro', [
  (f, g) => { for (const y of [g - 50, g - 30, g - 10]) faixa(f, 10, y, 176, y, 8); por(f, tigre, 50, g - 10, { tinta: [150, 210, 255, .3] }); brilho(f, 50, g - 30, 30, AZ, .35); jog(f, PX, g - 20); },
  (f, g) => { faixa(f, 10, g - 10, 176, g - 10, 8); por(f, tigre, 110, g - 30, { tinta: [150, 210, 255, .3] }); velocidade(f, 76, g - 36, 26, 40); jog(f, PX, g - 4); },
  (f, g) => { for (const [x, y] of [[40, g - 50], [90, g - 30], [130, g - 10]]) vento(f, x, y, 9, 2); por(f, tigre, 30, g - 10, { flip: 1, tinta: [150, 210, 255, .3] }); jog(f, PX, g - 26, { dano: 1 }); },
]);

ataque('50a', 'Taotie (andar 50)', 'g', 'obs', 'Mordida (perto)', '1) de perto, abre a bocarra · 2) avança e morde · 3) a mordida joga a jogadora para trás', [
  (f, g) => { por(f, taotie, 90, g, { inclina: -.08 }); brilho(f, 108, g - 24, 10, LAVA, .5); jog(f, PX, g); },
  (f, g) => { por(f, taotie, 104, g, { inclina: .12 }); jog(f, PX, g, { dano: 1 }); dano(f, 142, g - 16); },
  (f, g) => { por(f, taotie, 98, g); jog(f, 168, g, { dano: 1 }); velocidade(f, 160, g - 10, 20, 16); },
]);
ataque('50b', 'Taotie (andar 50)', 'g', 'obs', 'Inspirar Devorador', '1) enche o peito · 2) inspira e puxa tudo na frente para a boca · 3) a jogadora é arrastada até ela (correr para trás resiste)', [
  (f, g) => { por(f, taotie, 56, g, { sx: 1.05, sy: 1.05 }); jog(f, PX, g); },
  (f, g) => { por(f, taotie, 56, g); for (let i = 0; i < 6; i++) { const y = g - 40 + i * 7; linha(f, 170, y, 100, g - 20, [255, 255, 255], .3); } cone(f, 92, g - 20, 84, .55, [255, 255, 255], .12); jog(f, 130, g); velocidade(f, 140, g - 10, 20, 10, 1); },
  (f, g) => { por(f, taotie, 56, g); for (let i = 0; i < 4; i++) linha(f, 150, g - 34 + i * 8, 100, g - 20, [255, 255, 255], .3); jog(f, 104, g, { dano: 1 }); },
]);
ataque('50c', 'Taotie (andar 50)', 'g', 'obs', 'Cuspe de Lava', '1) três marcas no chão · 2) cospe três bolas de lava em arco · 3) as marcas viram poças de lava por alguns segundos', [
  (f, g) => { for (const [x, y] of [[110, g - 30], [140, g - 6], [160, g - 36]]) marca(f, x, y, 10); por(f, taotie, 50, g); jog(f, 138, g - 18); },
  (f, g) => { for (const [x, y] of [[110, g - 30], [140, g - 6], [160, g - 36]]) { marca(f, x, y, 10); trajeto(f, 68, g - 24, x, y, 22, LAVA); } por(f, taotie, 50, g); const [x, y] = noAr(.6, 68, g - 24, 140, g - 6, 22); bola(f, x, y, 3.5, LAVA, [255, 230, 140]); jog(f, 128, g - 18); },
  (f, g) => { for (const [x, y] of [[110, g - 30], [140, g - 6], [160, g - 36]]) { poca(f, x, y, 10, 4, [220, 90, 30], [255, 200, 90]); chamas(f, x, y, 2, 6); } por(f, taotie, 50, g); jog(f, 128, g - 18); },
]);
ataque('50d', 'Taotie (andar 50)', 'g', 'obs', 'Fúria: Fome Insaciável (abaixo de 50%)', '1) devora as rochas da arena · 2) cresce e esquenta · 3) solta um anel de lava em volta (afastar-se a tempo)', [
  (f, g) => { por(f, taotie, 60, g); for (const [x, y] of [[120, g - 40], [150, g - 20], [100, g - 54]]) { pedra(f, x, y, 4); linha(f, x - 4, y, 90, g - 22, [255, 255, 255], .25); } jog(f, PX + 10, g); },
  (f, g) => { brilho(f, 62, g - 24, 40, LAVA, .35); por(f, taotie, 64, g, { sx: 1.12, sy: 1.12, tinta: [255, 120, 50, .15] }); marca(f, 64, g - 8, 58, 16); jog(f, PX + 10, g); },
  (f, g) => { por(f, taotie, 64, g, { sx: 1.12, sy: 1.12 }); anel(f, 64, g - 8, 56, 3, LAVA, .85, .3); for (let i = 0; i < 8; i++) chamas(f, 64 + Math.cos(i * .8) * 54, g - 6 + Math.sin(i * .8) * 15, 1); jog(f, 168, g); },
]);

ataque('70a', 'Centopeia Gigante (andar 70)', 'g', 'pan', 'Mandíbulas (perto)', '1) ergue a cabeça · 2) fecha as mandíbulas · 3) a mordida envenena', [
  (f, g) => { por(f, centop, 96, g, { inclina: -.1 }); jog(f, PX, g); },
  (f, g) => { por(f, centop, 104, g, { inclina: .1 }); corte(f, 138, g - 12, 7, -1.5, 1.5, [240, 210, 140]); jog(f, PX, g, { dano: 1 }); },
  (f, g) => { por(f, centop, 100, g); jog(f, PX + 4, g, { dano: 1, tinta: [150, 230, 70, .3] }); bolhas(f, PX + 6, g - 30, TOX); },
]);
ataque('70b', 'Centopeia Gigante (andar 70)', 'g', 'pan', 'Corrida em Curva', '1) marca um caminho em S · 2) corre por ele · 3) deixa um rastro de veneno no chão', [
  (f, g) => { for (let i = 0; i < 20; i++) { const t = i / 19; marca(f, 20 + t * 150, g - 40 + Math.sin(t * 6.3) * 22, 4, 2.4); } por(f, centop, 40, g - 40 + 22); jog(f, PX, g - 6); },
  (f, g) => { for (let i = 0; i < 10; i++) { const t = i / 19; elipse(f, 20 + t * 150, g - 40 + Math.sin(t * 6.3) * 22, 6, 3, [110, 190, 50], .5); } por(f, centop, 100, g - 40 + Math.sin(.5 * 6.3) * 22 + 10); velocidade(f, 66, g - 40, 10, 18); jog(f, PX, g - 6); },
  (f, g) => { for (let i = 0; i < 20; i++) { const t = i / 19; elipse(f, 20 + t * 150, g - 40 + Math.sin(t * 6.3) * 22, 6, 3, [110, 190, 50], .55); } bolhas(f, 60, g - 30, TOX); jog(f, PX, g - 6); },
]);
ataque('70c', 'Centopeia Gigante (andar 70)', 'g', 'pan', 'Mergulho na Terra', '1) cava e some · 2) o chão racha sob a jogadora · 3) sai de baixo dela; sair da marca evita', [
  (f, g) => { elipse(f, 50, g - 2, 34, 5, [70, 60, 40], .8); por(f, centop, 50, g, { afunda: .6 }); jog(f, PX, g); },
  (f, g) => { marca(f, 148, g - 3, 18, 8, [200, 160, 90]); zigue(f, 134, g - 3, 162, g - 4, [40, 30, 20], 2, 4); jog(f, 148, g); },
  (f, g) => { elipse(f, 148, g - 3, 22, 6, [70, 60, 40], .8); for (const [dx, dy] of [[-16, -8], [14, -10], [-6, -14], [20, -3]]) pedra(f, 148 + dx, g - 3 + dy, 1.6, [110, 95, 70]); por(f, centop, 148, g - 1, { afunda: .25, inclina: -.25 }); jog(f, 104, g); velocidade(f, 112, g - 10, 18, 10, 1); },
]);
ataque('70d', 'Centopeia Gigante (andar 70)', 'g', 'pan', 'Fúria: Anel que Aperta (abaixo de 50%)', '1) corre em volta da jogadora · 2) fecha um anel com o corpo · 3) aperta; pular para fora antes de fechar', [
  (f, g) => { anel(f, 110, g - 24, 46, 1, VERM, .5); for (let i = 0; i < 9; i++) { const a = -1.2 + i * .45; elipse(f, 110 + Math.cos(a) * 46, g - 24 + Math.sin(a) * 25, 4.5, 4, i % 2 ? [150, 60, 36] : [120, 40, 30]); } jog(f, 110, g - 6); },
  (f, g) => { for (let i = 0; i < 18; i++) { const a = i * .35; elipse(f, 110 + Math.cos(a) * 40, g - 24 + Math.sin(a) * 22, 4.5, 4, i % 2 ? [150, 60, 36] : [120, 40, 30]); } elipse(f, 150, g - 24, 6, 5, [185, 52, 32]); jog(f, 110, g - 6); },
  (f, g) => { for (let i = 0; i < 16; i++) { const a = i * .4; elipse(f, 110 + Math.cos(a) * 24, g - 24 + Math.sin(a) * 13, 4.5, 4, i % 2 ? [150, 60, 36] : [120, 40, 30]); } jog(f, 110, g - 6, { dano: 1 }); dano(f, 110, g - 26); },
]);

ataque('90a', 'Qilin do Trovão (andar 90)', 'g', 'ceu', 'Coice de Casco (perto)', '1) de perto, ergue as patas · 2) dá o coice com faísca · 3) joga a jogadora longe', [
  (f, g) => { por(f, qilin, 100, g, { inclina: -.12 }); jog(f, PX, g); },
  (f, g) => { por(f, qilin, 104, g, { inclina: .1 }); anel(f, 138, g - 14, 7, 1.5, [255, 240, 140]); raio(f, 140, g - 26, g - 8, 3); jog(f, PX, g, { dano: 1 }); },
  (f, g) => { por(f, qilin, 100, g); jog(f, 172, g, { dano: 1 }); velocidade(f, 164, g - 10, 20, 18); },
]);
ataque('90b', 'Qilin do Trovão (andar 90)', 'g', 'ceu', 'Galope nas Nuvens', '1) sobe numa nuvem e marca uma linha · 2) galopa pelo ar por cima dela · 3) raios caem ao longo da linha', [
  (f, g) => { faixa(f, 20, g - 10, 176, g - 10, 10, [255, 230, 110]); nuvem(f, 40, g - 4, 1.4); por(f, qilin, 40, g - 6, { sobe: 16 }); jog(f, PX, g); },
  (f, g) => { faixa(f, 20, g - 10, 176, g - 10, 10, [255, 230, 110]); nuvem(f, 110, g - 4, 1.4); por(f, qilin, 110, g - 6, { sobe: 22 }); velocidade(f, 76, g - 50, 18, 26); jog(f, PX, g - 30); },
  (f, g) => { for (const x of [40, 80, 120, 160]) raio(f, x, 6, g - 10, x); jog(f, PX, g - 34); },
]);
ataque('90c', 'Qilin do Trovão (andar 90)', 'g', 'ceu', 'Chifre do Trovão', '1) o chifre acende e marca 3 pontos · 2) os raios descem · 3) o chão fica chamuscado', [
  (f, g) => { brilho(f, 92, g - 54, 10, [255, 240, 120], .9); for (const [x, y] of [[120, g - 30], [150, g - 8], [164, g - 40]]) marca(f, x, y, 9, 5, [255, 230, 110]); por(f, qilin, 66, g); jog(f, 150, g - 8); },
  (f, g) => { for (const [x, y] of [[120, g - 30], [150, g - 8], [164, g - 40]]) raio(f, x, 4, y, x); por(f, qilin, 66, g); jog(f, 140, g - 22); },
  (f, g) => { for (const [x, y] of [[120, g - 30], [150, g - 8], [164, g - 40]]) elipse(f, x, y, 8, 4, [20, 20, 30], .5); por(f, qilin, 66, g); jog(f, 140, g - 22); },
]);
ataque('90d', 'Qilin do Trovão (andar 90)', 'g', 'ceu', 'Fúria: Tempestade (abaixo de 50%)', '1) o céu da arena escurece · 2) raios marcam o chão atrás da jogadora, seguindo seus passos · 3) o último raio cai bem em cima (correr sem parar evita)', [
  (f, g) => { for (let y = 0; y < 40; y++) for (let x = 0; x < f.w; x++) mix(f, x, y, [10, 10, 20], .4 * (1 - y / 40)); nuvem(f, 40, 16, 2, [70, 80, 110]); nuvem(f, 120, 12, 2.4, [70, 80, 110]); por(f, qilin, 50, g); jog(f, PX, g); },
  (f, g) => { for (let y = 0; y < 40; y++) for (let x = 0; x < f.w; x++) mix(f, x, y, [10, 10, 20], .4 * (1 - y / 40)); for (const [x, y] of [[100, g - 4], [116, g - 14], [132, g - 24]]) marca(f, x, y, 7, 4, [255, 230, 110]); raio(f, 100, 6, g - 4, 4); por(f, qilin, 50, g); jog(f, 150, g - 30); },
  (f, g) => { for (let y = 0; y < 40; y++) for (let x = 0; x < f.w; x++) mix(f, x, y, [10, 10, 20], .4 * (1 - y / 40)); raio(f, 150, 4, g - 30, 9); por(f, qilin, 50, g); jog(f, 150, g - 30, { dano: 1 }); },
]);

ataque('40a', 'Tartaruga Negra (andar 40)', 'g', 'jade', 'Bote da Serpente (perto, qualquer lado)', '1) a jogadora vai por trás · 2) a serpente da cauda dá o bote sozinha · 3) a mordida envenena', [
  (f, g) => { por(f, tartaruga, 110, g); brilho(f, 84, g - 38, 6, [255, 70, 50], .7); jog(f, 50, g, { direita: 1 }); },
  (f, g) => { por(f, tartaruga, 110, g); linha(f, 84, g - 38, 58, g - 22, [45, 100, 78], 1, 3); jog(f, 50, g, { direita: 1, dano: 1 }); },
  (f, g) => { por(f, tartaruga, 110, g); jog(f, 44, g, { direita: 1, dano: 1, tinta: [150, 230, 70, .3] }); bolhas(f, 44, g - 30, TOX); },
]);
ataque('40b', 'Tartaruga Negra (andar 40)', 'g', 'jade', 'Casco Fechado', '1) recolhe a cabeça e o casco acende · 2) golpe de frente não faz nada · 3) só a parte de trás do casco leva dano', [
  (f, g) => { por(f, tartaruga, 80, g, { sy: .9, tinta: [90, 225, 185, .15] }); brilho(f, 80, g - 26, 26, JADE, .3); jog(f, PX, g); },
  (f, g) => { por(f, tartaruga, 80, g, { sy: .9, tinta: [90, 225, 185, .15] }); jog(f, 128, g); corte(f, 118, g - 20, 10, -2.2, -.5); estrelas(f, 110, g - 30); },
  (f, g) => { por(f, tartaruga, 90, g, { sy: .9 }); jog(f, 30, g, { direita: 1 }); corte(f, 42, g - 20, 10, -1, .9); dano(f, 54, g - 20); },
]);
ataque('40c', 'Tartaruga Negra (andar 40)', 'g', 'jade', 'Pisão da Montanha', '1) ergue a frente do corpo · 2) pisa e solta uma onda em anel · 3) pedras de jade brotam onde a onda passou', [
  (f, g) => { marca(f, 70, g - 8, 56, 15); por(f, tartaruga, 70, g, { inclina: -.15 }); jog(f, PX, g); },
  (f, g) => { por(f, tartaruga, 70, g, { inclina: .05 }); anel(f, 70, g - 8, 48, 3, [200, 220, 200], .85, .3); jog(f, PX, g); },
  (f, g) => { por(f, tartaruga, 70, g); for (let i = 0; i < 10; i++) { const a = i * .63; pedra(f, 70 + Math.cos(a) * 58, g - 8 + Math.sin(a) * 16, 3, [110, 200, 160]); } jog(f, PX, g, { dano: 1 }); },
]);
ataque('40d', 'Tartaruga Negra (andar 40)', 'g', 'jade', 'Fúria: Casco Pião (abaixo de 50%)', '1) entra no casco · 2) gira como pião pela arena · 3) espalha lascas de jade em volta', [
  (f, g) => { por(f, tartaruga, 70, g, { sy: .82, tinta: [90, 225, 185, .2] }); jog(f, PX, g); },
  (f, g) => { por(f, tartaruga, 104, g, { sy: .82, tinta: [90, 225, 185, .2] }); for (const r of [36, 44]) anel(f, 104, g - 14, r, .8, [255, 255, 255], .4); velocidade(f, 60, g - 10, 20, 24); jog(f, 168, g); },
  (f, g) => { por(f, tartaruga, 104, g, { sy: .82 }); for (let i = 0; i < 8; i++) { const a = i * .785; lasca(f, 104 + Math.cos(a) * 50, g - 14 + Math.sin(a) * 26, a); } jog(f, 168, g, { dano: 1 }); },
]);

ataque('60a', 'Pássaro Vermelhão (andar 60)', 'g', 'obs', 'Bicada de Fogo (perto)', '1) de perto, recua o pescoço · 2) bica · 3) a jogadora pega fogo por um instante', [
  (f, g) => { por(f, fenix, 100, g, { inclina: -.1 }); jog(f, PX, g); },
  (f, g) => { por(f, fenix, 106, g, { inclina: .12 }); brilho(f, 142, g - 40, 8, LAVA, .7); jog(f, PX, g, { dano: 1 }); },
  (f, g) => { por(f, fenix, 100, g); jog(f, PX + 4, g, { dano: 1 }); chamas(f, PX + 4, g - 12, 3, 4); },
]);
ataque('60b', 'Pássaro Vermelhão (andar 60)', 'g', 'obs', 'Chuva de Penas de Fogo', '1) voa alto e marca vários pontos · 2) as penas de fogo caem · 3) cada ponto vira fogo no chão', [
  (f, g) => { for (const [x, y] of [[90, g - 10], [120, g - 34], [150, g - 6], [168, g - 30], [60, g - 30]]) marca(f, x, y, 8); por(f, fenix, 46, g - 26, { sobe: 14 }); jog(f, 140, g - 20); },
  (f, g) => { for (const [x, y] of [[90, g - 10], [120, g - 34], [150, g - 6], [168, g - 30], [60, g - 30]]) { marca(f, x, y, 8); pena(f, x, y - 18, 1.3); } por(f, fenix, 46, g - 26, { sobe: 14 }); jog(f, 140, g - 20); },
  (f, g) => { for (const [x, y] of [[90, g - 10], [120, g - 34], [150, g - 6], [168, g - 30], [60, g - 30]]) chamas(f, x, y, 2, 5); por(f, fenix, 46, g - 26, { sobe: 14 }); jog(f, 140, g - 20); },
]);
ataque('60c', 'Pássaro Vermelhão (andar 60)', 'g', 'obs', 'Rasante Flamejante', '1) marca uma faixa reta · 2) passa rasante por ela · 3) deixa uma linha de fogo no chão', [
  (f, g) => { faixa(f, 10, g - 12, 176, g - 12, 12); por(f, fenix, 40, g - 8, { sobe: 20 }); jog(f, PX, g - 10); },
  (f, g) => { faixa(f, 10, g - 12, 176, g - 12, 12); chamas(f, 50, g - 10, 6, 7); por(f, fenix, 116, g - 8, { sobe: 10 }); velocidade(f, 80, g - 30, 20, 24); jog(f, PX + 10, g - 34); },
  (f, g) => { chamas(f, 92, g - 10, 22, 7.5); jog(f, PX + 10, g - 34); },
]);
ataque('60d', 'Pássaro Vermelhão (andar 60)', 'g', 'obs', 'Fúria: Renascer das Cinzas (abaixo de 50%, uma vez)', '1) desaba em cinzas · 2) as cinzas explodem num anel de fogo · 3) renasce brilhando, com parte da vida de volta', [
  (f, g) => { elipse(f, 80, g - 4, 22, 6, [90, 85, 90]); for (let i = 0; i < 12; i++) mix(f, 64 + (i * 37) % 34, g - 6 - (i * 13) % 6, [255, 130, 50]); jog(f, PX, g); },
  (f, g) => { brilho(f, 80, g - 20, 50, LAVA, .6); anel(f, 80, g - 8, 46, 3, LAVA, .85, .32); for (let i = 0; i < 10; i++) chamas(f, 80 + Math.cos(i * .63) * 46, g - 6 + Math.sin(i * .63) * 14, 1); jog(f, PX + 10, g, { dano: 1 }); },
  (f, g) => { brilho(f, 80, g - 30, 40, [255, 200, 90], .5); por(f, fenix, 80, g, { tinta: [255, 220, 120, .25] }); jog(f, PX + 10, g); },
]);

ataque('80a', 'Serpente de Nove Cabeças (andar 80)', 'g', 'pan', 'Botes (perto)', '1) as cabeças da frente recuam · 2) duas dão o bote juntas · 3) a mordida envenena', [
  (f, g) => { por(f, hidra, 96, g, { inclina: -.08 }); jog(f, PX, g); },
  (f, g) => { por(f, hidra, 100, g); for (const y of [g - 50, g - 30]) linha(f, 126, y, 146, g - 18, [70, 110, 70], 1, 3); jog(f, PX, g, { dano: 1 }); },
  (f, g) => { por(f, hidra, 96, g); jog(f, PX + 4, g, { dano: 1, tinta: [150, 230, 70, .3] }); bolhas(f, PX + 6, g - 30, TOX); },
]);
ataque('80b', 'Serpente de Nove Cabeças (andar 80)', 'g', 'pan', 'Sopro Tóxico', '1) as cabeças brilham verde e marcam um cone · 2) sopram névoa tóxica · 3) a névoa fica no chão e soma toxina', [
  (f, g) => { cone(f, 96, g - 24, 80, .55, VERM, .22); por(f, hidra, 56, g); for (const [x, y] of [[80, g - 50], [86, g - 40], [90, g - 28]]) brilho(f, x, y, 5, TOX, .8); jog(f, PX, g); },
  (f, g) => { cone(f, 92, g - 24, 84, .55, TOX, .4); por(f, hidra, 56, g); jog(f, PX, g, { tinta: [150, 230, 70, .3] }); },
  (f, g) => { for (const [x, y, r] of [[120, g - 26, 14], [150, g - 14, 12], [140, g - 40, 10]]) brilho(f, x, y, r * 1.5, TOX, .45); por(f, hidra, 56, g); jog(f, PX, g, { dano: 1, tinta: [150, 230, 70, .35] }); bolhas(f, PX, g - 30, TOX); },
]);
ataque('80c', 'Serpente de Nove Cabeças (andar 80)', 'g', 'pan', 'Chuva de Veneno', '1) quatro marcas no chão · 2) as cabeças cospem em arco · 3) poças tóxicas ficam na arena', [
  (f, g) => { for (const [x, y] of [[110, g - 8], [130, g - 36], [156, g - 14], [170, g - 44]]) marca(f, x, y, 9, 5, TOX); por(f, hidra, 50, g); jog(f, 150, g - 24); },
  (f, g) => { for (const [x, y] of [[110, g - 8], [130, g - 36], [156, g - 14], [170, g - 44]]) { marca(f, x, y, 9, 5, TOX); trajeto(f, 70, g - 50, x, y, 20, TOX); } por(f, hidra, 50, g); jog(f, 140, g - 24); },
  (f, g) => { for (const [x, y] of [[110, g - 8], [130, g - 36], [156, g - 14], [170, g - 44]]) { poca(f, x, y, 10, 4, [110, 190, 50]); bolhas(f, x, y, TOX); } por(f, hidra, 50, g); jog(f, 140, g - 24); },
]);
ataque('80d', 'Serpente de Nove Cabeças (andar 80)', 'g', 'pan', 'Fúria: Nove Botes (abaixo de 50%)', '1) as nove cabeças marcam nove linhas · 2) atacam uma depois da outra · 3) a última fecha o leque; achar o vão entre as linhas', [
  (f, g) => { for (let i = 0; i < 9; i++) { const a = -.7 + i * .17; faixa(f, 70, g - 26, 70 + Math.cos(a) * 110, g - 26 + Math.sin(a) * 60, 5); } por(f, hidra, 50, g); jog(f, 150, g - 16); },
  (f, g) => { for (let i = 0; i < 9; i++) { const a = -.7 + i * .17, x1 = 70 + Math.cos(a) * 110, y1 = g - 26 + Math.sin(a) * 60; if (i < 4) linha(f, 70, g - 26, x1, y1, [70, 110, 70], 1, 3); else faixa(f, 70, g - 26, x1, y1, 5); } por(f, hidra, 50, g); jog(f, 150, g - 16); },
  (f, g) => { for (let i = 0; i < 9; i++) { const a = -.7 + i * .17; linha(f, 70, g - 26, 70 + Math.cos(a) * 110, g - 26 + Math.sin(a) * 60, [70, 110, 70], 1, 3); } por(f, hidra, 50, g); jog(f, 150, g - 16); },
]);

ataque('100a', 'Dragão Azul Celeste (andar 100)', 'g', 'ceu', 'Garra e Mordida (perto)', '1) de perto, ergue o corpo · 2) garrada · 3) mordida com faísca', [
  (f, g) => { por(f, dragao, 96, g, { inclina: -.08 }); jog(f, PX, g); },
  (f, g) => { por(f, dragao, 100, g, { inclina: .08 }); garras(f, 146, g - 22, [200, 230, 255]); jog(f, PX, g, { dano: 1 }); },
  (f, g) => { por(f, dragao, 104, g, { inclina: .12 }); raio(f, 148, g - 30, g - 12, 6); jog(f, PX + 6, g, { dano: 1 }); },
]);
ataque('100b', 'Dragão Azul Celeste (andar 100)', 'g', 'ceu', 'Sopro de Trovão', '1) enche a garganta de luz e marca uma faixa larga · 2) solta o sopro · 3) a faixa fica chamuscada', [
  (f, g) => { faixa(f, 80, g - 50, 184, g - 30, 18); por(f, dragao, 46, g); brilho(f, 76, g - 52, 10, AZ, .8); jog(f, PX, g - 40); },
  (f, g) => { feixe(f, 80, g - 50, 184, g - 30, [170, 220, 255], 10); zigue(f, 80, g - 50, 184, g - 30, [255, 255, 200], 3, 2); por(f, dragao, 46, g); jog(f, PX, g - 4); },
  (f, g) => { linha(f, 80, g - 50, 184, g - 30, [20, 20, 40], .4, 12); por(f, dragao, 46, g); jog(f, PX, g - 4); },
]);
ataque('100c', 'Dragão Azul Celeste (andar 100)', 'g', 'ceu', 'Voo entre as Nuvens', '1) sobe e some nas nuvens · 2) uma sombra grande marca onde vai cair · 3) despenca e solta uma onda', [
  (f, g) => { nuvem(f, 60, 20, 2.2); nuvem(f, 130, 14, 2); por(f, dragao, 70, g - 10, { sobe: 30, alfa: .6 }); jog(f, PX, g); },
  (f, g) => { nuvem(f, 60, 20, 2.2); nuvem(f, 130, 14, 2); elipse(f, 140, g - 6, 34, 10, [0, 0, 0], .35); marca(f, 140, g - 6, 34, 12); jog(f, 140, g - 6); },
  (f, g) => { anel(f, 126, g - 6, 44, 3, [200, 225, 255], .85, .3); por(f, dragao, 126, g); for (const x of [84, 168]) nuvem(f, x, g - 6, 1, [200, 210, 240], .7); jog(f, 40, g, { direita: 1 }); },
]);
ataque('100d', 'Dragão Azul Celeste (andar 100)', 'g', 'ceu', 'Fúria: Pérola do Dragão (abaixo de 50%)', '1) a pérola se solta e cura o dragão · 2) raios cercam a arena, só o meio fica seguro · 3) acertar a pérola a racha e o dragão fica tonto', [
  (f, g) => { por(f, dragao, 50, g); bola(f, 130, g - 50, 4, [210, 225, 255], [255, 255, 255]); feixe(f, 126, g - 48, 70, g - 40, [120, 255, 160], 1); jog(f, PX + 10, g); },
  (f, g) => { for (const x of [16, 40, 152, 176]) raio(f, x, 4, g - 4, x); marca(f, 96, g - 20, 30, 14, [140, 255, 170]); por(f, dragao, 40, g - 30, { sobe: 10, alfa: .8 }); bola(f, 100, g - 56, 4, [210, 225, 255], [255, 255, 255]); jog(f, 96, g - 16); },
  (f, g) => { por(f, dragao, 50, g, { tinta: [200, 210, 255, .2] }); estrelas(f, 60, g - 66); bola(f, 120, g - 40, 4, [210, 225, 255], [255, 255, 255]); zigue(f, 116, g - 44, 124, g - 36, [60, 70, 110], 1, 3); jog(f, 140, g); corte(f, 130, g - 34, 9, -2.4, -.5); },
]);

// lista para a montagem das folhas
fs.writeFileSync(path.join(AQUI, 'ataques.txt'), '﻿' + lista.map(l => [path.basename(l.arq), l.bicho + ' · ' + l.titulo, l.desc, l.bioma].join('|')).join('\r\n'), 'utf8');
console.log('ok', lista.length, 'ataques');

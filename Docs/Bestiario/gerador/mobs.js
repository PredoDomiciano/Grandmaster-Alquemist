// Prévia do bestiário 21–100: cada bicho desenhado em pixel art (vista lateral 3/4,
// luz de cima/esquerda, contorno na cor escura do próprio bicho, sombra de contato).
const fs = require('fs'), zlib = require('zlib'), path = require('path');
const OUT = path.join(__dirname, '..', 'sprites'); fs.mkdirSync(OUT, { recursive: true });

// ---------- utilidades ----------
const C = (r, g, b, a = 255) => [r, g, b, a];
const dk = (c, k) => [Math.round(c[0] * k), Math.round(c[1] * k), Math.round(c[2] * k), c[3] ?? 255];
const lt = (c, k) => [0, 1, 2].map(i => Math.min(255, Math.round(c[i] + (255 - c[i]) * (k - 1)))).concat(c[3] ?? 255);
const tons = c => Array.isArray(c[0]) ? c : [lt(c, 1.3), c, dk(c, .76), dk(c, .56)];
const tom = (t, luz) => luz > .6 ? t[0] : luz > -.2 ? t[1] : luz > -.65 ? t[2] : t[3];
function tela(w, h) { return { w, h, p: new Array(w * h).fill(null) }; }
function set(d, x, y, c) { x = Math.floor(x); y = Math.floor(y); if (x < 0 || y < 0 || x >= d.w || y >= d.h || !c) return; d.p[y * d.w + x] = c; }
function get(d, x, y) { return x < 0 || y < 0 || x >= d.w || y >= d.h ? null : d.p[y * d.w + x]; }
function ell(d, cx, cy, rx, ry, c, liso = false) {
  const t = tons(c);
  for (let y = Math.floor(cy - ry - 1); y <= Math.ceil(cy + ry + 1); y++)
    for (let x = Math.floor(cx - rx - 1); x <= Math.ceil(cx + rx + 1); x++) {
      const nx = (x + .5 - cx) / rx, ny = (y + .5 - cy) / ry; if (nx * nx + ny * ny > 1) continue;
      set(d, x, y, liso ? t[1] : tom(t, -.55 * nx - .8 * ny));
    }
}
function poly(d, pts, c) {
  const t = tons(c); let x0 = 1e9, x1 = -1e9, y0 = 1e9, y1 = -1e9;
  for (const [x, y] of pts) { x0 = Math.min(x0, x); x1 = Math.max(x1, x); y0 = Math.min(y0, y); y1 = Math.max(y1, y); }
  const cx = (x0 + x1) / 2, cy = (y0 + y1) / 2, hw = Math.max(1, (x1 - x0) / 2), hh = Math.max(1, (y1 - y0) / 2);
  for (let y = Math.floor(y0); y <= y1; y++) for (let x = Math.floor(x0); x <= x1; x++) {
    const px = x + .5, py = y + .5; let dentro = false;
    for (let i = 0, j = pts.length - 1; i < pts.length; j = i++) {
      const [xi, yi] = pts[i], [xj, yj] = pts[j];
      if ((yi > py) !== (yj > py) && px < (xj - xi) * (py - yi) / (yj - yi) + xi) dentro = !dentro;
    }
    if (dentro) set(d, x, y, tom(t, -.5 * (px - cx) / hw - .8 * (py - cy) / hh));
  }
}
function lin(d, x0, y0, x1, y1, c, g = 1) {
  const n = Math.max(1, Math.ceil(Math.max(Math.abs(x1 - x0), Math.abs(y1 - y0)) * 2));
  for (let i = 0; i <= n; i++) { const x = x0 + (x1 - x0) * i / n, y = y0 + (y1 - y0) * i / n;
    for (let a = 0; a < g; a++) for (let b = 0; b < g; b++) set(d, x + a - (g >> 1), y + b - (g >> 1), c); }
}
// Tubo: círculos ao longo de uma linha quebrada (pescoço, cauda, corpo de serpente).
function tubo(d, pts, r0, r1, c) {
  let total = 0; const seg = [];
  for (let i = 1; i < pts.length; i++) { const l = Math.hypot(pts[i][0] - pts[i - 1][0], pts[i][1] - pts[i - 1][1]); seg.push(l); total += l; }
  let acc = 0;
  for (let i = 1; i < pts.length; i++) {
    const [ax, ay] = pts[i - 1], [bx, by] = pts[i], n = Math.max(1, Math.ceil(seg[i - 1] * 1.5));
    for (let k = 0; k < n; k++) { const f = k / n, t = (acc + seg[i - 1] * f) / total; const r = r0 + (r1 - r0) * t;
      ell(d, ax + (bx - ax) * f, ay + (by - ay) * f, r, r, c); }
    acc += seg[i - 1];
  }
}
// Contorno na cor escura do próprio bicho (vizinho mais escuro × 0,4); pixels translúcidos não ganham contorno.
function contorno(d) {
  const nv = d.p.slice();
  for (let y = 0; y < d.h; y++) for (let x = 0; x < d.w; x++) {
    if (d.p[y * d.w + x]) continue; let viz = null;
    for (const [a, b] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) { const v = get(d, x + a, y + b); if (v && v[3] === 255 && (!viz || v[0] + v[1] + v[2] < viz[0] + viz[1] + viz[2])) viz = v; }
    if (viz) nv[y * d.w + x] = dk(viz, .4);
  }
  d.p = nv;
}
function sombra(d, cx, cy, rx, ry) {
  for (let y = Math.floor(cy - ry); y <= cy + ry; y++) for (let x = Math.floor(cx - rx); x <= cx + rx; x++) {
    const nx = (x + .5 - cx) / rx, ny = (y + .5 - cy) / ry; if (nx * nx + ny * ny <= 1 && !get(d, x, y)) set(d, x, y, C(0, 0, 0, 80));
  }
}
function brilho(d, cx, cy, r, c, a = 70) { // halo translúcido (depois do contorno)
  for (let y = Math.floor(cy - r); y <= cy + r; y++) for (let x = Math.floor(cx - r); x <= cx + r; x++) {
    const k = Math.hypot(x + .5 - cx, y + .5 - cy) / r; if (k > 1 || get(d, x, y)) continue;
    set(d, x, y, [c[0], c[1], c[2], Math.round(a * (1 - k))]);
  }
}

// ---------- PNG ----------
const crcT = (() => { const t = []; for (let n = 0; n < 256; n++) { let c = n; for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1; t[n] = c >>> 0; } return t; })();
function crc(b) { let c = 0xffffffff; for (const x of b) c = crcT[(c ^ x) & 255] ^ (c >>> 8); return (c ^ 0xffffffff) >>> 0; }
function chunk(t, data) { const l = Buffer.alloc(4); l.writeUInt32BE(data.length); const td = Buffer.concat([Buffer.from(t), data]); const c = Buffer.alloc(4); c.writeUInt32BE(crc(td)); return Buffer.concat([l, td, c]); }
function salvar(nome, d) {
  const raw = Buffer.alloc((d.w * 4 + 1) * d.h);
  for (let y = 0; y < d.h; y++) { raw[y * (d.w * 4 + 1)] = 0; for (let x = 0; x < d.w; x++) { const c = d.p[y * d.w + x] || [0, 0, 0, 0]; raw.set(c.map(v => v ?? 255), y * (d.w * 4 + 1) + 1 + x * 4); } }
  const ih = Buffer.alloc(13); ih.writeUInt32BE(d.w, 0); ih.writeUInt32BE(d.h, 4); ih[8] = 8; ih[9] = 6;
  fs.writeFileSync(path.join(OUT, nome + '.png'), Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', ih), chunk('IDAT', zlib.deflateSync(raw)), chunk('IEND', Buffer.alloc(0))]));
}
function bicho(nome, w, h, desenhar, somb, depois) {
  const d = tela(w, h); desenhar(d); contorno(d); if (somb) sombra(d, ...somb); if (depois) depois(d); salvar(nome, d);
}

// ================= FAIXA 21–30 (Veios de Jade) =================
const JADE = C(70, 170, 120), PEDRA = C(120, 128, 112), BRILHO_JADE = C(190, 255, 225);
bicho('22_lesma_cristal', 28, 20, d => {
  ell(d, 13, 15, 11, 3.5, C(150, 190, 170)); ell(d, 22, 13, 4, 3.5, C(160, 200, 180));
  lin(d, 23, 10, 25, 6, C(150, 190, 170)); lin(d, 21, 10, 21, 6, C(130, 170, 150));
  set(d, 25, 5, BRILHO_JADE); set(d, 21, 5, BRILHO_JADE);
  for (const t of [[[6, 13], [8, 6], [11, 13]], [[10, 13], [13, 2], [16, 13]], [[15, 13], [17, 7], [19, 13]]]) {
    poly(d, t, C(110, 225, 210)); lin(d, t[0][0] + 1, t[0][1] - 1, t[1][0], t[1][1] + 1, C(225, 255, 250));
  }
  set(d, 24, 12, C(20, 40, 30));
}, [13, 18, 11, 2]);

// ================= FAIXA 31–40 (Veios de Jade, fundo) =================
bicho('31_louva_deus_jade', 34, 40, d => {
  const V = C(96, 200, 112), E = dk(V, .7);
  for (const [a, b, c2, e] of [[12, 27, 8, 37], [14, 27, 13, 37], [16, 26, 19, 37], [17, 26, 25, 37]]) { lin(d, a, b, (a + c2) / 2 + (c2 > a ? 1 : -1), b - 3, E); lin(d, (a + c2) / 2 + (c2 > a ? 1 : -1), b - 3, c2, e, E); }
  tubo(d, [[16, 26], [9, 29], [2, 31]], 3.6, 2, V);                                   // abdome comprido
  poly(d, [[16, 23], [3, 27], [2, 30], [15, 27]], C(180, 238, 196));                   // asa dobrada
  tubo(d, [[16, 26], [18, 18], [19, 12]], 1.8, 1.6, V);                                // tórax em pé
  poly(d, [[15, 8], [25, 9], [20, 14]], V);                                            // cabeça triangular
  set(d, 15, 8, C(255, 240, 120)); set(d, 24, 9, C(255, 240, 120)); set(d, 16, 9, C(60, 40, 10));
  lin(d, 18, 8, 14, 1, lt(V, 1.2)); lin(d, 21, 8, 26, 1, lt(V, 1.2));
  lin(d, 19, 14, 25, 20, lt(V, 1.15), 2); lin(d, 25, 20, 23, 11, lt(V, 1.15), 2);      // pata-foice dobrada
  for (const y of [12, 15, 18]) set(d, 23 + (y - 11) / 4.5 - 1, y, C(235, 255, 235));
}, [14, 38, 10, 2]);

bicho('32_vespa_esmeralda', 24, 22, d => {
  const V = C(45, 170, 112), PR = C(22, 50, 38);
  ell(d, 11, 4, 4.5, 2.5, C(215, 245, 238)); ell(d, 15, 5, 3.5, 2, C(195, 235, 225));
  tubo(d, [[8, 10], [4, 12], [1, 14]], 3.4, 1.2, V); for (const x of [3, 5]) lin(d, x, 9, x - 1, 15, PR);
  ell(d, 11, 10, 3.6, 3.2, lt(V, 1.05)); ell(d, 16, 10, 2.8, 2.8, V);
  set(d, 0, 15, C(240, 230, 120)); set(d, 17, 9, C(255, 70, 60));
  lin(d, 10, 13, 9, 16, PR); lin(d, 12, 13, 13, 16, PR); lin(d, 16, 7, 19, 4, PR);
}, [10, 20, 6, 1.5]);

bicho('40_tartaruga_negra', 68, 56, d => {
  const CASCO = C(48, 54, 66), PELE = C(78, 86, 92), JAD = C(90, 225, 185);
  for (const [x, k] of [[16, .75], [44, .75]]) poly(d, [[x, 36], [x + 7, 36], [x + 8, 50], [x - 1, 50]], dk(PELE, k));
  tubo(d, [[48, 33], [54, 31], [58, 31]], 4, 4, PELE); ell(d, 60, 32, 6, 5, PELE);
  ell(d, 32, 37, 23, 7, dk(CASCO, 1.25));                                         // borda do casco
  ell(d, 32, 28, 22, 14, CASCO);
  for (const [a, b, c2, e] of [[20, 20, 28, 16], [28, 16, 36, 20], [36, 20, 44, 17], [28, 16, 28, 26], [20, 20, 18, 30], [36, 20, 38, 30], [28, 26, 38, 30], [18, 30, 28, 26], [44, 17, 48, 28]])
    lin(d, a, b, c2, e, JAD);
  for (const [x] of [[22], [40]]) poly(d, [[x, 37], [x + 7, 37], [x + 8, 51], [x - 1, 51]], PELE);
  set(d, 63, 30, C(255, 220, 80)); lin(d, 62, 34, 65, 34, dk(PELE, .5));
  // serpente da cauda enrolada sobre o casco
  tubo(d, [[10, 36], [6, 28], [9, 18], [18, 11], [28, 10], [34, 14]], 3, 2.6, C(45, 100, 78));
  ell(d, 36, 15, 4.5, 3.2, C(55, 115, 88)); set(d, 38, 14, C(255, 70, 50)); lin(d, 40, 16, 43, 17, C(220, 60, 60));
}, [32, 52, 27, 3], d => { brilho(d, 30, 22, 14, JAD_HALO(), 28); });
function JAD_HALO() { return C(90, 225, 185); }

// ================= FAIXA 41–50 (Obsidiana) =================
const LAVA = C(255, 140, 40), LAVA2 = C(255, 220, 110);
bicho('41_salamandra_lava', 40, 24, d => {
  const B = C(64, 44, 46);
  lin(d, 13, 17, 10, 21, dk(B, .8), 2); lin(d, 25, 17, 27, 21, dk(B, .8), 2);
  tubo(d, [[9, 15], [4, 14], [1, 10]], 3, 1, B);
  ell(d, 19, 14, 11, 4.5, B); ell(d, 32, 13, 5.5, 4, B);
  lin(d, 16, 17, 14, 21, B, 2); lin(d, 27, 17, 30, 21, B, 2);
  for (const [x, y] of [[12, 12], [16, 11], [20, 12], [24, 11], [28, 12], [7, 13], [4, 12]]) { set(d, x, y, LAVA); set(d, x + 1, y, LAVA2); }
  set(d, 34, 11, C(255, 230, 60)); lin(d, 34, 15, 37, 14, C(255, 120, 40));
}, [19, 21, 14, 2], d => { for (const x of [14, 22, 30]) brilho(d, x, 11, 5, LAVA, 45); });

bicho('42_rato_brasa', 24, 18, d => {
  const B = C(92, 72, 68);
  tubo(d, [[4, 12], [1, 9], [1, 5]], 1.2, 1, C(150, 90, 70));
  ell(d, 10, 11, 7, 4.5, B); ell(d, 17, 11, 4, 3.4, B); poly(d, [[19, 10], [23, 12], [19, 13]], B);
  ell(d, 14, 7, 2, 2, C(205, 120, 110));
  lin(d, 8, 15, 8, 16, dk(B, .7)); lin(d, 14, 15, 15, 16, dk(B, .7));
  for (const [x, y] of [[7, 7], [10, 7], [12, 8]]) set(d, x, y, LAVA);
  set(d, 1, 4, LAVA2); set(d, 0, 5, LAVA); set(d, 19, 10, C(255, 60, 40));
}, [11, 16, 8, 1.5], d => brilho(d, 1, 4, 4, LAVA, 70));

function OLHO_H() { return C(255, 80, 40); }

// ================= FAIXA 51–60 (Obsidiana, fundo) =================
bicho('51_caranguejo_obsidiana', 40, 28, d => {
  const B = C(56, 50, 72);
  for (let i = 0; i < 3; i++) { lin(d, 12 + i * 3, 18, 8 + i * 2, 25, dk(B, .8)); lin(d, 26 - i * 3, 18, 31 - i * 2, 25, dk(B, .8)); }
  lin(d, 12, 15, 6, 12, B, 2); lin(d, 27, 15, 33, 12, B, 2);
  ell(d, 5, 10, 5, 4, lt(B, 1.1)); ell(d, 34, 10, 5, 4, lt(B, 1.1));
  lin(d, 1, 8, 5, 10, C(30, 25, 40)); lin(d, 38, 8, 34, 10, C(30, 25, 40));
  ell(d, 19.5, 15, 11, 7, B);
  lin(d, 16, 9, 16, 6, B); lin(d, 23, 9, 23, 6, B); set(d, 16, 5, C(255, 220, 80)); set(d, 23, 5, C(255, 220, 80));
  for (const [x, y] of [[14, 13], [19, 11], [24, 13], [21, 16]]) set(d, x, y, C(230, 70, 60));
  lin(d, 13, 12, 17, 10, C(170, 160, 200));
}, [20, 25, 14, 2.5]);

bicho('52_espirito_chama', 22, 28, d => {
  ell(d, 11, 17, 6.5, 6.5, LAVA, true); poly(d, [[4.5, 16], [10, 1], [12, 8], [14, 3], [17.5, 16]], LAVA);
  ell(d, 11, 18, 4, 4.5, LAVA2, true); poly(d, [[8, 17], [11, 7], [14, 17]], LAVA2);
  set(d, 9, 17, C(90, 30, 20)); set(d, 13, 17, C(90, 30, 20)); lin(d, 10, 20, 12, 20, C(160, 60, 30));
}, null, d => { brilho(d, 11, 15, 10, LAVA, 60); sombra(d, 11, 26, 5, 1.2); });

bicho('60_passaro_vermelhao', 68, 60, d => {
  const V = C(212, 52, 42), OURO = C(240, 190, 80), FOGO = C(255, 150, 50);
  poly(d, [[34, 28], [56, 6], [54, 16], [62, 14], [52, 26], [58, 28], [40, 34]], dk(V, .72));      // asa de trás
  for (const [a, b] of [[10, 50], [16, 55], [23, 57]]) { tubo(d, [[28, 38], [(28 + a) / 2, 44], [a, b]], 2.2, 1.2, V); ell(d, a, b, 2.5, 2.5, FOGO, true); }
  lin(d, 34, 40, 33, 48, OURO, 1); lin(d, 37, 40, 37, 48, OURO, 1);
  ell(d, 33, 33, 9.5, 8, V);
  tubo(d, [[37, 27], [41, 20], [44, 15]], 3.5, 3, V); ell(d, 45, 13, 4.5, 4, V);
  poly(d, [[49, 12], [55, 14], [49, 16]], OURO);
  for (const [a, b] of [[43, 10], [41, 9], [45, 9]]) lin(d, a, b, a - 3, b - 7, OURO);
  set(d, 47, 12, C(255, 245, 160)); set(d, 48, 12, C(40, 10, 10));
  poly(d, [[32, 28], [6, 4], [10, 15], [2, 17], [12, 25], [4, 30], [24, 35]], V);                   // asa da frente
  for (const [a, b, c2, e] of [[30, 29, 8, 6], [28, 31, 4, 18], [26, 33, 6, 30]]) lin(d, a, b, c2, e, OURO);
}, [34, 56, 14, 2.5], d => { brilho(d, 33, 30, 18, C(255, 150, 50), 35); });

// ================= FAIXA 61–70 (Pântano Tóxico) =================
const TOX = C(150, 230, 70);
bicho('61_sapo_venenoso', 32, 26, d => {
  const R = C(96, 52, 142);
  ell(d, 9, 19, 5.5, 3.8, dk(R, .85));
  ell(d, 14, 15, 10, 7, R); ell(d, 22, 12, 6, 5, R); ell(d, 24, 17, 3.5, 2.5, C(205, 230, 95));
  ell(d, 20, 7, 2.8, 2.8, C(235, 220, 70)); set(d, 21, 7, C(20, 10, 10));
  lin(d, 21, 18, 24, 23, R, 2); lin(d, 23, 14, 27, 14, C(40, 20, 60));
  for (const [x, y] of [[9, 12], [13, 10], [16, 15], [10, 16], [18, 11]]) { set(d, x, y, TOX); set(d, x + 1, y, lt(TOX, 1.2)); }
}, [15, 23, 11, 2]);

bicho('62_aranha_pantano', 30, 22, d => {
  const B = C(52, 74, 42);
  for (const [lado, k] of [[-1, .65], [1, .85]]) for (let i = 0; i < 4; i++) {
    const bx = 13 + lado * 1, jx = 13 + lado * (4 + i * 2.5), px_ = 13 + lado * (7 + i * 3.4);
    const c = dk(B, k + i * .05); lin(d, bx, 11, jx, 4 + i, c); lin(d, jx, 4 + i, px_ + (lado > 0 ? 2 : 0), 19, c);
  }
  ell(d, 8, 11, 6.5, 5, B); ell(d, 16, 12, 4, 3.5, lt(B, 1.1));
  for (const [x, y] of [[6, 9], [8, 8], [9, 11], [7, 12]]) set(d, x, y, TOX);
  set(d, 18, 11, C(255, 60, 50)); set(d, 19, 12, C(255, 60, 50)); set(d, 18, 13, C(255, 60, 50));
}, [14, 20, 11, 1.8]);

bicho('70_centopeia', 68, 36, d => {
  const A = C(122, 42, 32), B2 = C(155, 64, 36), PE = C(225, 155, 60);
  const seg = []; for (let i = 0; i < 9; i++) seg.push([7 + i * 6, 20 + Math.sin(i * .9) * 3]);
  for (const [x, y] of seg) { lin(d, x, y + 2, x - 3, y + 10, dk(PE, .7)); }
  seg.forEach(([x, y], i) => ell(d, x, y, 4.6, 4.4, i % 2 ? B2 : A));
  for (const [x, y] of seg) { lin(d, x, y + 3, x + 2, y + 11, PE); }
  ell(d, 61, 16, 6, 5, C(185, 52, 32));
  lin(d, 64, 20, 67, 23, C(240, 200, 120)); lin(d, 62, 21, 63, 25, C(240, 200, 120));
  lin(d, 62, 12, 66, 2, C(150, 60, 40)); lin(d, 59, 12, 58, 2, C(150, 60, 40));
  set(d, 63, 14, C(255, 230, 60)); set(d, 60, 14, C(255, 230, 60));
  for (const [x, y] of seg) set(d, x - 1, y - 3, C(230, 120, 80));
}, [35, 32, 30, 2.5]);

// ================= FAIXA 71–80 (Pântano Tóxico, fundo) =================
bicho('72_fogo_fatuo', 18, 22, d => {
  ell(d, 9, 9, 4.5, 5, C(140, 250, 215), true); ell(d, 9, 9, 2.5, 3, C(235, 255, 250), true);
  lin(d, 8, 14, 6, 17, C(120, 220, 190)); set(d, 5, 18, C(120, 220, 190));
  set(d, 8, 9, C(30, 90, 80)); set(d, 10, 9, C(30, 90, 80));
}, null, d => { brilho(d, 9, 9, 9, C(140, 255, 210), 90); sombra(d, 9, 20, 3.5, 1); });

bicho('80_serpente_nove_cabecas', 78, 66, d => {
  const S = C(62, 96, 62), BAR = C(150, 110, 170), PE = C(90, 130, 80);
  ell(d, 39, 55, 25, 8, dk(S, .9)); ell(d, 39, 50, 19, 7, S);
  lin(d, 22, 56, 56, 56, BAR, 1);
  const n = 9;
  for (let i = 0; i < n; i++) {
    const ang = Math.PI * (1.08 + .84 * i / (n - 1)), bx = 39 + Math.cos(ang) * 10, by = 46;
    const hx = 39 + Math.cos(ang) * 32, hy = 40 + Math.sin(ang) * 32 * .95;
    const mx = (bx + hx) / 2 + Math.cos(ang + 1.3) * 4, my = (by + hy) / 2 + 2;
    tubo(d, [[bx, by], [mx, my], [hx, hy]], 3, 2.2, i % 2 ? S : PE);
    const dir = hx >= 39 ? 1 : -1;
    ell(d, hx + dir * 1.5, hy, 4, 3, i % 2 ? lt(S, 1.1) : PE);
    set(d, hx + dir * 2, hy - 1, C(255, 60, 50)); set(d, hx + dir * 5, hy + 1, C(240, 240, 220));
    set(d, hx + dir * 4, hy + 3, TOX);
  }
}, [39, 62, 28, 3], d => { for (let i = 0; i < 6; i++) brilho(d, 20 + i * 8, 63, 3, TOX, 40); });

// ================= FAIXA 81–90 (Céu Estrelado) =================
const RAIO = C(255, 240, 120), AZUL = C(70, 110, 200);
bicho('81_raposa_ilusoria', 42, 32, d => {
  const F = C(200, 190, 232), PONTA = C(250, 250, 255);
  for (const [pts, k] of [[[[12, 17], [4, 12], [2, 4], [6, 1]], .85], [[[12, 17], [7, 10], [9, 3], [13, 1]], .95], [[[12, 17], [3, 18], [1, 11]], .8]]) {
    tubo(d, pts, 3, 2.4, dk(F, k)); const p = pts[pts.length - 1]; ell(d, p[0], p[1], 2.4, 2.4, PONTA);
  }
  lin(d, 15, 21, 14, 28, dk(F, .8), 2); lin(d, 27, 21, 28, 28, dk(F, .8), 2);
  ell(d, 21, 18, 9.5, 5.5, F);
  lin(d, 19, 22, 18, 28, F, 2); lin(d, 25, 22, 26, 28, F, 2);
  ell(d, 32, 13, 5.5, 4.5, F); poly(d, [[35, 12], [41, 14], [35, 16]], F);
  poly(d, [[28, 10], [29, 4], [32, 9]], F); poly(d, [[32, 9], [35, 3], [36, 10]], F);
  set(d, 34, 12, C(200, 120, 255)); set(d, 41, 14, C(40, 30, 50));
}, [22, 29, 13, 2], d => { brilho(d, 34, 12, 5, C(200, 120, 255), 60); });

bicho('82_pardal_trovao', 22, 20, d => {
  lin(d, 5, 11, 1, 13, dk(AZUL, .8), 2);
  ell(d, 9, 10, 5.5, 4, AZUL); ell(d, 14, 7, 3.8, 3.6, lt(AZUL, 1.1));
  ell(d, 8, 9, 4, 2.5, lt(AZUL, 1.25)); poly(d, [[17, 6], [21, 7], [17, 8]], C(250, 200, 80));
  set(d, 15, 6, C(255, 255, 255)); lin(d, 8, 14, 8, 16, C(60, 60, 80)); lin(d, 11, 14, 11, 16, C(60, 60, 80));
  for (const [x, y] of [[3, 4], [4, 5], [3, 6], [19, 12], [20, 13]]) set(d, x, y, RAIO);
}, [9, 18, 5, 1.3]);

// ================= FAIXA 91–100 (Céu Estrelado, fundo) =================
bicho('92_jiangshi', 26, 40, d => {
  const R = C(52, 62, 115), P = C(172, 205, 182), CHAP = C(30, 30, 40);
  poly(d, [[9, 35], [12, 35], [12, 38], [8, 38]], CHAP); poly(d, [[13, 35], [16, 35], [17, 38], [13, 38]], CHAP);
  poly(d, [[6, 14], [18, 14], [19, 36], [5, 36]], R);
  poly(d, [[9, 19], [15, 19], [15, 25], [9, 25]], C(210, 170, 70));
  poly(d, [[15, 15], [24, 16], [24, 20], [15, 20]], R); poly(d, [[24, 16], [26, 16], [26, 19], [24, 19]], P);
  ell(d, 12, 10, 4.5, 4, P);
  poly(d, [[6, 4], [18, 4], [17, 8], [7, 8]], CHAP); ell(d, 12, 3, 1.5, 1.5, C(210, 50, 40));
  poly(d, [[11, 7], [14, 7], [14, 16], [11, 16]], C(240, 212, 92));
  for (const [x, y] of [[12, 9], [13, 10], [12, 11], [13, 12], [12, 13]]) set(d, x, y, C(200, 40, 40));
  set(d, 10, 11, C(60, 30, 30)); set(d, 15, 11, C(60, 30, 30));
}, [12, 38, 7, 1.6]);

bicho('100_dragao_azul', 86, 68, d => {
  const A = C(52, 122, 205), BAR = C(232, 212, 150), BAR2 = C(80, 200, 235), OURO = C(250, 220, 120), NUV = C(230, 236, 250);
  for (const [x, y, r] of [[10, 60, 6], [20, 62, 7], [32, 61, 6], [58, 62, 6], [70, 60, 7]]) ell(d, x, y, r, r * .55, NUV);
  const corpo = [[4, 52], [12, 42], [24, 37], [34, 45], [46, 53], [58, 46], [63, 33], [58, 22], [63, 14]];
  tubo(d, corpo.map(([x, y]) => [x, y + 2.5]), 4, 4, BAR);
  tubo(d, corpo, 5, 4.5, A);
  for (let i = 1; i < corpo.length - 1; i++) { const [x, y] = corpo[i]; poly(d, [[x - 2, y - 4], [x, y - 8], [x + 2, y - 4]], BAR2); }
  for (const i of [2, 5]) { const [x, y] = corpo[i]; lin(d, x, y + 3, x + 2, y + 9, A, 2); for (let k = -1; k <= 1; k++) set(d, x + 2 + k, y + 10, OURO); }
  lin(d, 66, 10, 60, 2, C(240, 230, 210), 1); lin(d, 62, 5, 58, 6, C(240, 230, 210)); lin(d, 68, 9, 68, 1, C(240, 230, 210));
  ell(d, 68, 14, 7, 5.5, A); ell(d, 76, 16, 5.5, 3.5, lt(A, 1.15));
  for (const y of [8, 11, 14]) lin(d, 62, y, 56, y + 3, BAR2);
  lin(d, 80, 18, 85, 24, OURO); lin(d, 78, 13, 85, 9, OURO);
  set(d, 70, 12, C(255, 230, 80)); set(d, 71, 12, C(40, 20, 10)); lin(d, 74, 18, 80, 18, C(30, 50, 90));
  ell(d, 80, 34, 3.2, 3.2, C(240, 244, 255));
}, null, d => { brilho(d, 80, 34, 8, C(180, 210, 255), 90); for (const [x, y] of [[40, 30], [18, 28], [50, 20]]) brilho(d, x, y, 4, C(255, 240, 140), 70); });

// Linha só por cima do que já foi pintado (listras, rachaduras, veios).
function linM(d, x0, y0, x1, y1, c, g = 1) {
  const n = Math.max(1, Math.ceil(Math.max(Math.abs(x1 - x0), Math.abs(y1 - y0)) * 2));
  for (let i = 0; i <= n; i++) { const x = x0 + (x1 - x0) * i / n, y = y0 + (y1 - y0) * i / n;
    for (let a = 0; a < g; a++) { const v = get(d, Math.floor(x + a), Math.floor(y)); if (v && v[3] === 255) set(d, x + a, y, c); } }
}
// Peça da frente: desenha e escurece a borda onde ela encosta no que já estava pintado
// (separa braço, cabeça e perna do corpo, como o contorno faz por fora).
function peca(d, f, k = .5) {
  const antes = d.p.slice(); f(); const borda = [];
  for (let y = 0; y < d.h; y++) for (let x = 0; x < d.w; x++) {
    const i = y * d.w + x; if (!d.p[i] || d.p[i] === antes[i]) continue;
    for (const [a, b] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) {
      const xx = x + a, yy = y + b; if (xx < 0 || yy < 0 || xx >= d.w || yy >= d.h) continue;
      const j = yy * d.w + xx; if (antes[j] && d.p[j] === antes[j]) { borda.push(i); break; }
    }
  }
  for (const i of borda) d.p[i] = dk(d.p[i], k);
}
function cachos(d, x, y, r, c, miolo) { peca(d, () => { ell(d, x, y, r, r, c); set(d, x - .5, y - .5, miolo); set(d, x + .6, y + .4, dk(c, .55)); }, .45); }

// ---------- Golem de Jade ----------
bicho('21_golem_jade', 46, 46, d => {
  const P = C(122, 128, 112), PE = dk(P, .76), J = C(60, 178, 122), JB = C(190, 255, 225);
  ell(d, 10, 22, 5, 6, PE); ell(d, 8, 31, 5, 6, PE); ell(d, 8, 38, 5.5, 4, PE);
  poly(d, [[14, 33], [21, 33], [21, 42], [13, 42]], PE);
  for (const t of [[[9, 17], [10, 6], [14, 16]], [[13, 15], [16, 4], [19, 15]], [[6, 20], [3, 12], [10, 18]], [[18, 15], [21, 8], [23, 16]]]) {
    poly(d, t, J); lin(d, t[0][0] + 1, t[0][1] - 1, t[1][0], t[1][1] + 1, JB);
  }
  ell(d, 22, 26, 12, 10, P); ell(d, 22, 34, 9, 3.5, PE);
  peca(d, () => { poly(d, [[24, 33], [31, 33], [32, 42], [23, 42]], P); ell(d, 28, 42, 5, 2, dk(P, .9)); });
  peca(d, () => { ell(d, 24, 25, 4.5, 4.5, J); ell(d, 24, 25, 2, 2, JB); }, .6);
  for (const [a, b] of [[17, 20], [17, 31], [31, 21], [30, 31]]) linM(d, 24, 25, a, b, dk(J, .85));
  peca(d, () => { poly(d, [[25, 6], [36, 6], [37, 15], [25, 16]], lt(P, 1.08)); lin(d, 26, 9, 36, 9, dk(P, .55)); poly(d, [[28, 13], [36, 13], [35, 16], [28, 16]], P); });
  set(d, 31, 11, JB); set(d, 34, 11, JB);
  for (const [x, y] of [[14, 18], [15, 19], [29, 33], [17, 31]]) set(d, x, y, C(96, 140, 80));
  peca(d, () => { ell(d, 36, 21, 5.5, 5.5, P); ell(d, 38, 30, 5, 6.5, P); ell(d, 39, 39, 6.5, 4.8, lt(P, 1.05)); });
  for (const x of [36, 39, 42]) set(d, x, 37, J);
  linM(d, 36, 26, 39, 30, dk(P, .6)); linM(d, 13, 27, 17, 31, dk(P, .6));
}, [24, 43, 15, 2.5], d => { brilho(d, 24, 25, 8, C(150, 255, 200), 55); brilho(d, 32, 11, 4, C(150, 255, 200), 60); });

// ---------- Tigre Branco ----------
function listra(d, x, y, len, c) { linM(d, x, y, x + 2, y + len * .5, c, 2); linM(d, x + 2, y + len * .5, x + 1, y + len, c); }
bicho('30_tigre_branco', 68, 46, d => {
  const B = C(236, 236, 242), BS = dk(B, .78), L = C(38, 40, 58), AZ = C(120, 205, 255);
  poly(d, [[44, 29], [49, 29], [49, 40], [51, 42], [45, 42]], BS);
  poly(d, [[15, 30], [20, 30], [18, 36], [20, 42], [15, 42], [13, 36]], BS);
  tubo(d, [[10, 23], [5, 21], [2, 15], [4, 9], [8, 7]], 2.4, 1.8, B);
  for (const [x, y] of [[4, 19], [2, 14], [5, 10]]) linM(d, x - 2, y, x + 2, y - 1, L, 1);
  ell(d, 8, 7, 1.8, 1.8, L);
  ell(d, 17, 25, 9, 9, B); ell(d, 31, 26, 15, 7.5, B); ell(d, 43, 23, 8.5, 9.5, B);
  ell(d, 30, 31, 12, 2.4, C(250, 250, 252));
  [[11, 6], [16, 8], [21, 6], [26, 8], [31, 7], [36, 8], [41, 6]].forEach(([x, l]) => listra(d, x, x < 14 || x > 40 ? 17 : 19, l, L));
  for (const x of [20, 30]) linM(d, x, 31, x + 1, 28, L);
  peca(d, () => { poly(d, [[12, 31], [19, 31], [17, 37], [20, 42], [13, 42], [11, 36]], B); ell(d, 16, 42, 4, 1.5, B); });
  linM(d, 12, 34, 16, 34, L);
  peca(d, () => { poly(d, [[40, 28], [47, 28], [46, 38], [49, 42], [41, 42], [41, 36]], B); ell(d, 46, 42, 4.5, 1.5, B); });
  linM(d, 41, 33, 45, 33, L);
  peca(d, () => {
    ell(d, 54, 20, 8, 7, B); ell(d, 50, 25, 4.5, 3, C(250, 250, 252)); ell(d, 61, 23, 4.5, 3.4, C(248, 246, 244));
    ell(d, 49, 13.5, 2.6, 2.6, B); ell(d, 55, 12.5, 2.6, 2.6, B);
  }, .62);
  set(d, 49, 13, C(225, 160, 170)); set(d, 55, 12, C(225, 160, 170));
  for (const y of [15, 17]) linM(d, 52, y, 56, y, L); linM(d, 54, 14, 54, 18, L);
  listra(d, 48, 17, 5, L); linM(d, 58, 17, 60, 19, L);
  lin(d, 56, 18, 59, 18, L); set(d, 57, 19, AZ); set(d, 58, 19, C(220, 245, 255));
  set(d, 65, 22, C(215, 125, 135)); linM(d, 61, 25, 65, 25, L);
}, [34, 43, 21, 2.5], d => { brilho(d, 57, 19, 5, C(120, 205, 255), 65); });

// ---------- Afogado do Pântano: sai da lama curvado, cabelo cobrindo o rosto, braço comprido esticado ----------
bicho('71_afogado', 34, 40, d => {
  const P = C(128, 158, 148), R = C(64, 84, 76), ALG = C(46, 96, 52), LAMA = C(62, 72, 46);
  ell(d, 16, 34, 13, 3, dk(LAMA, .85));
  lin(d, 11, 20, 7, 27, dk(P, .75), 2); lin(d, 7, 27, 8, 33, dk(P, .75), 2);
  poly(d, [[8, 17], [20, 14], [23, 24], [21, 35], [10, 35], [7, 27]], R);
  for (const [x, y] of [[10, 18], [14, 16], [19, 15]]) linM(d, x, y, x - 1, y + 9, ALG, 2);
  const CAB = C(30, 46, 36);
  peca(d, () => { ell(d, 22, 13, 5, 5, P); ell(d, 23, 17, 3, 1.6, dk(P, .9)); });
  peca(d, () => { ell(d, 21, 9.5, 5.6, 3.4, CAB); });
  for (const [x, y] of [[17, 20], [19, 18], [21, 16], [26, 15]]) lin(d, x + 1, 10, x, y, CAB);
  set(d, 24, 13, C(200, 255, 220)); set(d, 22, 13, C(90, 130, 110)); lin(d, 22, 17, 24, 17, C(40, 30, 30));
  peca(d, () => { tubo(d, [[20, 18], [25, 21], [30, 20]], 1.9, 1.6, P); });
  lin(d, 30, 20, 32, 18, P); lin(d, 30, 20, 33, 20, P); lin(d, 30, 20, 32, 22, P);
  for (const [x, y] of [[32, 24], [31, 26], [8, 36]]) set(d, x, y, C(120, 180, 170));
  peca(d, () => { ell(d, 16, 36, 15, 2.6, LAMA); for (const x of [6, 13, 22, 27]) set(d, x, 35, lt(LAMA, 1.3)); }, .7);
}, null, d => { brilho(d, 24, 13, 4, C(170, 255, 210), 70); });

// ---------- Grou Celeste: grou branco de pescoço escuro, asas com pontas de céu estrelado ----------
bicho('91_grou_celeste', 40, 46, d => {
  const B = C(238, 240, 248), N = C(36, 42, 78), OURO = C(232, 200, 110), EST = C(255, 248, 200);
  lin(d, 19, 32, 19, 43, C(70, 66, 80)); lin(d, 21, 32, 24, 36, C(70, 66, 80)); lin(d, 24, 36, 21, 38, C(70, 66, 80));
  poly(d, [[16, 22], [3, 7], [8, 17], [1, 21], [13, 28]], dk(B, .8));
  poly(d, [[3, 7], [8, 17], [1, 21], [5, 13]], N);
  poly(d, [[9, 26], [2, 31], [10, 30]], N);
  ell(d, 17, 26, 9, 6.5, B);
  tubo(d, [[23, 22], [26, 14], [24, 9], [27, 6]], 1.7, 1.5, N);
  ell(d, 29, 6, 2.8, 2.4, B); set(d, 29, 4, C(225, 50, 50)); set(d, 30, 4, C(225, 50, 50));
  lin(d, 32, 6, 38, 8, OURO); set(d, 30, 6, C(20, 20, 30));
  peca(d, () => {
    poly(d, [[15, 23], [31, 14], [27, 20], [35, 21], [24, 27], [15, 29]], B);
    poly(d, [[31, 14], [27, 20], [35, 21], [29, 18]], N);
  });
  for (const [x, y] of [[4, 10], [6, 15], [3, 20], [30, 16], [33, 20], [28, 19], [5, 29]]) set(d, x, y, EST);
}, [20, 43, 8, 1.8], d => { brilho(d, 30, 17, 5, C(200, 210, 255), 50); brilho(d, 5, 14, 5, C(200, 210, 255), 50); });

// ---------- Taotie, a Fera Devoradora (chefe 50): fera de obsidiana dos vasos de bronze ----------
// Cabeçorra baixa com dois chifres de carneiro, olhos saltados com aro de bronze, presas para cima,
// corpo com placas de bronze em espiral quadrada (padrão dos vasos antigos) e rachaduras de lava.
function espiral(d, x, y, c) { // espiral quadrada 7×7 (padrão de nuvem-trovão dos bronzes)
  for (const [a, b, c2, e] of [[0, 6, 6, 6], [6, 6, 6, 0], [6, 0, 0, 0], [0, 0, 0, 4], [0, 4, 4, 4], [4, 4, 4, 2], [4, 2, 2, 2]])
    linM(d, x + a, y + b, x + c2, y + e, c);
}
bicho('50_taotie', 72, 58, d => {
  const O = C(62, 56, 80), OE = dk(O, .76), BR = C(186, 142, 76), BRE = dk(BR, .7), LAVA = C(255, 130, 45), LAVA2 = C(255, 215, 110), DENTE = C(242, 236, 214);
  // patas do lado de longe
  poly(d, [[15, 37], [22, 37], [23, 44], [21, 50], [14, 50]], OE); poly(d, [[40, 39], [47, 39], [47, 50], [40, 50]], OE);
  // cauda grossa com tufo de fogo
  tubo(d, [[12, 31], [6, 28], [4, 22]], 3, 2, O);
  poly(d, [[1, 22], [3, 13], [5, 18], [7, 12], [8, 22]], LAVA); poly(d, [[3, 22], [5, 16], [7, 22]], LAVA2);
  // corpo pesado e corcunda
  ell(d, 28, 33, 17, 11, O); ell(d, 37, 27, 10, 8.5, O);
  for (const [x, y] of [[22, 22], [27, 20], [32, 19], [37, 18.5], [42, 19.5]]) { ell(d, x, y, 1.8, 1.8, BR); set(d, x - .5, y - .5, lt(BR, 1.3)); }   // cravos de bronze
  peca(d, () => { ell(d, 18, 30, 6.5, 6, BRE); }, .6); espiral(d, 15, 27, lt(BR, 1.15));                          // placa da anca
  peca(d, () => { ell(d, 33, 30, 6.5, 6, BRE); }, .6); espiral(d, 30, 27, lt(BR, 1.15));                          // placa do flanco
  for (const [a, b, c2, e] of [[14, 40, 20, 42], [20, 42, 27, 41], [27, 41, 33, 43], [33, 43, 40, 41], [24, 37, 27, 41]]) linM(d, a, b, c2, e, LAVA);
  // patas do lado de perto, com garras de bronze
  peca(d, () => { poly(d, [[19, 38], [27, 38], [28, 44], [26, 51], [18, 51]], O); poly(d, [[44, 38], [51, 38], [52, 51], [44, 51]], O); });
  for (const x of [18, 44]) for (let k = 0; k < 3; k++) { set(d, x + 1 + k * 3, 51, BR); set(d, x + 1 + k * 3, 52, BRE); }
  // chifre de longe
  tubo(d, [[52, 17], [49, 11], [51, 6], [56, 6], [57, 10]], 2.6, 1.5, BRE);
  // cabeçorra
  peca(d, () => { ell(d, 55, 27, 11, 10, O); ell(d, 63, 29, 5.5, 4.5, lt(O, 1.12)); }, .55);
  set(d, 66, 27, C(25, 20, 30)); set(d, 64, 27, C(25, 20, 30));
  // olhos saltados com aro de bronze
  ell(d, 52, 22, 3.6, 3.4, BR); ell(d, 52, 22, 2.6, 2.4, LAVA2, true); lin(d, 52, 20.5, 52, 23.5, C(110, 20, 10));
  ell(d, 59, 22.5, 3.2, 3, BRE); ell(d, 59, 22.5, 2.2, 2, LAVA2, true); lin(d, 59, 21.5, 59, 23.5, C(110, 20, 10));
  lin(d, 47, 18, 55, 17, dk(O, .45), 2); lin(d, 57, 18, 62, 19, dk(O, .45));                                  // sobrancelha pesada
  // bocarra: mandíbula de baixo aberta, dentes pendurados no focinho, presas subindo, lava no fundo da garganta
  poly(d, [[50, 33], [68, 32], [67, 43], [52, 39]], C(64, 12, 18));
  ell(d, 54, 35, 3.2, 2.2, LAVA, true); ell(d, 53.5, 35, 1.6, 1.1, LAVA2, true);
  ell(d, 60, 41, 5.5, 1.8, C(168, 58, 70)); lin(d, 57, 41, 63, 41, C(130, 40, 52));
  peca(d, () => { poly(d, [[49, 37], [53, 40], [68, 43], [68, 47.5], [53, 47.5], [48, 41]], lt(O, 1.06)); }, .55);
  lin(d, 53, 46.5, 66, 46, dk(O, .6));
  for (let x = 53; x <= 66; x += 3.3) poly(d, [[x, 32.4], [x + 1.2, x > 62 ? 37.5 : 35.5], [x + 2.4, 32.4]], DENTE);
  for (let x = 58; x <= 62; x += 3) poly(d, [[x, 43.4], [x + 1.2, 41], [x + 2.4, 43.4]], DENTE);
  poly(d, [[53.2, 43], [55, 35], [56.8, 43]], DENTE); poly(d, [[64.2, 44.5], [66, 35.5], [67.8, 44.5]], DENTE);   // presas para cima
  set(d, 54, 37, lt(DENTE, 1.1)); set(d, 65, 37.5, lt(DENTE, 1.1));
  lin(d, 69, 44, 69, 48, LAVA); set(d, 69, 49, LAVA2);                                                           // baba de lava
  // chifre de perto (carneiro, com anéis)
  peca(d, () => { tubo(d, [[48, 20], [42, 16], [41, 10], [45, 6], [49, 8], [48, 12]], 3, 1.6, BR); }, .55);
  for (const [x, y] of [[44, 17], [41, 12], [43, 7], [48, 9]]) set(d, x, y, BRE);
}, [34, 52, 28, 3], d => {
  brilho(d, 55, 35, 7, C(255, 130, 45), 60); brilho(d, 69, 49, 3, C(255, 130, 45), 70); brilho(d, 55, 22, 8, C(255, 170, 60), 45);
  brilho(d, 27, 41, 12, C(255, 110, 40), 35); brilho(d, 4, 16, 6, C(255, 130, 45), 60);
});

// ---------- Qilin do Trovão (chefe 90): corpo de cervo coberto de escamas, cabeça de dragão com chifres, crina de chamas, cascos fendidos sobre nuvens ----------
function escamas(d, x0, y0, x1, y1, c) { for (let y = y0; y <= y1; y += 3) for (let x = x0 + (y % 2) * 2; x <= x1; x += 4) { linM(d, x, y, x + 1, y + 1, c); linM(d, x + 1, y + 1, x + 2, y, c); } }
bicho('90_qilin_trovao', 70, 58, d => {
  const Q = C(66, 128, 192), QE = dk(Q, .78), OURO = C(240, 200, 100), CR = C(165, 236, 255), CASCO = C(44, 40, 60), NUV = C(220, 232, 250), RAIO = C(255, 240, 120);
  for (const [x, y, r] of [[16, 52, 5], [24, 53, 4], [40, 53, 5], [48, 52, 4]]) ell(d, x, y, r, r * .5, NUV);
  poly(d, [[22, 31], [26, 31], [25, 38], [27, 47], [23, 47], [21, 38]], QE); poly(d, [[22, 46], [28, 46], [28, 49], [22, 49]], CASCO);   // pata traseira (longe)
  tubo(d, [[46, 30], [51, 35], [49, 40]], 2.4, 2, QE); poly(d, [[47, 39], [52, 39], [52, 42], [47, 42]], CASCO);                    // pata dianteira erguida
  tubo(d, [[14, 27], [9, 26], [6, 21]], 1.6, 1.3, Q);                                                                              // cauda de boi
  for (const [x, y] of [[5, 19], [3, 16], [7, 16], [5, 13]]) ell(d, x, y, 2.2, 2.2, CR);
  ell(d, 19, 28, 7.5, 7.5, Q); ell(d, 31, 29, 14, 7, Q); ell(d, 43, 26, 7, 8.5, Q);
  ell(d, 31, 34, 11, 2.4, OURO); for (let x = 22; x <= 40; x += 3) linM(d, x, 33, x, 36, dk(OURO, .7));                          // barriga de placas douradas
  escamas(d, 14, 22, 48, 31, lt(Q, 1.3));
  for (let i = 0; i < 6; i++) { const x = 16 + i * 5; lin(d, x, 21, x - 2, 17, CR); set(d, x - 2, 16, OURO); }                   // crina nas costas
  for (let i = 0; i < 5; i++) { const x = 43 + i * 1.8, y = 22 - i * 2.8; lin(d, x, y, x - 7, y - 2, CR); lin(d, x - 7, y - 2, x - 9, y, OURO); }   // crina de chamas
  peca(d, () => { tubo(d, [[44, 22], [48, 15], [51, 10]], 4.2, 3.6, Q); });
  escamas(d, 44, 12, 52, 22, lt(Q, 1.3));
  peca(d, () => { ell(d, 53, 9, 5.5, 4.8, Q); poly(d, [[55, 6], [64, 8], [64, 12], [55, 13]], lt(Q, 1.12)); });                  // cabeça de dragão
  set(d, 63, 9, C(30, 40, 70)); lin(d, 57, 12, 64, 12, C(30, 40, 70)); set(d, 58, 13, C(240, 240, 230)); set(d, 62, 13, C(240, 240, 230));
  for (const [a, b, c2, e] of [[52, 5, 48, 0], [49, 2, 46, 2], [54, 5, 52, 0], [53, 2, 55, 0]]) lin(d, a, b, c2, e, OURO);         // chifres galhados
  lin(d, 63, 11, 69, 7, OURO); lin(d, 63, 12, 69, 16, OURO);                                                                       // bigodes
  lin(d, 56, 13, 55, 18, CR); lin(d, 58, 13, 58, 17, CR);                                                                          // barba
  set(d, 56, 8, RAIO); set(d, 57, 8, C(255, 255, 230));
  peca(d, () => { poly(d, [[17, 31], [23, 31], [22, 38], [24, 46], [19, 46], [17, 38]], Q); poly(d, [[38, 31], [44, 31], [43, 46], [39, 46]], Q); });
  for (const [x] of [[18], [38]]) { poly(d, [[x, 45], [x + 6, 45], [x + 6, 48], [x, 48]], CASCO); set(d, x + 3, 46, dk(CASCO, .5)); set(d, x + 3, 47, dk(CASCO, .5)); }
  for (const [x, y] of [[16, 36], [37, 36], [45, 34]]) { lin(d, x, y, x - 4, y - 2, CR); set(d, x - 5, y - 2, OURO); }              // chamas nas juntas
  for (const [x, y] of [[8, 40], [9, 41], [8, 42], [9, 43], [60, 30], [61, 31], [60, 32], [61, 33]]) set(d, x, y, RAIO);
}, null, d => { brilho(d, 51, 3, 6, C(255, 240, 120), 60); brilho(d, 57, 8, 4, C(255, 240, 120), 70); });

console.log('ok', fs.readdirSync(OUT).length);

// Os 8 peixes do jogo, cada um com o corpo da própria espécie (antes era o mesmo desenho com a cor trocada).
// Um peixe = perfil do corpo (altura acima/abaixo da espinha, do focinho à cauda), nadadeiras e padrão de escamas.
// O mesmo peixe é desenhado em dois tamanhos: ícone 16x16 (mochila) e nado 48x32 em 4 quadros (minijogo).
// Usado por minijogos.js (que grava os ícones, as tiras do nado e a prévia).
const fs = require('fs'), path = require('path');
const RAIZ = path.join(__dirname, '..', '..', '..'), B = require(path.join(RAIZ, 'Docs/Escolas/gerador/base.js'));
const clamp = (v, a, b) => Math.max(a, Math.min(b, v));
const mist = (a, b, t) => [0, 1, 2].map(i => Math.round(a[i] + (b[i] - a[i]) * t));
const h = (x, y, s = 0) => (B.hash(x * 7 + s * 131, y * 13 + s * 17) % 1000) / 1000;

function tela(w, hh) {
  const T = { w, h: hh, p: new Array(w * hh).fill(null) };
  T.set = (x, y, c, a = 255) => {
    x = Math.round(x); y = Math.round(y); if (!c || x < 0 || y < 0 || x >= w || y >= hh) return;
    const i = y * w + x, f = T.p[i]; if (a >= 255 || !f) { T.p[i] = [c[0], c[1], c[2], a]; return; }
    const t = a / 255; T.p[i] = [...mist(f, c, t), Math.max(f[3], a)];
  };
  T.get = (x, y) => (x >= 0 && y >= 0 && x < w && y < hh) ? T.p[y * w + x] : null;
  return T;
}
function contornar(T, cor, minimo = 100) {
  const c = T.p.slice();
  for (let y = 0; y < T.h; y++) for (let x = 0; x < T.w; x++) {
    if (c[y * T.w + x]) continue;
    if ([[1, 0], [-1, 0], [0, 1], [0, -1]].some(([a, b]) => { const X = x + a, Y = y + b; return X >= 0 && Y >= 0 && X < T.w && Y < T.h && c[Y * T.w + X] && c[Y * T.w + X][3] > minimo; })) T.set(x, y, cor);
  }
}
// valor do perfil em u (0..1), com curva suave entre os pontos
function perfil(v, u) {
  const n = v.length - 1, p = clamp(u, 0, 1) * n, i = Math.min(n - 1, Math.floor(p)), t = p - i;
  const a = v[Math.max(0, i - 1)], b = v[i], c = v[i + 1], d = v[Math.min(n, i + 2)];
  return 0.5 * ((2 * b) + (-a + c) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (-a + 3 * b - 3 * c + d) * t * t * t);
}
function dentro(pts, x, y) {
  let d = false;
  for (let i = 0, j = pts.length - 1; i < pts.length; j = i++) {
    const [xi, yi] = pts[i], [xj, yj] = pts[j];
    if ((yi > y) !== (yj > y) && x < (xj - xi) * (y - yi) / (yj - yi) + xi) d = !d;
  }
  return d;
}

// Nado: quadro 0..3. A cauda "encurta" quando vira para o fundo e a espinha ondula de leve.
const CAUDA = [1, 0.8, 0.62, 0.82];

// ---------------------------------------------------------------------------------------------------
// Espécies. Unidades = pixels do desenho grande (48x32, focinho em x 42). cores: do mais escuro ao mais claro.
// cima/baixo = perfil do corpo; cauda/nad = polígonos [x atrás do pé da cauda | u no corpo, y].
// ---------------------------------------------------------------------------------------------------
const ESPECIES = {
  Carpa_Prateada: {   // esguia, prata azulada, cauda bem bifurcada
    L: 27, nariz: 43, cima: [0.8, 4, 5.6, 5.8, 4.8, 3, 1.8], baixo: [0.8, 3.2, 4.8, 5, 4, 2.6, 1.8],
    cor: [[40, 48, 70], [84, 100, 134], [134, 152, 184], [190, 204, 224], [236, 242, 250]], ventre: [250, 250, 252], fin: [[96, 112, 146], [150, 166, 196]],
    cauda: [[[1, -1.5], [-9, -9], [-5, 0], [1, 0.5]], [[1, 1.5], [-9, 8], [-5, 0], [1, -0.5]]],
    nad: [[[0.42, -5], [0.56, -10], [0.68, -8], [0.72, -4]], [[0.66, 4], [0.76, 8], [0.84, 3]], [[0.44, 4], [0.52, 8], [0.58, 4]]], escama: 0.5,
  },
  Bagre_Lodo: {   // cabeça larga e chata, bigodes compridos, corpo que afina, pintas de lodo
    L: 29, nariz: 41, cima: [2.6, 5.2, 5.6, 4.8, 4, 3, 2], baixo: [2.4, 4.4, 5.4, 5.2, 3.8, 2.8, 2],
    cor: [[38, 28, 22], [74, 56, 40], [108, 84, 58], [142, 114, 80], [178, 150, 110]], ventre: [214, 196, 158], fin: [[70, 52, 38], [104, 80, 56]],
    cauda: [[[2, -2], [-5, -5.5], [-7, -2], [-7, 2], [-5, 5.5], [2, 2]]],
    nad: [[[0.3, -4.5], [0.4, -10], [0.46, -9], [0.48, -4]], [[0.52, 3], [0.6, 7.5], [0.86, 5.5], [0.95, 1.5]]],
    peito: [[0.28, 2.5], [0.46, 8], [0.5, 6], [0.36, 2]], pat: (u, v, x, y, o) => (v < 0.35 && h(Math.floor(x / 2), Math.floor(y / 2), 4) < 0.2) ? o.cor[1] : null,
    bigodes: [[[0, 1], [4, 2], [5, 6], [4, 9]], [[-1, 1.6], [1.5, 5], [1, 9]], [[-1, -1], [4, -3], [5.5, -6]]], olho: [0.15, -2.6], semEscama: true,
  },
  Carpa_Arrozal: {   // costas altas, dorsal comprida, escamas em rede verde-oliva e douradas
    L: 27, nariz: 42, cima: [1, 4.6, 8, 8.4, 6.4, 3.8, 2.2], baixo: [1, 4, 6, 6.2, 5, 3.2, 2.2],
    cor: [[58, 44, 20], [112, 88, 38], [164, 134, 62], [208, 180, 98], [238, 218, 148]], ventre: [248, 238, 200], fin: [[146, 86, 40], [194, 124, 58]],
    cauda: [[[1, -2], [-8, -8], [-6, -0.5], [1, 0.5]], [[1, 2], [-8, 8], [-6, 0.5], [1, -0.5]]],
    nad: [[[0.34, -7.5], [0.4, -12], [0.62, -10.5], [0.8, -7], [0.82, -3.5]], [[0.68, 4], [0.76, 8.5], [0.86, 3]], [[0.42, 5], [0.52, 9.5], [0.58, 5]]], escama: 1,
    bigodes: [[[-0.5, 1.4], [1, 3.5]]],
  },
  Perca_Jade: {   // dorsal de espinhos, listras verticais, nadadeiras alaranjadas
    L: 27, nariz: 42, cima: [0.8, 4.6, 7, 7, 5.4, 3.4, 2], baixo: [1.2, 4.4, 5.8, 5.6, 4.4, 3, 2],
    cor: [[16, 52, 40], [38, 98, 72], [78, 154, 112], [128, 204, 154], [190, 238, 200]], ventre: [236, 246, 214], fin: [[176, 74, 34], [232, 132, 58]],
    cauda: [[[1, -2], [-7, -7], [-6, 0], [1, 0.5]], [[1, 2], [-7, 7], [-6, 0], [1, -0.5]]],
    nad: [[[0.28, -6.5], [0.3, -13], [0.36, -9.6], [0.4, -13.5], [0.46, -9.6], [0.5, -12.5], [0.56, -8.6], [0.6, -10.5], [0.66, -5]], [[0.68, -4], [0.74, -8.5], [0.84, -6], [0.86, -3]], [[0.64, 4], [0.7, 9], [0.82, 3]], [[0.36, 5], [0.42, 10], [0.5, 5]]],
    pat: (u, v, x, y, o) => [0.3, 0.46, 0.62, 0.78].some(k => Math.abs(u - k + v * 0.02) < 0.032 * (1.25 - Math.max(0, v))) && v < 0.6 ? o.cor[1] : null, escama: 0.3,
  },
  Enguia_Lago: { enguia: true, cor: [[26, 34, 28], [50, 64, 50], [80, 98, 72], [118, 136, 96], [160, 172, 124]], ventre: [206, 204, 148], fin: [[44, 70, 62], [72, 108, 92]] },
  Carpa_Dourada: {   // redondinha, dourada, cauda em véu dupla
    L: 22, nariz: 43, cima: [1.2, 5.4, 8.2, 8.4, 6.2, 3.8, 2.4], baixo: [1.2, 4.8, 7.8, 8.2, 6, 3.4, 2.4],
    cor: [[118, 54, 14], [190, 98, 22], [234, 152, 40], [252, 198, 74], [255, 234, 144]], ventre: [255, 244, 190], fin: [[226, 112, 40], [255, 176, 84]],
    cauda: [[[1, -2], [-6, -9], [-14, -12], [-12, -6], [-9, -1], [1, 0.5]], [[1, 2], [-5, 9], [-13, 13], [-12, 6], [-9, 0], [1, -0.5]]],
    nad: [[[0.28, -7.5], [0.4, -13], [0.6, -12.5], [0.78, -8], [0.8, -4]], [[0.66, 6], [0.82, 12], [0.9, 10], [0.88, 3]], [[0.38, 7], [0.5, 13], [0.58, 11], [0.54, 7]]], escama: 1, veu: true,
  },
  Peixe_Lua: {   // corpo de lua cheia, facetas de cristal, cauda em lua crescente
    L: 22, nariz: 41, cima: [1.4, 7, 10, 10.6, 9, 5.4, 2], baixo: [1.4, 7, 10, 10.6, 9, 5.4, 2],
    cor: [[44, 62, 124], [86, 122, 190], [138, 182, 232], [194, 226, 252], [240, 250, 255]], ventre: [226, 240, 255], fin: [[112, 136, 218], [176, 198, 250]],
    crescente: true, nad: [[[0.56, -9], [0.82, -15], [0.96, -14], [0.8, -7]], [[0.56, 9], [0.82, 15], [0.96, 14], [0.8, 7]]],
    pat: (u, v, x, y, o) => { const a = x + y, b = x - y; return (a % 7 === 0 || (b + 70) % 9 === 0) && u > 0.26 ? o.cor[4] : ((Math.floor(a / 7) + Math.floor((b + 70) / 9)) % 3 === 0 && u > 0.26) ? o.cor[2] : null; }, semEscama: true, olho: [0.17, -1.5],
  },
  Koi_Espiritual: {   // branca com manchas vermelhas, nadadeiras longas e translúcidas, bigodes e brilho de Qi
    L: 25, nariz: 43, cima: [1, 4.4, 6.2, 6.4, 5, 3.2, 2], baixo: [1, 3.8, 5.4, 5.6, 4.4, 2.8, 2],
    cor: [[112, 84, 92], [176, 160, 172], [222, 212, 214], [246, 240, 234], [255, 253, 248]], ventre: [255, 255, 255], fin: [[170, 214, 214], [226, 246, 240]],
    cauda: [[[1, -1.6], [-7, -6], [-15, -13], [-13, -5], [-8, -0.5], [1, 0.5]], [[1, 1.6], [-7, 6], [-15, 11], [-12, 4], [-8, -0.5], [1, -0.5]]],
    nad: [[[0.34, -5.5], [0.44, -12], [0.7, -12], [0.86, -9], [0.74, -4]], [[0.66, 4], [0.9, 10], [0.96, 8], [0.84, 2.5]]],
    peito: [[0.28, 2.5], [0.44, 11], [0.62, 11], [0.42, 3]], veu: true, escama: 0.5,
    pat: (u, v, x, y, o) => { const m = (cu, cv, ru, rv) => ((u - cu) / ru) ** 2 + ((v - cv) / rv) ** 2 < 1; return (m(0.1, -0.7, 0.1, 0.65) || m(0.42, -0.65, 0.13, 0.95) || m(0.74, -0.35, 0.1, 0.9)) ? (v < -0.5 ? [244, 96, 64] : v < 0 ? [222, 58, 42] : [178, 36, 34]) : null; },
    bigodes: [[[-0.5, 1.2], [2, 2.5], [3, 5]], [[-0.5, 0.8], [3, 0.5], [4, -1]]], aura: [150, 250, 210],
  },
};

function nadadeira(T, pts, o, alfa = 255) {
  const xs = pts.map(p => p[0]), ys = pts.map(p => p[1]), n = pts.length;
  const bx = (pts[0][0] + pts[n - 1][0]) / 2, by = (pts[0][1] + pts[n - 1][1]) / 2, dist = Math.max(...pts.map(p => Math.hypot(p[0] - bx, p[1] - by)));
  for (let y = Math.floor(Math.min(...ys)); y <= Math.max(...ys) + 1; y++) for (let x = Math.floor(Math.min(...xs)); x <= Math.max(...xs) + 1; x++) {
    if (!dentro(pts, x + 0.01, y + 0.01)) continue;
    // raios: riscos em leque a partir da base da nadadeira
    const raioN = Math.floor(Math.atan2(y - by, x - bx) * (dist / 3.2)), borda = Math.hypot(x - bx, y - by) / dist;
    T.set(x, y, raioN & 1 ? (borda > 0.72 ? mist(o.fin[1], [255, 255, 255], 0.3) : o.fin[1]) : o.fin[0], alfa);
  }
}

// K = escala (1 no desenho grande); quadro do nado 0..3
function peixeGrande(nome, q) {
  const o = ESPECIES[nome], T = tela(48, 32), cy = 16, fase = q * Math.PI / 2;
  if (o.enguia) return enguia(T, o, fase, 43, 38, cy, 2.9, 3.4);
  const onda = u => Math.sin(fase - u * 2.6) * u * u * 1.4;
  const pe = o.nariz - o.L, sx = CAUDA[q], yCauda = cy + onda(1);
  // cauda atrás
  if (o.crescente) {
    for (let y = -9; y <= 9; y++) for (let x = -13; x <= 2; x++) {
      const X = x / sx, d1 = Math.hypot(X + 3.2, y), d2 = Math.hypot(X + 8.5, y); if (d1 > 8.6 || d2 < 7.6) continue;
      T.set(pe + x, yCauda + y, d1 > 7.2 ? o.cor[2] : (x + y) % 3 === 0 ? o.cor[4] : o.cor[3]);
    }
  } else for (const c of o.cauda) nadadeira(T, c.map(([x, y]) => [pe + (x > 0 ? x : x * sx), yCauda + y * (o.veu ? 1 + (1 - sx) * 0.25 : 1)]), o, o.veu ? 235 : 255);
  const mov = Math.sin(fase) * 0.8;
  for (const f of o.nad) nadadeira(T, f.map(([u, y], i) => [o.nariz - u * o.L - (i > 0 && i < f.length - 1 ? mov : 0), cy + onda(u) + y]), o, o.veu ? 235 : 255);
  // corpo
  for (let x = pe; x <= o.nariz; x++) {
    const u = (o.nariz - x) / o.L, t = perfil(o.cima, u), b = perfil(o.baixo, u), s = cy + onda(u);
    for (let y = Math.round(s - t); y <= Math.round(s + b); y++) {
      const v = y < s ? (y - s) / Math.max(1, t) : (y - s) / Math.max(1, b);
      let c = v < -0.86 ? o.cor[2] : v < -0.45 ? o.cor[3] : v < -0.2 ? (u > 0.22 && u < 0.7 ? o.cor[4] : o.cor[3]) : v < 0.22 ? o.cor[3] : v < 0.62 ? o.cor[2] : o.ventre;
      if (v < -0.62 && u > 0.3) c = o.cor[2];                                   // costas mais escuras
      if (v > 0.86) c = mist(o.ventre, o.cor[2], 0.45);                          // sombra embaixo do ventre
      if (u > 0.86) c = mist(c, o.cor[1], 0.35);                                // pé da cauda na sombra
      const p = o.pat && o.pat(u, v, x, y, o); if (p) c = p;
      else if (!o.semEscama && u > 0.3 && u < 0.92 && Math.abs(v) < 0.75) {     // escamas: arquinhos em fileiras alternadas
        const m = (x + (((y % 4) + 4) % 4 < 2 ? 0 : 2)) % 4;
        if (m === 0 && y % 2 === 0) c = mist(c, o.cor[1], 0.22 + 0.4 * o.escama);
        else if (m === 1 && y % 2 === 0) c = mist(c, o.cor[4], 0.5);
      }
      T.set(x, y, c);
    }
  }
  // guelra (arco), olho, boca
  const ug = 0.27, xg = o.nariz - ug * o.L, sg = cy + onda(ug), hg = perfil(o.cima, ug);
  for (let i = -Math.floor(hg * 0.6); i <= Math.floor(hg * 0.6); i++) T.set(xg - Math.round(1.6 * Math.sqrt(Math.max(0, 1 - (i / hg) ** 2))), sg + i, o.cor[1]);
  if (o.peito) nadadeira(T, o.peito.map(([u, y], i) => [o.nariz - u * o.L - (i === 1 || i === 2 ? mov * 1.5 : 0), cy + onda(u) + y]), o);
  else { const bx = Math.round(o.nariz - 0.36 * o.L), by = Math.round(cy + 1.5); for (let i = 0; i < 5; i++) for (let j = 0; j <= Math.min(i, 3); j++) T.set(bx - i, by + j + (mov > 0.3 && i > 2 ? 1 : 0), j === 0 ? o.cor[1] : (i + j) % 2 ? o.fin[1] : o.fin[0]); }
  const [uo, vo] = o.olho || [0.15, -1.2], xo = Math.round(o.nariz - uo * o.L), yo = Math.round(cy + vo);
  for (const [a, b] of [[-1, 0], [0, -1], [1, -1], [2, 0], [-1, 1], [2, 1], [0, 2], [1, 2]]) if (T.get(xo + a, yo + b)) T.set(xo + a, yo + b, o.cor[4]);
  for (const [a, b] of [[0, 0], [1, 0], [0, 1], [1, 1]]) T.set(xo + a, yo + b, [18, 14, 18]);
  T.set(xo, yo, [255, 255, 255]);
  const xb = o.nariz; T.set(xb - 1, cy + 1, o.cor[1]); T.set(xb - 2, cy + 2, o.cor[1]);
  contornar(T, o.cor[0]);
  for (const b of o.bigodes || []) fio(T, b.map(([x, y], i) => [o.nariz + x, cy + y + (i === b.length - 1 ? mov : 0)]), mist(o.cor[0], o.cor[2], 0.35));
  return T;
}
function fio(T, pts, cor) {
  for (let i = 0; i < pts.length - 1; i++) { const [a, b] = pts[i], [c, d] = pts[i + 1], n = Math.ceil(Math.max(Math.abs(c - a), Math.abs(d - b)) * 2); for (let k = 0; k <= n; k++) T.set(a + (c - a) * k / n, b + (d - b) * k / n, cor); }
}
// Enguia: corpo comprido em onda (a onda corre da cabeça para a cauda), com a nadadeira contínua nas costas.
function enguia(T, o, fase, nariz, L, cy, r, amp, pequeno = false) {
  const meio = u => cy + Math.sin(u * 7.2 - fase) * amp * (0.25 + u * 0.75), raio = u => u < 0.12 ? r * (0.2 + 0.85 * Math.sqrt(u / 0.12)) : r * (1.05 - u * 0.72);
  for (let x = nariz - L; x <= nariz; x++) { const u = (nariz - x) / L, s = meio(u), R = raio(u); if (u > 0.2) { T.set(x, s - R - (pequeno ? 0.6 : 1), o.fin[1]); if (!pequeno) { T.set(x, s - R - 2, x % 3 === 0 ? o.fin[0] : o.fin[1]); if (u > 0.45) T.set(x, s + R + 1, o.fin[0]); } } }
  for (let x = nariz - L; x <= nariz; x++) {
    const u = (nariz - x) / L, s = meio(u), R = raio(u);
    for (let y = Math.round(s - R); y <= Math.round(s + R); y++) { const v = (y - s) / Math.max(0.8, R); T.set(x, y, v < -0.5 ? o.cor[3] : v < -0.1 ? (Math.floor(x / 3) % 3 === 0 ? o.cor[3] : o.cor[4]) : v < 0.5 ? (h(x, y, 2) < 0.15 ? o.cor[1] : o.cor[2]) : (u < 0.6 ? o.ventre : o.cor[1])); }
  }
  const s = meio(0.1); T.set(nariz - (pequeno ? 1 : 4), s - (pequeno ? 0.4 : 1), [18, 14, 18]); if (!pequeno) { T.set(nariz - 5, s - 1, [236, 214, 90]); T.set(nariz - 1, s + 1, o.cor[0]); T.set(nariz - 2, s + 1, o.cor[0]); T.set(nariz - 8, s, o.cor[1]); T.set(nariz - 8, s + 1, o.cor[1]); }
  contornar(T, o.cor[0]); return T;
}

const ICONES = require('./icones_peixes.js');
function icone(nome) {
  const o = ESPECIES[nome], T = tela(16, 16);
  const C = { K: o.cor[0], 1: o.cor[1], 2: o.cor[2], 3: o.cor[3], 4: o.cor[4], V: o.ventre, f: o.fin[0], F: o.fin[1], o: [18, 14, 18], b: [255, 255, 255], g: mist(o.cor[1], o.cor[2], 0.4), r: [178, 36, 34], R: [232, 72, 50], w: [255, 255, 255] };
  ICONES[nome].forEach((l, y) => { if (l.length !== 16) console.log('linha torta', nome, y, l.length); [...l].forEach((ch, x) => { if (C[ch]) T.set(x, y, C[ch]); }); });
  return T;
}

module.exports = { icone, ESPECIES, peixeGrande, tela, contornar, clamp, mist, h, dentro, B, RAIZ };

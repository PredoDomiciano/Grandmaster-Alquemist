// Prévia dos dojos das 3 escolas marciais, em pixel art por código (PPU 16, vista 3/4: frente + lateral direita
// subindo 1 px a cada 2, luz de cima/esquerda, sombra de contato, contorno na cor escura de cada parte).
// Cada escola tem um prédio com cara própria (pedido do Diogo, 17/12: "os dojos não são para ser iguais a qualquer casa"):
//  - Espada (Yun Feng): Pavilhão da Espada Celeste — terraço de mármore branco em dois níveis com balaustrada,
//    telhado duplo de telhas azuis vidradas, paredes brancas com colunas índigo, portal redondo (lua) e uma
//    espada gigante cravada na cumeeira;
//  - Corpo (Tie Shan): Salão do Punho de Ferro — baixo e largo, alicerce de pedras brutas, paredes de blocos de
//    pedra e madeira escura, frente aberta (vê-se o saco de pancada lá dentro), colunas amarradas com corda,
//    telhado pesado de ferro com cravos, disco de bronze com o punho, faixas cor de ferrugem e pesos de pedra;
//  - Cinco Elementos (Lan Yue): Templo do Grande Ciclo — salão retangular no estilo das casas, telhado e colunas
//    de jade, faixa com as cinco cores, porta de laca preta com o disco do ciclo (terra no centro), lanternas dos
//    outros quatro elementos e um pagode de 4 andares atrás com a pérola dos cinco elementos. (O templo redondo
//    em anéis foi recusado em 17/12: "desconexo com o estilo das casas".)
// Rodar na raiz: node Docs/Escolas/gerador/dojos.js  → Docs/Escolas/previas/Dojo_<nome>.png (1×) e
// Prints/previa_dojos.png (3×, sobre grama, com a jogadora e a casa grande para comparar o tamanho).
// Com --assets grava também Assets/Tiles/Art/Dojos/Dojo_<nome>.png e Dojos_medidas.json (paredes e porta, em px,
// lidas pelo Editor/ArteDojos.cs para montar o colisor e a porta de cada prefab).
// As funções de desenho são exportadas (require) para o interiores_dojos.js.
const fs = require('fs'), path = require('path');
const RAIZ = path.join(__dirname, '..', '..', '..'), B = require(path.join(__dirname, 'base.js'));
const h = (x, y, s = 0) => (B.hash(x * 7 + s * 131, y * 13 + s * 17) % 1000) / 1000;
const clamp = (v, a, b) => Math.max(a, Math.min(b, v));
function mancha(x, y, n, s) {
  const gx = Math.floor(x / n), gy = Math.floor(y / n), fx = (((x % n) + n) % n) / n, fy = (((y % n) + n) % n) / n;
  const a = h(gx, gy, s), b = h(gx + 1, gy, s), c = h(gx, gy + 1, s), d = h(gx + 1, gy + 1, s);
  return (a * (1 - fx) + b * fx) * (1 - fy) + (c * (1 - fx) + d * fx) * fy;
}
const BAYER = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]];
const dither = (x, y, t) => t * 16 > BAYER[((y % 4) + 4) % 4][((x % 4) + 4) % 4] + 0.5;
const esc = (c, k) => c.map(v => clamp(Math.round(v * k), 0, 255));
const misturar = (a, b, t) => a.map((v, i) => Math.round(v * (1 - t) + b[i] * t));

// ---------- paleta ----------
const TELHA = {
  azul: [[16, 26, 54], [28, 48, 96], [44, 78, 142], [74, 118, 188], [150, 188, 236]],
  ferro: [[22, 20, 22], [40, 38, 42], [60, 58, 62], [84, 80, 84], [118, 112, 112]],
  jade: [[14, 46, 42], [24, 80, 70], [40, 118, 96], [72, 160, 126], [136, 206, 170]],
};
const CONT = [32, 22, 20], OURO = [228, 184, 86], OURO_C = [255, 226, 140], OURO_E = [150, 106, 40];
const PRATA = [[60, 66, 78], [118, 128, 142], [176, 186, 198], [226, 234, 242], [255, 255, 255]];
const MARM = [[108, 110, 118], [150, 152, 160], [190, 192, 198], [222, 222, 226], [244, 244, 246]];
const PED = [[70, 68, 66], [98, 94, 90], [126, 122, 116], [154, 150, 142], [184, 180, 170]];
const MAD = [[40, 24, 18], [64, 40, 28], [92, 60, 40], [124, 86, 56], [156, 114, 76]];
const INDIGO = [[22, 26, 54], [36, 44, 86], [54, 66, 120], [86, 102, 160]];
const REB = [[196, 196, 200], [220, 220, 224], [236, 236, 240], [248, 248, 250]];
const PAPEL = [[208, 210, 220], [232, 236, 244], [246, 248, 252]], TRELA = [42, 52, 84];
const FERR = [[96, 34, 18], [150, 62, 28], [196, 98, 44], [232, 146, 80]];
const BRONZE = [[86, 52, 22], [136, 88, 36], [184, 130, 58], [226, 178, 96]];
const CORDA = [[120, 92, 54], [176, 144, 96], [214, 188, 136]];
const JADEP = [[22, 70, 64], [36, 108, 96], [60, 150, 128], [112, 196, 170]];
const VERM = [[92, 18, 18], [146, 32, 28], [184, 54, 44], [222, 96, 72]];
const ELEM = { madeira: [64, 150, 70], fogo: [212, 58, 40], terra: [214, 168, 58], metal: [226, 228, 232], agua: [40, 58, 96] };

function tela(w, hh) {
  const T = { w, h: hh, p: new Array(w * hh).fill(null) };
  T.set = (x, y, c, a = 255) => { x = Math.round(x); y = Math.round(y); if (!c || x < 0 || y < 0 || x >= w || y >= hh) return;
    if (a >= 255) { T.p[y * w + x] = [c[0], c[1], c[2], 255]; return; }
    const f = T.p[y * w + x]; if (f && f[3] === 255) { T.p[y * w + x] = [...misturar(f, c, a / 255), 255]; return; }
    T.p[y * w + x] = [c[0], c[1], c[2], Math.max(a, f ? f[3] : 0)]; };
  T.get = (x, y) => (x >= 0 && y >= 0 && x < w && y < hh) ? T.p[y * w + x] : null;
  T.ret = (xa, ya, xb, yb, c) => { for (let y = Math.round(ya); y <= Math.round(yb); y++) for (let x = Math.round(xa); x <= Math.round(xb); x++) T.set(x, y, typeof c === 'function' ? c(x, y) : c); };
  return T;
}
// Contorno na cor escura do próprio objeto: o pixel da borda (vizinho transparente) escurece.
function contornar(T) {
  const borda = [];
  for (let y = 0; y < T.h; y++) for (let x = 0; x < T.w; x++) {
    const c = T.get(x, y); if (!c || c[3] < 255) continue;
    for (const [dx, dy] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) { const v = T.get(x + dx, y + dy); if (!v || v[3] < 200) { borda.push([x, y]); break; } }
  }
  for (const [x, y] of borda) { const c = T.get(x, y); T.p[y * T.w + x] = [...esc(c, 0.5), 255]; }
}
// Sombra de contato no chão (elipse achatada, mais forte perto da base e para a direita).
function sombra(T, cx, cy, rx, ry, a = 110) {
  for (let y = Math.floor(cy - ry); y <= cy + ry; y++) for (let x = Math.floor(cx - rx); x <= cx + rx; x++) {
    const d = ((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2; if (d > 1) continue;
    T.set(x, y, [16, 26, 16], Math.round(a * (1 - d * 0.7)));
  }
}

// ---------- telhado de quatro águas com beiral curvo (o mesmo das casas novas, com paleta e opções) ----------
function telhado(T, R, { cx, yE, eave, topo, RH, lift, ladoD, cumeeira = true, remate = true, cravos = false, pontaCor = OURO }) {
  const yR = yE - RH, tt = t => Math.min(1, t / (1 - (lift + 1) / RH)), largura = t => topo + 1 + (eave - topo - 1) * Math.pow(tt(t), 1.3);
  const hipE = t => topo + (eave - 9 - topo) * Math.pow(tt(t), 1.3), hipD = t => topo + (eave - ladoD - topo) * Math.pow(tt(t), 1.3);
  const beiral = x => yE - Math.round(lift * Math.pow(Math.abs(x - cx) / eave, 3));
  for (let y = yR; y <= yE; y++) { const t = (y - yR) / RH, half = largura(t);
    for (let x = Math.ceil(cx - half); x <= cx + half; x++) {
      const by = beiral(x); if (y > by) continue;
      const dx = x - cx; let i;
      if (dx > hipD(t)) i = [0, 1, 2, 1][(((x - y) % 4) + 4) % 4];
      else if (dx < -hipE(t)) i = [1, 2, 3, 3][(((x + y) % 4) + 4) % 4];
      else { i = [1, 2, 3, 2][(((x - Math.round(cx)) % 4) + 4) % 4]; if ((y - yR) % 5 === 4 && i > 1) i--; }
      if (y === by) i = 0;
      else if (y === by - 1) i = (((x - Math.round(cx)) % 4) + 4) % 4 === 2 ? 4 : 1;
      else if (y === by - 2 && i > 1) i--;
      let c = R[i];
      if (cravos && y < by - 2 && (y - yR) % 5 === 2 && (((x - Math.round(cx)) % 8) + 8) % 8 === 4 && dx <= hipD(t)) c = BRONZE[2];
      T.set(x, y, c);
    }
    for (const [fx, s] of [[cx - hipE(t), -1], [cx + hipD(t), 1]]) { if (y > beiral(Math.round(fx))) continue; T.set(fx, y, R[0]); T.set(fx + s, y, R[0]); T.set(fx - s, y, R[s < 0 ? 3 : 2]); }
  }
  for (const s of [-1, 1]) { const ex = Math.round(cx + s * eave), ey = beiral(ex), n = lift > 2 ? 4 : 2;
    for (let i = 0; i < n; i++) { T.set(ex + s * i, ey - i, R[0]); T.set(ex + s * i, ey - i - 1, R[2]); } T.set(ex + s * n, ey - n - 1, pontaCor); }
  if (!cumeeira) return yR;
  T.ret(Math.round(cx - topo - 2), yR - 3, Math.round(cx + topo + 2), yR, (x, y) => y === yR - 3 ? R[3] : y === yR - 2 ? R[2] : y === yR - 1 ? R[1] : R[0]);
  for (const s of [-1, 1]) { const ex = Math.round(cx + s * (topo + 2));
    for (let i = 0; i < 4; i++) { T.set(ex + s * i, yR - 3 - i, R[1]); T.set(ex + s * i, yR - 2 - i, R[0]); T.set(ex + s * (i + 1), yR - 2 - i, R[0]); }
    T.set(ex + s * 3, yR - 7, pontaCor); T.set(ex + s * 4, yR - 7, esc(pontaCor, 0.7)); }
  if (remate) { const m = Math.round(cx); T.ret(m - 1, yR - 5, m + 1, yR - 4, OURO); T.set(m, yR - 6, OURO); T.set(m - 2, yR - 4, OURO_E); T.set(m + 2, yR - 4, OURO_E); }
  return yR;
}

// Caixa (plataforma, parede) em 3/4: frente de x0 a x1 entre yTopo e yBase, lateral com profundidade D.
// cor(face, u, v, x, y): face = 'frente' | 'lado' | 'topo'; u/v = coordenadas na face.
function caixa(T, x0, x1, yTopo, yBase, D, cor) {
  const sobe = i => Math.floor(i / 2);
  for (let i = D - 1; i >= 0; i--) for (let y = yTopo; y <= yBase; y++) T.set(x1 + 1 + i, y - sobe(i), cor('lado', i, y - yTopo, x1 + 1 + i, y));
  for (let i = 0; i < D; i++) for (let x = x0 + sobe(i) * 2 - 0; x <= x1 + i; x++) { const y = yTopo - 1 - sobe(i); if (x - i >= x0 && x - i <= x1) T.set(x, y, cor('topo', x - i - x0, i, x, y)); }
  for (let y = yTopo; y <= yBase; y++) for (let x = x0; x <= x1; x++) T.set(x, y, cor('frente', x - x0, y - yTopo, x, y));
}
// Pedra em blocos (frente) com junta e variação.
function blocos(u, v, lb, ab, s, P) {
  const f = Math.floor(v / ab), bx = Math.floor((u + (f % 2) * (lb >> 1)) / lb);
  if (v % ab === 0 || (u + (f % 2) * (lb >> 1)) % lb === 0) return P[0];
  const t = h(bx, f, s); return t < 0.25 ? P[1] : t > 0.8 ? P[3] : P[2];
}
function degraus(T, xa, xb, yTopo, n, P) {   // escada de frente, n degraus de 2 px
  for (let k = 0; k < n; k++) { const y = yTopo + k * 2, d = k; T.ret(xa - d, y, xb + d, y, P[4]); T.ret(xa - d, y + 1, xb + d, y + 1, P[2]); T.set(xa - d - 1, y, P[0]); T.set(xa - d - 1, y + 1, P[0]); T.set(xb + d + 1, y, P[1]); T.set(xb + d + 1, y + 1, P[1]); }
}
function lanterna(T, lx, ly, cor = [210, 46, 36]) {
  const L = esc(cor, 1.3), E = esc(cor, 0.7);
  T.set(lx + 2, ly - 2, CONT); T.set(lx + 2, ly - 1, CONT); T.ret(lx + 1, ly, lx + 3, ly, OURO);
  T.ret(lx, ly + 1, lx + 4, ly + 5, (x, y) => (x === lx || x === lx + 4) ? ((y === ly + 1 || y === ly + 5) ? null : E) : x === lx + 2 ? L : cor);
  T.ret(lx + 1, ly + 6, lx + 3, ly + 6, OURO); T.set(lx + 2, ly + 7, OURO_E); T.set(lx + 2, ly + 8, cor);
}

// =====================================================================================================
// 1) Escola da Espada — Pavilhão da Espada Celeste
// =====================================================================================================
function dojoEspada() {
  const W = 120, D = 20, WH = 44, L = 200, A = 214, T = tela(L, A);
  const x0 = 34, x1 = x0 + W - 1, yBase = A - 6;
  sombra(T, x0 + W / 2 + 12, yBase - 4, W / 2 + 30, 9);
  // terraço em dois níveis de mármore, com balaustrada
  const terraco = (xa, xb, yt, yb, dd) => caixa(T, xa, xb, yt, yb, dd, (f, u, v, x, y) => {
    if (f === 'topo') return h(x, y, 4) < 0.1 ? MARM[3] : (u + v * 2) % 14 === 0 ? MARM[2] : MARM[4];
    if (f === 'lado') return v === 0 ? MARM[3] : u % 10 === 0 ? MARM[0] : MARM[1];
    if (v === 0) return MARM[4]; if (v === yb - yt) return MARM[0]; if (v === 1) return MARM[3];
    return (u % 16 === 0 || v % 6 === 0) ? MARM[1] : mancha(x, y, 6, 2) > 0.7 ? MARM[3] : MARM[2];
  });
  terraco(x0 - 22, x1 + 22, yBase - 9, yBase, D + 6);
  terraco(x0 - 10, x1 + 10, yBase - 19, yBase - 10, D + 2);
  // balaustradas brancas nas bordas dos dois níveis (com vão no meio para a escada)
  const meio = Math.round((x0 + x1) / 2);
  for (const [xa, xb, y] of [[x0 - 22, x1 + 22, yBase - 10], [x0 - 10, x1 + 10, yBase - 20]]) {
    for (let x = xa; x <= xb; x++) { if (Math.abs(x - meio) < 16) continue;
      T.set(x, y - 6, MARM[4]); T.set(x, y - 5, MARM[2]);
      if ((x - xa) % 6 === 0) { T.ret(x, y - 7, x + 1, y - 1, (xx) => xx === x ? MARM[4] : MARM[1]); T.set(x, y - 8, MARM[3]); }
      else if ((x - xa) % 2 === 0) T.ret(x, y - 4, x, y - 1, MARM[2]);
    }
  }
  degraus(T, meio - 14, meio + 14, yBase - 9, 5, MARM);
  degraus(T, meio - 12, meio + 12, yBase - 19, 5, MARM);
  // parede lateral (índigo + reboco)
  const yW1 = yBase - 21, yW0 = yW1 - WH + 1, sobe = i => Math.floor(i / 2);
  for (let i = 0; i < D; i++) for (let y = yW0; y <= yW1; y++) {
    const x = x1 + 1 + i, yy = y - sobe(i); let c = mancha(x, y, 6, 3) > 0.6 ? REB[1] : REB[0];
    if (y > yW1 - 6) c = MARM[1]; if (y < yW0 + 12) c = esc(REB[0], 0.8); if (y < yW0 + 5) c = MAD[0];
    if (i === D - 1 || i === D - 2) c = INDIGO[i === D - 1 ? 0 : 1];
    T.set(x, yy, c);
  }
  // janela redonda na lateral
  { const cx = x1 + 10, cy = yW0 + 24 - 5; for (let dy = -5; dy <= 5; dy++) for (let dx = -4; dx <= 4; dx++) { const r = Math.hypot(dx * 1.2, dy); if (r > 5.6) continue;
    T.set(cx + dx, cy + dy - Math.round(dx / 2), r > 4.4 ? INDIGO[0] : (dx === 0 || dy === 0 || Math.abs(dx) === Math.abs(dy)) ? TRELA : PAPEL[0]); } }
  // parede da frente: reboco branco, base de mármore
  T.ret(x0, yW0, x1, yW1, (x, y) => {
    if (y > yW1 - 6) return y === yW1 - 5 ? MARM[4] : MARM[2];
    if (y < yW0 + 5) return MAD[0]; if (y < yW0 + 12) return REB[0];
    const m = mancha(x, y, 7, 1); return m > 0.66 ? REB[3] : m < 0.3 ? REB[1] : REB[2];
  });
  // faixa pintada sob o beiral (azul e prata, com nuvens)
  const vigaY = yW0 + 5;
  T.ret(x0, vigaY, x1, vigaY + 5, (x, y) => { if (y === vigaY || y === vigaY + 5) return INDIGO[0]; const k = (x - x0) % 10;
    if (k === 4 || k === 5) return PRATA[3]; if (y === vigaY + 1) return INDIGO[3]; return k < 2 || k > 7 ? INDIGO[2] : INDIGO[1]; });
  for (let i = 0; i < D; i++) for (let y = vigaY; y <= vigaY + 5; y++) T.set(x1 + 1 + i, y - sobe(i), y === vigaY || y === vigaY + 5 ? INDIGO[0] : INDIGO[1]);
  // colunas índigo com base de mármore e capitel prateado
  const cols = [x0, x0 + 26, x1 - 29, x1 - 3];
  for (const c of cols) { T.ret(c, vigaY + 6, c + 3, yW1 - 6, (x) => [INDIGO[2], INDIGO[3], INDIGO[1], INDIGO[0]][x - c]); T.ret(c - 1, vigaY + 6, c + 4, vigaY + 7, PRATA[2]); T.ret(c - 1, yW1 - 7, c + 4, yW1 - 6, MARM[3]); }
  // painéis de treliça entre as colunas (papel azulado)
  for (const [a, b] of [[x0 + 5, x0 + 24], [x1 - 24, x1 - 5]]) T.ret(a, vigaY + 10, b, yW1 - 9, (x, y) => {
    if (x === a || x === b || y === vigaY + 10 || y === yW1 - 9) return INDIGO[0];
    const rx = x - a, ry = y - vigaY - 10; if ((rx + ry) % 6 === 0 || (rx - ry + 60) % 6 === 0) return TRELA;
    return y > yW1 - 14 ? PAPEL[0] : mancha(x, y, 5, 9) > 0.6 ? PAPEL[2] : PAPEL[1]; });
  // portal redondo (lua) no meio, com o salão escuro lá dentro e o tatame
  { const cx = meio, cy = yW1 - 14, r = 14;
    for (let y = cy - r - 2; y <= yW1 - 6; y++) for (let x = cx - r - 2; x <= cx + r + 2; x++) {
      const d = Math.hypot(x - cx, Math.min(0, y - cy)); if (d > r + 2) continue; if (y > yW1 - 6) continue;
      if (d > r) { T.set(x, y, d > r + 1 ? INDIGO[0] : PRATA[2]); continue; }
      const fundo = y > yW1 - 12 ? (y % 2 ? [150, 140, 96] : [170, 160, 110]) : (h(x, y, 30) < 0.1 ? [44, 40, 58] : [30, 28, 44]);
      T.set(x, y, fundo);
    }
    // pergaminho com a espada pendurado no fundo do salão
    T.ret(cx - 3, cy - 9, cx + 3, cy + 3, PAPEL[1]); T.ret(cx - 4, cy - 10, cx + 4, cy - 10, MAD[1]); T.ret(cx - 4, cy + 4, cx + 4, cy + 4, MAD[1]);
    T.ret(cx, cy - 8, cx, cy + 1, PRATA[1]); T.ret(cx - 1, cy - 2, cx + 1, cy - 2, OURO_E);
    // placa acima do portal
    T.ret(cx - 12, vigaY + 6, cx + 12, vigaY + 11, (x, y) => (y === vigaY + 6 || y === vigaY + 11 || x === cx - 12 || x === cx + 12) ? OURO_E : INDIGO[0]);
    for (let x = cx - 8; x <= cx + 8; x += 4) { T.set(x, vigaY + 8, PRATA[3]); T.set(x + 1, vigaY + 9, PRATA[2]); }
  }
  // estandartes azuis com a espada branca, ao lado do portal
  for (const bx of [meio - 26, meio + 22]) { T.ret(bx, vigaY + 7, bx + 4, vigaY + 7, OURO_E);
    T.ret(bx, vigaY + 8, bx + 4, vigaY + 26, (x, y) => x === bx ? INDIGO[3] : x === bx + 4 ? INDIGO[0] : INDIGO[2]);
    T.set(bx + 1, vigaY + 27, INDIGO[1]); T.set(bx + 3, vigaY + 27, INDIGO[1]);
    T.ret(bx + 2, vigaY + 11, bx + 2, vigaY + 22, PRATA[3]); T.ret(bx + 1, vigaY + 19, bx + 3, vigaY + 19, PRATA[2]); }
  // telhado duplo azul
  const cx = (x0 + x1) / 2 + D / 2, eave = W / 2 + 14 + D / 2, yE = yW0 + 3;
  const yTopo = telhado(T, TELHA.azul, { cx, yE, eave, topo: W * 0.36 + 3, RH: 24, lift: 6, ladoD: D + 10, cumeeira: false, pontaCor: PRATA[3] });
  const uw = W * 0.34, ya = yTopo - 9;
  T.ret(Math.round(cx - uw), ya, Math.round(cx + uw), yTopo, (x, y) => { const rx = x - Math.round(cx - uw);
    if (y === yTopo) return INDIGO[0]; if (y <= ya + 1) return REB[0];
    if (rx % 12 < 2 || x >= Math.round(cx + uw) - 1) return rx % 12 === 0 ? INDIGO[2] : INDIGO[1];
    return (rx % 3 === 0 || (y - ya) % 3 === 1) ? TRELA : PAPEL[1]; });
  const yR = telhado(T, TELHA.azul, { cx, yE: ya + 2, eave: uw + 13, topo: uw * 0.45, RH: 28, lift: 6, ladoD: 12, remate: false, pontaCor: PRATA[3] });
  // espada gigante cravada na cumeeira (lâmina prateada, guarda e cabo dourados, borla azul)
  { const m = Math.round(cx), base = yR - 3, comp = 30;
    for (let y = base - comp; y <= base; y++) { const ponta = base - comp; const w = y < ponta + 3 ? 0 : 1;
      T.set(m - 1 - w, y, PRATA[3]); T.set(m - 1, y, PRATA[3]); T.set(m, y, y % 5 === 0 ? PRATA[4] : PRATA[2]); T.set(m + 1, y, PRATA[1]); if (w) T.set(m + 2, y, PRATA[0]); }
    T.set(m - 1, base - comp - 1, PRATA[3]); T.set(m, base - comp - 1, PRATA[2]);
    T.ret(m - 1, base - comp + 6, m - 1, base - 4, PRATA[4]);   // brilho do fio
    const g = base - comp - 2;   // a espada está de ponta para baixo: guarda e cabo ficam em cima
    T.ret(m - 7, g - 2, m + 7, g, (x, y) => y === g - 2 ? OURO_C : y === g ? OURO_E : (Math.abs(x - m) > 5 ? OURO_E : OURO));
    T.set(m - 8, g - 3, OURO); T.set(m + 8, g - 3, OURO_E);
    for (let y = g - 13; y <= g - 3; y++) { T.set(m - 1, y, y % 2 ? MAD[3] : MAD[4]); T.set(m, y, y % 2 ? MAD[2] : MAD[3]); T.set(m + 1, y, MAD[1]); }
    T.ret(m - 2, g - 17, m + 2, g - 14, (x, y) => (x === m - 2 || y === g - 17) ? OURO_C : x === m + 2 ? OURO_E : OURO);
    for (let i = 0; i < 9; i++) T.set(m + 3 + Math.floor(i / 2), g - 14 + i, i < 4 ? INDIGO[3] : INDIGO[2]);   // borla ao vento
  }
  // a espada entra no telhado pela ponta: a cumeeira tampa a ponta
  T.ret(Math.round(cx) - 3, yR - 3, Math.round(cx) + 3, yR - 2, TELHA.azul[2]);
  // lanternas azuis nos cantos do terraço de cima
  for (const px of [x0 - 8, x1 + 8]) { const py = yBase - 21; T.ret(px, py - 16, px + 1, py, (x) => x === px ? MARM[4] : MARM[1]); T.ret(px - 1, py - 17, px + 2, py - 17, MARM[3]); lanterna(T, px - 2, py - 26, [60, 96, 170]); }
  contornar(T);
  return { T, nome: 'Espada', porta: meio / L, x0, x1, D, yW0, yW1, meio };
}

// =====================================================================================================
// 2) Escola do Corpo — Salão do Punho de Ferro
// =====================================================================================================
function dojoCorpo() {
  const W = 140, D = 22, WH = 38, L = 214, A = 150, T = tela(L, A);
  const x0 = 30, x1 = x0 + W - 1, yBase = A - 8, meio = Math.round((x0 + x1) / 2);
  sombra(T, x0 + W / 2 + 14, yBase - 2, W / 2 + 34, 10, 130);
  // alicerce de pedras brutas (contorno irregular)
  const yA = yBase - 10;
  caixa(T, x0 - 10, x1 + 10, yA, yBase, D + 4, (f, u, v, x, y) => {
    if (f === 'topo') return h(x, y, 5) < 0.15 ? PED[2] : (h(Math.floor(x / 5), Math.floor(y / 3), 6) < 0.3 ? PED[3] : PED[4]);
    const P = f === 'lado' ? [PED[0], PED[0], PED[1], PED[1]] : [PED[0], PED[1], PED[2], PED[3]];
    const cel = (Math.floor(u / 7) + Math.floor(v / 4) * 3), t = h(cel, Math.floor(v / 4), 7);
    const borda = (u + Math.floor(v / 4) * 3) % 7 === 0 || v % 4 === 0;
    if (borda) return P[0]; if (v === 1 || (v % 4 === 1 && f === 'frente')) return P[3];
    return t < 0.3 ? P[1] : t > 0.75 ? P[3] : P[2];
  });
  // pedregulhos soltos na frente do alicerce
  for (const [bx, r] of [[x0 - 14, 5], [x0 - 6, 3], [x1 + 12, 4], [x1 + 20, 6], [x0 + 18, 3]]) {
    const by = yBase + 1; for (let y = -r; y <= 1; y++) for (let x = -r - 1; x <= r + 1; x++) { const d = (x / (r + 1)) ** 2 + (y / r) ** 2; if (d > 1) continue;
      T.set(bx + x, by + y, d > 0.7 ? PED[0] : x + y < -r * 0.6 ? PED[4] : x > r * 0.3 ? PED[1] : PED[2]); }
  }
  degraus(T, meio - 18, meio + 18, yA, 5, PED);
  // paredes: blocos de pedra embaixo, madeira escura em cima; frente aberta no meio
  const yW1 = yA - 1, yW0 = yW1 - WH + 1, sobe = i => Math.floor(i / 2), meioParede = yW1 - 16;
  for (let i = 0; i < D; i++) for (let y = yW0; y <= yW1; y++) {
    const x = x1 + 1 + i, yy = y - sobe(i);
    let c = y > meioParede ? blocos(i, y - meioParede, 8, 4, 11, [PED[0], PED[0], PED[1], PED[2]]) : ((i % 5 === 0) ? MAD[0] : (y % 7 === 0 ? MAD[0] : MAD[1]));
    if (y < yW0 + 5) c = MAD[0];
    T.set(x, yy, c);
  }
  T.ret(x0, yW0, x1, yW1, (x, y) => {
    if (y > meioParede) return blocos(x - x0, y - meioParede, 10, 4, 12, [PED[0], PED[1], PED[2], PED[3]]);
    if (y === meioParede) return MAD[3];
    if (y < yW0 + 5) return MAD[0];
    const u = x - x0; if (u % 6 === 0) return MAD[0];
    return mancha(x, y, 5, 4) > 0.65 ? MAD[3] : h(u, Math.floor(y / 9), 3) < 0.2 ? MAD[1] : MAD[2];
  });
  // vão aberto: o salão escuro, piso de madeira, saco de pancada e boneco de madeira
  const va = meio - 30, vb = meio + 30, vy0 = yW0 + 9;
  T.ret(va, vy0, vb, yW1, (x, y) => y > yW1 - 7 ? ((x + y) % 6 === 0 ? MAD[1] : (y % 2 ? MAD[2] : MAD[3])) : (h(x, y, 40) < 0.06 ? [42, 32, 28] : [28, 20, 18]));
  T.ret(va, vy0, vb, vy0 + 2, [18, 12, 12]);   // sombra do lintel
  { const sx = meio - 13, sy = vy0 + 3; T.ret(sx, sy, sx, sy + 4, CORDA[0]);
    T.ret(sx - 4, sy + 5, sx + 4, sy + 22, (x, y) => { const d = Math.abs(x - sx); if (d === 4 && (y === sy + 5 || y === sy + 22)) return null;
      if (y === sy + 9 || y === sy + 18) return CORDA[1]; return d === 4 ? FERR[0] : x < sx - 1 ? FERR[3] : x > sx + 1 ? FERR[1] : FERR[2]; }); }
  { const bx = meio + 12, by = yW1 - 7; T.ret(bx - 2, by - 22, bx + 2, by, (x) => x === bx - 2 ? MAD[4] : x === bx + 2 ? MAD[1] : MAD[3]);
    for (const [dy, s] of [[-18, -1], [-14, 1], [-9, -1]]) T.ret(s < 0 ? bx - 7 : bx + 3, by + dy, s < 0 ? bx - 3 : bx + 7, by + dy + 1, (x, y) => y === by + dy ? MAD[4] : MAD[2]);
    T.ret(bx - 4, by - 1, bx + 4, by, MAD[1]); }
  // lintel grosso e colunas amarradas com corda
  T.ret(va - 4, vy0 - 4, vb + 4, vy0 - 1, (x, y) => y === vy0 - 4 ? MAD[4] : y === vy0 - 1 ? MAD[0] : MAD[2]);
  for (const c of [x0, va - 5, vb + 1, x1 - 4]) {
    T.ret(c, yW0 + 5, c + 4, yW1, (x) => [MAD[3], MAD[4], MAD[2], MAD[1], MAD[0]][x - c]);
    for (const ry of [yW0 + 12, yW0 + 15, yW1 - 21, yW1 - 18]) T.ret(c - 1, ry, c + 5, ry + 1, (x, y) => y === ry ? CORDA[2] : CORDA[0]);
    T.ret(c - 2, yW1 - 2, c + 6, yW1, PED[3]);
  }
  // disco de bronze com o punho, acima do vão
  { const cx = meio, cy = yW0 + 1, r = 9;
    for (let y = -r; y <= r; y++) for (let x = -r; x <= r; x++) { const d = Math.hypot(x, y); if (d > r) continue;
      T.set(cx + x, cy + y, d > r - 1 ? BRONZE[0] : d > r - 2.5 ? BRONZE[3] : (x + y < -4 ? BRONZE[3] : x + y > 5 ? BRONZE[1] : BRONZE[2])); }
    // punho fechado em relevo
    T.ret(cx - 4, cy - 3, cx + 3, cy + 2, (x, y) => (y === cy - 3 || x === cx - 4) ? BRONZE[3] : (x === cx + 3 || y === cy + 2) ? BRONZE[0] : (x - cx + 4) % 2 === 0 && y < cy ? BRONZE[1] : BRONZE[2]);
    T.ret(cx - 2, cy + 3, cx + 2, cy + 5, (x, y) => x === cx + 2 ? BRONZE[0] : BRONZE[2]); T.ret(cx + 3, cy - 1, cx + 4, cy + 1, BRONZE[1]);
  }
  // faixas cor de ferrugem penduradas nas pontas
  for (const fx of [x0 + 8, x1 - 13]) { T.ret(fx - 1, yW0 + 5, fx + 6, yW0 + 5, MAD[0]);
    T.ret(fx, yW0 + 6, fx + 5, yW0 + 26, (x, y) => x === fx ? FERR[3] : x === fx + 5 ? FERR[0] : (y - yW0) % 9 === 0 ? FERR[1] : FERR[2]);
    T.set(fx, yW0 + 27, FERR[1]); T.set(fx + 2, yW0 + 28, FERR[1]); T.set(fx + 5, yW0 + 27, FERR[1]);
    // disco de bronze (antes era um traço em cruz, que lembrava uma cruz cristã)
    for (let y = -2; y <= 2; y++) for (let x = -2; x <= 2; x++) if (x * x + y * y <= 5) T.set(fx + 2.5 + x, yW0 + 12 + y, x * x + y * y > 3 ? BRONZE[0] : x + y < 0 ? BRONZE[3] : BRONZE[2]);
    for (const y of [yW0 + 17, yW0 + 20]) T.ret(fx + 1, y, fx + 4, y, [40, 18, 10]); }
  // telhado pesado de ferro, beiral quase reto, com cravos de bronze
  const cx = (x0 + x1) / 2 + D / 2, eave = W / 2 + 12 + D / 2;
  const yR = telhado(T, TELHA.ferro, { cx, yE: yW0 + 3, eave, topo: W * 0.32, RH: 30, lift: 2, ladoD: D + 10, cravos: true, remate: false, pontaCor: BRONZE[2] });
  // cumeeira reforçada com dois punhos de pedra nas pontas
  for (const s of [-1, 1]) { const ex = Math.round(cx + s * (W * 0.32 + 4)); T.ret(ex - 3, yR - 9, ex + 3, yR - 3, (x, y) => (y === yR - 9 || x === ex - 3) ? PED[4] : (x === ex + 3 || y === yR - 3) ? PED[0] : PED[2]); T.ret(ex - 2, yR - 7, ex + 2, yR - 7, PED[1]); }
  // pesos de pedra (cadeados de pedra) e um tronco de chute ao lado da escada
  for (const [px, py] of [[x0 - 8, yA - 1], [x0 - 1, yA - 1]]) { T.ret(px - 3, py - 6, px + 3, py, (x, y) => (y === py - 6 || x === px - 3) ? PED[4] : (x === px + 3 || y === py) ? PED[0] : PED[2]);
    T.ret(px - 2, py - 10, px + 2, py - 7, (x, y) => (x === px - 2 || x === px + 2 || y === py - 10) ? PED[1] : null); }
  { const tx = x1 + 6, ty = yA - 1; T.ret(tx - 2, ty - 16, tx + 2, ty, (x) => x === tx - 2 ? MAD[4] : x === tx + 2 ? MAD[1] : MAD[3]); for (const ry of [ty - 12, ty - 6]) T.ret(tx - 3, ry, tx + 3, ry + 1, CORDA[1]); }
  contornar(T);
  return { T, nome: 'Corpo', porta: meio / L, x0, x1, D, yW0, yW1, meio };
}

// =====================================================================================================
// 3) Escola dos Cinco Elementos — Templo do Grande Ciclo (redondo)
// =====================================================================================================
function dojoElementos() {
  // Salão retangular como as casas do jogo, com telhado de jade, e um pagode de quatro andares saindo de trás.
  const W = 124, D = 20, WH = 40, L = 206, A = 236, T = tela(L, A);
  const x0 = 34, x1 = x0 + W - 1, yBase = A - 6, meio = Math.round((x0 + x1) / 2), sobe = i => Math.floor(i / 2);
  const VERDE = TELHA.jade, ORDEM = ['madeira', 'fogo', 'terra', 'metal', 'agua'];
  const REBO = [[214, 203, 180], [232, 224, 204], [242, 236, 220]], LATO = [[158, 146, 126], [178, 166, 146], [190, 178, 158]];
  sombra(T, x0 + W / 2 + 12, yBase - 3, W / 2 + 30, 9, 120);

  // ---------- pagode atrás do salão (desenhado antes, o salão tampa a base) ----------
  const pcx = meio + D / 2 + 2, yW0 = yBase - 12 - WH + 1;
  let yb = yW0 - 6;   // base do primeiro andar do pagode, escondida atrás do telhado do salão
  const andares = 4;
  for (let k = 0; k < andares; k++) {
    const tw = 50 - k * 9, dk = 8, xa = Math.round(pcx - tw / 2 - dk / 2), xb = xa + tw - 1, alt = k === 0 ? 16 : 9, yt = yb - alt + 1;
    caixa(T, xa, xb, yt, yb, dk, (f, u, v, x, y) => {
      if (f === 'topo') return VERDE[0];
      if (f === 'lado') return v < 3 ? MAD[0] : (u === dk - 1 ? JADEP[0] : LATO[0]);
      if (v < 3) return MAD[0];
      if (u % 10 < 2) return u % 10 === 0 ? JADEP[2] : JADEP[1];
      if (v > 4 && v < alt - 1 && (u % 10) > 3 && (u % 10) < 8) return ((u + v) % 3 === 0) ? TRELA : PAPEL[1];
      return REBO[1];
    });
    // faixa das cinco cores sob o beiral de cada andar
    for (let x = xa; x <= xb; x++) T.set(x, yt + 3, ELEM[ORDEM[Math.floor((x - xa) / 3) % 5]]);
    const ultimo = k === andares - 1;
    const yR = telhado(T, VERDE, { cx: pcx, yE: yt + 2, eave: tw / 2 + 7 + dk / 2, topo: ultimo ? 2 : tw * 0.28, RH: ultimo ? 16 : 11, lift: 4, ladoD: dk + 6, cumeeira: ultimo, remate: false });
    yb = yR - 1 + (ultimo ? 0 : 3);
    if (ultimo) {   // remate: haste dourada e a pérola dos cinco elementos
      const m = Math.round(pcx), b = yR - 5;
      T.ret(m - 1, b - 9, m + 1, b, (x) => x === m - 1 ? OURO_C : x === m + 1 ? OURO_E : OURO);
      for (const [dy, w] of [[-2, 3], [-6, 2]]) { T.ret(m - w, b + dy, m + w, b + dy, OURO); T.set(m + w, b + dy, OURO_E); }
      const py = b - 14;
      for (let y = -4; y <= 4; y++) for (let x = -4; x <= 4; x++) { const d = Math.hypot(x, y); if (d > 4.3) continue; T.set(m + x, py + y, d > 3.3 ? [40, 86, 120] : x + y < -2 ? [236, 250, 255] : [120, 200, 236]); }
      for (let q = 0; q < 5; q++) { const a = q * Math.PI * 2 / 5 - Math.PI / 2, qx = Math.round(m + Math.cos(a) * 7), qy = Math.round(py + Math.sin(a) * 6); T.set(qx, qy, ELEM[ORDEM[q]]); T.set(qx + 1, qy, esc(ELEM[ORDEM[q]], 0.7)); }
    }
  }

  // ---------- plataforma de pedra com degraus ----------
  const yP = yBase - 10;
  caixa(T, x0 - 12, x1 + 12, yP, yBase, D + 4, (f, u, v, x, y) => {
    if (f === 'topo') return h(x, y, 3) < 0.12 ? PED[3] : PED[4];
    if (f === 'lado') return v === 0 ? PED[3] : u % 8 === 0 ? PED[0] : PED[1];
    if (v === 0) return PED[4]; if (v === yBase - yP) return PED[0];
    return blocos(u, v - 1, 8, 3, 31, PED);
  });
  degraus(T, meio - 16, meio + 16, yP, 5, PED);

  // ---------- paredes ----------
  const yW1 = yP - 1, rodape = 8, vigaY = yW0 + 4;
  for (let i = 0; i < D; i++) for (let y = yW0; y <= yW1; y++) {
    const x = x1 + 1 + i, m = mancha(x, y, 6, 3); let c = m > 0.64 ? LATO[2] : m < 0.32 ? LATO[0] : LATO[1];
    if (y > yW1 - rodape) c = (y % 3 === 0 || i % 6 === 0) ? PED[0] : PED[1];
    if (y <= yW0 + 9) c = LATO[0]; if (y < yW0 + 4) c = MAD[0];
    if (i >= D - 2) c = JADEP[i === D - 1 ? 0 : 1];
    T.set(x, y - sobe(i), c);
  }
  // janela da lateral: losango de treliça
  { const cx = x1 + 10, cy = yW0 + 22 - 5; for (let dy = -5; dy <= 5; dy++) for (let dx = -5; dx <= 5; dx++) { const d = Math.abs(dx) + Math.abs(dy); if (d > 5) continue;
    T.set(cx + dx, cy + dy - Math.round(dx / 2), d === 5 ? MAD[0] : (dx === 0 || dy === 0) ? TRELA : PAPEL[0]); } }
  T.ret(x0, yW0, x1, yW1, (x, y) => {
    if (y > yW1 - rodape) return blocos(x - x0, y - (yW1 - rodape), 8, 3, 32, PED);
    if (y === yW1 - rodape) return PED[3];
    if (y < yW0 + 4) return MAD[0]; if (y <= yW0 + 12) return REBO[0];
    const m = mancha(x, y, 7, 1); return m > 0.66 ? REBO[2] : m < 0.3 ? REBO[0] : REBO[1];
  });
  // faixa pintada com as cinco cores dos elementos, separadas por dourado
  T.ret(x0, vigaY, x1, vigaY + 5, (x, y) => { if (y === vigaY || y === vigaY + 5) return CONT; const k = (x - x0) % 30, bloco = Math.floor(k / 6);
    if (k % 6 === 0) return OURO_E; const c = ELEM[ORDEM[bloco]]; return y === vigaY + 1 ? esc(c, 1.2) : y === vigaY + 4 ? esc(c, 0.75) : c; });
  for (let i = 0; i < D; i++) for (let y = vigaY; y <= vigaY + 5; y++) T.set(x1 + 1 + i, y - sobe(i), y === vigaY || y === vigaY + 5 ? CONT : esc(ELEM[ORDEM[Math.floor(i / 4) % 5]], 0.75));
  // janelas de treliça (padrão de rachadura de gelo) entre as colunas
  const cols = [x0, x0 + 24, meio - 15, meio + 12, x1 - 27, x1 - 3];
  for (const [a, b] of [[x0 + 7, x0 + 20], [x1 - 23, x1 - 7], [x0 + 31, meio - 19], [meio + 19, x1 - 31]]) {
    const ja = a, jb = b, jy0 = vigaY + 10, jy1 = yW1 - rodape - 3;
    T.ret(ja, jy0, jb, jy1, (x, y) => {
      if (x === ja || x === jb || y === jy0 || y === jy1) return MAD[0];
      const rx = x - ja - 2, ry = y - jy0 - 2; if (rx % 4 === 3 || ry % 4 === 3 || (rx % 4 === 1 && ry % 4 === 1)) return TRELA;
      return y > jy1 - 4 ? PAPEL[0] : mancha(x, y, 5, 13) > 0.6 ? PAPEL[2] : PAPEL[1]; });
    T.ret(ja - 1, jy1 + 1, jb + 1, jy1 + 1, MAD[3]);
  }
  // porta de duas folhas de laca preta com tachas douradas e o disco do ciclo em cima
  { const px0 = meio - 9, px1 = meio + 9, py0 = vigaY + 13, py1 = yW1;
    T.ret(px0 - 1, py0 - 2, px1 + 1, py1, CONT);
    T.ret(px0, py0, px1, py1 - 1, (x, y) => { if (x === meio || x === meio - 1) return x === meio ? [30, 34, 40] : CONT;
      const folha = x < meio ? x - px0 : px1 - x; if (y >= py1 - 2) return [24, 26, 32]; if (folha === 0) return [70, 78, 88];
      if (folha % 3 === 2 && (y - py0) % 4 === 2) return OURO; return [40, 44, 52]; });
    const dcx = meio, dcy = vigaY + 13 - 6;
    for (let y = -6; y <= 6; y++) for (let x = -6; x <= 6; x++) { const d = Math.hypot(x, y); if (d > 6.4) continue; T.set(dcx + x, dcy + y, d > 5.4 ? OURO_E : d > 4.6 ? OURO : [34, 30, 30]); }
    // a terra fica no centro (como no ciclo chinês); os outros quatro em volta
    T.ret(dcx - 1, dcy - 1, dcx + 1, dcy + 1, ELEM.terra); T.set(dcx - 1, dcy - 1, esc(ELEM.terra, 1.2));
    for (const [e, dx, dy] of [['madeira', -3, 0], ['fogo', 0, -3], ['metal', 3, 0], ['agua', 0, 3]]) { T.set(dcx + dx, dcy + dy, ELEM[e]); T.set(dcx + dx + Math.sign(dy), dcy + dy + Math.sign(dx), esc(ELEM[e], 0.8)); }
  }
  // colunas de jade com base de pedra
  for (const c of cols) { T.ret(c, vigaY + 6, c + 3, yW1, (x) => [JADEP[2], JADEP[3], JADEP[1], JADEP[0]][x - c]);
    T.ret(c - 1, yW1 - 1, c + 4, yW1, (x, y) => y === yW1 - 1 ? PED[4] : PED[2]); T.ret(c, vigaY + 6, c + 3, vigaY + 6, OURO_E); }
  // telhado de jade do salão
  const cx = (x0 + x1) / 2 + D / 2, eave = W / 2 + 11 + D / 2;
  telhado(T, VERDE, { cx, yE: yW0 + 3, eave, topo: W * 0.3, RH: 30, lift: 5, ladoD: D + 9 });
  // cinco lanternas penduradas no beiral, uma de cada elemento
  // (a da terra é o disco dourado no meio, em cima da porta)
  [[x0 + 11, ELEM.madeira], [x0 + 35, ELEM.fogo], [x1 - 41, [200, 204, 212]], [x1 - 17, [52, 76, 130]]].forEach(([lx, c]) => lanterna(T, lx, vigaY + 7, c));
  // braseiro de bronze (caldeirão de três pés) na frente, à esquerda, e pedras dos elementos à direita
  { const bx = x0 - 6, by = yP - 1;
    for (let y = -9; y <= -2; y++) for (let x = -6; x <= 6; x++) { const d = (x / 6.5) ** 2 + ((y + 5) / 4.6) ** 2; if (d > 1) continue; T.set(bx + x, by + y, y === -9 ? BRONZE[3] : x < -3 && y < -5 ? BRONZE[3] : x > 3 ? BRONZE[0] : y === -6 ? BRONZE[1] : BRONZE[2]); }
    for (const dx of [-5, 0, 5]) T.ret(bx + dx, by - 2, bx + dx, by, BRONZE[0]);
    for (const dx of [-7, 7]) T.ret(bx + dx, by - 11, bx + dx, by - 8, BRONZE[1]);
    T.set(bx - 1, by - 10, [255, 200, 90]); T.set(bx, by - 11, [255, 150, 60]); T.set(bx + 1, by - 10, [255, 200, 90]); T.set(bx, by - 12, [255, 110, 50]);
    for (let i = 0; i < 5; i++) T.set(bx + (i % 2 ? 1 : 0), by - 14 - i * 2, [200, 200, 200], 120 - i * 18); }
  ORDEM.forEach((e, q) => { const sx = x1 + 2 + q * 5, sy = yP + 3 - Math.floor(q / 2); const c = ELEM[e];
    for (let y = -2; y <= 1; y++) for (let x = -2; x <= 2; x++) if ((x / 2.5) ** 2 + (y / 2.2) ** 2 <= 1) T.set(sx + x, sy + y, y < 0 && x < 1 ? esc(c, 1.2) : esc(c, 0.85)); });
  contornar(T);
  return { T, nome: 'Elementos', porta: meio / L, x0, x1, D, yW0, yW1, meio };
}

// =====================================================================================================
module.exports = { h, clamp, mancha, dither, esc, misturar, TELHA, CONT, OURO, OURO_C, OURO_E, PRATA, MARM, PED, MAD, INDIGO, REB, PAPEL, TRELA, FERR, BRONZE, CORDA, JADEP, VERM, ELEM, tela, contornar, sombra, telhado, caixa, blocos, degraus, lanterna };
if (require.main === module) {
const dojos = [dojoEspada(), dojoCorpo(), dojoElementos()];
const pasta = path.join(RAIZ, 'Docs/Escolas/previas');
fs.mkdirSync(pasta, { recursive: true });
for (const d of dojos) B.gravar(path.join(pasta, 'Dojo_' + d.nome + '.png'), d.T);
// folha 3×: os três dojos lado a lado sobre grama, com a casa grande e a jogadora para comparar o tamanho
{
  const K = 3, M = 10, extras = [];
  const casa = path.join(RAIZ, 'Assets/Tiles/Art/Casas Chinesas/Casa_Grande.png');
  if (fs.existsSync(casa)) extras.push(B.lerPNG(casa));
  const jog = path.join(RAIZ, 'Assets/Sprites/MCMasc/MCM Modelo.png');
  let boneco = null; if (fs.existsSync(jog)) { const im = B.lerPNG(jog); const bw = 20, bh = 36; boneco = { w: bw, h: bh, p: [] }; for (let y = 0; y < bh; y++) for (let x = 0; x < bw; x++) boneco.p.push(im.p[y * im.w + x]); }
  const itens = [...dojos.map(d => d.T), ...extras];
  const alt = Math.max(...itens.map(i => i.h));
  const W = (itens.reduce((s, i) => s + i.w + M, M) + (boneco ? 30 : 0)) * K, H = (alt + M * 2) * K, P = { w: W, h: H, p: new Array(W * H) };
  for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) P.p[y * W + x] = [(B.hash(x / K | 0, y / K | 0) % 9 === 0) ? 104 : 96, 128, 88, 255];
  const colar = (im, xa, ya) => { for (let y = 0; y < im.h; y++) for (let x = 0; x < im.w; x++) { const c = im.p[y * im.w + x]; if (!c || !c[3]) continue; const t = c[3] / 255;
    for (let u = 0; u < K; u++) for (let v = 0; v < K; v++) { const i = ((ya + y) * K + v) * W + (xa + x) * K + u, f = P.p[i];
      P.p[i] = [Math.round(f[0] * (1 - t) + c[0] * t), Math.round(f[1] * (1 - t) + c[1] * t), Math.round(f[2] * (1 - t) + c[2] * t), 255]; } } };
  let x0 = M; for (const im of itens) { colar(im, x0, M + alt - im.h); x0 += im.w + M; }
  if (boneco) colar(boneco, x0 + 4, M + alt - boneco.h - 2);
  B.gravar(path.join(RAIZ, 'Prints', 'previa_dojos.png'), P);
}
if (process.argv.includes('--assets')) {
  const destino = path.join(RAIZ, 'Assets/Tiles/Art/Dojos');
  fs.mkdirSync(destino, { recursive: true });
  for (const d of dojos) B.gravar(path.join(destino, 'Dojo_' + d.nome + '.png'), d.T);
  const medidas = dojos.map(d => ({ nome: d.nome, L: d.T.w, A: d.T.h, x0: d.x0, x1: d.x1, D: d.D, yW0: d.yW0, yW1: d.yW1, meio: d.meio }));
  fs.writeFileSync(path.join(destino, 'Dojos_medidas.json'), JSON.stringify({ dojos: medidas }, null, 1));
  console.log('assets gravados em', destino);
}
console.log('ok', dojos.map(d => d.nome + ' ' + d.T.w + 'x' + d.T.h).join(' | '));
}

// Quadro de avisos da praça (17/12, pedido do Diogo: o antigo era do pacote de arte do começo do jogo e destoava).
// Painel de madeira entre dois postes de laca, telhadinho de telhas com beiral curvo, prateleira e avisos pregados. Vista 3/4.
// Rodar na raiz: node Docs/Props/quadro_avisos.js  → Docs/Props/previas/quadro_avisos.png (6×, com a jogadora do lado)
// Com --assets grava Assets/Tiles/Art/Props/Chines_Quadro_Avisos.png (Editor/ArtePlacas.cs monta o prefab).
const path = require('path');
const RAIZ = path.join(__dirname, '..', '..'), B = require(path.join(RAIZ, 'Docs/Escolas/gerador/base.js'));
const { h, esc, OURO, OURO_C, OURO_E, MAD, PED, tela, contornar, sombra } = require(path.join(RAIZ, 'Docs/Escolas/gerador/dojos.js'));

const W = 64, H = 60, T = tela(W, H), BASE = 57;
const LACA = [[74, 14, 16], [118, 24, 24], [162, 38, 32], [200, 62, 48], [234, 112, 84]];
const TEL = [[30, 38, 52], [46, 58, 78], [66, 82, 106], [94, 114, 140], [130, 150, 174]];
const PAP = [[176, 148, 104], [222, 200, 154], [244, 230, 194]], TINTA = [92, 70, 56], SELO = [196, 44, 36];

// postes com base de pedra (topo claro, frente, lado direito na sombra)
for (const x of [10, 49]) {
  T.ret(x, 16, x + 4, BASE - 4, (px, y) => LACA[px === x ? 4 : px === x + 1 ? 3 : px === x + 4 ? 1 : 2]);
  T.ret(x, BASE - 8, x + 4, BASE - 7, (px, y) => y === BASE - 8 ? OURO : OURO_E);
  T.ret(x - 2, BASE - 5, x + 6, BASE - 4, PED[4]);
  T.ret(x - 2, BASE - 3, x + 6, BASE, (px, y) => px >= x + 5 ? PED[0] : y === BASE ? PED[1] : PED[2]);
}
// travessa de baixo entre os postes
T.ret(15, 47, 48, 49, (x, y) => y === 47 ? MAD[4] : y === 48 ? MAD[2] : MAD[1]);

// painel: moldura, fundo de tábuas e a espessura do lado direito
T.ret(8, 17, 55, 44, (x, y) => x === 8 || y === 17 ? MAD[4] : x === 55 || y === 44 ? MAD[1] : MAD[3]);
T.ret(56, 18, 57, 44, MAD[0]);
T.ret(11, 20, 52, 41, (x, y) => {
  const tab = Math.floor((y - 20) / 6), k = (y - 20) % 6;
  let c = k === 5 ? [112, 76, 46] : h(Math.floor(x / 4), y, 5) > .8 ? [150, 108, 68] : [166, 122, 78];
  if (h(tab, 2, 3) > .5 && k < 5) c = esc(c, .95);
  if (y < 23) c = esc(c, .6 + (y - 20) * .1);       // sombra do beiral e da moldura
  if (x === 11) c = esc(c, .82);
  return c; });
for (const [x, y] of [[9, 18], [54, 18], [9, 43], [54, 43]]) T.set(x, y, OURO);

// prateleira embaixo: topo iluminado e frente
T.ret(7, 44, 57, 45, (x, y) => y === 44 ? MAD[4] : MAD[3]); T.ret(7, 46, 57, 46, MAD[1]);

// avisos: papel com sombra, linhas de tinta, prego
function aviso(x, y, l, a, linhas, dobra) {
  T.ret(x + 1, y + 1, x + l, y + a, [92, 62, 40]);
  T.ret(x, y, x + l - 1, y + a - 1, (px, py) => px === x + l - 1 || py === y + a - 1 ? PAP[0] : py === y || px === x ? PAP[2] : PAP[1]);
  for (const [ly, n] of linhas) T.ret(x + 2, y + ly, x + 1 + n, y + ly, TINTA);
  if (dobra) { T.set(x + l - 1, y + a - 1, [92, 62, 40]); T.set(x + l - 2, y + a - 1, PAP[2]); T.set(x + l - 1, y + a - 2, PAP[2]); }
  T.set(x + (l >> 1), y, SELO); T.set(x + (l >> 1), y - 1, [240, 120, 90]);
}
aviso(13, 24, 10, 13, [[3, 6], [5, 5], [7, 6]], true); T.ret(19, 33, 20, 34, SELO);
aviso(40, 23, 10, 9, [[3, 6], [5, 4]], false);
aviso(41, 34, 9, 6, [[2, 5]], true);
// o edital do meio: maior, com borda vermelha e um retrato
T.ret(26, 23, 37, 40, [92, 62, 40]);
T.ret(25, 22, 36, 39, (x, y) => x === 25 || y === 22 ? LACA[3] : x === 36 || y === 39 ? LACA[1] : PAP[x === 35 ? 1 : 2]);
T.ret(28, 25, 33, 31, (x, y) => y < 27 ? [40, 34, 40] : (x === 28 || x === 33) ? [40, 34, 40] : y > 30 ? [70, 110, 92] : [228, 180, 140]);
T.set(30, 28, [40, 30, 30]); T.set(32, 28, [40, 30, 30]);
T.ret(28, 33, 33, 33, TINTA); T.ret(28, 35, 32, 35, TINTA); T.ret(32, 36, 33, 37, SELO);
T.set(30, 22, OURO_C); T.set(31, 22, OURO);

// telhado: cumeeira, água da frente com telhas em canaleta, beiral com pontas viradas para cima
const yB = 15;
for (let y = 5; y <= yB; y++) {
  const k = (y - 5) / (yB - 5), meia = 22 + k * 8, x0 = Math.round(31.5 - meia), x1 = Math.round(32.5 + meia);
  for (let x = x0; x <= x1; x++) {
    const u = (x - 32) / (1 + k * .28), m = ((Math.floor(u + 400)) % 5 + 5) % 5;
    let i = m === 0 ? 4 : m === 1 ? 3 : m === 4 ? 1 : 2;
    if ((y - 5) % 4 === 3) i = Math.max(0, i - 1);
    if (x > x1 - 3) i = Math.max(0, i - 1);
    if (x < x0 + 2) i = Math.min(4, i + 1);
    T.set(x, y, TEL[i]);
  }
}
for (let x = 2; x <= 62; x++) {                                         // ponta das telhas e faixa pintada do beiral
  const p = Math.abs(x - 32), s = p > 27 ? 2 : p > 24 ? 1 : 0;
  T.set(x, yB + 1 - s, x % 5 === 0 ? OURO : TEL[1]); T.set(x, yB + 2 - s, x % 5 === 0 ? OURO_E : TEL[0]);
}
T.set(1, 13, TEL[2]); T.set(1, 12, OURO); T.set(63, 13, TEL[1]); T.set(63, 12, OURO_E);
T.ret(9, 3, 55, 4, (x, y) => y === 3 ? TEL[4] : TEL[2]);
for (const [x, d] of [[8, -1], [56, 1]]) { T.ret(x - 1, 2, x + 1, 4, OURO); T.set(x + d, 1, OURO_C); T.set(x + 1, 4, OURO_E); T.set(x - 1, 2, OURO_C); }
T.ret(31, 1, 33, 3, OURO); T.set(31, 1, OURO_C); T.set(32, 0, OURO_C); T.set(33, 3, OURO_E);

contornar(T);
sombra(T, 33, BASE, 27, 2.4);
T.p = T.p.map(c => c && c.length > 4 ? [c[0], c[1], c[2], 255] : c);   // a função esc também escurece o alfa: contorno e base têm de ser opacos

if (process.argv.includes('--assets')) B.gravar(path.join(RAIZ, 'Assets/Tiles/Art/Props/Chines_Quadro_Avisos.png'), T);

const K = 6, PW = 100, PH = 74, F = tela(PW, PH);
for (let y = 0; y < PH; y++) for (let x = 0; x < PW; x++) { const r = h(x >> 1, y >> 1, 3); F.set(x, y, r > .8 ? [150, 108, 70] : r < .2 ? [112, 76, 48] : [130, 92, 58]); }
const cola = (S, dx, dy, w = S.w, hh = S.h) => { for (let y = 0; y < hh; y++) for (let x = 0; x < w; x++) { const c = S.p[y * S.w + x]; if (c) F.set(x + dx, y + dy, c, c[3] ?? 255); } };
cola(T, 6, 6); cola(B.lerPNG(path.join(RAIZ, 'Docs/Personagem/modelo/MCM Modelo.png')), 74, 34, 20, 36);
const G = { w: PW * K, h: PH * K, p: [] };
for (let y = 0; y < G.h; y++) for (let x = 0; x < G.w; x++) G.p.push(F.p[Math.floor(y / K) * PW + Math.floor(x / K)]);
B.gravar(path.join(RAIZ, 'Docs/Props/previas/quadro_avisos.png'), G);

// Móveis e pisos dos interiores dos dojos do Punho (Tie Shan) e dos Cinco Elementos (Lan Yue), em pixel art por
// código (PPU 16, vista 3/4, luz de cima/esquerda, sombra de contato, contorno na cor escura de cada peça).
// O salão da Espada (Yun Feng) continua o de antes (Editor/GeradorEscola.MobiliarSalao).
//
// Cada sala tem a cara do mestre (pedido do Diogo, 17/12):
//  - Punho: salão de pedra e madeira escura, ringue de areia batida, sacos de pancada, pesos de pedra, tina de
//    ervas fumegante (banho de têmpera do corpo), suporte de bastões, braseiros e o estandarte do punho de bronze;
//  - Cinco Elementos: piso de pedra azulada, lambri de jade, viga com as cinco cores, tapete do ciclo (terra no
//    meio), quatro pedestais (madeira = bonsai, fogo = chama, metal = sino, água = bacia), pintura do ciclo e
//    estantes de pergaminhos. O pedestal da terra (cristal dourado) fica no pátio, na frente do templo: dentro ele
//    tapava o caminho até o mestre.
//
// Rodar na raiz: node Docs/Escolas/gerador/interiores_dojos.js  → Docs/Escolas/previas/interiores/*.png e as
// prévias das salas montadas Prints/previa_interior_punho.png e previa_interior_elementos.png (3×, com o mestre).
// Com --assets grava as peças em Assets/Tiles/Art/Dojos (pisos e paredes em Dojos/Pisos) e a disposição das salas
// em Assets/Tiles/Art/Dojos/Interiores_dojos.json, que o Editor/ArteDojos.cs lê para montar os interiores.
const fs = require('fs'), path = require('path');
const RAIZ = path.join(__dirname, '..', '..', '..'), B = require(path.join(__dirname, 'base.js'));
const {
  h, mancha, esc, misturar, CONT, OURO, OURO_C, OURO_E, PRATA, MARM, PED, MAD, PAPEL, FERR, BRONZE, CORDA, JADEP, ELEM,
  tela, contornar, sombra, caixa, blocos,
} = require(path.join(__dirname, 'dojos.js'));

const COURO = [[62, 34, 22], [98, 56, 32], [136, 84, 46], [172, 118, 70]];
const FERRO = [[30, 30, 34], [52, 52, 58], [80, 80, 88], [116, 116, 124]];
const AREIA = [[150, 124, 84], [176, 150, 104], [198, 174, 126], [218, 198, 152]];
const AZUL_P = [[78, 88, 102], [98, 110, 124], [120, 132, 146], [146, 158, 170]];   // pedra azulada do piso
const FOGO = [[178, 40, 24], [236, 110, 36], [255, 186, 70], [255, 236, 160]];
const AGUA = [[30, 60, 110], [48, 96, 156], [86, 146, 200], [170, 214, 240]];
const VERDE = [[30, 70, 34], [48, 108, 48], [76, 146, 64], [120, 186, 96]];
const ERVA = [[40, 74, 40], [70, 120, 60], [110, 160, 84], [170, 206, 130]];

// Elipse cheia: fn(x, y, d) com d = distância normalizada (0 no centro, 1 na borda).
function elipse(T, cx, cy, rx, ry, fn) {
  for (let y = Math.floor(cy - ry); y <= Math.ceil(cy + ry); y++) for (let x = Math.floor(cx - rx); x <= Math.ceil(cx + rx); x++) {
    const d = ((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2; if (d > 1) continue; T.set(x, y, fn(x, y, d));
  }
}
// Poste de madeira de 3 px (luz na esquerda) com topo claro.
function poste(T, x, ya, yb, P = MAD) { T.ret(x, ya, x + 2, yb, (xx) => [P[3], P[2], P[1]][xx - x]); T.ret(x, ya, x + 2, ya, P[4] || P[3]); }
// Chama em camadas (de fora para dentro: vermelho, laranja, amarelo, quase branco).
function chama(T, cx, yb, alt, larg) {
  for (let k = 0; k < 4; k++) { const a = alt * (1 - k * 0.22), l = larg * (1 - k * 0.24);
    for (let y = 0; y < a; y++) { const t = y / a, w = l * Math.sin(Math.PI * (0.15 + 0.85 * (1 - t))) * (1 - t * 0.35), oc = Math.sin(y * 0.9 + k) * (t * 1.4);
      for (let x = Math.ceil(-w); x <= w; x++) T.set(cx + x + oc, yb - y, FOGO[k]); } }
}

// =====================================================================================================
// Escola do Punho
// =====================================================================================================
function sacoPancada() {
  const T = tela(34, 52); sombra(T, 18, 49, 15, 3, 120);
  // base de pedra
  caixa(T, 3, 26, 44, 49, 6, (f, u, v, x, y) => f === 'topo' ? PED[3] : f === 'lado' ? PED[0] : v === 0 ? PED[4] : blocos(u, v, 8, 3, 3, PED));
  poste(T, 5, 4, 44); poste(T, 24, 4, 44);
  // viga de cima, com a lateral
  T.ret(3, 3, 28, 6, (x, y) => y === 3 ? MAD[4] : y === 6 ? MAD[0] : MAD[2]);
  T.ret(29, 2, 30, 5, MAD[1]);
  // corda e o saco de couro (cilindro: claro à esquerda, escuro à direita)
  T.ret(15, 7, 16, 12, (x) => x === 15 ? CORDA[2] : CORDA[0]);
  for (let y = 13; y <= 39; y++) for (let x = 10; x <= 21; x++) {
    const r = (x - 10) / 11; if ((y === 13 || y === 39) && (x === 10 || x === 21)) continue;
    let c = r < 0.18 ? COURO[3] : r < 0.5 ? COURO[2] : r < 0.82 ? COURO[1] : COURO[0];
    if (y === 13) c = COURO[3]; if (y === 17 || y === 18 || y === 34 || y === 35) c = y % 2 ? CORDA[1] : CORDA[2];
    if (h(x, y, 9) < 0.06 && y > 19 && y < 33) c = esc(c, 0.85);
    T.set(x, y, c);
  }
  T.ret(12, 21, 12, 31, esc(COURO[3], 1.1));   // brilho do couro
  contornar(T); return T;
}

function pesosPedra() {
  const T = tela(42, 24); sombra(T, 21, 21, 20, 3, 120);
  // dois cadeados de pedra (corpo arredondado e alça em arco)
  for (const bx of [3, 19]) {
    for (let y = 10; y <= 20; y++) for (let x = bx; x <= bx + 13; x++) {
      if ((y === 10 || y === 20) && (x === bx || x === bx + 13)) continue;
      const u = (x - bx) / 13; T.set(x, y, y === 10 ? PED[4] : u < 0.2 ? PED[3] : u > 0.8 ? PED[0] : h(x, y, 2) < 0.12 ? PED[1] : PED[2]);
    }
    T.ret(bx + 1, 18, bx + 12, 18, PED[1]);
    for (let a = 0; a <= 20; a++) { const t = Math.PI * a / 20, x = bx + 6.5 - Math.cos(t) * 4.5, y = 10 - Math.sin(t) * 6;
      T.set(x, y, a < 10 ? PED[3] : PED[1]); T.set(x + 1, y, PED[2]); }
  }
  // bola de pedra
  elipse(T, 37, 18, 4, 3.6, (x, y, d) => d > 0.7 ? PED[1] : x < 36 && y < 18 ? PED[4] : PED[2]);
  contornar(T); return T;
}

function painelPunho() {
  const T = tela(44, 44);
  T.ret(1, 1, 42, 3, (x, y) => (x < 3 || x > 40) ? OURO_E : y === 1 ? MAD[3] : MAD[1]);   // vara de cima
  T.ret(5, 4, 38, 38, (x, y) => (x === 5 || x === 38) ? FERR[0] : (x === 6 || x === 37) ? [40, 18, 10] : mancha(x, y, 5, 3) > 0.62 ? FERR[2] : FERR[1]);
  T.ret(4, 39, 39, 40, (x, y) => y === 39 ? MAD[2] : MAD[0]);   // vara de baixo
  // disco de bronze com o punho fechado em relevo
  const cx = 21, cy = 19, r = 11;
  elipse(T, cx, cy, r, r, (x, y, d) => d > 0.84 ? BRONZE[0] : d > 0.66 ? BRONZE[3] : (x - cx) + (y - cy) < -5 ? BRONZE[3] : (x - cx) + (y - cy) > 6 ? BRONZE[1] : BRONZE[2]);
  T.ret(cx - 5, cy - 4, cx + 4, cy + 3, (x, y) => (y === cy - 4 || x === cx - 5) ? BRONZE[3] : (x === cx + 4 || y === cy + 3) ? BRONZE[0] : (x - cx + 5) % 3 === 0 && y < cy ? BRONZE[1] : BRONZE[2]);
  T.ret(cx - 3, cy + 4, cx + 2, cy + 7, (x) => x === cx + 2 ? BRONZE[0] : BRONZE[2]);
  T.ret(cx + 5, cy - 2, cx + 6, cy + 1, BRONZE[1]);
  // duas faixas escuras embaixo do disco e as borlas
  T.ret(10, 33, 33, 33, [40, 18, 10]); T.ret(10, 35, 33, 35, [40, 18, 10]);
  for (const bx of [8, 35]) { T.ret(bx, 41, bx, 43, OURO); T.set(bx, 43, OURO_E); }
  contornar(T); return T;
}

function faixaPunho() {
  const T = tela(12, 42);
  T.ret(0, 0, 11, 1, (x, y) => y === 0 ? MAD[3] : MAD[1]);
  T.ret(1, 2, 10, 36, (x, y) => x === 1 ? FERR[3] : x === 10 ? FERR[0] : (y - 2) % 11 === 0 ? FERR[1] : FERR[2]);
  for (const [x, y] of [[1, 37], [3, 38], [5, 37], [8, 38], [10, 37]]) T.set(x, y, FERR[1]);
  elipse(T, 5.5, 10, 3.6, 3.6, (x, y, d) => d > 0.7 ? BRONZE[0] : x < 5 && y < 10 ? BRONZE[3] : BRONZE[2]); T.ret(5, 9, 6, 11, BRONZE[1]);
  for (const y of [18, 24, 30]) T.ret(3, y, 8, y, [40, 18, 10]);
  contornar(T); return T;
}

function tinaErvas() {
  const T = tela(34, 34); sombra(T, 18, 31, 16, 3, 120);
  const cx = 16, topo = 13, base = 29, rx = 13, ry = 5;
  // corpo da tina (aduelas) com dois aros de ferro
  for (let y = topo; y <= base; y++) for (let x = cx - rx; x <= cx + rx; x++) {
    const dx = (x - cx) / rx, e = Math.sqrt(Math.max(0, 1 - dx * dx)) * ry; if (y > base - ry + e + 0) continue;
    let c = (x - cx + 40) % 4 === 0 ? MAD[1] : dx < -0.5 ? MAD[3] : dx > 0.5 ? MAD[1] : MAD[2];
    const aro = Math.round(y - e * 0.6); if (aro === topo + 4 || aro === base - 5) c = dx < 0 ? FERRO[3] : FERRO[1];
    T.set(x, y, c);
  }
  elipse(T, cx, base - ry + 1, rx, ry - 1, (x, y) => T.get(x, y));   // fecha a curva de baixo
  // borda e caldo verde fumegante
  elipse(T, cx, topo, rx, ry, (x, y, d) => d > 0.7 ? (y < topo ? MAD[4] : MAD[2]) : null);
  elipse(T, cx, topo + 0.5, rx - 2, ry - 1.5, (x, y, d) => d < 0.25 && x < cx ? ERVA[3] : (h(x, y, 5) < 0.15 ? ERVA[2] : ERVA[1]));
  for (const [x, y] of [[11, 13], [18, 12], [21, 14]]) T.set(x, y, ERVA[3]);   // folhas boiando
  // vapor (meio transparente)
  for (let i = 0; i < 14; i++) { const x = 9 + (i * 5) % 16 + Math.round(Math.sin(i) * 1.5), y = 9 - (i % 5) * 2; T.set(x, y, [236, 244, 236], 110 - (i % 5) * 18); T.set(x + 1, y - 1, [236, 244, 236], 80 - (i % 5) * 14); }
  contornar(T); return T;
}

function suporteArmas() {
  const T = tela(36, 44); sombra(T, 19, 41, 17, 3, 110);
  poste(T, 3, 8, 40); poste(T, 29, 8, 40);
  T.ret(3, 39, 6, 40, MAD[0]); T.ret(29, 39, 32, 40, MAD[0]);
  T.ret(2, 10, 33, 12, (x, y) => y === 10 ? MAD[4] : y === 12 ? MAD[0] : MAD[2]);   // trava de cima
  T.ret(2, 31, 33, 32, (x, y) => y === 31 ? MAD[3] : MAD[1]);                          // trava de baixo
  // bastões encostados (madeira clara/escura) e uma lança com ponta de ferro
  [[8, MAD, 3], [12, [[70, 46, 30], [110, 74, 44], [150, 104, 62], [186, 140, 90]], 2], [16, MAD, 4], [21, [[70, 46, 30], [110, 74, 44], [150, 104, 62], [186, 140, 90]], 3]].forEach(([x, P, y0]) => {
    T.ret(x, y0, x + 1, 38, (xx) => xx === x ? P[3] : P[1]); T.ret(x, y0 + 6, x + 1, y0 + 7, CORDA[1]);
  });
  T.ret(25, 4, 26, 38, (x) => x === 25 ? MAD[3] : MAD[1]);
  T.ret(24, 0, 27, 4, (x, y) => y === 0 ? null : x === 24 ? FERRO[3] : x === 27 ? FERRO[0] : FERRO[2]); T.set(25, 0, FERRO[3]); T.set(26, 0, FERRO[2]);
  T.ret(24, 5, 27, 5, FERR[2]);
  // manoplas de ferro penduradas na trava de baixo
  for (const bx of [8, 18]) { T.ret(bx, 33, bx + 4, 37, (x, y) => y === 33 ? FERRO[3] : x === bx + 4 ? FERRO[0] : (x - bx) % 2 ? FERRO[1] : FERRO[2]); }
  contornar(T); return T;
}

function braseiro() {
  const T = tela(22, 32); sombra(T, 11, 30, 9, 2, 120);
  // três pés de ferro
  for (const [x0, x1] of [[5, 3], [11, 11], [16, 19]]) for (let y = 20; y <= 29; y++) { const t = (y - 20) / 9; T.set(Math.round(x0 + (x1 - x0) * t), y, FERRO[x0 < 11 ? 2 : 1]); }
  // bacia
  for (let y = 15; y <= 21; y++) { const w = 9 - Math.max(0, y - 18) * 1.6; for (let x = Math.ceil(11 - w); x <= 11 + w; x++) T.set(x, y, y === 15 ? FERRO[3] : x < 8 ? FERRO[3] : x > 14 ? FERRO[0] : FERRO[1]); }
  elipse(T, 11, 15, 8, 1.6, (x, y, d) => d > 0.6 ? FERRO[3] : [255, 150, 60]);
  chama(T, 11, 15, 13, 5);
  contornar(T); return T;
}

function ringue() {
  const T = tela(128, 72);
  T.ret(0, 0, 127, 71, (x, y) => {
    if (x < 3 || x > 124 || y < 3 || y > 68) return (x + y) % 3 === 0 ? CORDA[0] : (x < 2 || y < 2 || x > 125 || y > 69) ? CORDA[0] : CORDA[2];
    const m = mancha(x, y, 12, 21); return h(x, y, 4) < 0.02 ? AREIA[1] : m > 0.78 ? AREIA[3] : m < 0.22 ? AREIA[1] : AREIA[2];
  });
  // estacas de madeira nos cantos
  for (const [x, y] of [[0, 0], [123, 0], [0, 67], [123, 67]]) T.ret(x, y, x + 4, y + 4, (xx, yy) => yy === y ? MAD[4] : xx === x + 4 ? MAD[0] : MAD[2]);
  // marcas de pés no meio
  for (const [x, y] of [[50, 30], [56, 34], [74, 38], [70, 32]]) T.ret(x, y, x + 2, y + 3, AREIA[0]);
  return T;
}

function estrado(P, faixa) {
  const T = tela(96, 40); sombra(T, 50, 37, 48, 3, 120);
  caixa(T, 2, 85, 27, 35, 24, (f, u, v, x, y) => {
    if (f === 'topo') return (v === 0 || v === 23) ? P[1] : faixa && u > 8 && u < 76 && v > 4 && v < 19 ? (u === 9 || u === 75 || v === 5 || v === 18 ? OURO_E : faixa[(u + v) % 7 === 0 ? 0 : 1]) : ((u + v * 3) % 19 === 0 ? P[2] : P[3]);
    if (f === 'lado') return v === 0 ? P[2] : P[0];
    return v === 0 ? P[4] || P[3] : v === 8 ? P[0] : blocos(u, v, 12, 4, 7, P);
  });
  return contornar(T), T;
}

function coluna(P, corda) {
  const T = tela(12, 60); sombra(T, 6, 58, 6, 2, 120);
  T.ret(2, 0, 9, 1, P[4] || P[3]);
  T.ret(3, 2, 8, 55, (x, y) => [P[3], P[3], P[2], P[2], P[1], P[0]][x - 3]);
  if (corda) for (const ry of [8, 11, 42, 45]) T.ret(2, ry, 9, ry + 1, (x, y) => y === ry ? CORDA[2] : CORDA[0]);
  T.ret(1, 54, 10, 57, (x, y) => y === 54 ? PED[4] : x > 8 ? PED[1] : PED[2]);
  contornar(T); return T;
}

// Pisos e paredes (16×16, repetem sem emenda).
function pisoPunho() { const T = tela(16, 16);
  T.ret(0, 0, 15, 15, (x, y) => { const linha = y < 8 ? 0 : 1, xx = (x + linha * 8) % 16;
    if (y === 0 || y === 8 || xx === 0) return PED[0]; if (y === 1 || y === 9 || xx === 1) return PED[3];
    const t = h(Math.floor((x + linha * 8) / 16), linha, 8); return h(x, y, 6) < 0.1 ? PED[1] : t < 0.4 ? PED[2] : misturar(PED[2], PED[3], 0.4); }); return T; }
function paredeBasePunho() { const T = tela(16, 16); T.ret(0, 0, 15, 15, (x, y) => y > 13 ? [40, 38, 36] : blocos(x, y, 8, 4, 13, PED)); return T; }
function paredeMeioPunho() { const T = tela(16, 16); T.ret(0, 0, 15, 15, (x, y) => (x % 8 === 0) ? MAD[0] : y === 6 ? MAD[3] : y === 7 ? MAD[0] : (x % 8 === 1) ? MAD[2] : h(x, Math.floor(y / 5), 4) < 0.2 ? MAD[1] : MAD[2]); return T; }
function paredeTopoPunho() { const T = tela(16, 16); T.ret(0, 0, 15, 15, (x, y) => y < 6 ? (y === 5 ? MAD[0] : MAD[1]) : y === 6 ? MAD[4] : y === 15 ? MAD[0] : (x === 8 && (y === 10 || y === 11)) ? BRONZE[3] : (x === 9 && (y === 10 || y === 11)) ? BRONZE[1] : y < 9 ? MAD[3] : MAD[2]); return T; }

// =====================================================================================================
// Escola dos Cinco Elementos
// =====================================================================================================
// Pedestal de pedra com faixa de jade; conteudo(T, cx, yTopo) desenha o elemento em cima.
function pedestal(conteudo) {
  const T = tela(26, 46); sombra(T, 14, 44, 12, 2.5, 120);
  caixa(T, 5, 18, 32, 43, 6, (f, u, v, x, y) => f === 'topo' ? (u === 0 ? MARM[4] : MARM[3]) : f === 'lado' ? (v === 2 || v === 3 ? JADEP[0] : MARM[0]) :
    (v === 0 ? MARM[4] : v === 2 || v === 3 ? (u % 4 === 0 ? OURO_E : JADEP[2]) : v === 11 ? MARM[0] : u < 2 ? MARM[3] : MARM[2]));
  conteudo(T, 13, 29);
  contornar(T); return T;
}
const bonsai = (T, cx, y) => {
  T.ret(cx - 5, y - 3, cx + 5, y, (x, yy) => yy === y - 3 ? [140, 70, 50] : x > cx + 3 ? [70, 34, 26] : [110, 54, 38]);   // vaso
  for (let i = 0; i < 9; i++) T.set(cx - 1 + Math.round(Math.sin(i * 0.8) * 2), y - 4 - i, i % 2 ? MAD[2] : MAD[3]);       // tronco torto
  for (const [fx, fy, r] of [[cx - 5, y - 12, 5], [cx + 4, y - 14, 4.5], [cx - 1, y - 18, 5], [cx + 2, y - 21, 3.5]])
    elipse(T, fx, fy, r + 0.5, r * 0.75, (x, yy, d) => d > 0.7 ? VERDE[0] : x < fx && yy < fy ? VERDE[3] : h(x, yy, 3) < 0.3 ? VERDE[1] : VERDE[2]);
};
const fogoTigela = (T, cx, y) => {
  for (let yy = y - 4; yy <= y; yy++) { const w = 6 - (yy - (y - 4)); for (let x = cx - w; x <= cx + w; x++) T.set(x, yy, yy === y - 4 ? BRONZE[3] : x < cx - 2 ? BRONZE[3] : x > cx + 2 ? BRONZE[0] : BRONZE[2]); }
  chama(T, cx, y - 4, 13, 4.5);
};
const sino = (T, cx, y) => {
  T.ret(cx - 7, y - 1, cx + 7, y, MAD[1]); poste(T, cx - 7, y - 22, y - 1); poste(T, cx + 5, y - 22, y - 1); T.ret(cx - 8, y - 23, cx + 8, y - 21, (x, yy) => yy === y - 23 ? MAD[4] : MAD[2]);
  for (let yy = y - 18; yy <= y - 4; yy++) { const w = 2.5 + (yy - (y - 18)) * 0.28; for (let x = Math.ceil(cx - w); x <= cx + w; x++) T.set(x, yy, x < cx - w + 2 ? BRONZE[3] : x > cx + w - 2 ? BRONZE[0] : (yy - y) % 4 === 0 ? BRONZE[1] : BRONZE[2]); }
  T.ret(cx - 1, y - 20, cx, y - 19, BRONZE[1]); T.ret(cx - 4, y - 3, cx + 4, y - 3, BRONZE[0]);
  for (const [dx, dy] of [[-2, -14], [1, -14], [-2, -11], [1, -11]]) T.set(cx + dx, y + dy, OURO_C);
};
const bacia = (T, cx, y) => {
  for (let yy = y - 5; yy <= y; yy++) { const w = 8 - Math.max(0, yy - (y - 2)) * 2; for (let x = cx - w; x <= cx + w; x++) T.set(x, yy, x < cx - 4 ? MARM[3] : x > cx + 4 ? MARM[0] : MARM[2]); }
  elipse(T, cx, y - 5, 8, 2.2, (x, yy, d) => d > 0.7 ? MARM[4] : (x + yy) % 5 === 0 ? AGUA[3] : d < 0.25 ? AGUA[2] : AGUA[1]);
  elipse(T, cx + 3, y - 9, 2.4, 1.4, (x, yy, d) => d > 0.6 ? [190, 70, 110] : [240, 150, 180]);   // flor de lótus
  T.set(cx + 3, y - 10, [255, 210, 230]);
  for (const [x, yy] of [[cx - 4, y - 5], [cx - 2, y - 6], [cx + 1, y - 4]]) T.set(x, yy, AGUA[3]);
};
const terraCristal = (T, cx, y) => {
  elipse(T, cx, y - 2, 7, 3, (x, yy, d) => d > 0.7 ? [120, 86, 40] : x < cx ? [196, 150, 70] : [160, 118, 54]);
  for (const [dx, alt, w] of [[-3, 9, 2], [1, 14, 2.5], [4, 8, 1.5]]) for (let yy = 0; yy < alt; yy++) { const ww = yy > alt - 3 ? w * (alt - yy) / 3 : w;
    for (let x = Math.ceil(-ww); x <= ww; x++) T.set(cx + dx + x, y - 3 - yy, x < 0 ? [255, 226, 120] : x > ww - 1 ? [176, 128, 30] : [228, 184, 70]); }
};
function painelCiclo() {
  const T = tela(56, 50);
  T.ret(1, 0, 54, 2, (x, y) => (x < 4 || x > 51) ? OURO_E : y === 0 ? JADEP[3] : JADEP[1]);
  T.ret(5, 3, 50, 44, (x, y) => (x === 5 || x === 50) ? [180, 166, 130] : mancha(x, y, 6, 5) > 0.65 ? [248, 240, 216] : [236, 226, 196]);
  T.ret(4, 45, 51, 46, (x, y) => y === 45 ? JADEP[2] : JADEP[0]);
  const cx = 28, cy = 23;
  // anel dourado do ciclo e os quatro elementos em volta da terra
  for (let a = 0; a < 360; a += 2) { const r = a * Math.PI / 180; T.set(cx + Math.cos(r) * 13, cy + Math.sin(r) * 13, OURO_E); }
  const bola = (bx, by, c, r) => elipse(T, bx, by, r, r, (x, y, d) => d > 0.75 ? esc(c, 0.6) : x < bx && y < by ? esc(c, 1.25) : c);
  bola(cx, cy, ELEM.terra, 5);
  bola(cx - 13, cy, ELEM.madeira, 4); bola(cx, cy - 13, ELEM.fogo, 4); bola(cx + 13, cy, [200, 204, 212], 4); bola(cx, cy + 13, [52, 76, 130], 4);
  // traços finos de nuvem nos cantos
  for (const [x, y] of [[9, 7], [43, 7], [9, 39], [43, 39]]) { T.ret(x, y, x + 4, y, [180, 166, 130]); T.set(x + 1, y - 1, [180, 166, 130]); }
  for (const bx of [8, 47]) { T.ret(bx, 47, bx, 49, ELEM.fogo); }
  contornar(T); return T;
}
function tapeteCiclo() {
  const T = tela(96, 52), cx = 47.5, cy = 25.5;
  elipse(T, cx, cy, 47.5, 25.5, (x, y, d) => {
    if (d > 0.9) return JADEP[0]; if (d > 0.8) return (Math.round(Math.atan2(y - cy, (x - cx) / 1.85) * 12) % 2 === 0) ? OURO_E : JADEP[2];
    if (d < 0.2) return d > 0.15 ? OURO_E : (x + y) % 6 === 0 ? esc(ELEM.terra, 1.15) : ELEM.terra;
    const a = Math.atan2(y - cy, (x - cx) / 1.85) * 180 / Math.PI;   // 0 = direita, 90 = baixo
    const c = a > -45 && a <= 45 ? [196, 200, 208] : a > 45 && a <= 135 ? [56, 84, 140] : a > -135 && a <= -45 ? ELEM.fogo : ELEM.madeira;
    if (Math.abs(((a + 360) % 90) - 45) < 1.4) return OURO_E;
    return d > 0.6 ? esc(c, 0.85) : (x * 3 + y) % 11 === 0 ? esc(c, 1.15) : c;
  });
  return T;
}
function estantePergaminhos() {
  const T = tela(38, 50); sombra(T, 20, 47, 18, 3, 110);
  caixa(T, 2, 31, 4, 46, 6, (f, u, v) => f === 'topo' ? MAD[3] : f === 'lado' ? MAD[0] : (u < 2 || u > 27 || v < 2 || v > 40 || v % 13 === 1) ? MAD[2] : [34, 22, 16]);
  for (const prat of [0, 1, 2]) { const yb = 4 + 13 * (prat + 1);
    for (let k = 0; k < 6; k++) { const x = 5 + k * 4, cores = [ELEM.madeira, ELEM.fogo, ELEM.terra, [200, 204, 212], [52, 76, 130]];
      if ((k + prat) % 5 === 4) { T.ret(x, yb - 7, x + 2, yb - 1, (xx) => xx === x ? [196, 210, 200] : [120, 150, 140]); continue; }   // jarro
      for (let y = yb - 4; y <= yb - 1; y++) T.ret(x, y, x + 3, y, (xx) => xx === x ? PAPEL[2] : xx === x + 3 ? [176, 168, 140] : PAPEL[1]);
      T.ret(x + 1, yb - 4, x + 1, yb - 1, cores[(k + prat * 2) % 5]);
    } }
  contornar(T); return T;
}
function pisoElementos() { const T = tela(16, 16);
  T.ret(0, 0, 15, 15, (x, y) => { if (x === 0 || y === 0) return AZUL_P[0]; if (x === 1 || y === 1) return AZUL_P[3];
    if ((x === 8 && y === 8)) return JADEP[2]; if (Math.abs(x - 8) + Math.abs(y - 8) === 3) return AZUL_P[1];
    return h(x, y, 11) < 0.08 ? AZUL_P[1] : AZUL_P[2]; }); return T; }
function paredeBaseElementos() { const T = tela(16, 16); T.ret(0, 0, 15, 15, (x, y) => y > 13 ? JADEP[0] : y === 0 ? OURO_E : (x % 8 === 0) ? JADEP[0] : (x % 8 === 1 || y === 2) ? JADEP[3] : (y === 12) ? JADEP[1] : JADEP[2]); return T; }
function paredeMeioElementos() { const T = tela(16, 16); T.ret(0, 0, 15, 15, (x, y) => { const m = mancha(x, y, 5, 17); return m > 0.66 ? [242, 236, 218] : m < 0.3 ? [222, 212, 188] : [234, 226, 204]; }); return T; }
function paredeTopoElementos() { const T = tela(16, 16), cores = [ELEM.madeira, ELEM.fogo, ELEM.terra, ELEM.metal, ELEM.agua];
  T.ret(0, 0, 15, 15, (x, y) => { if (y < 5) return y === 4 ? JADEP[0] : JADEP[1]; if (y === 5 || y === 12) return CONT; if (y > 12) return JADEP[2];
    if (x === 15) return OURO_E; const c = cores[Math.floor(x / 3)]; return y === 6 ? esc(c, 1.2) : y === 11 ? esc(c, 0.75) : c; }); return T; }

// =====================================================================================================
// Peças e salas
// =====================================================================================================
const PECAS = {
  Punho_Saco_Pancada: sacoPancada(), Punho_Pesos_Pedra: pesosPedra(), Punho_Painel: painelPunho(), Punho_Faixa: faixaPunho(),
  Punho_Tina_Ervas: tinaErvas(), Punho_Suporte_Armas: suporteArmas(), Punho_Braseiro: braseiro(), Punho_Ringue: ringue(),
  Punho_Estrado: estrado(PED, null), Punho_Coluna: coluna(MAD, true),
  Elem_Pedestal_Madeira: pedestal(bonsai), Elem_Pedestal_Fogo: pedestal(fogoTigela), Elem_Pedestal_Terra: pedestal(terraCristal),
  Elem_Pedestal_Metal: pedestal(sino), Elem_Pedestal_Agua: pedestal(bacia), Elem_Painel_Ciclo: painelCiclo(), Elem_Tapete_Ciclo: tapeteCiclo(),
  Elem_Estrado: estrado(MARM, [JADEP[1], JADEP[2]]), Elem_Estante: estantePergaminhos(), Elem_Coluna: coluna(JADEP, false),
};
const PISOS = {
  Punho_Piso: pisoPunho(), Punho_Parede_Base: paredeBasePunho(), Punho_Parede_Meio: paredeMeioPunho(), Punho_Parede_Topo: paredeTopoPunho(),
  Elem_Piso: pisoElementos(), Elem_Parede_Base: paredeBaseElementos(), Elem_Parede_Meio: paredeMeioElementos(), Elem_Parede_Topo: paredeTopoElementos(),
};

const DOJO = 'Assets/Tiles/Art/Dojos/', ESCOLA = 'Assets/Tiles/Art/Interior Chines/';
const P = n => DOJO + n + '.png';
// Luz: cor (0–1), raio, intensidade, tremor (0 = parada) e altura (dy) acima da base da peça.
const luzFogo = { cor: [1, 0.66, 0.36], raio: 4, forca: 0.9, tremor: 0.14, dy: 1.3 };
const SALAS = [
  {
    nome: 'Punho', largura: 20, altura: 12, mestre: [10, 9.6],
    piso: 'Punho_Piso', parede: ['Punho_Parede_Base', 'Punho_Parede_Meio', 'Punho_Parede_Topo'], luzAmbiente: [1, 0.78, 0.6],
    itens: [
      { arq: P('Punho_Ringue'), x: 10, y: 2.1, ordem: 1 },
      { arq: P('Punho_Estrado'), x: 10, y: 8.4, ordem: 1 },
      { arq: P('Punho_Painel'), x: 10, y: 12.1, ordem: -1 },
      { arq: P('Punho_Faixa'), x: 5.6, y: 12.4, ordem: -1 }, { arq: P('Punho_Faixa'), x: 14.4, y: 12.4, ordem: -1 },
      { arq: P('Punho_Braseiro'), x: 5.4, y: 9.3, ordem: 5, colisor: true, luz: luzFogo },
      { arq: P('Punho_Braseiro'), x: 14.6, y: 9.3, ordem: 5, colisor: true, luz: luzFogo },
      { arq: P('Punho_Coluna'), x: 4.2, y: 0.7, ordem: 5, colisor: true }, { arq: P('Punho_Coluna'), x: 15.8, y: 0.7, ordem: 5, colisor: true },
      { arq: P('Punho_Saco_Pancada'), x: 1.6, y: 8.6, ordem: 5, colisor: true },
      { arq: P('Punho_Saco_Pancada'), x: 1.6, y: 4.6, ordem: 5, colisor: true },
      { arq: ESCOLA + 'Escola_Boneco_Treino.png', x: 2.0, y: 1.0, ordem: 5, colisor: true },
      { arq: P('Punho_Suporte_Armas'), x: 18.3, y: 9.4, ordem: 5, colisor: true },
      { arq: P('Punho_Tina_Ervas'), x: 18.0, y: 5.4, ordem: 5, colisor: true, luz: { cor: [0.55, 1, 0.55], raio: 2.6, forca: 0.6, tremor: 0.05, dy: 1.2 } },
      { arq: P('Punho_Pesos_Pedra'), x: 17.9, y: 1.2, ordem: 5, colisor: true },
      { arq: ESCOLA + 'Escola_Tambor.png', x: 7.3, y: 10.6, ordem: 5, colisor: true },
    ],
  },
  {
    nome: 'Elementos', largura: 20, altura: 12, mestre: [10, 9.6],
    piso: 'Elem_Piso', parede: ['Elem_Parede_Base', 'Elem_Parede_Meio', 'Elem_Parede_Topo'], luzAmbiente: [0.86, 0.92, 1],
    itens: [
      { arq: P('Elem_Tapete_Ciclo'), x: 10, y: 2.6, ordem: 1 },
      { arq: P('Elem_Estrado'), x: 10, y: 8.4, ordem: 1 },
      { arq: P('Elem_Painel_Ciclo'), x: 10, y: 12.1, ordem: -1 },
      { arq: ESCOLA + 'Janela_Trelica.png', x: 3.4, y: 12.7, ordem: -1, luz: { cor: [0.85, 0.92, 1], raio: 4, forca: 0.5, tremor: 0, dy: -1.2 } },
      { arq: ESCOLA + 'Janela_Trelica.png', x: 16.6, y: 12.7, ordem: -1, luz: { cor: [0.85, 0.92, 1], raio: 4, forca: 0.5, tremor: 0, dy: -1.2 } },
      { arq: P('Elem_Pedestal_Madeira'), x: 3.0, y: 4.6, ordem: 5, colisor: true, luz: { cor: [0.5, 1, 0.55], raio: 2.4, forca: 0.6, tremor: 0.03, dy: 2 } },
      { arq: P('Elem_Pedestal_Fogo'), x: 5.4, y: 8.9, ordem: 5, colisor: true, luz: luzFogo },
      { arq: P('Elem_Pedestal_Metal'), x: 14.6, y: 8.9, ordem: 5, colisor: true, luz: { cor: [1, 0.95, 0.8], raio: 2.4, forca: 0.6, tremor: 0.03, dy: 2 } },
      { arq: P('Elem_Pedestal_Agua'), x: 17.0, y: 4.6, ordem: 5, colisor: true, luz: { cor: [0.5, 0.75, 1], raio: 2.6, forca: 0.7, tremor: 0.05, dy: 2 } },
      { arq: P('Elem_Estante'), x: 1.6, y: 9.4, ordem: 5, colisor: true }, { arq: P('Elem_Estante'), x: 18.4, y: 9.4, ordem: 5, colisor: true },
      { arq: P('Elem_Coluna'), x: 4.2, y: 0.7, ordem: 5, colisor: true }, { arq: P('Elem_Coluna'), x: 15.8, y: 0.7, ordem: 5, colisor: true },
      { arq: ESCOLA + 'Lanterna_Papel.png', x: 0.8, y: 1.6, ordem: 5, colisor: true, luz: { cor: [1, 0.82, 0.55], raio: 5, forca: 0.9, tremor: 0.06, dy: 1.7 } },
      { arq: ESCOLA + 'Lanterna_Papel.png', x: 19.2, y: 1.6, ordem: 5, colisor: true, luz: { cor: [1, 0.82, 0.55], raio: 5, forca: 0.9, tremor: 0.06, dy: 1.7 } },
    ],
  },
];

// ---------- gravar ----------
const prev = path.join(RAIZ, 'Docs/Escolas/previas/interiores');
fs.mkdirSync(prev, { recursive: true });
for (const [n, T] of Object.entries({ ...PECAS, ...PISOS })) B.gravar(path.join(prev, n + '.png'), T);
const assets = process.argv.includes('--assets');
if (assets) {
  fs.mkdirSync(path.join(RAIZ, DOJO, 'Pisos'), { recursive: true });
  for (const [n, T] of Object.entries(PECAS)) B.gravar(path.join(RAIZ, DOJO, n + '.png'), T);
  for (const [n, T] of Object.entries(PISOS)) B.gravar(path.join(RAIZ, DOJO, 'Pisos', n + '.png'), T);
  const semLuz = { cor: [0, 0, 0], raio: 0, forca: 0, tremor: 0, dy: 0 };
  const json = { salas: SALAS.map(s => ({ ...s, itens: s.itens.map(i => ({ colisor: false, ...i, luz: i.luz || semLuz })) })) };
  fs.writeFileSync(path.join(RAIZ, DOJO, 'Interiores_dojos.json'), JSON.stringify(json, null, 1));
}

// ---------- prévia das salas montadas (3×), na ordem de desenho do jogo ----------
function lerArq(arq) {
  const nome = path.basename(arq, '.png');
  if (PECAS[nome]) return PECAS[nome];
  const f = path.join(RAIZ, arq); return fs.existsSync(f) ? B.lerPNG(f) : null;
}
function mestre(id) {
  const f = path.join(RAIZ, 'Assets/Resources/Moradores', id + ' Down.png'); if (!fs.existsSync(f)) return null;
  const im = B.lerPNG(f), w = im.w / 4, o = { w, h: im.h, p: [] };
  for (let y = 0; y < im.h; y++) for (let x = 0; x < w; x++) o.p.push(im.p[y * im.w + x]);
  return o;
}
for (const [s, id] of [[SALAS[0], 'tie_shan'], [SALAS[1], 'lan_yue']]) {
  const K = 3, U = 16, M = 2, W = (s.largura + M * 2) * U, Hh = (s.altura + 3 + M * 2) * U, F = { w: W * K, h: Hh * K, p: new Array(W * K * Hh * K) };
  for (let i = 0; i < F.p.length; i++) F.p[i] = [8, 8, 10, 255];
  const colar = (im, xa, ya, flip) => { if (!im) return; for (let y = 0; y < im.h; y++) for (let x = 0; x < im.w; x++) { const c = im.p[y * im.w + (flip ? im.w - 1 - x : x)]; if (!c || !c[3]) continue; const t = c[3] / 255;
    for (let u = 0; u < K; u++) for (let v = 0; v < K; v++) { const X = (Math.round(xa) + x) * K + u, Y = (Math.round(ya) + y) * K + v; if (X < 0 || Y < 0 || X >= F.w || Y >= F.h) continue;
      const i = Y * F.w + X, f = F.p[i]; F.p[i] = [Math.round(f[0] * (1 - t) + c[0] * t), Math.round(f[1] * (1 - t) + c[1] * t), Math.round(f[2] * (1 - t) + c[2] * t), 255]; } } };
  const telaY = yLocal => (s.altura + 3 + M - yLocal) * U;   // y local (em unidades, para cima) → y da imagem (para baixo)
  for (let x = 0; x < s.largura; x++) {
    for (let y = 0; y < s.altura; y++) colar(PISOS[s.piso], (x + M) * U, telaY(y + 1));
    s.parede.forEach((n, k) => colar(PISOS[n], (x + M) * U, telaY(s.altura + k + 1)));
  }
  const itens = s.itens.map(i => ({ ...i, im: lerArq(i.arq) })).filter(i => i.im);
  const npc = mestre(id); if (npc) itens.push({ im: npc, x: s.mestre[0], y: s.mestre[1] - 2.5 / 16, ordem: 5 });
  itens.sort((a, b) => a.ordem - b.ordem || b.y - a.y);
  for (const i of itens) colar(i.im, (i.x + M) * U - i.im.w / 2, telaY(i.y) - i.im.h);
  B.gravar(path.join(RAIZ, 'Prints', `previa_interior_${s.nome.toLowerCase()}.png`), F);
}
console.log('ok', Object.keys(PECAS).length, 'peças,', Object.keys(PISOS).length, 'pisos', assets ? '(gravados em Assets)' : '');

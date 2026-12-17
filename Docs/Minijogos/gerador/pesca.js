// Peças do minijogo da pesca (pixel art, 1 pixel = 4 unidades do Canvas 1920x1080, como o menu novo).
// Tanque = o lago visto de lado: superfície, raios de luz, pedras, lanterna de pedra afundada, areia e algas.
// A rede tem duas camadas (fundo e frente) e o peixe nada no meio delas.
// Usado por minijogos.js (que grava as peças e monta as prévias).
const path = require('path');
process.env.MENU_PECAS = process.env.MENU_PECAS || path.join(require('os').tmpdir(), 'minijogos_pecas');
const M = require('../../Menu/gerador/menu_novo.js');
const { tela, contornar, h, dither, clamp, mist, mancha, CONT, OURO, OURO_C, OURO_E, LACA, MAD, JADE, JADE_C, JADE_E } = M;

const LT = 122, AT = 176;            // miolo do tanque (AT = altura do canal no MinigamePesca)
const REDE = 46;                     // altura da rede (26% do canal)
const DIA = { agua: [[18, 58, 92], [26, 82, 118], [40, 110, 146], [66, 146, 172], [116, 190, 200]], areia: [[84, 78, 66], [126, 114, 86], [166, 150, 108], [198, 182, 134]], pedra: [[26, 48, 62], [44, 72, 84], [68, 98, 106], [100, 130, 130]], luz: [210, 244, 236] };
const NOITE = { agua: [[10, 18, 48], [16, 30, 70], [24, 46, 94], [38, 68, 124], [78, 116, 170]], areia: [[40, 42, 62], [62, 64, 86], [88, 90, 112], [116, 118, 140]], pedra: [[14, 22, 44], [26, 38, 64], [42, 58, 88], [66, 86, 118]], luz: [176, 200, 255] };

// pedra arredondada com luz de cima/esquerda
function pedra(T, cx, cy, rx, ry, C, s) {
  for (let y = Math.floor(cy - ry); y <= cy + ry; y++) for (let x = Math.floor(cx - rx); x <= cx + rx; x++) {
    const nx = (x - cx) / rx, ny = (y - cy) / ry, r = nx * nx + ny * ny + (mancha(x + 50, y + 50, 4, s) - 0.5) * 0.35; if (r > 1) continue;
    const l = -nx * 0.5 - ny * 0.8 + (mancha(x + 90, y + 20, 3, s + 1) - 0.5) * 0.5;
    T.set(x, y, r > 0.86 && l < 0.2 ? C[0] : C[l > 0.45 ? 3 : l > 0 ? 2 : l > -0.5 ? 1 : 0]);
  }
}
function fundoTanque(P) {
  const T = tela(LT, AT);
  for (let y = 0; y < AT; y++) for (let x = 0; x < LT; x++) {   // água: faixas com pontilhado, mais escura no fundo
    const t = clamp(3.7 - y / AT * 4 + (mancha(x, y, 22, 3) - 0.5) * 0.9, 0, 3.99), i = Math.floor(t); T.set(x, y, dither(x, y, t - i) ? P.agua[Math.min(4, i + 1)] : P.agua[i]);
  }
  // paredões de pedra ao longe (silhuetas em duas distâncias)
  for (let x = 0; x < LT; x++) {
    const a = 104 + Math.abs(x - 64) * -0.55 + mancha(x, 0, 9, 11) * 26, b = 132 - Math.max(0, Math.abs(x - 58) - 26) * 0.9 + mancha(x, 0, 7, 12) * 18;
    for (let y = Math.floor(a); y < AT; y++) T.set(x, y, mist(P.agua[0], P.agua[1], y - a < 2 ? 0.95 : 0.5));
    for (let y = Math.floor(b); y < AT; y++) T.set(x, y, mist(P.agua[0], P.pedra[0], y - b < 2 ? 0 : 0.5));
  }
  // areia com ondinhas
  for (let x = 0; x < LT; x++) { const a = 158 + Math.sin(x * 0.07) * 2.5 + mancha(x, 0, 14, 21) * 4; for (let y = Math.floor(a); y < AT; y++) { const d = y - a, o = Math.sin(x * 0.35 + y * 1.1 + mancha(x, y, 8, 5) * 4); T.set(x, y, d < 1 ? P.areia[3] : o > 0.55 ? P.areia[3] : o < -0.6 ? P.areia[1] : h(x, y, 6) < 0.03 ? P.areia[0] : P.areia[2]); } }
  // lanterna de pedra afundada, tombada para o lado, meio enterrada
  const lx = 90, ly = 160, inc = (x, y) => [lx + x * 0.97 - y * 0.2, ly + y * 0.97 + x * 0.2];
  const peca3 = (x0, x1, y0, y1, fx) => { for (let y = y0; y <= y1; y += 0.5) for (let x = x0; x <= x1; x += 0.5) { const [X, Y] = inc(x, y); T.set(X, Y, fx(x, y)); } };
  const C = P.pedra, musgo = mist(C[2], [70, 140, 90], 0.5);
  const tomPedra = (x, w) => x < -w * 0.4 ? C[3] : x < w * 0.35 ? C[2] : C[1];
  peca3(-3, 3, -14, 2, (x) => tomPedra(x, 3));                                          // coluna
  peca3(-7, 7, -17, -14, (x, y) => y < -16 ? C[3] : x > 4 ? C[0] : C[1]);               // prato
  peca3(-5, 5, -26, -17, (x, y) => Math.abs(x) < 2.4 && y > -25 && y < -18.5 ? mist(P.luz, OURO_C, 0.6) : tomPedra(x, 5));   // caixa de luz
  for (let i = 0; i < 6; i++) peca3(-10 + i * 1.5, 10 - i * 1.5, -28 - i, -27 - i, (x, y) => i === 0 ? C[0] : h(Math.round(x), i, 8) < 0.3 ? musgo : x < 0 ? C[3] : C[2]);
  peca3(-1, 1, -36, -33, () => C[3]);
  pedra(T, 14, 164, 15, 10, P.pedra, 1); pedra(T, 30, 168, 9, 6, P.pedra, 2); pedra(T, 111, 168, 13, 9, P.pedra, 3); pedra(T, 99, 171, 7, 4, P.pedra, 4);
  for (const [x, y, c] of [[48, 168, 3], [56, 171, 1], [64, 167, 3], [70, 172, 2], [42, 173, 1]]) { T.set(x, y, P.pedra[3]); T.set(x + 1, y, P.pedra[c]); T.set(x, y + 1, P.pedra[1]); T.set(x + 1, y + 1, P.pedra[0]); }
  // vinheta nas laterais (o tanque tem profundidade)
  for (let y = 0; y < AT; y++) for (let x = 0; x < LT; x++) { const d = Math.min(x, LT - 1 - x); if (d < 5) T.set(x, y, P.agua[0], d < 2 ? 130 : 60); }
  return T;
}
// Raios de luz (camada por cima, pulsa no jogo) e superfície com ondas (4 quadros).
function raios(P) {
  const T = tela(LT, 130);
  for (const [x0, larg, inc, forca] of [[18, 10, 0.28, 70], [40, 5, 0.3, 50], [62, 14, 0.26, 78], [92, 6, 0.3, 54]])
    for (let y = 4; y < 130; y++) for (let x = 0; x < LT; x++) { const c = x - (x0 + y * inc), w = larg * (1 + y * 0.006); if (c < 0 || c > w) continue; const a = forca * (1 - y / 130) * (c < 1 || c > w - 1 ? 0.5 : 1); if (a > 4) T.set(x, y, P.luz, Math.round(a / 8) * 8); }
  return T;
}
function superficie(P, q) {
  const T = tela(LT, 14);
  for (let x = 0; x < LT; x++) {
    const o = 5 + Math.sin(x * 0.17 + q * Math.PI / 2) * 1.6 + Math.sin(x * 0.07 - q * Math.PI / 2) * 1.2;
    for (let y = 0; y < o; y++) T.set(x, y, mist(P.agua[4], P.luz, 0.55), 235);
    T.set(x, o, [255, 255, 255], 235); T.set(x, o + 1, P.luz, 170); if (Math.sin(x * 0.29 + q * 1.57) > 0.2) T.set(x, o + 3, P.luz, 120); if (Math.sin(x * 0.21 - q * 1.57 + 2) > 0.65) T.set(x, o + 5, P.luz, 80);
  }
  return T;
}
// Folhas de lótus boiando (vistas por baixo da linha d'água, com talos).
function lotus() {
  const T = tela(LT, 60), V = [[22, 66, 48], [40, 104, 66], [70, 146, 86], [122, 190, 112]];
  const folha = (cx, cy, rx) => { for (let y = -3; y <= 3; y++) for (let x = -rx; x <= rx; x++) { const r = (x / rx) ** 2 + (y / 3.2) ** 2; if (r > 1 || (x > 2 && x < 5 && y > 0)) continue; T.set(cx + x, cy + y, y < -1 ? V[3] : y < 1 ? (x % 5 === 0 ? V[1] : V[2]) : V[1]); } };
  const talo = (x, y0, n, s) => { for (let i = 0; i < n; i++) { const X = x + Math.sin(i * 0.12 + s) * 2; T.set(X, y0 + i, V[1]); T.set(X + 1, y0 + i, V[0]); } };
  talo(13, 6, 46, 0); talo(103, 6, 38, 2); talo(111, 6, 52, 1);
  folha(13, 4, 11); folha(112, 4, 9); folha(98, 5, 8);
  // flor de lótus
  const R = [[170, 60, 100], [226, 116, 148], [250, 184, 200], [255, 236, 240]];
  for (const [x, y, c] of [[26, 2, 1], [27, 1, 2], [27, 2, 2], [28, 0, 3], [28, 1, 3], [28, 2, 2], [29, 1, 2], [29, 2, 2], [30, 2, 1], [25, 3, 0], [26, 3, 1], [27, 3, 1], [28, 3, 1], [29, 3, 1], [30, 3, 1], [31, 3, 0]]) T.set(x, y, R[c]);
  contornar(T, V[0]); return T;
}
// Moita de algas (4 quadros de balanço). Fica nas laterais, na frente da areia.
function alga(q, s) {
  const T = tela(34, 62), V = s ? [[30, 48, 34], [74, 92, 40], [122, 136, 58], [178, 184, 96]] : [[14, 54, 48], [30, 94, 70], [58, 140, 92], [118, 192, 124]];
  const fitas = s ? [[8, 34, 0.2], [14, 46, 1.3], [20, 38, 2.4], [26, 26, 3]] : [[7, 40, 0], [12, 56, 0.9], [18, 48, 2], [23, 34, 2.6], [28, 22, 3.4]];
  for (const [x, alt, f] of fitas) for (let i = 0; i < alt; i++) {
    const t = i / alt, X = x + Math.sin(i * 0.16 + f - q * Math.PI / 2) * 3.2 * t, w = t > 0.85 ? 0 : 1, y = 61 - i;
    for (let k = 0; k <= w + (t < 0.6 ? 1 : 0); k++) T.set(X + k, y, k === 0 ? V[3] : k === 1 ? V[2] : V[1]);
    if (i % 5 === 2 && t < 0.9) { const l = Math.floor(i / 5) % 2 ? 1 : -1; T.set(X + (l > 0 ? w + 2 : -1), y, V[2]); T.set(X + (l > 0 ? w + 3 : -2), y - 1, V[3]); }
  }
  contornar(T, V[0]); return T;
}
// Moldura do tanque: laca com filete dourado e sombra por dentro (miolo vazado).
function moldura(w, hh, b = 4) {
  const T = tela(w + b * 2, hh + b * 2);
  T.ret(0, 0, T.w - 1, T.h - 1, (x, y) => {
    const d = Math.min(x, y, T.w - 1 - x, T.h - 1 - y), esc = (x === T.w - 1 - d || y === T.h - 1 - d) && !(x === d || y === d);
    if (d >= b) return null;
    return d === 0 ? CONT : d === 1 ? (esc ? OURO_E : OURO_C) : d === 2 ? (esc ? LACA[0] : LACA[3]) : CONT;
  });
  for (const [x, y, sx, sy] of [[b, b, 1, 1], [b + w - 1, b, -1, 1], [b, b + hh - 1, 1, -1], [b + w - 1, b + hh - 1, -1, -1]])   // cantoneiras douradas
    for (let i = 0; i < 7; i++) for (let j = 0; j < 7 - i; j++) if (i + j === 6 || i === 0 || j === 0) T.set(x + i * sx, y + j * sy, i + j === 6 ? OURO_E : OURO);
  return T;
}
// Puçá: aro de bambu em elipse (3/4), saco de malha e pesinhos de pedra embaixo.
const LR = 88;
function rede(frente) {
  const T = tela(LR, REDE + 4), cx = LR / 2 - 0.5, rx = 41, ry = 5, y0 = 6, fim = REDE + 1;
  const C = [[64, 88, 70], [128, 168, 128], [198, 226, 180], [240, 250, 220]], BA = [[78, 58, 24], [142, 112, 50], [198, 168, 84], [236, 214, 136]];
  const raioX = y => rx * (1 - 0.16 * Math.pow((y - y0) / (fim - y0), 2.2));
  // malha em losangos, presa no aro; a do fundo é mais escura e transparente
  for (let y = y0; y <= fim; y++) for (let x = 0; x < LR; x++) {
    const R = raioX(y), nx = (x - cx) / R; if (Math.abs(nx) > 1) continue;
    const arco = Math.sqrt(1 - nx * nx) * ry * (frente ? 1 : -1), yy = y - arco, base = fim - 4 + arco * 0.8; if (y > base || y < y0 + arco) continue;
    const a = Math.asin(clamp(nx, -1, 1)) * 34, u = a + yy, v = a - yy;
    const passo = frente ? 12 : 8, linha = ((Math.round(u) % passo) + passo) % passo === 0 || ((Math.round(v) % passo) + passo) % passo === 0;
    if (linha) T.set(x, y, frente ? (nx < -0.2 ? C[3] : C[2]) : C[0], frente ? 190 : 150);
    if (Math.abs(nx) > 0.965) T.set(x, y, frente ? C[2] : C[1]);
  }
  for (let x = 0; x < LR; x++) {   // borda de baixo com os pesinhos
    const nx = (x - cx) / raioX(fim); if (Math.abs(nx) > 1) continue; const y = fim - 4 + Math.sqrt(1 - nx * nx) * ry * 0.8 * (frente ? 1 : -1);
    T.set(x, y, frente ? C[3] : C[0]); if (frente) { T.set(x, y + 1, C[1]); if (x % 10 === 4) for (const [a, b, c] of [[0, 1, 2], [1, 1, 1], [0, 2, 1], [1, 2, 0], [-1, 1, 2], [-1, 2, 1]]) T.set(x + a, y + b, [[70, 76, 84], [112, 120, 126], [164, 172, 174]][c]); }
  }
  for (let x = 0; x < LR; x++) {   // aro de bambu, com os nós
    const nx = (x - cx) / (rx + 1.5); if (Math.abs(nx) > 1) continue; const y = Math.round(y0 + Math.sqrt(1 - nx * nx) * ry * (frente ? 1 : -1)), no = x % 14 === 6;
    T.set(x, y - 1, no ? BA[1] : BA[3]); T.set(x, y, no ? BA[0] : BA[2]); T.set(x, y + 1, BA[0]);
  }
  for (const s of [0, LR - 3]) { T.set(s, y0 - 1, BA[2]); T.set(s + 1, y0 - 1, BA[2]); T.set(s + 2, y0 - 1, BA[2]); T.set(s, y0, BA[1]); T.set(s + 1, y0, BA[1]); T.set(s + 2, y0, BA[1]); T.set(s, y0 + 1, BA[0]); T.set(s + 1, y0 + 1, BA[0]); T.set(s + 2, y0 + 1, BA[0]); }
  return T;
}
// Brilho de jade em volta da rede quando o peixe está dentro.
function redeBrilho() {
  const T = tela(LR + 8, REDE + 8), w = T.w, hh = T.h;
  T.ret(0, 0, w - 1, hh - 1, (x, y) => null);
  for (let y = 0; y < hh; y++) for (let x = 0; x < w; x++) { const d = Math.min(x, y, w - 1 - x, hh - 1 - y), canto = Math.min(x, w - 1 - x) + Math.min(y, hh - 1 - y); if (canto < 5) continue; if (d < 4) T.set(x, y, JADE_C, [36, 80, 130, 60][d]); else T.set(x, y, JADE, 26); }
  return T;
}
function cabo() {   // vara de bambu que segura a rede, sai pela superfície
  const T = tela(5, 190), BA = [[78, 58, 24], [142, 112, 50], [198, 168, 84], [236, 214, 136]];
  for (let y = 0; y < 190; y++) { const no = y % 24 < 2; T.set(0, y, BA[0]); T.set(1, y, no ? BA[1] : BA[3]); T.set(2, y, no ? BA[1] : BA[2]); T.set(3, y, BA[1]); T.set(4, y, BA[0]); if (y % 24 === 0) { T.set(1, y, BA[0]); T.set(2, y, BA[0]); } }
  return T;
}
// Medidor da captura: cano de bambu com o miolo aberto; a parte cheia é uma peça à parte.
function medidor(hh) {
  const T = tela(18, hh), BA = [[58, 44, 20], [118, 92, 42], [172, 144, 70], [214, 190, 110], [244, 228, 160]];
  for (let y = 0; y < hh; y++) for (let x = 0; x < 18; x++) {
    const ponta = y < 5 || y >= hh - 5, d = Math.min(x, 17 - x);
    if (ponta) { const k = Math.min(y, hh - 1 - y); if (k === 0 && d < 2) continue; T.set(x, y, k === 0 || d === 0 ? CONT : x < 5 ? OURO_C : x < 12 ? OURO : OURO_E); if (k === 4) T.set(x, y, CONT); continue; }
    if (d === 0) { T.set(x, y, BA[0]); continue; }
    if (d < 4) { const no = (y - 5) % 33 < 2; T.set(x, y, x < 9 ? (d === 1 ? (no ? BA[2] : BA[4]) : d === 2 ? (no ? BA[1] : BA[3]) : BA[0]) : (d === 1 ? BA[1] : d === 2 ? BA[2] : BA[0])); if ((y - 5) % 33 === 2) T.set(x, y, BA[0]); continue; }
    T.set(x, y, x < 6 ? MAD[0] : MAD[1]);
  }
  return T;
}
function medidorCheio(hh, baixo) {
  const C = baixo ? [[110, 20, 22], [172, 40, 34], [226, 84, 62], [255, 160, 130]] : [[146, 92, 26], [212, 148, 48], [248, 204, 92], [255, 244, 190]], T = tela(10, hh);
  for (let y = 0; y < hh; y++) for (let x = 0; x < 10; x++) T.set(x, y, x === 0 ? C[1] : x < 3 ? C[3] : x < 6 ? C[2] : x < 8 ? C[1] : C[0]);
  for (let y = 4; y < hh; y += 9) { T.set(5 + (y % 4), y, C[3]); T.set(3 + (y % 5), y + 4, C[3]); }
  return T;
}
function bolha(r) { const n = r * 2 + 1, T = tela(n, n); for (let y = 0; y < n; y++) for (let x = 0; x < n; x++) { const d = Math.hypot(x - r, y - r); if (d > r + 0.3) continue; if (d > r - 0.8) T.set(x, y, [214, 242, 250], 220); else T.set(x, y, [170, 220, 240], 60); } if (r > 1) T.set(r - 1, r - 1, [255, 255, 255]); return T; }
function gota() { const T = tela(4, 5); for (const [x, y, c] of [[1, 0, 2], [1, 1, 2], [2, 1, 1], [0, 2, 2], [1, 2, 2], [2, 2, 1], [3, 2, 0], [0, 3, 1], [1, 3, 1], [2, 3, 0], [3, 3, 0], [1, 4, 0], [2, 4, 0]]) T.set(x, y, [[70, 140, 180], [150, 210, 232], [236, 252, 255]][c]); return T; }
function silhueta() { const T = tela(13, 7), C = [12, 40, 66]; ['....ooooo....', 'o.ooooooooo..', 'ooooooooooooo', 'o.ooooooooo..', '....ooooo....'].forEach((l, y) => [...l].forEach((c, x) => { if (c === 'o') T.set(x, y + 1, C, 150); })); return T; }
// Raios dourados atrás do peixe pescado (2 quadros que se alternam).
function brilhoRaios(q, c1 = OURO_C, c2 = OURO) {
  const N = 96, T = tela(N, N), m = N / 2 - 0.5;
  for (let y = 0; y < N; y++) for (let x = 0; x < N; x++) { const d = Math.hypot(x - m, y - m); if (d > 47) continue; const a = (Math.atan2(y - m, x - m) / Math.PI * 8 + 16 + q * 0.5) % 1, f = 1 - d / 47; if (a < 0.5) T.set(x, y, a < 0.12 || a > 0.38 ? c2 : c1, Math.round(f * 190 / 12) * 12); else if (d < 26) T.set(x, y, c1, Math.round((1 - d / 26) * 120 / 12) * 12); }
  return T;
}
function mouse() {   // desenho do mouse com o botão esquerdo aceso (dica de controle)
  const T = tela(13, 18); T.ret(0, 0, 12, 17, (x, y) => { const nx = (x - 6) / 6.4, ny = y < 7 ? (y - 7) / 7.2 : (y - 10) / 7.6; if (nx * nx + ny * ny > 1) return null; if (y === 7 || (x === 6 && y < 7)) return [58, 36, 24]; if (y < 7 && x < 6) return x < 3 ? OURO_C : OURO; return x < 4 ? [252, 244, 222] : x < 9 ? [226, 212, 182] : [184, 166, 136]; });
  T.ret(6, 3, 6, 5, [58, 36, 24]); contornar(T); return T;
}
module.exports = { M, LT, AT, REDE, LR, DIA, NOITE, fundoTanque, raios, superficie, lotus, alga, moldura, rede, redeBrilho, cabo, medidor, medidorCheio, bolha, gota, silhueta, brilhoRaios, mouse, pedra };

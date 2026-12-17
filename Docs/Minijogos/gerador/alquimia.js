// Peças do minijogo da alquimia: sala de refino (parede, janela da lua, prateleiras), caldeirão ding grande em 3/4
// sobre a fornalha, fogo em 3 forças, termômetro de bronze, vareta de incenso (o tempo), bandejas e explosão.
// 1 pixel = 4 unidades do Canvas 1920x1080. Usado por minijogos.js.
const P = require('./pesca.js'), M = P.M;
const { tela, contornar, h, dither, clamp, mist, mancha, CONT, OURO, OURO_C, OURO_E, LACA, MAD, JADE, JADE_C, JADE_E } = M;
const BR = [[34, 20, 16], [70, 44, 28], [112, 74, 38], [158, 112, 54], [204, 160, 82], [246, 214, 138]];   // bronze
const PE = [[34, 32, 40], [58, 56, 66], [88, 86, 96], [122, 120, 126], [164, 160, 158]];                       // pedra
const LS = 212, AS = 142;                                                                                     // sala

// ---------- sala ----------
function sala() {
  const T = tela(LS, AS), chao = 104, PAR = [[40, 28, 32], [54, 38, 40], [70, 50, 48], [88, 64, 56]];
  for (let y = 0; y < chao; y++) for (let x = 0; x < LS; x++) {   // parede de tijolo escuro
    const f = Math.floor(y / 6), bx = (x + (f % 2) * 7) % 14, by = y % 6, n = h(Math.floor((x + (f % 2) * 7) / 14), f, 3);
    T.set(x, y, by === 5 || bx === 13 ? PAR[0] : by === 0 || bx === 0 ? PAR[n > 0.5 ? 3 : 2] : n > 0.75 ? PAR[2] : PAR[1]);
  }
  for (const x0 of [0, 60, 146, LS - 6]) T.ret(x0, 0, x0 + 5, chao, (x) => x - x0 === 0 ? MAD[4] : x - x0 < 3 ? LACA[1] : x - x0 < 5 ? LACA[0] : CONT);   // pilares de laca
  T.ret(0, 0, LS - 1, 7, (x, y) => y === 7 ? CONT : y === 0 ? MAD[4] : y === 6 ? OURO_E : y < 3 ? MAD[3] : MAD[2]);                        // viga
  for (let x = 4; x < LS; x += 12) { T.set(x, 3, OURO); T.set(x + 1, 3, OURO_C); T.set(x, 4, OURO_E); }
  // janela redonda da lua, atrás do caldeirão
  const jx = 106, jy = 42, r = 28;
  for (let y = -r - 3; y <= r + 3; y++) for (let x = -r - 3; x <= r + 3; x++) {
    const d = Math.hypot(x, y); if (d > r + 3) continue;
    if (d > r) { T.set(jx + x, jy + y, d > r + 2 ? CONT : x + y < 0 ? MAD[4] : MAD[2]); continue; }
    const t = (y + r) / (2 * r); let c = dither(x + 40, y + 40, t * 3 - Math.floor(t * 3)) ? [[24, 30, 66], [38, 46, 92], [62, 70, 122], [92, 96, 146]][Math.min(3, Math.floor(t * 3) + 1)] : [[24, 30, 66], [38, 46, 92], [62, 70, 122], [92, 96, 146]][Math.floor(t * 3)] || [92, 96, 146];
    if (h(x, y, 9) < 0.012) c = [230, 236, 255];
    const dl = Math.hypot(x + 12, y + 12); if (dl < 7) c = Math.hypot(x + 9.5, y + 10) < 2 || Math.hypot(x + 15, y + 14) < 1.3 ? [214, 206, 176] : [248, 242, 214]; else if (dl < 10) c = mist(c, [248, 242, 214], 0.25);
    const m1 = 10 - Math.abs(x - 8) * 0.8 + mancha(x + 60, 0, 5, 2) * 8, m2 = 4 - Math.abs(x + 12) * 0.5 + mancha(x + 60, 0, 6, 4) * 6;
    if (y > r - 12 - m1) c = [44, 50, 92]; if (y > r - 6 - m2) c = [28, 34, 66];
    T.set(jx + x, jy + y, c);
  }
  for (let i = -r; i <= r; i++) for (const k of [-10, 10]) { if (Math.hypot(i, k) < r) { T.set(jx + i, jy + k, MAD[2]); T.set(jx + k, jy + i, MAD[2]); } }   // treliça
  // prateleiras com potes, cabaça e rolos
  const prat = (x0, x1, y) => { T.ret(x0, y, x1, y + 2, (x, yy) => yy === y ? MAD[4] : yy === y + 1 ? MAD[3] : CONT); T.ret(x0 + 1, y + 3, x1 + 1, y + 4, () => PAR[0]); for (const x of [x0 + 3, x1 - 4]) T.ret(x, y + 3, x + 1, y + 6, MAD[2]); };
  const pote = (cx, y, w, a, C, tampa) => { for (let j = 0; j < a; j++) { const t = j / (a - 1), R = w * (0.62 + 0.38 * Math.sin(Math.PI * (0.18 + t * 0.7))); for (let x = -Math.ceil(R); x <= R; x++) T.set(cx + x, y - a + 1 + j, Math.abs(x) >= R - 0.5 ? C[0] : x < -R * 0.35 ? C[3] : x < R * 0.3 ? C[2] : C[1]); } if (tampa) { T.ret(cx - 3, y - a - 1, cx + 3, y - a, (x, yy) => yy === y - a ? CONT : x < cx ? tampa[1] : tampa[0]); T.set(cx, y - a - 2, tampa[1]); } T.ret(cx - Math.round(w * 0.6), y - a + Math.round(a * 0.45), cx + Math.round(w * 0.5), y - a + Math.round(a * 0.45), C[0]); };
  const AZ = [[26, 44, 76], [52, 82, 128], [96, 134, 180], [176, 204, 228]], VD = [[20, 54, 44], [42, 98, 76], [84, 152, 116], [164, 214, 176]], TE = [[70, 34, 24], [122, 62, 38], [174, 96, 56], [222, 150, 94]], BC = [[104, 92, 84], [160, 148, 134], [208, 198, 180], [244, 238, 222]];
  prat(9, 56, 34); pote(17, 33, 5, 11, AZ, [LACA[1], LACA[3]]); pote(30, 33, 4.5, 8, TE, [MAD[2], MAD[4]]); pote(44, 33, 6, 13, VD, [OURO_E, OURO]);
  prat(9, 56, 62); pote(47, 61, 5, 10, BC, [LACA[1], LACA[3]]);
  for (const [x, y] of [[15, 59], [21, 59], [18, 55]]) { for (let b = -2; b <= 2; b++) for (let a = -2; a <= 2; a++) { const d = Math.hypot(a, b); if (d < 2.6) T.set(x + a, y + b, d < 0.9 ? MAD[0] : d < 1.7 ? BC[2] : a + b < 0 ? BC[3] : BC[1]); } }   // rolos de pergaminho (pontas)
  pote(33, 61, 4, 7, TE, null); pote(33, 55, 2.4, 5, TE, null); T.ret(32, 50, 34, 50, LACA[2]);                                                // cabaça
  prat(155, 202, 34); pote(163, 33, 5, 12, TE, [LACA[1], LACA[3]]); pote(178, 33, 6, 10, BC, [AZ[1], AZ[2]]); pote(193, 33, 4.5, 9, AZ, [MAD[2], MAD[4]]);
  for (let i = 0; i < 4; i++) { const x = 160 + i * 12; T.ret(x, 40, x, 46, MAD[3]); for (let j = 0; j < 12; j++) for (let k = -3; k <= 3; k++) if (Math.abs(k) <= 3 - Math.abs(j - 5) * 0.45 && h(x + k, j, 5) < 0.85) T.set(x + k, 47 + j, (i % 2 ? VD : [[70, 40, 64], [122, 66, 104], [172, 104, 142], [222, 168, 190]])[k < 0 ? (j < 6 ? 3 : 2) : 1]); }   // ervas secando
  T.ret(156, 40, 202, 40, MAD[3]);
  // chão de lajes em perspectiva
  for (let y = chao; y < AS; y++) for (let x = 0; x < LS; x++) {
    const t = (y - chao) / (AS - chao), fila = Math.floor(Math.sqrt(t) * 4.2), fy = Math.floor(Math.sqrt((y + 1 - chao) / (AS - chao)) * 4.2) !== fila, px = (x - 106) / (0.62 + t * 0.6) + (fila % 2) * 13 + 520, cx = Math.floor(px / 26), jx2 = px % 26 < 1.1, n = h(cx, fila, 6);
    let c = fy || jx2 ? PE[0] : n > 0.7 ? PE[2] : PE[1]; if (!fy && !jx2 && h(x, y, 4) < 0.05) c = PE[2];
    T.set(x, y, mist(c, [60, 40, 36], 0.35));
  }
  T.ret(0, chao - 3, LS - 1, chao, (x, y) => y === chao ? CONT : y === chao - 3 ? MAD[4] : MAD[2]);   // rodapé
  return T;
}
// Luz quente do fogo sobre a sala (pulsa com a temperatura).
function luzFogo() { const T = tela(LS, AS); for (let y = 0; y < AS; y++) for (let x = 0; x < LS; x++) { const d = Math.hypot((x - 106) / 1.25, (y - 118) * 1.05); const a = clamp(1 - d / 86, 0, 1); const q = Math.floor(a * 7 + (dither(x, y, (a * 7) % 1) ? 1 : 0)); if (q > 0) T.set(x, y, [255, 150, 60], q * 17); } return T; }

// ---------- caldeirão 112x104: alças, boca em elipse, faixa com tachas, medalhão de jade, 3 pés ----------
const LC = 112, AC = 104, CX = 55.5, BOCA = 24, RB = 37, RYB = 9;
function caldeirao(parte) {   // 'corpo' (tudo) | 'frente' (só a borda da frente, por cima do líquido)
  const T = tela(LC, AC);
  const borda = (frente) => { for (let y = -RYB - 4; y <= RYB + 6; y++) for (let x = -RB - 6; x <= RB + 6; x++) {   // anel grosso da boca
    const fora = (x / (RB + 5)) ** 2 + (y / (RYB + 3.2)) ** 2, dentro2 = (x / RB) ** 2 + (y / RYB) ** 2, baixo = (x / (RB + 5)) ** 2 + ((y - 4) / (RYB + 3.2)) ** 2;
    if (fora <= 1 && dentro2 > 1) { if (frente && y < 0) continue; T.set(CX + x, BOCA + y, fora > 0.93 ? BR[4] : dentro2 < 1.08 ? BR[2] : x < -10 ? BR[5] : x < 16 ? BR[4] : BR[3]); }
    else if (fora > 1 && baixo <= 1 && y > 0) T.set(CX + x, BOCA + y, x < -14 ? BR[3] : x < 12 ? BR[2] : BR[1]);   // espessura da borda
  } };
  if (parte === 'frente') { borda(true); return T; }
  // pés (atrás o do meio, dos lados os da frente) com cabeça de fera em cima
  const pe = (x0, y0, y1, s, tom) => { for (let y = y0; y <= y1; y++) { const t = (y - y0) / (y1 - y0), w = 6.5 - 2.6 * Math.sin(t * Math.PI * 0.8) + (t > 0.85 ? 1.5 : 0), dx = s * (Math.sin(t * Math.PI) * 2.2); for (let x = -w; x <= w; x++) T.set(x0 + dx + x, y, BR[clamp((x < -w * 0.45 ? 4 : x < w * 0.25 ? 3 : 2) - tom, 0, 5)]); } };
  pe(CX, 74, 94, 0, 2); pe(27, 64, 101, -1, 0); pe(84, 64, 101, 1, 1);
  // bojo
  const cy = 52, rx = 42, ry = 31;
  for (let y = BOCA + 4; y < cy + ry; y++) for (let x = -rx; x <= rx; x++) {
    const ny = (y - cy) / ry, larg = y < 38 ? (RB + 1) + (rx - RB) * Math.sin((y - BOCA - 4) / 14 * Math.PI / 2) : rx * Math.sqrt(Math.max(0, 1 - Math.max(0, ny) ** 2.3)); if (Math.abs(x) > larg) continue;
    const nx = x / rx, nz = Math.sqrt(Math.max(0, 1 - nx * nx - Math.max(0, ny) ** 2)), l = -nx * 0.62 - ny * 0.42 + nz * 0.42, t = clamp((l + 0.55) * 3.7, 0, 5), i = Math.floor(t);
    T.set(CX + x, y, BR[dither(x + 60, y, (t - i) * 0.9) ? Math.min(5, i + 1) : i]);
  }
  // faixa gravada: gregas entre dois filetes, seguindo a curva
  for (let x = -rx; x <= rx; x++) {
    const nx = x / rx, cur = Math.round(Math.sqrt(1 - nx * nx) * 5) - 5, Y = 43 + cur; if (Math.abs(x) > rx - 1) continue;
    const tom = nx < -0.3 ? 1 : nx < 0.35 ? 0 : -1, u = Math.round(Math.asin(nx) * rx * 0.75) + 200;
    T.set(CX + x, Y, BR[4 + tom]); T.set(CX + x, Y + 1, BR[1]); T.set(CX + x, Y + 10, BR[4 + tom]); T.set(CX + x, Y + 11, BR[1]);
    for (let j = 2; j < 10; j++) { const G = ['11111110', '10000010', '10111010', '10101010', '10100010', '10111110', '10000000', '11111111'][j - 2][u % 8]; T.set(CX + x, Y + j, G === '1' ? BR[clamp(3 + tom, 0, 5)] : BR[1]); }
  }
  // medalhão de jade com taiji
  const mx = CX, my = 50; for (let y = -10; y <= 10; y++) for (let x = -10; x <= 10; x++) { const d = Math.hypot(x, y); if (d > 10.2) continue; let c; if (d > 8.8) c = x + y < 0 ? OURO_C : OURO_E; else if (d > 7.6) c = BR[0]; else { const a = Math.hypot(x, y + 3.8), b = Math.hypot(x, y - 3.8); const claro = a < 3.8 ? true : b < 3.8 ? false : x < 0; c = a < 1.3 ? JADE_E : b < 1.3 ? JADE_C : claro ? (x + y < -5 ? [224, 255, 238] : JADE_C) : (x + y > 5 ? [22, 70, 54] : JADE_E); } T.set(mx + x, my + y, c); }
  // voluta (nuvem em espiral) no alto de cada pé da frente
  const VOL = ['..kkkkk..', '.k44443k.', 'k44kkk43k', 'k4k343k3k', 'k4k3kk33k', 'k44k3333k', '.k44333k.', '..kkkkk..'];
  for (const [x0, d] of [[23, 0], [80, 1]]) VOL.forEach((l, y) => [...l].forEach((c, x) => { if (c !== '.') T.set(x0 + x, 63 + y, c === 'k' ? BR[1] : BR[+c + 1 - d]); }));
  // boca: fundo escuro + alças + borda de trás
  for (let y = -RYB; y <= RYB; y++) for (let x = -RB; x <= RB; x++) if ((x / RB) ** 2 + (y / RYB) ** 2 <= 1) T.set(CX + x, BOCA + y, y < -4 ? BR[0] : [22, 14, 14]);
  borda(false);
  for (const s of [-1, 1]) for (let y = 0; y < 22; y++) for (let x = -8; x <= 8; x++) { const ex = x - s * (21 - y) * 0.16, r = (ex / 7.4) ** 2 + ((y - 11) / 11) ** 2, ri = (ex / 3.6) ** 2 + ((y - 12) / 6.6) ** 2; if (r > 1 || ri < 1) continue; T.set(CX + s * 36 + x, y, ex < -3.6 ? BR[5] : ex < 0 ? BR[4] : ex < 4 ? BR[3] : BR[2]); }
  contornar(T, BR[0]); return T;
}
// Líquido na boca (tons de cinza: o jogo pinta com a cor da pureza), 4 quadros de fervura.
function liquido(q) {
  const T = tela(RB * 2 + 1, 17), C = [[112, 112, 112], [156, 156, 156], [196, 196, 196], [232, 232, 232], [255, 255, 255]];
  for (let y = 0; y < 17; y++) for (let x = 0; x < T.w; x++) {
    const nx = (x - RB) / (RB - 0.5), ny = (y - 10) / 8.6; if (nx * nx + ny * ny > 1 || y < 2) continue;
    const a = Math.atan2(ny, nx), d = Math.hypot(nx, ny), o = Math.sin(d * 11 + a * 2 - q * Math.PI / 2);
    T.set(x, y, d > 0.93 ? C[1] : o > 0.75 ? C[4] : o > 0.2 ? C[3] : o > -0.6 ? C[2] : C[1]);
  }
  for (const [bx, by, f, r] of [[18, 9, 0, 2.5], [34, 12, 1, 3], [50, 8, 2, 2.5], [60, 11, 3, 2], [27, 6, 2, 2], [43, 6, 0, 2]]) { const k = (q + f) % 4; if (k === 3) { T.set(bx - 3, by, C[4]); T.set(bx + 3, by, C[4]); continue; } const R = r * (0.5 + k * 0.28); for (let y = -3; y <= 3; y++) for (let x = -3; x <= 3; x++) { const d = Math.hypot(x, y * 1.2); if (d <= R) T.set(bx + x, by + y, d > R - 1 ? C[1] : x + y < -1 ? C[4] : C[3]); } }
  return T;
}
function brasaBojo() { const T = tela(LC, AC); for (let y = 54; y < 84; y++) for (let x = 14; x < 98; x++) { const nx = (x - CX) / 42, ny = (y - 52) / 31; if (nx * nx + ny ** 2.3 > 0.97) continue; const a = clamp((y - 56) / 26, 0, 1) * (1 - Math.abs(nx) * 0.6); const q = Math.floor(a * 6 + (dither(x, y, (a * 6) % 1) ? 1 : 0)); if (q > 0) T.set(x, y, [255, 92, 30], q * 30); } return T; }

// ---------- fornalha (base redonda de pedra) e fogo ----------
function fornalha() {
  const T = tela(132, 30);
  for (let y = 0; y < 30; y++) for (let x = 0; x < 132; x++) {
    const nx = (x - 65.5) / 65, topo = nx * nx + ((y - 11) / 11) ** 2 <= 1, lado = Math.abs(nx) <= 1 && y >= 11 && y <= 18 + Math.sqrt(Math.max(0, 1 - nx * nx)) * 11;
    if (topo) { const d = Math.hypot(nx, (y - 11) / 11), a = Math.atan2((y - 11) / 11, nx); T.set(x, y, d > 0.94 ? PE[4] : d > 0.82 ? PE[3] : d > 0.78 ? PE[1] : d < 0.6 ? (h(x, y, 3) < 0.25 ? [92, 44, 30] : h(x, y, 5) < 0.3 ? [30, 22, 24] : [48, 32, 32]) : (Math.floor((a + Math.PI) / (Math.PI / 4) * 3) % 3 === 0 ? OURO_E : PE[2])); }
    else if (lado) { const b = Math.floor((Math.asin(clamp(nx, -1, 1)) + 1.6) * 5.2), yy = y - 11 - Math.sqrt(Math.max(0, 1 - nx * nx)) * 11, j = (Math.asin(clamp(nx, -1, 1)) + 1.6) * 5.2 % 1; T.set(x, y, j < 0.07 || yy > 6.4 ? PE[0] : yy < 1 ? PE[4] : PE[nx < -0.3 ? 3 : nx < 0.4 ? 2 : 1]); if (h(b, 1, 2) > 0.6 && j > 0.2 && j < 0.6 && yy > 2 && yy < 5) T.set(x, y, PE[1]); }
  }
  // lenha cruzada
  for (const [x0, y0, x1, y1] of [[42, 15, 80, 9], [50, 9, 90, 15], [40, 11, 92, 12]]) for (let i = 0; i <= 50; i++) { const X = x0 + (x1 - x0) * i / 50, Y = y0 + (y1 - y0) * i / 50; T.set(X, Y - 1, [146, 96, 56]); T.set(X, Y, [106, 64, 40]); T.set(X, Y + 1, [62, 36, 28]); }
  contornar(T, PE[0]); return T;
}
// Fogo: línguas que sobem, forca 0..2 (brasa, chama, labareda), 4 quadros.
function fogo(forca, q) {
  const T = tela(84, 44), alt = [15, 27, 41][forca], larg = [26, 33, 39][forca];
  const C = forca === 2 ? [[170, 34, 24], [236, 84, 28], [255, 158, 46], [255, 224, 120], [255, 252, 226]] : [[140, 30, 24], [216, 70, 28], [250, 138, 40], [255, 206, 94], [255, 242, 190]];
  const L = [[-0.78, 0.45, 0], [-0.5, 0.72, 2], [-0.22, 0.92, 1], [0.06, 1, 3], [0.34, 0.86, 0], [0.6, 0.66, 2], [0.84, 0.42, 1]];
  for (let y = 0; y < 44; y++) for (let x = 0; x < 84; x++) {
    const Y = 43 - y, X = x - 41.5; let v = 0;
    for (const [c, a, f] of L) { const bal = Math.sin(q * Math.PI / 2 + f * 1.57), A = alt * a * (0.88 + 0.16 * Math.sin(q * Math.PI / 2 + f * 2.1)), t = Y / A; if (t > 1) continue; const w = larg * 0.25 * Math.pow(1 - t, 0.75) * (1 + 0.35 * Math.sin(t * 3.1)), dx = X - c * larg - bal * t * t * 4 - Math.sin(t * 5 + q * 1.57) * 1.1; const k = 1 - Math.abs(dx) / Math.max(0.5, w); if (k > 0) v = Math.max(v, k * (1.12 - t * 0.75) + (1 - t) * 0.22); }
    if (v <= 0.04) continue; T.set(x, y, C[v > 0.95 ? 4 : v > 0.68 ? 3 : v > 0.42 ? 2 : v > 0.2 ? 1 : 0]);
  }
  for (let i = 0; i < 2 + forca * 4; i++) { const x = 41 + (h(i, q, 4) - 0.5) * larg * 2, y = 43 - alt * (0.5 + h(i, q, 6) * 0.55); if (!T.get(x, y)) T.set(x, y, C[3]); }
  return T;
}

// ---------- termômetro: coluna de bronze com a escala da chama ----------
const AT = 132;   // altura útil (AlturaBarra no MinigameAlquimia)
function termometro() {
  const b = 9, T = tela(34, AT + b * 2 + 10), x0 = 10, x1 = 23;
  T.ret(x0 - 4, b - 3, x1 + 4, b + AT + 2, (x, y) => { const d = Math.min(x - (x0 - 4), x1 + 4 - x); if (x >= x0 && x <= x1 && y >= b && y < b + AT) return null; return d === 0 ? BR[0] : x < x0 ? (d === 1 ? BR[5] : d === 2 ? BR[4] : BR[1]) : x > x1 ? (d === 1 ? BR[1] : d === 2 ? BR[3] : BR[1]) : BR[1]; });
  for (let i = 0; i < AT; i++) {   // escala de cor: frio azul → jade → dourado → vermelho (perigo)
    const t = 1 - i / AT, C = t > 0.85 ? [[130, 22, 26], [196, 46, 36]] : t > 0.62 ? [[148, 78, 30], [206, 128, 48]] : t > 0.3 ? [[44, 92, 70], [78, 142, 98]] : [[32, 48, 84], [56, 80, 128]];
    for (let x = x0; x <= x1; x++) T.set(x, b + i, x === x0 ? mist(C[0], CONT, 0.6) : x === x1 ? mist(C[0], CONT, 0.3) : x < x0 + 4 ? C[0] : (t > 0.85 && ((x + i) % 8 < 3)) ? mist(C[1], OURO_C, 0.35) : C[1]);
    if (i % 13 === 0) { T.set(x1 - 1, b + i, OURO_C); T.set(x1 - 2, b + i, OURO_C); T.set(x1 - 3, b + i, OURO_E); }
  }
  const pomo = (cy, R) => { for (let y = -R; y <= R; y++) for (let x = -12; x <= 12; x++) { const r = (x / 12) ** 2 + (y / R) ** 2; if (r > 1) continue; const l = -x * 0.06 - y / R * 0.5; T.set(16.5 + x, cy + y, BR[clamp(Math.round(2.8 + l * 2.2), 1, 5)]); } };
  pomo(b - 4, 4); pomo(b + AT + 7, 7); for (let y = -3; y <= 3; y++) for (let x = -3; x <= 3; x++) if (Math.hypot(x, y) < 3.4) T.set(16.5 + x, b + AT + 7 + y, Math.hypot(x, y) > 2.4 ? BR[0] : x + y < -1 ? [255, 214, 150] : [236, 92, 44]);
  contornar(T, BR[0]); return T;
}
function faixaCerta(alt) {   // suporte dourado que marca a faixa boa (o meio deixa ver a escala)
  const T = tela(26, alt); T.ret(0, 0, 25, alt - 1, (x, y) => { const d = Math.min(x, 25 - x), e = Math.min(y, alt - 1 - y); if (d > 4 && e > 2) return null; if (e === 0 || d === 0) return CONT; if (e === 1) return y < 3 ? OURO_C : OURO; if (d === 1) return OURO_C; if (d === 2) return OURO; if (d === 3 || e === 2) return OURO_E; return null; });
  for (let y = 3; y < alt - 3; y++) for (let x = 5; x < 21; x++) T.set(x, y, [255, 226, 140], (x + y) % 2 ? 96 : 60); return T;
}
function marcador(quente) {   // pérola de fogo com setas dos dois lados
  const T = tela(40, 11), C = quente ? [[126, 16, 20], [220, 50, 36], [255, 128, 84], [255, 226, 200]] : [[130, 70, 24], [236, 150, 50], [255, 216, 120], [255, 252, 230]];
  for (const s of [0, 1]) for (let i = 0; i < 5; i++) for (let y = -i; y <= i; y++) { const x = s ? 39 - (4 - i) - 4 + i * 0 : 4 - i + 4; const X = s ? 31 + i : 8 - i; T.set(X, 5 + y, y < 0 ? C[2] : C[1]); }
  T.ret(9, 5, 30, 5, C[3]); T.ret(9, 4, 30, 4, C[2]); T.ret(9, 6, 30, 6, C[1]);
  for (let y = -4; y <= 4; y++) for (let x = -4; x <= 4; x++) { const d = Math.hypot(x, y); if (d < 4.4) T.set(19.5 + x, 5 + y, d > 3.4 ? C[1] : x + y < -2 ? C[3] : C[2]); }
  contornar(T, C[0]); return T;
}
// ---------- incenso: porta-incenso de bronze; a vareta é cortada pelo jogo conforme o tempo passa ----------
function portaIncenso() { const T = tela(30, 22); for (let y = 0; y < 14; y++) for (let x = 0; x < 30; x++) { const nx = (x - 14.5) / (12 - Math.max(0, y - 8) * 0.8); if (Math.abs(nx) > 1 || y < 3) continue; const boca = ((x - 14.5) / 12) ** 2 + ((y - 4) / 2.6) ** 2 <= 1; T.set(x, y, boca ? (y < 4 ? BR[0] : [176, 164, 150]) : BR[nx < -0.5 ? 5 : nx < 0 ? 4 : nx < 0.5 ? 3 : 2]); } for (const x of [5, 14, 22]) T.ret(x, 14, x + 2, 18, (a) => a === x ? BR[4] : BR[2]); T.ret(5, 9, 24, 9, (x) => x % 2 ? BR[1] : OURO); contornar(T, BR[0]); return T; }
function vareta() { const T = tela(3, 46); T.ret(0, 0, 2, 45, (x, y) => x === 0 ? [214, 120, 84] : x === 1 ? [164, 66, 52] : [96, 34, 32]); return T; }
function brasaIncenso() { const T = tela(5, 5); for (let y = 0; y < 5; y++) for (let x = 0; x < 5; x++) { const d = Math.hypot(x - 2, y - 2); if (d < 2.6) T.set(x, y, d < 1.1 ? [255, 240, 190] : d < 1.9 ? [255, 140, 50] : [220, 60, 30], d < 1.9 ? 255 : 150); } return T; }
function mesinha() { const T = tela(38, 20); T.ret(0, 0, 37, 6, (x, y) => y < 4 ? (y === 0 ? MAD[4] : (x + y) % 9 === 0 ? MAD[2] : MAD[3]) : y === 4 ? OURO_E : LACA[1]); for (const x of [2, 32]) T.ret(x, 7, x + 3, 19, (a) => a === x ? LACA[2] : a === x + 3 ? CONT : LACA[0]); contornar(T); return T; }

// ---------- linhas da receita, bandejas e barra de pureza ----------
function passo(estado) {   // espera | atual | feito | erro
  const w = 136, a = 26, T = tela(w, a), F = { espera: [MAD[1], MAD[2], MAD[3]], atual: [[96, 62, 24], [138, 94, 38], [190, 140, 62]], feito: [[18, 62, 48], [30, 88, 66], [66, 138, 102]], erro: [LACA[0], LACA[2], LACA[4]] }[estado], B = { espera: OURO_E, atual: OURO_C, feito: JADE, erro: LACA[4] }[estado];
  T.ret(0, 0, w - 1, a - 1, (x, y) => { const d = Math.min(x, y, w - 1 - x, a - 1 - y); if (d === 0 && (x === 0 || x === w - 1) && (y === 0 || y === a - 1)) return null; if (d === 0) return CONT; if (d === 1) return (y === a - 2 || x === w - 2) ? mist(B, CONT, 0.45) : B; if (x > 2 && x < 23 && y > 2 && y < a - 3) { const e = Math.min(x - 3, 22 - x, y - 3, a - 4 - y); return e === 0 ? CONT : y < 6 ? MAD[0] : MAD[1]; } if (y === 2) return F[2]; return h(Math.floor(x / 6), y, 4) < 0.1 ? F[0] : F[1]; });
  if (estado === 'feito') for (const [x, y] of [[0, 4], [1, 5], [2, 6], [3, 7], [4, 6], [5, 5], [6, 4], [7, 3], [8, 2], [9, 1]]) { T.set(w - 16 + x, 8 + y, JADE_C); T.set(w - 16 + x, 9 + y, JADE_C); T.set(w - 16 + x, 10 + y, JADE_E); }
  return T;
}
function bandeja(foco) { const N = 24, T = tela(N, N); T.ret(0, 0, N - 1, N - 1, (x, y) => { const d = Math.min(x, y, N - 1 - x, N - 1 - y); if (d === 0 && (x === 0 || x === N - 1) && (y === 0 || y === N - 1)) return null; const esc = y >= N - 1 - d || x >= N - 1 - d; if (d === 0) return CONT; if (d === 1) return foco ? (esc ? OURO : [255, 246, 200]) : esc ? OURO_E : OURO; if (d === 2) return foco ? (esc ? OURO_E : OURO_C) : LACA[esc ? 0 : 2]; if (d === 3) return CONT; return y < 7 ? MAD[0] : foco ? MAD[3] : MAD[2]; }); return T; }
function barraPureza(w, cheia) { const T = tela(w, 12); T.ret(0, 0, w - 1, 11, (x, y) => { const d = Math.min(x, y, w - 1 - x, 11 - y); if (d === 0) return (x === 0 || x === w - 1) && (y === 0 || y === 11) ? null : CONT; if (d === 1) return y === 10 || x === w - 2 ? OURO_E : OURO; if (d === 2) return CONT; if (!cheia) return y < 5 ? MAD[0] : MAD[1]; return y === 3 ? JADE_C : y < 6 ? JADE : y < 8 ? mist(JADE, JADE_E, 0.5) : JADE_E; }); return T; }
// ---------- fumaça, faíscas e explosão ----------
function fumaca(r, tom) { const n = r * 2 + 1, T = tela(n, n), C = tom === 'escura' ? [[34, 28, 32], [62, 54, 58], [96, 86, 88]] : [[150, 178, 170], [200, 224, 214], [240, 252, 246]]; for (let y = 0; y < n; y++) for (let x = 0; x < n; x++) { const d = Math.hypot(x - r, y - r) + (mancha(x + r * 9, y, 3, r) - 0.5) * r * 0.5; if (d > r) continue; const l = (r - x + r - y) / r; T.set(x, y, C[l > 0.5 ? 2 : l > -0.5 ? 1 : 0], 190); } return T; }
function faisca() { const T = tela(3, 3); T.set(1, 0, OURO); T.set(0, 1, OURO); T.set(1, 1, [255, 250, 220]); T.set(2, 1, OURO); T.set(1, 2, OURO_E); return T; }
function estrela() { const T = tela(9, 9); for (let i = -4; i <= 4; i++) { const c = Math.abs(i) < 2 ? [255, 255, 240] : Math.abs(i) < 3 ? OURO_C : OURO; T.set(4 + i, 4, c); T.set(4, 4 + i, c); } for (const [a, b] of [[1, 1], [-1, 1], [1, -1], [-1, -1]]) T.set(4 + a, 4 + b, OURO_C); return T; }
function explosao(q) {
  const N = 132, T = tela(N, N), m = 65.5, R = [20, 40, 54, 60, 64, 65][q], furo = [0, 0, 10, 26, 34, 40][q];
  const C = [[[255, 252, 226], [255, 226, 130], [255, 166, 56], [232, 84, 34]], [[255, 250, 210], [255, 206, 92], [248, 130, 42], [190, 50, 30]], [[255, 226, 130], [250, 142, 48], [196, 58, 34], [84, 40, 40]], [[240, 124, 48], [170, 58, 40], [92, 52, 52], [54, 42, 48]], [[120, 70, 64], [92, 76, 80], [66, 56, 62], [44, 38, 44]], [[96, 84, 88], [78, 68, 74], [60, 52, 58], [44, 38, 44]]][q];
  for (let y = 0; y < N; y++) for (let x = 0; x < N; x++) { const a = Math.atan2(y - m, x - m), lob = 1 + 0.12 * Math.sin(a * 7 + q) + 0.09 * Math.sin(a * 11 - q * 2) + (mancha(x, y, 9, q) - 0.5) * 0.35, d = Math.hypot(x - m, y - m) / lob; if (d > R || d < furo * (0.8 + mancha(x, y, 7, q + 9) * 0.6)) continue; const t = clamp((d - furo) / (R - furo) * 4 + (mancha(x, y, 6, q + 3) - 0.5) * 1.8, 0, 3.9); if (q > 3 && h(Math.floor(x / 2), Math.floor(y / 2), q) < (q - 3) * 0.2) continue; T.set(x, y, C[Math.floor(t)], q > 3 ? 210 : 255); }
  if (q < 4) for (let i = 0; i < 12; i++) { const a = i * 0.5236 + 0.2, r = R * (1.05 + h(i, 1, 2) * 0.25) ; for (let k = 0; k < 5; k++) T.set(m + Math.cos(a) * (r - k), m + Math.sin(a) * (r - k), C[k < 2 ? 0 : 1]); }
  return T;
}
module.exports = { LS, AS, LC, AC, RB, AT, sala, luzFogo, caldeirao, liquido, brasaBojo, fornalha, fogo, termometro, faixaCerta, marcador, portaIncenso, vareta, brasaIncenso, mesinha, passo, bandeja, barraPureza, fumaca, faisca, estrela, explosao };

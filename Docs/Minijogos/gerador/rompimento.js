// Peças do minijogo do rompimento (e da circulação do Qi, do tomo): céu sobre o mar de nuvens, portão do reino (anel com
// os oito trigramas), rachaduras, corpo em meditação visto por dentro, meridianos, flor de lótus e cacos do portão.
// O que é branco/cinza é pintado no jogo com a cor do reino. 1 pixel = 4 unidades do Canvas. Usado por minijogos.js.
const P = require('./pesca.js'), M = P.M;
const { tela, h, dither, clamp, mist, mancha, CONT, OURO, OURO_C, OURO_E, MAD } = M;
const G = [[96, 96, 96], [140, 140, 140], [184, 184, 184], [222, 222, 222], [255, 255, 255]];   // cinzas para pintar
const PE = [[26, 24, 44], [44, 42, 70], [68, 66, 100], [98, 96, 134], [140, 138, 172]];           // pedra ao luar
const degrau = (C, t, x, y) => { t = clamp(t, 0, 0.9999) * (C.length - 1); const i = Math.floor(t); return C[dither(x, y, t - i) ? i + 1 : i]; };

// ---------- céu, montanhas, mar de nuvens e plataforma ----------
function fundo() {
  const L = 480, A = 270, T = tela(L, A), CEU = [[12, 10, 30], [20, 16, 46], [32, 24, 66], [50, 34, 88], [78, 48, 108], [116, 68, 122], [160, 96, 130]];
  for (let y = 0; y < A; y++) for (let x = 0; x < L; x++) T.set(x, y, degrau(CEU, Math.pow(y / 215, 1.35) + (mancha(x, y, 60, 3) - 0.5) * 0.16, x, y));
  for (let i = 0; i < 190; i++) { const x = Math.floor(h(i, 1, 1) * L), y = Math.floor(Math.pow(h(i, 2, 1), 1.5) * 150), b = h(i, 3, 1); T.set(x, y, b > 0.85 ? [255, 250, 230] : b > 0.5 ? [186, 186, 230] : [120, 112, 170]); if (b > 0.95) for (const [a, c] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) T.set(x + a, y + c, [170, 160, 214]); }
  // via láctea: faixa de névoa inclinada
  for (let y = 0; y < 150; y++) for (let x = 0; x < L; x++) { const d = Math.abs((y - 10) - (x - 60) * 0.28) / 34, v = (1 - d) * mancha(x, y, 13, 7); if (v > 0.28 && dither(x, y, (v - 0.28) * 1.6)) T.set(x, y, mist(T.get(x, y) || CEU[2], [168, 140, 214], 0.35)); }
  // serras distantes, cada vez mais claras na névoa
  const serra = (base, alt, esc, sem, cor, luz) => { for (let x = 0; x < L; x++) { const p = (mancha(x, 0, esc, sem) - 0.35) * alt + (mancha(x, 0, esc / 4, sem + 5) - 0.5) * alt * 0.35, y0 = Math.round(base - Math.max(0, p)); for (let y = y0; y < A; y++) { const f = clamp((y - y0) / 46, 0, 1); let c = mist(cor, [150, 106, 150], f * 0.55); if (y - y0 < 2) c = luz; T.set(x, y, c); } } };
  serra(196, 96, 46, 11, [62, 44, 96], [104, 74, 132]); serra(212, 80, 33, 23, [44, 34, 78], [86, 64, 120]);
  // agulhas de pedra dos lados, com pinheiros
  const agulha = (cx, topo, w) => { for (let y = topo; y < A; y++) { const t = (y - topo) / (A - topo), L2 = w * (0.35 + 0.65 * Math.pow(t, 0.6)) + (mancha(cx, y, 6, 4) - 0.5) * 9, R2 = w * (0.35 + 0.65 * Math.pow(t, 0.6)) + (mancha(cx + 90, y, 6, 8) - 0.5) * 9; for (let x = Math.round(cx - L2); x <= cx + R2; x++) { const u = (x - cx) / (x < cx ? L2 : R2), v = 0.62 - u * 0.5 + (mancha(x * 2, y, 5, 9) - 0.5) * 0.8 - t * 0.35; T.set(x, y, degrau(PE, v, x, y)); } }
    for (const [dx, dy, s] of [[-2, 0, 1], [w * 0.5, 26, 0.8], [-w * 0.6, 44, 0.9]]) { const px = cx + dx, py = topo + dy; for (let i = 0; i < 3; i++) { const R = (11 - i * 3) * s, yy = py - 4 - i * 5 * s; for (let b = -3; b <= 2; b++) for (let a = -R; a <= R; a++) if ((a / R) ** 2 + (b / 3) ** 2 <= 1) T.set(px + a, yy + b, b < -1 ? [70, 118, 116] : b < 1 ? [42, 82, 92] : [24, 48, 66]); } T.ret(px, py - 4, px, py + 2, [40, 26, 42]); } };
  agulha(44, 118, 30); agulha(436, 104, 34); agulha(96, 176, 16); agulha(388, 170, 17);
  // mar de nuvens em camadas
  const nuvens = (y0, sem, cores) => { for (let i = 0; i < 46; i++) { const cx = i * 11 + h(i, sem, 1) * 10 - 8, r = 9 + h(i, sem, 2) * 13, cy = y0 + h(i, sem, 3) * 9; for (let b = -r; b <= r; b++) for (let a = -r * 1.5; a <= r * 1.5; a++) { if ((a / (r * 1.5)) ** 2 + (b / r) ** 2 > 1) continue; const l = -a / r * 0.22 - b / r * 0.7 + 0.35; const Y = Math.round(cy + b); if (Y < 0 || Y >= A) continue; T.set(cx + a, Y, degrau(cores, clamp(l, 0, 1), Math.round(cx + a), Y)); } } T.ret(0, y0 + 12, L - 1, A - 1, (x, y) => degrau(cores, clamp(0.4 - (y - y0) / 60, 0, 1), x, y)); };
  nuvens(212, 5, [[84, 62, 122], [112, 80, 142], [150, 108, 162], [196, 146, 182]]); nuvens(232, 9, [[62, 50, 104], [92, 74, 136], [134, 108, 166], [186, 156, 198]]); nuvens(254, 13, [[46, 38, 88], [70, 58, 118], [108, 88, 148], [156, 130, 184]]);
  // plataforma redonda de pedra, em 3/4
  const px = 239.5, py = 220, rx = 104, ry = 21;
  for (let y = -ry; y <= ry + 20; y++) for (let x = -rx; x <= rx; x++) {
    const topo = (x / rx) ** 2 + (y / ry) ** 2, nx = x / rx, frente = Math.sqrt(Math.max(0, 1 - nx * nx)) * ry;
    if (topo <= 1) { const d = Math.sqrt(topo), a = Math.atan2(y / ry, nx); let c = PE[2]; if (d > 0.95) c = PE[4]; else if (d > 0.9) c = PE[1]; else if (d > 0.8) c = Math.floor((a + Math.PI) / (Math.PI / 12)) % 2 ? OURO_E : PE[1]; else if (d > 0.77) c = PE[3]; else if (Math.floor(d * 6) !== Math.floor((d - 0.016) * 6) || Math.abs((((a + Math.PI) / (Math.PI / 6) + Math.floor(d * 6) * 0.5) % 1) - 0.02) < 0.02) c = PE[1]; else c = h(Math.floor(a * 2 + 9), Math.floor(d * 6), 3) > 0.6 ? PE[3] : PE[2]; T.set(px + x, py + y, c); }
    else if (y > 0 && y <= frente + 16) { const yy = y - frente, u = Math.asin(clamp(nx, -1, 1)); let c = yy < 2 ? PE[3] : yy > 13 ? PE[0] : PE[nx < -0.35 ? 2 : 1]; const g = Math.floor((u + 2) * 24); if (yy > 4 && yy < 11) c = ['0111110', '0100010', '0101110', '0101000', '0101111', '0100001'][Math.min(5, Math.floor(yy - 4.5) < 0 ? 0 : Math.floor(yy - 4.5))]?.[g % 7] === '1' ? (nx < 0 ? OURO : OURO_E) : PE[0]; T.set(px + x, py + y, c); }
  }
  // dois incensários de bronze com brasa
  for (const bx of [152, 327]) { for (let y = 0; y < 13; y++) for (let x = -7; x <= 7; x++) { const w = y < 3 ? 7 : y < 8 ? 6 - (y - 3) * 0.5 : y < 10 ? 2 : 4; if (Math.abs(x) <= w) T.set(bx + x, 204 + y, y < 2 ? (x < 0 ? OURO_C : OURO) : x < -w * 0.3 ? OURO : x < w * 0.4 ? OURO_E : MAD[1]); } for (let i = 0; i < 9; i++) T.set(bx - 4 + i, 203, i % 2 ? [255, 190, 90] : [236, 96, 44]); }
  return T;
}
// Brilho redondo atrás do portão (pintado com a cor do reino).
function aura() { const N = 270, T = tela(N, N); for (let y = 0; y < N; y++) for (let x = 0; x < N; x++) { const a = clamp(1 - Math.hypot(x - 134.5, y - 134.5) / 134, 0, 1) ** 1.4 * 7, q = Math.floor(a) + (dither(x, y, a % 1) ? 1 : 0); if (q > 0) T.set(x, y, [255, 255, 255], q * 17); } return T; }

// ---------- portão do reino: anel com os 8 trigramas, 48 quadros (uma volta inteira) ----------
const NP = 184, R1 = 68, R2 = 89;
const TRI = ['111', '110', '101', '100', '000', '001', '010', '011'];   // linha cheia ou partida
function portao(q) {
  const T = tela(NP, NP), m = NP / 2 - 0.5, giro = q * Math.PI / 24;
  for (let y = 0; y < NP; y++) for (let x = 0; x < NP; x++) {
    const dx = x - m, dy = y - m, r = Math.hypot(dx, dy); if (r < R1 - 2 || r > R2 + 2) continue;
    const a = ((Math.atan2(dy, dx) - giro) / (Math.PI / 4) + 16) % 8, i = Math.floor(a), f = (a - i - 0.5) * (Math.PI / 4) * r, luz = clamp(0.62 - (dx + dy) / (R2 * 2.6), 0, 0.999);
    const base = degrau(G, 0.25 + luz * 0.7, x, y);
    if (r > R2 || r < R1) { T.set(x, y, G[0], 150); continue; }
    if (r > R2 - 2.2 || r < R1 + 2) { T.set(x, y, base); continue; }
    if (r > R2 - 3.4 || r < R1 + 3) { T.set(x, y, [44, 44, 44]); continue; }
    const k = Math.floor((r - (R1 + 4.4)) / 4.2), dentro = ((r - (R1 + 4.4)) % 4.2) < 2.6;   // 3 linhas do trigrama
    const separa = Math.abs(a - Math.round(a)) * (Math.PI / 4) * r;
    if (separa < 2.6 && Math.abs(r - (R1 + R2) / 2) < 3.4 - Math.abs(separa)) { T.set(x, y, G[4]); continue; }
    if (k >= 0 && k < 3 && dentro && Math.abs(f) < 12 && !(TRI[i][k] === '0' && Math.abs(f) < 2.4)) { T.set(x, y, degrau(G, 0.45 + luz * 0.55, x, y)); continue; }
    T.set(x, y, [58, 58, 58], 205);
  }
  return T;
}
function rachadura(n) {   // 1..5: cada vez mais rachado (linhas quebradas, com ramos)
  const T = tela(NP, NP), m = NP / 2 - 0.5, linhas = [];
  for (let i = 0; i < n * 4; i++) {
    let a = i * 2.39996 + 0.4, r = R1 + 1; const pts = [[a, r]];
    for (let k = 0; k < 4; k++) { r += 3.5 + h(i, k, 2) * 2.6; a += (h(i, k, 5) - 0.5) * 0.13; pts.push([a, Math.min(r, R2)]); }
    linhas.push(pts); const [ba, br] = pts[2], s = h(i, 9, 3) > 0.5 ? 1 : -1; linhas.push([[ba, br], [ba + s * 0.07, br + 3], [ba + s * 0.13, br + 1.5 + h(i, 4, 4) * 5]]);
  }
  const risca = (dy, cor) => { for (const pts of linhas) for (let i = 0; i + 1 < pts.length; i++) { const P0 = [m + Math.cos(pts[i][0]) * pts[i][1], m + Math.sin(pts[i][0]) * pts[i][1]], P1 = [m + Math.cos(pts[i + 1][0]) * pts[i + 1][1], m + Math.sin(pts[i + 1][0]) * pts[i + 1][1]], N = Math.ceil(Math.max(Math.abs(P1[0] - P0[0]), Math.abs(P1[1] - P0[1]))) || 1; for (let k = 0; k <= N; k++) { const x = Math.round(P0[0] + (P1[0] - P0[0]) * k / N), y = Math.round(P0[1] + (P1[1] - P0[1]) * k / N); T.set(x, y + dy, cor); if (!dy && i === 1) T.set(x + 1, y, cor); } } };
  risca(1, [16, 10, 22]); risca(0, [255, 255, 255]); return T;
}

// ---------- corpo em lótus visto por dentro 96x92 ----------
const LC = 96, AC = 92, CX = 47.5;
const seg = (x, y, x0, y0, x1, y1) => { const t = clamp(((x - x0) * (x1 - x0) + (y - y0) * (y1 - y0)) / ((x1 - x0) ** 2 + (y1 - y0) ** 2), 0, 1); return [Math.hypot(x - x0 - (x1 - x0) * t, y - y0 - (y1 - y0) * t), t]; };
function parte(x, y) {   // 0 fora, 1 cabelo, 2 rosto, 3 tronco, 4 braço, 5 perna
  const ax = Math.abs(x - CX);
  if (Math.hypot(ax, y - 4) < 4) return 1;
  if ((ax / 8.4) ** 2 + ((y - 18) / 9.6) ** 2 <= 1) return y < 13 - ax * 0.25 || (ax > 6.4 && y < 22) ? 1 : 2;
  if ((ax / 11) ** 2 + ((y - 17) / 11.6) ** 2 <= 1 && y < 22) return 1;
  for (const [x0, y0, x1, y1, r0, r1] of [[15, 37, 23, 51, 5, 4.2], [23, 51, 27, 64, 4.2, 3.4]]) { const [d, t] = seg(ax, y, x0, y0, x1, y1); if (d < r0 + (r1 - r0) * t) return 4; }
  if (Math.hypot(ax - 28, (y - 65) * 1.2) < 4) return 2;
  for (const [x0, y0, x1, y1, r0, r1] of [[7, 70, 34, 76, 8.5, 6.5], [34, 77, 4, 83, 6.2, 5]]) { const [d, t] = seg(ax, y, x0, y0, x1, y1); if (d < r0 + (r1 - r0) * t) return 5; }
  if (y >= 64 && y < 82 && ax < 10) return 5;
  if (y >= 25 && y < 32 && ax < 4) return 2;
  if (y >= 30 && y < 70) { const w = y < 35 ? 7 + (y - 30) * 2 : y < 57 ? 16.5 - (y - 35) * 0.25 : 11 + (y - 57) * 0.35; if (ax < w) return 3; }
  return 0;
}
function corpo() {
  const T = tela(LC, AC), AZ = [[18, 14, 40], [30, 24, 62], [46, 38, 88], [68, 58, 118], [98, 88, 150]], CAB = [[12, 10, 26], [24, 20, 46], [42, 36, 72]];
  for (let y = 0; y < AC; y++) for (let x = 0; x < LC; x++) {
    const p = parte(x, y); if (!p) continue; const ax = Math.abs(x - CX);
    const miolo = clamp(1 - Math.hypot((x - CX) / 24, (y - 54) / 30), 0, 1), luz = clamp(0.28 + miolo * 0.55 - (x - CX) / 130 - (y - 46) / 260, 0, 0.99);
    let c = p === 1 ? CAB[(x * 3 + y) % 7 === 0 || (x < CX && (x + y) % 5 === 0) ? 2 : y < 12 ? 1 : 0] : degrau(AZ, p === 2 ? luz + 0.22 : p === 5 ? luz * 0.85 : luz, x, y);
    if (p === 3 && Math.abs(ax - (y - 31) * 0.45) < 0.8 && y < 54) c = AZ[3];                         // gola cruzada
    if (p === 3 && y >= 55 && y < 58) c = AZ[4];                                                         // faixa da cintura
    if (p === 2 && y > 17 && y < 19.5 && ax > 2 && ax < 6) c = CAB[0];                                   // olhos fechados
    if (p === 2 && Math.round(y) === 23 && ax < 1.6) c = AZ[1];
    T.set(x, y, c);
  }
  T.ret(44, 8, 51, 9, OURO); T.ret(44, 9, 51, 9, OURO_E);                                                 // fita do coque
  return T;
}
function corpoLuz() {   // fio de luz em volta do corpo
  const T = tela(LC, AC);
  for (let y = 0; y < AC; y++) for (let x = 0; x < LC; x++) { const p = parte(x, y); if (!p) continue; const b = !parte(x - 1, y) || !parte(x, y - 1), s = !parte(x + 1, y) || !parte(x, y + 1); if (b) T.set(x, y, [255, 255, 255]); else if (s) T.set(x, y, [200, 200, 200], 190); else if (parte(x, y) !== parte(x + 1, y) || parte(x, y) !== parte(x, y + 1)) T.set(x, y, [170, 170, 170], 90); }
  return T;
}
// Meridianos: [pontos do caminho]. As mesmas posições dos nós estão na CenaCultivo.Nos (C#).
const CAMINHOS = [[[CX, 3], [CX, 17], [CX, 29], [CX, 42], [CX, 58]]];
for (const s of [-1, 1]) CAMINHOS.push([[CX, 33], [CX + s * 15, 37], [CX + s * 22, 51], [CX + s * 27, 64]], [[CX, 58], [CX + s * 14, 69], [CX + s * 33, 76], [CX + s * 8, 83]], [[CX, 42], [CX + s * 8, 50], [CX, 58]]);
function meridianos() { const T = tela(LC, AC); for (const c of CAMINHOS) for (let i = 0; i + 1 < c.length; i++) { const [x0, y0] = c[i], [x1, y1] = c[i + 1], n = Math.ceil(Math.hypot(x1 - x0, y1 - y0) * 2); for (let k = 0; k <= n; k++) { const x = x0 + (x1 - x0) * k / n, y = y0 + (y1 - y0) * k / n; for (const [a, b] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) if (!T.get(Math.round(x) + a, Math.round(y) + b)) T.set(x + a, y + b, [255, 255, 255], 70); T.set(x, y, [255, 255, 255]); } } return T; }
function dantian(q) { const T = tela(21, 21), R = [5, 6, 7][q]; for (let y = 0; y < 21; y++) for (let x = 0; x < 21; x++) { const d = Math.hypot(x - 10, y - 10); if (d < R - 3) T.set(x, y, [255, 255, 255]); else if (d < R - 1) T.set(x, y, [236, 236, 236], 235); else if (d < R) T.set(x, y, [200, 200, 200], 190); else if (d < R + 2.5 && dither(x, y, 0.6)) T.set(x, y, [200, 200, 200], 90); } return T; }
function no() { const T = tela(7, 7); for (let y = 0; y < 7; y++) for (let x = 0; x < 7; x++) { const d = Math.hypot(x - 3, y - 3); if (d < 1.2) T.set(x, y, [255, 255, 255]); else if (d < 2.3) T.set(x, y, [214, 214, 214]); else if (d < 3.4) T.set(x, y, [150, 150, 150], 130); } return T; }

// ---------- flor de lótus que sustenta o corpo ----------
function lotus(frente) {
  const T = tela(128, 40), C = frente ? [[128, 128, 128], [176, 176, 176], [222, 222, 222], [255, 255, 255]] : [[92, 92, 92], [124, 124, 124], [158, 158, 158], [190, 190, 190]];
  const petala = (cx, by, ang, comp, larg) => { for (let y = -2; y < 42; y++) for (let x = -2; x < 130; x++) { const dx = x - cx, dy = by - y, u = dx * Math.sin(ang) + dy * Math.cos(ang), v = dx * Math.cos(ang) - dy * Math.sin(ang); if (u < 0 || u > comp) continue; const t = u / comp, w = larg * Math.sin(Math.PI * Math.pow(t, 0.72)) * (1 - t * 0.12); if (Math.abs(v) > w) continue; const b = w - Math.abs(v); T.set(x, y, b < 1 ? (v < 0 ? C[3] : C[0]) : Math.abs(v) < 0.6 && t < 0.8 ? C[0] : degrau(C, clamp(0.3 + t * 0.6 - v / larg * 0.3, 0, 0.99), x, y)); } };
  const L = frente ? [[-1.42, 46, 8], [1.42, 46, 8], [-1.12, 40, 9], [1.12, 40, 9], [-0.72, 32, 9.5], [0.72, 32, 9.5], [-0.3, 27, 9.5], [0.3, 27, 9.5]] : [[-1.25, 52, 8], [1.25, 52, 8], [-0.95, 40, 8], [0.95, 40, 8], [-0.5, 32, 8], [0.5, 32, 8], [0, 30, 8]];
  for (const [a, c, w] of L) petala(63.5 + a * 13, frente ? 38 : 34, a, c, w); return T;
}
// ---------- pétala da vida, barra, coluna de luz, cacos e ondas do choque ----------
const PETALA = ['......o......', '.....oLo.....', '....oLPLo....', '.o..oPPPo..o.', 'oLo.oPPPo.oLo', 'oPLooPRPooLPo', 'oPPLoPRPoLPPo', '.oPPPPRPPPPo.', '.oRPPPRPPPRo.', '..oRRPRPRRo..', '...oYYYYYo...', '....ooooo....'];
function petala(viva) { const T = tela(13, 12), C = viva ? { o: [96, 22, 62], L: [255, 226, 240], P: [246, 138, 182], R: [206, 78, 138], Y: OURO } : { o: [40, 28, 44], L: [96, 78, 100], P: [72, 56, 78], R: [56, 42, 62], Y: [74, 58, 52] }; PETALA.forEach((l, y) => [...l].forEach((c, x) => { if (C[c]) T.set(x, y, C[c]); })); return T; }
function barra(w, cheia) { const T = tela(w, 14); T.ret(0, 0, w - 1, 13, (x, y) => { const d = Math.min(x, y, w - 1 - x, 13 - y); if (d === 0) return (x === 0 || x === w - 1) && (y === 0 || y === 13) ? null : CONT; if (d === 1) return y === 12 || x === w - 2 ? OURO_E : OURO; if (d === 2) return CONT; if (!cheia) return y < 5 ? [18, 12, 30] : [30, 22, 46]; return y === 3 ? G[4] : y < 7 ? G[3] : y < 9 ? G[2] : G[1]; }); if (cheia) { const S = tela(w - 6, 8); for (let y = 0; y < 8; y++) for (let x = 0; x < w - 6; x++) S.set(x, y, T.get(x + 3, y + 3)); return S; } return T; }
function coluna() { const T = tela(72, 270); for (let y = 0; y < 270; y++) for (let x = 0; x < 72; x++) { const a = clamp(1 - Math.abs(x - 35.5) / 35.5, 0, 1), v = a * 6 + Math.sin(x * 0.9) * 0.4, q = Math.floor(v) + (dither(x, y, ((v % 1) + 1) % 1) ? 1 : 0); if (q > 0) T.set(x, y, [255, 255, 255], Math.min(255, q * 40)); } return T; }
const CACOS = [['..a..', '.aab.', 'aabbc', '.bbc.', '..c..'], ['aaaa...', '.aabbb.', '..bbbcc', '...bc..'], ['...a....', '..aab...', '.aabbb..', 'aabbbccc', '..bbcc..', '...c....']];
function caco(i) { const L = CACOS[i], T = tela(Math.max(...L.map(l => l.length)), L.length); L.forEach((l, y) => [...l].forEach((c, x) => { if (c !== '.') T.set(x, y, { a: G[4], b: G[3], c: G[1] }[c]); })); return T; }

module.exports = { fundo, aura, portao, rachadura, corpo, corpoLuz, meridianos, dantian, no, lotus, petala, barra, coluna, caco, LC, AC, NP };

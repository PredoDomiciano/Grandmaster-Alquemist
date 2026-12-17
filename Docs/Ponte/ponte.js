// Ponte da fazenda (17/12, pedido do Diogo: "refaça a ponte, deixe mais bonita"): ponte chinesa em arco, vista 3/4.
// Base de pedra com arco sobre o rio, tabuleiro de tábuas que sobe no meio, guarda-corpo de laca vermelha com treliça
// e ouro, e quatro postes-lanterna de telhadinho azul nas pontas.
// Rodar na raiz: node Docs/Ponte/ponte.js  → Docs/Ponte/previas/*.png e Prints/previa_ponte.png (4×).
// Com --assets grava também Assets/Tiles/Art/Ponte/Ponte_Arco_*.png e Ponte_Arco_medidas.json (Editor/ArtePonte.cs lê).
// São 3 camadas no mesmo quadro: Base (pedra e tábuas, sempre atrás da jogadora), Fundo e Frente (corrimões, cada um
// ordenado pelo próprio pivô). A colisão segue a curva dos corrimões (pontos no json).
const fs = require('fs'), path = require('path');
const RAIZ = path.join(__dirname, '..', '..'), B = require(path.join(RAIZ, 'Docs/Escolas/gerador/base.js'));
const D = require(path.join(RAIZ, 'Docs/Escolas/gerador/dojos.js'));
const { h, clamp, esc, misturar, OURO, OURO_C, OURO_E, MAD, PED, TELHA, tela, contornar, sombra } = D;

const W = 208, H = 156, CX = 103.5, MEIA = 80, YB = 56, YF = YB + 64, SOBE = 14;   // YB/YF = borda de trás/da frente do tabuleiro nas pontas
const alt = x => { const t = Math.min(1, Math.abs(x - CX) / MEIA); return Math.round(SOBE * (1 - Math.pow(t, 2.2))); };   // quanto o arco sobe
const LACA = [[74, 14, 16], [118, 24, 24], [162, 38, 32], [200, 62, 48], [234, 112, 84]];
const TAB = [[70, 42, 26], [112, 70, 42], [146, 96, 58], [172, 118, 74], [200, 150, 100]];
const PEDRA = [[58, 60, 68], [92, 95, 104], [124, 128, 136], [156, 160, 166], [192, 196, 200]];

const base = tela(W, H), fundo = tela(W, H), frente = tela(W, H);

// ---------- tabuleiro ----------
for (let x = Math.ceil(CX - MEIA); x <= CX + MEIA; x++) {
  const s = alt(x), i = Math.floor((x - CX + 200) / 5), dx = ((x - Math.floor(CX) + 200) % 5 + 5) % 5, lado = (x - CX) / MEIA;
  const luz = 1.04 - lado * 0.09 + (h(i, 3, 5) - 0.5) * 0.1;   // a subida da esquerda pega mais luz
  const em = 14 + Math.floor(h(i, 9, 2) * 34);
  for (let k = 0; k < 64; k++) {
    const y = YB - s + k;
    let c = dx === 4 ? TAB[0] : dx === 0 ? TAB[4] : dx === 3 ? TAB[2] : TAB[3];
    if (dx !== 4) {
      if (dx === 1 && h(i, Math.floor(k / 5), 7) > 0.62) c = TAB[2];         // veio
      if (dx === 2 && h(i, Math.floor(k / 3), 11) > 0.9) c = TAB[1];          // nó
      if (k === em) c = TAB[1];                                               // emenda
      if (k === em - 2 && dx === 1) c = [84, 72, 64];                         // prego
    }
    c = esc(c, luz);
    if (k < 5) c = esc(c, 0.62 + k * 0.07);                                   // sombra do corrimão de trás
    if (k === 63) c = esc(TAB[4], luz);
    base.set(x, y, c);
  }
}
// soleira de pedra nas duas pontas (a estrada encosta aqui)
for (const l of [-1, 1]) for (let j = 0; j < 4; j++) { const x = Math.round(CX + l * (MEIA + 1.5) + (j - 1.5));
  for (let k = 0; k < 64; k++) { const q = Math.floor((k + (l > 0 ? 5 : 0)) / 11), junta = (k + (l > 0 ? 5 : 0)) % 11 === 0;
    base.set(x, YB + k, junta ? PEDRA[1] : j === 0 ? PEDRA[4] : j === 3 ? PEDRA[1] : h(q, j, 4) > .6 ? PEDRA[2] : PEDRA[3]); } }

// ---------- parede da frente (pedra com arco) ----------
const RX = 27, YA = YF + 9, RY = 15;
for (let x = Math.ceil(CX - MEIA); x <= CX + MEIA; x++) {
  const ax = Math.abs(x - CX), topo = YF - alt(x), chao = ax < 37 ? YF + 9 + (ax > 29 ? 1 : 0) : YF + 2 - (ax > 60 ? 0 : 0);
  for (let y = topo; y <= chao; y++) {
    const k = y - topo;
    if (k < 4) { base.set(x, y, k === 0 ? LACA[4] : k === 3 ? LACA[0] : k === 1 ? LACA[3] : (Math.floor(x - CX + 200) % 10 === 4 ? OURO : LACA[2])); continue; }   // viga de laca
    const e = (ax / RX) ** 2 + ((y - YA) / RY) ** 2, e2 = (ax / (RX + 5)) ** 2 + ((y - YA) / (RY + 5)) ** 2;
    if (e <= 1) continue;                                                     // vão: pintado abaixo
    let c;
    if (e2 <= 1) {                                                            // aduelas do arco
      const ang = Math.atan2(YA - y, x - CX), p = Math.floor(ang / Math.PI * 15 + 0.5), f = ang / Math.PI * 15 + 0.5 - p;
      c = f < 0.12 ? PEDRA[1] : p % 2 ? PEDRA[4] : PEDRA[3];
      if (x > CX) c = esc(c, 0.92);
      if (e < 1.09) c = esc(c, 0.62);                                         // quina interna na sombra
    } else {                                                                  // fiadas de pedra
      const fi = Math.floor((y - YF + 60) / 5), yy = (y - YF + 60) % 5, off = fi % 2 ? 5 : 0, bx = Math.floor((x + off) / 10), xx = (x + off) % 10;
      c = yy === 4 || xx === 9 ? PEDRA[0] : yy === 0 || xx === 0 ? PEDRA[3] : h(bx, fi, 6) > 0.6 ? PEDRA[1] : PEDRA[2];
      if (x > CX) c = esc(c, 0.92);
    }
    if (k === 4) c = esc(c, 0.55); else if (k === 5) c = esc(c, 0.78);         // sombra da viga
    if (y >= chao - 1) c = ax < 37 ? misturar(esc(c, 0.6), [40, 74, 66], 0.35) : esc(c, 0.6);   // limo na água, contato no chão
    base.set(x, y, c);
  }
}
// vão do arco: a água de verdade passa por baixo (tilemap), aqui só a sombra
for (let y = YF - 8; y <= YA; y++) for (let x = Math.ceil(CX - RX); x <= CX + RX; x++) {
  const e = ((x - CX) / RX) ** 2 + ((y - YA) / RY) ** 2; if (e > 1) continue;
  base.p[y * W + x] = [8, 18, 40, Math.round(clamp(232 - (y - (YA - RY)) * 8 + (e > 0.8 ? 20 : 0), 90, 240))];
}
// sombra da ponte na água e no chão
for (let y = YF + 1; y < YF + 24; y++) for (let x = Math.ceil(CX - 34); x <= CX + 34; x++) if (!base.get(x, y)) {
  const ax = Math.abs(x - CX); if (ax > 31.5 || y <= YA) continue; base.set(x, y, [8, 20, 44], Math.round(clamp(112 - (y - YA) * 8, 0, 120))); }

// ---------- guarda-corpo ----------
function corrimao(T, y0, fundoLado) {
  const tom = (i, x) => esc(LACA[clamp(i, 0, 4)], (fundoLado ? 0.9 : 1) * (x > CX ? 0.95 : 1.02));
  const alt0 = 14, passo = 20;
  for (let x = Math.ceil(CX - MEIA + 2); x <= CX + MEIA - 2; x++) {
    const b = y0 - alt(x), m = ((x - Math.floor(CX) + 200) % passo + passo) % passo;   // m = posição entre postes
    T.set(x, b, tom(0, x)); T.set(x, b - 1, tom(2, x)); T.set(x, b - 2, tom(3, x));     // travessa de baixo
    T.set(x, b - 8, tom(1, x)); T.set(x, b - 9, tom(3, x));                             // travessa do meio
    for (const [k, i] of [[12, 1], [13, 2], [14, 4]]) T.set(x, b - k, tom(i, x));        // corrimão
    // painel de treliça: moldura quadrada com losango de ouro no centro; ripinhas em cima
    if (m > 2 && m < 18) {
      if (m === 5 || m === 15) for (let k = 3; k <= 7; k++) T.set(x, b - k, tom(2, x));
      const d = Math.abs(m - 10);
      if (d <= 4) for (let k = 3; k <= 7; k++) { const e = Math.abs(k - 5) * 1.6 + d; if (e > 2.6 && e < 4.4) T.set(x, b - k, tom(3, x)); if (d === 0 && k === 5) T.set(x, b - k, OURO); }
      if (m === 5 || m === 10 || m === 15) for (let k = 10; k <= 11; k++) T.set(x, b - k, tom(2, x));
    }
  }
  for (let n = -3; n <= 3; n++) {                                                        // postes com botão de lótus
    const px = Math.floor(CX) + n * passo, b = y0 - alt(px);
    for (let k = -1; k <= 17; k++) for (let j = -1; j <= 2; j++) T.set(px + j, b - k, tom(j < 0 ? 4 : j === 0 ? 3 : j === 1 ? 2 : 1, px));
    for (let j = -1; j <= 2; j++) { T.set(px + j, b - 16, j < 1 ? OURO : OURO_E); T.set(px + j, b + 1, tom(0, px)); }
    for (const [k, a, c] of [[18, -1, 2], [19, -1, 2], [20, 0, 1], [21, 0, 0]]) for (let j = a; j <= c; j++) T.set(px + j, b - k, j <= 0 ? (k === 19 ? OURO_C : OURO) : OURO_E);
  }
}
// poste-lanterna das pontas: base de pedra, coluna de laca, caixa de papel acesa e telhadinho azul
function poste(T, px, yb) {
  sombra(T, px + 2, yb, 7, 2.5, 110);
  const t = [];
  const put = (x, y, c) => t.push([px + x, yb - y, c]);
  for (let y = 0; y <= 5; y++) for (let x = -5; x <= 5; x++) put(x, y, y === 5 ? PEDRA[4] : x < -3 ? PEDRA[4] : x > 2 ? PEDRA[1] : y === 2 ? PEDRA[2] : PEDRA[3]);
  for (let y = 6; y <= 20; y++) for (let x = -3; x <= 3; x++) put(x, y, y === 7 || y === 18 ? (x < 1 ? OURO : OURO_E) : LACA[x === -3 ? 4 : x < 0 ? 3 : x < 2 ? 2 : 1]);
  for (let x = -5; x <= 5; x++) { put(x, 21, LACA[1]); put(x, 22, LACA[4]); }
  for (let y = 23; y <= 30; y++) for (let x = -4; x <= 4; x++) { const q = x === -4 || x === 4 || x === 0 || y === 30; const b = Math.hypot(x, y - 26) / 5;
    put(x, y, q ? LACA[x > 0 ? 1 : 2] : b < .55 ? [255, 244, 190] : b < .85 ? [255, 218, 128] : [240, 170, 78]); }
  for (let y = 31; y <= 37; y++) { const m = [7.5, 7, 5.6, 4.4, 3.2, 2.2, 1.2][y - 31]; for (let x = -Math.ceil(m); x <= m; x++) put(x, y, y === 31 ? TELHA.azul[0] : x % 2 === 0 ? TELHA.azul[x < 0 ? 3 : 2] : TELHA.azul[x < 0 ? 2 : 1]); }
  for (const [x, y] of [[0, 38], [0, 39], [-1, 38], [1, 38]]) put(x, y, x > 0 ? OURO_E : OURO);
  const aux = tela(T.w, T.h); for (const [x, y, c] of t) aux.set(x, y, c);
  contornar(aux); for (let i = 0; i < aux.p.length; i++) if (aux.p[i]) T.p[i] = aux.p[i];
}
corrimao(fundo, YB, true); corrimao(frente, YF, false);
const PX = [Math.round(CX - MEIA - 3), Math.round(CX + MEIA + 3)];
for (const x of PX) { poste(fundo, x, YB + 1); poste(frente, x, YF + 3); }

// ---------- medidas: pontos da curva (px a partir do centro em x, e da borda da frente/trás em y, para cima) ----------
const curva = []; for (let x = -MEIA; x <= MEIA; x += 16) curva.push({ x, y: alt(CX + x) });
const medidas = { largura: W, altura: H, centroX: CX + 0.5, yTras: YB, yFrente: YF, meia: MEIA, curva, postes: PX.map(x => ({ x: x - CX, y: 27 })) };

const prev = path.join(__dirname, 'previas'); fs.mkdirSync(prev, { recursive: true });
const camadas = { Base: base, Fundo: fundo, Frente: frente };
for (const [n, T] of Object.entries(camadas)) B.gravar(path.join(prev, `Ponte_Arco_${n}.png`), T);
if (process.argv.includes('--assets')) {
  const dest = path.join(RAIZ, 'Assets/Tiles/Art/Ponte');
  for (const [n, T] of Object.entries(camadas)) B.gravar(path.join(dest, `Ponte_Arco_${n}.png`), T);
  fs.writeFileSync(path.join(dest, 'Ponte_Arco_medidas.json'), JSON.stringify(medidas, null, 1));
}

// ---------- prévia 4× com a jogadora no meio ----------
{
  const K = 4, PW = 272, PH = 190, F = tela(PW, PH), ox = 32, oy = 18;
  const wx = x => x - ox, wy = y => y - oy;
  for (let y = 0; y < PH; y++) for (let x = 0; x < PW; x++) {
    const X = wx(x), Y = wy(y), r = h(x >> 1, y >> 1, 3);
    let c = r > .85 ? [104, 178, 78] : r < .12 ? [72, 142, 56] : [86, 160, 66];
    if (Y >= YB && Y < YF) c = r > .8 ? [150, 108, 70] : r < .2 ? [112, 76, 48] : [130, 92, 58];
    if (Math.abs(X - CX) < 32) c = r > .9 && y % 4 < 2 ? [150, 204, 232] : [52, 128, 190];
    else if (Math.abs(X - CX) < 34 && (Y < YB || Y >= YF)) c = [226, 240, 244];
    F.set(x, y, c);
  }
  const cola = (T, dx = 0, dy = 0) => { for (let y = 0; y < T.h; y++) for (let x = 0; x < T.w; x++) { const c = T.p[y * T.w + x]; if (c) F.set(x + ox + dx, y + oy + dy, c, c[3] ?? 255); } };
  cola(base); cola(fundo);
  const j = B.lerPNG(path.join(RAIZ, 'Docs/Personagem/modelo/MCM Modelo.png'));
  const jog = (fx, fy) => { for (let y = 0; y < 36; y++) for (let x = 0; x < 20; x++) { const c = j.p[y * j.w + x]; if (c) F.set(fx - 10 + x + ox, fy - 35 + y + oy, c, c[3]); } };
  jog(70, YF - 6); jog(130, YB + 12); cola(frente);
  const G = { w: PW * K, h: PH * K, p: new Array(PW * K * PH * K) };
  for (let y = 0; y < G.h; y++) for (let x = 0; x < G.w; x++) G.p[y * G.w + x] = F.p[Math.floor(y / K) * PW + Math.floor(x / K)];
  B.gravar(path.join(RAIZ, 'Prints/previa_ponte.png'), G);
}

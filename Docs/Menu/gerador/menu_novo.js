// Prévia de um MENU NOVO inteiro em pixel art, no estilo da HUD do jogo (laca vermelha, moldura dourada,
// madeira escura, jade): fundo pintado (ilhas flutuantes com palácios, Ilha Fênix e dois dragões; fundo_ilhas.js),
// placa do título com o caldeirão, painel, botões (normal / em foco / apertado / desligado), caixa de seleção,
// barra de volume com pino de moeda, lista (fechada e aberta), abas, teclas e seta de foco.
// Tudo é desenhado aqui, pixel a pixel, a 1x (as peças ficam em Docs/Menu/pecas/, prontas para virar sprites
// no Unity: PPU 16, Point, sem compressão). As telas são montadas em HTML (Docs/Menu/html/) com a fonte do jogo
// (Teachers) e fotografadas pelo Edge em 1920x1080 → Docs/Menu/previas/*.png.
// Rodar na raiz: node Docs/Menu/gerador/menu_novo.js (só prévias). Com --assets grava também as peças do jogo
// em Assets/Resources/MenuNovo (ver o fim do arquivo).
const fs = require('fs'), path = require('path'), { execFileSync } = require('child_process');
const RAIZ = path.join(__dirname, '..', '..', '..'), B = require(path.join(RAIZ, 'Docs/Escolas/gerador/base.js'));
const PECAS = process.env.MENU_PECAS || path.join(RAIZ, 'Docs/Menu/pecas'), HTML = path.join(RAIZ, 'Docs/Menu/html'), PREV = path.join(RAIZ, 'Docs/Menu/previas');
for (const p of [PECAS, HTML, PREV]) fs.mkdirSync(p, { recursive: true });

const h = (x, y, s = 0) => (B.hash(x * 7 + s * 131, y * 13 + s * 17) % 1000) / 1000;
const BAYER = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]];
const dither = (x, y, t) => t * 16 > BAYER[((y % 4) + 4) % 4][((x % 4) + 4) % 4] + 0.5;   // pontilhado ordenado (cara de pixel art)
const clamp = (v, a, b) => Math.max(a, Math.min(b, v));
const mist = (a, b, t) => [0, 1, 2].map(i => Math.round(a[i] + (b[i] - a[i]) * t));
function mancha(x, y, n, s) {
  const gx = Math.floor(x / n), gy = Math.floor(y / n), fx = (((x % n) + n) % n) / n, fy = (((y % n) + n) % n) / n;
  const a = h(gx, gy, s), b = h(gx + 1, gy, s), c = h(gx, gy + 1, s), d = h(gx + 1, gy + 1, s);
  return (a * (1 - fx) + b * fx) * (1 - fy) + (c * (1 - fx) + d * fx) * fy;
}

// ---------- paleta (a mesma do TemaUI.cs / HUD) ----------
const CONT = [24, 10, 8], OURO = [226, 184, 88], OURO_C = [255, 226, 140], OURO_E = [130, 92, 34];
const LACA = [[84, 16, 16], [124, 26, 24], [166, 40, 34], [204, 66, 52], [234, 112, 86]];
const MAD = [[30, 19, 17], [44, 28, 24], [58, 38, 31], [76, 51, 40], [96, 66, 50]];
const JADE = [90, 190, 140], JADE_C = [170, 236, 196], JADE_E = [36, 104, 76];
const CREME = [240, 228, 200], CINZA = [[52, 44, 42], [78, 68, 64], [104, 92, 86], [128, 116, 108]];
const BRONZE = [[40, 26, 18], [84, 56, 32], [130, 90, 46], [178, 130, 66], [222, 182, 104]];

function tela(w, hh) {
  const T = { w, h: hh, p: new Array(w * hh).fill(null) };
  T.set = (x, y, c, a = 255) => {
    x = Math.floor(x); y = Math.floor(y); if (!c || x < 0 || y < 0 || x >= w || y >= hh) return;
    const i = y * w + x, f = T.p[i];
    if (a >= 255 || !f) { T.p[i] = [c[0], c[1], c[2], a]; return; }
    const t = a / 255; T.p[i] = [Math.round(f[0] + (c[0] - f[0]) * t), Math.round(f[1] + (c[1] - f[1]) * t), Math.round(f[2] + (c[2] - f[2]) * t), Math.max(f[3], a)];
  };
  T.get = (x, y) => (x >= 0 && y >= 0 && x < w && y < hh) ? T.p[y * w + x] : null;
  T.ret = (xa, ya, xb, yb, c) => { for (let y = ya; y <= yb; y++) for (let x = xa; x <= xb; x++) { const v = typeof c === 'function' ? c(x, y) : c; if (v) T.set(x, y, v); } };
  return T;
}
// Contorno de 1 px em volta do que já foi desenhado (cor escura do próprio objeto).
function contornar(T, cor = CONT) {
  const copia = T.p.slice();
  for (let y = 0; y < T.h; y++) for (let x = 0; x < T.w; x++) {
    if (copia[y * T.w + x]) continue;
    const viz = [[1, 0], [-1, 0], [0, 1], [0, -1]].some(([a, b]) => { const xx = x + a, yy = y + b; return xx >= 0 && yy >= 0 && xx < T.w && yy < T.h && copia[yy * T.w + xx] && copia[yy * T.w + xx][3] > 160; });
    if (viz) T.set(x, y, cor);
  }
}
const pecasFeitas = {};
function peca(nome, fazer) {   // grava a peça uma vez e devolve { arq, w, h }
  if (!pecasFeitas[nome]) { const T = fazer(); B.gravar(path.join(PECAS, nome + '.png'), T); pecasFeitas[nome] = { arq: '../pecas/' + nome + '.png', w: T.w, h: T.h }; }
  return pecasFeitas[nome];
}

// ---------- ornamento de canto (gregas douradas, como as treliças das janelas) ----------
const GREGA = ['11111', '1....', '1.111', '1.1..', '1.1..'];
function grega(T, x0, y0, sx, sy, cor = OURO, sombra = OURO_E) {
  GREGA.forEach((linha, j) => [...linha].forEach((ch, i) => { if (ch === '1') { T.set(x0 + i * sx, y0 + j * sy, cor); T.set(x0 + i * sx + 1, y0 + j * sy + 1, sombra); } }));
}

// ---------- painel: moldura dourada, faixa de laca e fundo de madeira laqueada ----------
function painel(w, hh, estilo = 'madeira') {
  return peca(`painel_${estilo}_${w}x${hh}`, () => {
    const T = tela(w, hh);
    T.ret(0, 0, w - 1, hh - 1, (x, y) => {
      const d = Math.min(x, y, w - 1 - x, hh - 1 - y), canto = (x < 2 || x > w - 3) && (y < 2 || y > hh - 3);
      if (canto && d === 0) return null;
      const baixoDir = (x === w - 1 - d || y === hh - 1 - d) && !(x === d || y === d);
      if (d === 0) return CONT;
      if (d === 1) return baixoDir ? OURO_E : (x === 1 || y === 1) ? OURO_C : OURO;
      if (d === 2) return CONT;
      if (d === 3) return baixoDir ? LACA[0] : LACA[2];
      if (d === 4) return LACA[1];
      if (d === 5) return OURO_E;
      if (d === 6) return CONT;
      if (estilo === 'laca') {   // fundo vermelho (placas)
        const g = y < hh / 2 ? LACA[2] : LACA[1];
        return ((x - 7) % 10 === 0 || (y - 7) % 10 === 0) && h(x, y, 5) < 0.5 ? LACA[0] : (y === 7 ? LACA[3] : g);
      }
      if (d <= 8) return MAD[0];                                                      // sombra por dentro da moldura
      const n = h(Math.floor(x / 7), y, 3), g = h(Math.floor(x / 3), Math.floor(y / 2), 8);
      return n < 0.12 ? MAD[0] : n > 0.94 ? MAD[3] : g > 0.82 ? MAD[2] : MAD[1];    // veios finos da madeira
    });
    if (w >= 40 && hh >= 30) {   // gregas nos quatro cantos
      grega(T, 9, 9, 1, 1); grega(T, w - 10, 9, -1, 1); grega(T, 9, hh - 10, 1, -1); grega(T, w - 10, hh - 10, -1, -1);
    }
    return T;
  });
}
// Quadro interno (área de conteúdo das opções): borda fina e fundo um pouco mais claro.
function quadro(w, hh) {
  return peca(`quadro_${w}x${hh}`, () => {
    const T = tela(w, hh);
    T.ret(0, 0, w - 1, hh - 1, (x, y) => {
      const d = Math.min(x, y, w - 1 - x, hh - 1 - y);
      if (d === 0) return CONT; if (d === 1) return (x === 1 || y === 1) ? MAD[0] : MAD[3];
      if (y <= 3 || x <= 3) return MAD[1];
      const n = h(Math.floor(x / 6), y, 9); return n < 0.07 ? MAD[3] : n > 0.95 ? MAD[1] : MAD[2];   // veios bem leves
    });
    return T;
  });
}

// ---------- botão de laca (estados: normal, foco, apertado, desligado) ----------
function botao(w, hh, estado = 'normal') {
  return peca(`botao_${w}x${hh}_${estado}`, () => {
    const T = tela(w, hh + 2), aperto = estado === 'apertado' ? 1 : 0;
    // sombra de contato embaixo (o botão "sai" do painel; apertado encosta)
    if (!aperto) T.ret(1, hh, w - 2, hh + 1, (x, y) => y === hh ? CONT : null);
    const C = estado === 'desligado' ? [CINZA[0], CINZA[1], CINZA[2], CINZA[3], CINZA[3]] : estado === 'foco' ? [LACA[1], LACA[2], LACA[3], LACA[4], [252, 164, 124]] : LACA;
    for (let y = 0; y < hh; y++) for (let x = 0; x < w; x++) {
      const d = Math.min(x, y, w - 1 - x, hh - 1 - y), canto = (x === 0 || x === w - 1) && (y === 0 || y === hh - 1);
      if (canto) continue;
      let c;
      if (d === 0) c = CONT;
      else if (d === 1 && estado === 'foco') c = (y === hh - 2 || x === w - 2) ? OURO_E : (y === 1 || x === 1) ? OURO_C : OURO;
      else if (aperto && y <= 2) c = C[0];                                            // sombra de cima (afundou)
      else if (y === 1 + (estado === 'foco' ? 1 : 0)) c = C[3];                       // brilho de cima
      else if (y >= hh - 2 - (estado === 'foco' ? 1 : 0)) c = C[0];                   // borda de baixo na sombra
      else c = dither(x, y, clamp((y - hh * 0.45) / (hh * 0.2), 0, 1)) ? C[1] : C[2]; // meio: claro em cima, escuro embaixo
      T.set(x, y + aperto, c);
    }
    // losangos nas pontas (ornamento)
    const cy = Math.floor(hh / 2) + aperto, orn = estado === 'foco' ? OURO_C : estado === 'desligado' ? CINZA[3] : OURO;
    for (const cx of [4 + (estado === 'foco' ? 1 : 0), w - 5 - (estado === 'foco' ? 1 : 0)]) {
      T.set(cx, cy - 1, orn); T.set(cx - 1, cy, orn); T.set(cx + 1, cy, estado === 'desligado' ? CINZA[1] : OURO_E); T.set(cx, cy + 1, estado === 'desligado' ? CINZA[1] : OURO_E); T.set(cx, cy, CONT);
    }
    return T;
  });
}
// Seta de jade que aponta o item em foco.
function seta() {
  return peca('seta_foco', () => {
    const T = tela(8, 11);
    for (let y = 0; y < 11; y++) { const meia = 5 - Math.abs(y - 5); for (let x = 0; x <= meia; x++) T.set(x + 1, y, x === meia ? JADE_E : y < 5 ? JADE_C : y === 5 ? JADE : JADE); }
    T.set(2, 3, [240, 255, 245]); T.set(2, 4, JADE_C);
    contornar(T, [14, 40, 30]); return T;
  });
}
// ---------- caixa de seleção (ligada/desligada, com foco) ----------
function caixa(ligada, foco = false) {
  return peca(`caixa_${ligada ? 'ligada' : 'desligada'}${foco ? '_foco' : ''}`, () => {
    const T = tela(13, 14), N = 12;
    T.ret(1, 12, 11, 13, (x, y) => y === 12 ? CONT : null);
    T.ret(0, 0, N - 1, N - 1, (x, y) => {
      const d = Math.min(x, y, N - 1 - x, N - 1 - y); if (d === 0 && (x === 0 || x === N - 1) && (y === 0 || y === N - 1)) return null;
      if (d === 0) return CONT; if (d === 1) return foco ? OURO_C : ((x === N - 2 || y === N - 2) ? OURO_E : OURO);
      if (d === 2) return foco ? OURO : CONT;   // em foco: moldura dourada dupla if (y === 3 || x === 3) return MAD[0]; return MAD[2];
    });
    if (ligada) {   // visto dourado com sombra
      const pts = [[3, 6], [4, 7], [5, 8], [6, 7], [7, 6], [8, 5], [9, 4], [10, 3]];
      for (const [x, y] of pts) { T.set(x, y + 1, OURO_E); }
      for (const [x, y] of pts) { T.set(x, y, OURO_C); T.set(x, y - 1, OURO); }
      T.set(3, 5, CONT); T.set(10, 2, CONT);
    }
    return T;
  });
}
// ---------- barra de volume: canaleta de madeira, parte cheia em jade, pino de moeda ----------
function barra(w, valor) {
  return peca(`barra_${w}_${Math.round(valor * 100)}`, () => {
    const T = tela(w, 8), cheio = Math.round((w - 4) * valor) + 2;
    T.ret(0, 0, w - 1, 7, (x, y) => {
      const d = Math.min(x, y, w - 1 - x, 7 - y); if (d === 0 && (x === 0 || x === w - 1) && (y === 0 || y === 7)) return null;
      if (d === 0) return CONT; if (y === 6) return MAD[3];
      if (x <= cheio) return y === 1 ? JADE_E : y === 2 ? JADE_C : y >= 5 ? JADE_E : JADE;
      return y <= 2 ? MAD[0] : MAD[1];
    });
    for (let x = 2; x < w - 2; x += Math.round((w - 4) / 10)) if (x > cheio) T.set(x, 4, MAD[3]);   // marquinhas de 10 em 10%
    return T;
  });
}
function moeda(foco = false) {   // pino: moeda chinesa (furo quadrado)
  return peca(`moeda${foco ? '_foco' : ''}`, () => {
    const T = tela(13, 14), cx = 6, cy = 6, r = 6;
    for (let y = 0; y < 13; y++) for (let x = 0; x < 13; x++) {
      const dx = x - cx, dy = y - cy, d = Math.hypot(dx, dy); if (d > r + 0.3) continue;
      if (Math.abs(dx) <= 1 && Math.abs(dy) <= 1) { T.set(x, y, CONT); continue; }
      if (Math.abs(dx) <= 2 && Math.abs(dy) <= 2) { T.set(x, y, dx + dy < 0 ? OURO_E : OURO_C); continue; }   // aro do furo
      const luz = -(dx + dy) / (2 * r);
      T.set(x, y, d > r - 0.9 ? (luz > 0 ? OURO_C : OURO_E) : luz > 0.25 ? (foco ? [255, 244, 200] : OURO_C) : luz < -0.3 ? OURO_E : OURO);
    }
    contornar(T); T.ret(2, 13, 10, 13, CONT); return T;
  });
}
// ---------- lista (dropdown) ----------
function lista(w, aberta, foco = false) {
  return peca(`lista_${w}_${aberta ? 'aberta' : 'fechada'}${foco ? '_foco' : ''}`, () => {
    const hh = 16, T = tela(w, hh + 1), bx = w - 15;
    T.ret(1, hh, w - 2, hh, CONT);
    T.ret(0, 0, w - 1, hh - 1, (x, y) => {
      const d = Math.min(x, y, w - 1 - x, hh - 1 - y); if (d === 0 && (x === 0 || x === w - 1) && (y === 0 || y === hh - 1)) return null;
      if (d === 0) return CONT; if (d === 1) return foco ? ((x === w - 2 || y === hh - 2) ? OURO_E : OURO_C) : (x === w - 2 || y === hh - 2) ? MAD[3] : OURO_E;
      if (x === bx) return CONT;
      if (x > bx) return y === 2 ? LACA[3] : y >= hh - 3 ? LACA[0] : dither(x, y, (y - 5) / 6) ? LACA[1] : LACA[2];   // botão da seta
      return y <= 3 ? MAD[0] : MAD[1];
    });
    const ax = bx + 7, ay = 7;   // seta dourada (para baixo; aberta = para cima)
    for (let i = 0; i < 4; i++) for (let x = -3 + i; x <= 3 - i; x++) { const y = aberta ? ay + 2 - i : ay - 1 + i; T.set(ax + x, y + 1, OURO_E); T.set(ax + x, y, OURO_C); }
    return T;
  });
}
function listaItens(w, n, sel) {   // a parte que desce, com o item escolhido em laca
  return peca(`lista_itens_${w}_${n}_${sel}`, () => {
    const lh = 14, hh = n * lh + 6, T = tela(w, hh + 2);
    T.ret(2, hh, w - 1, hh + 1, CONT);
    T.ret(0, 0, w - 1, hh - 1, (x, y) => {
      const d = Math.min(x, y, w - 1 - x, hh - 1 - y); if (d === 0) return CONT; if (d === 1) return OURO_E; if (d === 2) return CONT;
      const i = Math.floor((y - 3) / lh), r = (y - 3) % lh;
      if (i === sel) return r === 0 ? LACA[3] : r === lh - 1 ? LACA[0] : LACA[2];
      return r === lh - 1 ? MAD[0] : i % 2 ? MAD[1] : MAD[2];
    });
    return T;
  });
}
// ---------- aba (só em cima e dos lados; a ativa é mais alta e "cola" no quadro) ----------
function aba(w, ativa) {
  return peca(`aba_${w}_${ativa ? 'ativa' : 'inativa'}`, () => {
    const hh = ativa ? 18 : 15, T = tela(w, hh);
    T.ret(0, 0, w - 1, hh - 1, (x, y) => {
      const d = Math.min(x, y, w - 1 - x); if (y < 2 && (x < 2 - y || x > w - 3 + y)) return null;
      if (d === 0 || (y === 1 && (x === 1 || x === w - 2))) return CONT;
      if (ativa) { if (d === 1) return x === w - 2 ? OURO_E : OURO_C; return y === 2 ? LACA[3] : dither(x, y, (y - 6) / 8) ? LACA[1] : LACA[2]; }
      if (d === 1) return x === w - 2 ? MAD[1] : OURO_E; return y === 2 ? MAD[4] : y >= hh - 2 ? MAD[0] : MAD[3];
    });
    if (!ativa) T.ret(0, hh - 1, w - 1, hh - 1, CONT);
    return T;
  });
}
// ---------- tecla (dica de controle), em 3/4: face de cima clara, frente escura ----------
function tecla(w) {
  return peca(`tecla_${w}`, () => {
    const hh = 13, T = tela(w, hh);
    T.ret(0, 0, w - 1, hh - 1, (x, y) => {
      const d = Math.min(x, y, w - 1 - x, hh - 1 - y); if (d === 0 && (x === 0 || x === w - 1) && (y === 0 || y === hh - 1)) return null;
      if (d === 0) return CONT; if (y >= hh - 4) return y === hh - 4 ? [150, 130, 104] : [176, 156, 126];
      return y === 1 ? [252, 244, 222] : x === 1 ? [246, 236, 210] : [226, 212, 182];
    });
    return T;
  });
}
// ---------- placa do título: laca com moldura, borlas penduradas ----------
function placaTitulo(w, hh, borlas = true) {
  return peca(`placa_${w}x${hh}${borlas ? '' : '_lisa'}`, () => {
    const p = B.lerPNG(path.join(PECAS, path.basename(painel(w, hh, 'laca').arq)));
    const T = tela(w, hh + (borlas ? 22 : 0)); for (let y = 0; y < hh; y++) for (let x = 0; x < w; x++) if (p.p[y * w + x]) T.set(x, y, p.p[y * w + x]);
    if (borlas) for (const bx of [16, w - 17]) {   // borlas: cordão, nó dourado e franja vermelha
      T.ret(bx, hh, bx, hh + 4, LACA[0]); T.ret(bx - 1, hh + 5, bx + 1, hh + 7, (x, y) => x === bx - 1 ? OURO_C : x === bx + 1 ? OURO_E : OURO);
      T.ret(bx - 2, hh + 8, bx + 2, hh + 19, (x, y) => (y > hh + 16 && (x + y) % 2) ? null : x === bx - 2 ? LACA[3] : x === bx + 2 ? LACA[0] : (x + bx) % 2 ? LACA[1] : LACA[2]);
      T.set(bx, hh + 20, LACA[1]);
    }
    contornar(T); return T;
  });
}
// ---------- caldeirão (ding de bronze, três pés, Qi saindo) ----------
function caldeirao() {
  return peca('caldeirao', () => {
    const W = 52, H = 50, T = tela(W, H), cx = 26, cy = 33, rx = 17, ry = 12, boca = 23;
    for (const lx of [16, 26, 36]) T.ret(lx - 2, 40, lx + 1, 47, (x, y) => (y > 44 && (x === lx - 2 || x === lx + 1)) ? null : x === lx - 2 ? BRONZE[3] : x === lx + 1 ? BRONZE[1] : BRONZE[2]);   // pés
    for (let y = boca; y < H; y++) for (let x = 0; x < W; x++) {   // bojo
      const nx = (x - cx) / rx, ny = (y - cy) / ry, r2 = nx * nx + ny * ny; if (r2 > 1) continue;
      const luz = -nx * 0.65 - ny * 0.45 + 0.35 * Math.sqrt(1 - r2);
      T.set(x, y, BRONZE[clamp(Math.floor((luz + 0.55) * 3.2), 0, 4)]);
    }
    for (let x = cx - 13; x <= cx + 13; x++) { T.set(x, 29, (x - cx) % 3 === 0 ? OURO : BRONZE[1]); T.set(x, 30, BRONZE[0]); }   // faixa com tachas
    for (let y = -3; y <= 3; y++) for (let x = -3; x <= 3; x++) {   // taiji no meio
      const d = Math.hypot(x, y); if (d > 3.4) continue;
      const claro = d > 2.6 ? false : (x < 0 ? Math.hypot(x, y + 1.5) > 1.3 || false : Math.hypot(x, y - 1.5) < 1.3) || (y < 0 && x <= 0 && Math.hypot(x, y + 1.5) > 1.3);
      T.set(cx + x, 36 + y, d > 2.6 ? BRONZE[0] : claro ? JADE_C : JADE_E);
    }
    T.ret(cx - 18, boca - 2, cx + 18, boca + 1, (x, y) => y === boca - 2 ? BRONZE[4] : y === boca - 1 ? BRONZE[3] : y === boca ? BRONZE[2] : BRONZE[1]);   // borda
    T.ret(cx - 15, boca - 3, cx + 15, boca - 3, (x) => Math.abs(x - cx) < 9 ? JADE_C : JADE);   // brilho de jade lá dentro
    for (const s of [-1, 1]) {   // alças: argolas em pé sobre a borda, um pouco abertas para fora
      const ax = cx + s * 13, ay = boca - 7;
      for (let y = ay - 5; y <= ay + 4; y++) for (let x = ax - 5; x <= ax + 5; x++) {
        const dx = x - ax - s * (ay + 4 - y) * 0.25, dy = y - ay, r = (dx * dx) / 9 + (dy * dy) / 20;
        if (r > 1 || r < 0.3 || y > ay + 3) continue;
        T.set(x, y, dx < -1 ? BRONZE[4] : dx > 1 ? BRONZE[1] : BRONZE[3]);
      }
    }
    contornar(T, BRONZE[0]);
    for (let i = 0; i < 26; i++) {   // fumaça de Qi em espiral
      const t = i / 25, y = boca - 4 - t * 19, x = cx + Math.sin(t * 7.5) * (3 + t * 6), a = Math.round(230 * (1 - t * 0.7));
      T.set(x, y, JADE_C, a); T.set(x + 1, y, JADE, a * 0.6); if (i % 4 === 0) T.set(x - 2, y + 1, OURO_C, a * 0.7);
    }
    return T;
  });
}

// ---------- fundo pintado: ilhas flutuantes, Ilha Fênix e dragões (desenho em fundo_ilhas.js) ----------
function fundo() { return peca('fundo_menu', () => require('./fundo_ilhas.js')()); }
// Fundo de madeira escura liso para a folha de peças.
function fundoMadeira() {
  return peca('fundo_madeira', () => { const T = tela(480, 270); T.ret(0, 0, 479, 269, (x, y) => { const n = h(Math.floor(x / 9), y, 3); return n < 0.1 ? MAD[0] : n > 0.95 ? MAD[2] : MAD[1]; }); return T; });
}

// =====================================================================================================
// Telas em HTML (coordenadas em pixels do jogo; S = escala na tela de 1920x1080)
// =====================================================================================================
const S = 4;
const sombra = (c, s = 3) => [[-s, 0], [s, 0], [0, -s], [0, s], [-s, -s], [s, -s], [-s, s], [s, s]].map(([a, b]) => `${a}px ${b}px 0 ${c}`).join(',') + `,0 ${s * 2}px 0 rgba(0,0,0,.5)`;
const img = (p, x, y, extra = '') => `<img src="${p.arq}" style="left:${x * S}px;top:${y * S}px;width:${p.w * S}px;height:${p.h * S}px;${extra}">`;
function txt(x, y, w, hh, texto, o = {}) {
  const tam = o.tam || 30, cor = o.cor || 'rgb(240,228,200)', al = o.al || 'center', fam = o.fam || 'T';
  return `<div class="t" style="left:${x * S}px;top:${y * S}px;width:${w * S}px;height:${hh * S}px;justify-content:${al === 'left' ? 'flex-start' : al === 'right' ? 'flex-end' : 'center'};font-family:${fam};font-size:${tam}px;color:${cor};text-shadow:${sombra(o.contorno || '#180a08', o.s || 3)};${o.extra || ''}">${texto}</div>`;
}
const OUROTXT = 'rgb(255,226,140)', CREMETXT = 'rgb(240,228,200)', APAGADO = 'rgb(150,132,112)';
function btn(x, y, w, hh, texto, estado = 'normal') {
  const b = botao(w, hh, estado), d = estado === 'apertado' ? 1 : 0;
  return img(b, x, y) + txt(x, y + d - 1, w, hh, texto, { cor: estado === 'foco' ? OUROTXT : estado === 'desligado' ? APAGADO : CREMETXT, tam: hh >= 18 ? 34 : 28 }) +
    (estado === 'foco' ? img(seta(), x - 11, y + Math.floor(hh / 2) - 5) : '');
}
function pagina(nome, corpo, fundoCss = '') {
  const fonte = '../../../Assets/Fonts/';
  const html = `<!DOCTYPE html><html><head><meta charset="utf-8"><style>
@font-face{font-family:T;src:url('${fonte}Teachers-Bold.ttf')} @font-face{font-family:TX;src:url('${fonte}Teachers-ExtraBold.ttf')} @font-face{font-family:TM;src:url('${fonte}Teachers-SemiBold.ttf')}
html,body{margin:0;background:#000} .tela{position:relative;width:1920px;height:1080px;overflow:hidden;${fundoCss}}
img{position:absolute;image-rendering:pixelated} .t{position:absolute;display:flex;align-items:center;white-space:nowrap;letter-spacing:1px}
.escuro{position:absolute;inset:0;background:rgba(10,4,8,.55)}</style></head><body><div class="tela">${corpo}</div></body></html>`;
  const arq = path.join(HTML, nome + '.html'); fs.writeFileSync(arq, html); return arq;
}

// ---------- 1. Tela inicial ----------
function telaInicial() {
  let c = img(fundo(), 0, 0);
  const PL = placaTitulo(220, 38);
  c += img(PL, 12, 52) + img(caldeirao(), 96, 6);
  c += txt(12, 52, 220, 38, 'Grandmaster Alchemist', { fam: 'TX', tam: 66, cor: OUROTXT, contorno: '#3a0c08', s: 4 });
  c += img(painel(132, 124), 56, 104);
  const itens = [['Continuar', 'foco'], ['Novo Jogo', 'normal'], ['Opções', 'normal'], ['Créditos', 'normal'], ['Sair', 'normal']];
  itens.forEach(([t, e], i) => { c += btn(72, 116 + i * 21, 100, 18, t, e); });
  c += txt(10, 252, 200, 12, 'v0.9 · Acesso Antecipado', { al: 'left', tam: 24, cor: 'rgb(214,196,170)', s: 2 });
  c += img(tecla(14), 330, 252) + txt(330, 252, 14, 12, 'E', { tam: 24, cor: '#3a2418', contorno: 'transparent', s: 0, extra: 'text-shadow:none' }) + txt(347, 252, 60, 13, 'Confirmar', { tam: 24, al: 'left', s: 2 });
  c += img(tecla(20), 400, 252) + txt(400, 252, 20, 12, 'Esc', { tam: 22, cor: '#3a2418', s: 0, extra: 'text-shadow:none' }) + txt(423, 252, 50, 13, 'Voltar', { tam: 24, al: 'left', s: 2 });
  return pagina('1_tela_inicial', c);
}
// ---------- moldura comum das Opções ----------
function moldOpcoes(abaAtiva) {
  let c = img(fundo(), 0, 0) + '<div class="escuro"></div>';
  c += img(painel(368, 226), 56, 26);
  const abas = ['Áudio', 'Vídeo', 'Controles', 'Idioma'];
  abas.forEach((a, i) => { const at = i === abaAtiva, x = 78 + i * 82, y = at ? 52 : 55; c += img(aba(78, at), x, y) + txt(x, y + 1, 78, at ? 16 : 14, a, { tam: 30, cor: at ? OUROTXT : 'rgb(200,180,150)' }); });
  c += img(quadro(324, 142), 78, 69);
  abas.forEach((a, i) => { if (i === abaAtiva) c += `<div style="position:absolute;left:${(80 + i * 82) * S}px;top:${69 * S}px;width:${74 * S}px;height:${2 * S}px;background:rgb(166,40,34)"></div>`; });
  const PL = placaTitulo(124, 24, false);
  c += img(PL, 178, 12) + txt(178, 12, 124, 24, 'Opções', { fam: 'TX', tam: 46, cor: OUROTXT, contorno: '#3a0c08', s: 3 });
  c += btn(250, 222, 70, 16, 'Padrão') + btn(330, 222, 70, 16, 'Voltar');
  return c;
}
function linhaRotulo(y, texto, foco) { return (foco ? img(seta(), 84, y + 1) : '') + txt(96, y, 120, 13, texto, { al: 'left', tam: 30, cor: foco ? OUROTXT : CREMETXT }); }
// ---------- 2. Opções - Áudio ----------
function telaAudio() {
  let c = moldOpcoes(0);
  [['Volume geral', 0.8, false], ['Música', 0.6, true], ['Ambiente', 0.7, false]].forEach(([t, v, f], i) => {
    const y = 86 + i * 26, bw = 140, bx = 210;
    c += linhaRotulo(y, t, f) + img(barra(bw, v), bx, y + 3) + img(moeda(f), bx + 2 + Math.round((bw - 4) * v) - 6, y + 0);
    c += txt(356, y, 36, 13, Math.round(v * 100) + '%', { tam: 30, al: 'right', cor: f ? OUROTXT : CREMETXT });
  });
  c += linhaRotulo(170, 'Sem som com a janela minimizada', false) + img(caixa(true), 372, 170);
  return pagina('2_opcoes_audio', c);
}
// ---------- 3. Opções - Vídeo (lista de resolução aberta) ----------
function telaVideo() {
  let c = moldOpcoes(1);
  c += linhaRotulo(84, 'Tela cheia', true) + img(caixa(true, true), 372, 84);
  c += linhaRotulo(108, 'Resolução', false) + img(lista(150, true), 236, 106) + txt(240, 106, 128, 16, '1920 × 1080', { tam: 28, al: 'left' });
  c += linhaRotulo(132, 'Qualidade', false) + img(lista(150, false), 236, 130) + txt(240, 130, 128, 16, 'Alta', { tam: 28, al: 'left' });
  c += linhaRotulo(156, 'Sincronia vertical (VSync)', false) + img(caixa(false), 372, 156);
  const L = listaItens(150, 4, 2); c += img(L, 236, 122);
  ['1280 × 720', '1600 × 900', '1920 × 1080', '2560 × 1440'].forEach((r, i) => { c += txt(244, 125 + i * 14, 130, 14, r, { tam: 26, al: 'left', cor: i === 2 ? OUROTXT : CREMETXT }); });
  return pagina('3_opcoes_video', c);
}
// ---------- 4. Diálogo de confirmação ----------
function telaDialogo() {
  let c = img(fundo(), 0, 0) + '<div class="escuro"></div>';
  c += img(painel(236, 104), 122, 84);
  c += txt(122, 98, 236, 16, 'Começar um novo jogo?', { fam: 'TX', tam: 40, cor: OUROTXT, s: 3 });
  c += `<div style="position:absolute;left:${150 * S}px;top:${116 * S}px;width:${180 * S}px;height:${S}px;background:rgb(130,92,34)"></div>`;
  c += txt(122, 122, 236, 13, 'O jogo salvo será apagado', { tam: 30 }) + txt(122, 135, 236, 13, 'e você começará do primeiro dia.', { tam: 30 });
  c += btn(150, 160, 80, 16, 'Novo jogo', 'foco') + btn(250, 160, 80, 16, 'Cancelar');
  return pagina('4_dialogo', c);
}
// ---------- 5. Pausa (por cima do jogo) ----------
function telaPausa() {
  let c = `<img src="../../../Prints/fig_interface.png" style="left:0;top:0;width:1920px;height:1080px;image-rendering:auto">` + '<div class="escuro"></div>';
  c += img(painel(140, 132), 170, 72);
  const PL = placaTitulo(104, 24, false); c += img(PL, 188, 58) + txt(188, 58, 104, 24, 'Pausa', { fam: 'TX', tam: 46, cor: OUROTXT, contorno: '#3a0c08', s: 3 });
  [['Continuar', 'foco'], ['Opções', 'normal'], ['Tela Inicial', 'normal'], ['Sair do Jogo', 'normal']].forEach(([t, e], i) => { c += btn(190, 96 + i * 24, 100, 18, t, e); });
  c += txt(170, 208, 140, 12, 'O jogo é salvo ao sair', { tam: 24, cor: 'rgb(214,196,170)', s: 2 });
  return pagina('5_pausa', c);
}
// ---------- 6. Folha de peças ----------
function telaPecas() {
  let c = img(fundoMadeira(), 0, 0);
  const rot = (x, y, w, t) => txt(x, y, w, 10, t, { tam: 22, cor: 'rgb(214,196,170)', s: 2 });
  c += txt(0, 6, 480, 16, 'Peças do menu novo (pixel art 1:1, ampliadas 4x)', { fam: 'TX', tam: 40, cor: OUROTXT });
  [['normal', 'Normal'], ['foco', 'Em foco'], ['apertado', 'Apertado'], ['desligado', 'Desligado']].forEach(([e, t], i) => { c += btn(22 + i * 112, 32, 96, 18, 'Botão', e) + rot(22 + i * 112, 54, 96, t); });
  c += img(caixa(false), 30, 74) + img(caixa(true), 52, 74) + img(caixa(true, true), 74, 74) + rot(14, 90, 90, 'Caixa de seleção');
  c += img(barra(120, 0.65), 120, 77) + img(moeda(), 120 + 2 + Math.round(116 * 0.65) - 6, 74) + rot(120, 90, 120, 'Barra + pino de moeda');
  c += img(lista(120, false), 262, 72) + txt(266, 72, 96, 16, 'Alta', { tam: 26, al: 'left' }) + rot(262, 90, 120, 'Lista fechada');
  c += img(aba(70, true), 398, 72) + rot(390, 90, 86, 'Aba ativa');
  c += img(aba(70, false), 22, 106) + txt(22, 106, 70, 14, 'Vídeo', { tam: 28, cor: 'rgb(200,180,150)' }) + rot(22, 122, 70, 'Aba inativa');
  c += img(lista(120, true), 110, 104) + txt(114, 104, 96, 16, 'Alta', { tam: 26, al: 'left' }) + img(listaItens(120, 3, 1), 110, 120);
  ['Baixa', 'Média', 'Alta'].forEach((t, i) => { c += txt(118, 123 + i * 14, 96, 14, t, { tam: 26, al: 'left', cor: i === 1 ? OUROTXT : CREMETXT }); });
  c += rot(110, 170, 120, 'Lista aberta');
  c += img(seta(), 250, 108) + rot(236, 122, 40, 'Foco');
  c += img(tecla(14), 290, 107) + txt(290, 107, 14, 12, 'E', { tam: 24, cor: '#3a2418', extra: 'text-shadow:none' }) + img(tecla(22), 308, 107) + txt(308, 107, 22, 12, 'Esc', { tam: 22, cor: '#3a2418', extra: 'text-shadow:none' }) + rot(284, 122, 56, 'Teclas');
  c += img(caldeirao(), 360, 98) + rot(350, 150, 72, 'Caldeirão');
  c += img(painel(96, 64), 22, 186) + rot(22, 252, 96, 'Painel');
  c += img(quadro(80, 50), 132, 190) + rot(132, 252, 80, 'Quadro');
  c += img(placaTitulo(150, 28), 236, 186) + txt(236, 186, 150, 28, 'Placa', { fam: 'TX', tam: 46, cor: OUROTXT, contorno: '#3a0c08', s: 3 }) + rot(236, 240, 150, 'Placa de título');
  return pagina('6_pecas', c);
}

// Usado por outro gerador (Docs/Minijogos): só empresta as funções de desenho, sem montar as telas do menu.
if (require.main !== module) {
  module.exports = { tela, contornar, peca, painel, quadro, botao, seta, tecla, placaTitulo, barra, h, dither, clamp, mist, mancha, CONT, OURO, OURO_C, OURO_E, LACA, MAD, JADE, JADE_C, JADE_E, CREME, CINZA, BRONZE, PECAS, RAIZ, B };
  return;
}

// =====================================================================================================
// --assets: grava as peças do menu do jogo em Assets/Resources/MenuNovo (lidas pelo MenuNovo.cs; a importação
// — Sprite, Point, sem compressão — é feita pelo Editor/ImportarMenuNovo.cs). Cada peça tem o tamanho exato
// em que aparece na tela (1 pixel da peça = 4 unidades do Canvas de 1920x1080).
if (process.argv.includes('--assets')) {
  const DEST = path.join(RAIZ, 'Assets/Resources/MenuNovo'); fs.mkdirSync(DEST, { recursive: true });
  const copiar = (p, nome) => fs.copyFileSync(path.join(PECAS, path.basename(p.arq)), path.join(DEST, nome + '.png'));
  copiar(fundo(), 'Fundo');
  copiar(placaTitulo(220, 38), 'PlacaTitulo'); copiar(placaTitulo(124, 24, false), 'PlacaOpcoes'); copiar(placaTitulo(104, 24, false), 'PlacaPausa');
  copiar(caldeirao(), 'Caldeirao');
  copiar(painel(132, 124), 'PainelPrincipal'); copiar(painel(368, 226), 'PainelOpcoes'); copiar(painel(236, 104), 'PainelDialogo'); copiar(painel(140, 132), 'PainelPausa');
  copiar(quadro(324, 142), 'Quadro');
  for (const e of ['normal', 'foco', 'apertado', 'desligado']) copiar(botao(100, 18, e), 'Botao100_' + e);
  for (const e of ['normal', 'foco', 'apertado']) { copiar(botao(70, 16, e), 'Botao70_' + e); copiar(botao(80, 16, e), 'Botao80_' + e); }
  copiar(seta(), 'Seta');
  copiar(caixa(false), 'CaixaDesligada'); copiar(caixa(true), 'CaixaLigada'); copiar(caixa(false, true), 'CaixaDesligadaFoco'); copiar(caixa(true, true), 'CaixaLigadaFoco');
  copiar(barra(140, 0), 'BarraVazia'); copiar(barra(140, 1), 'BarraCheia');
  copiar(moeda(false), 'Moeda'); copiar(moeda(true), 'MoedaFoco');
  copiar(lista(150, false), 'Lista'); copiar(lista(150, false, true), 'ListaFoco'); copiar(lista(150, true), 'ListaAberta');
  copiar(aba(78, true), 'AbaAtiva'); copiar(aba(78, false), 'AbaInativa');
  copiar(tecla(14), 'Tecla14'); copiar(tecla(20), 'Tecla20');
  console.log('peças gravadas em', path.relative(RAIZ, DEST));
}

// =====================================================================================================
const paginas = [telaInicial(), telaAudio(), telaVideo(), telaDialogo(), telaPausa(), telaPecas()];
const EDGE = ['C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe', 'C:/Program Files/Microsoft/Edge/Application/msedge.exe'].find(fs.existsSync);
if (!EDGE) { console.log('Edge não encontrado: abra os HTML de Docs/Menu/html no navegador.'); process.exit(0); }
const perfil = path.join(require('os').tmpdir(), 'menu_novo_edge');
for (const arq of paginas) {
  const saida = path.join(PREV, path.basename(arq, '.html') + '.png');
  execFileSync(EDGE, ['--headless=new', '--disable-gpu', '--hide-scrollbars', '--allow-file-access-from-files', `--user-data-dir=${perfil}`, '--virtual-time-budget=4000',
    '--window-size=1920,1080', `--screenshot=${saida}`, 'file:///' + arq.replace(/\\/g, '/')], { stdio: 'ignore' });
  console.log('ok', path.relative(RAIZ, saida));
}

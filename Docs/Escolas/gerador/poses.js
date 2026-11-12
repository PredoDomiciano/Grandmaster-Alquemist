// Poses da jogadora para as prévias das escolas. Parte dos quadros que já existem
// (Assets/Sprites/MCFem) e cria as poses novas mexendo nos pixels:
//  - de pé (andar para a direita, quadro 0);
//  - golpes da espada (os 6 quadros do ataque para a direita);
//  - soco / palma / lançar: o quadro do ataque com o braço esticado, sem a espada;
//  - chute: a perna da frente esticada na horizontal;
//  - cajado: o cajado na mão (de pé e apontando).
// Todas olham para a direita, com os pés na última linha e o corpo no meio.
const path = require('path');
const B = require('./base.js');
const MC = path.join(__dirname, '..', '..', '..', 'Assets', 'Sprites', 'MCFem');

function recorte(im, x0, y0, w, h) {
  const s = { w, h, p: new Array(w * h).fill(null) };
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) {
    const xx = x0 + x, yy = y0 + y;
    if (xx >= 0 && yy >= 0 && xx < im.w && yy < im.h) s.p[y * w + x] = im.p[yy * im.w + xx];
  }
  return s;
}
// Corta o quadro em volta do corpo: os pés viram a última linha e o meio dos pés vira o meio.
// Lâmina e rastro (claros ou cinza-azulados) não contam como corpo.
function ehCorpo(c) {
  if (!c) return false;
  const claro = c[0] + c[1] + c[2] > 420, cinzaAzul = Math.abs(c[0] - c[1]) < 30 && c[2] > c[0] + 25 && c[0] > 120;
  return !claro && !cinzaAzul;
}
function centrar(im, largura = 64) {
  let fundo = -1;
  for (let y = im.h - 1; y >= 0 && fundo < 0; y--) for (let x = 0; x < im.w; x++) if (ehCorpo(im.p[y * im.w + x])) { fundo = y; break; }
  let soma = 0, n = 0;
  for (let y = fundo - 6; y <= fundo; y++) for (let x = 0; x < im.w; x++) if (ehCorpo(im.p[y * im.w + x])) { soma += x; n++; }
  const cx = Math.round(soma / n);
  let topo = 0; for (let y = 0; y <= fundo; y++) { let tem = false; for (let x = 0; x < im.w; x++) if (im.p[y * im.w + x]) tem = true; if (tem) { topo = y; break; } }
  topo = Math.max(0, topo - 2);
  // Guarda até onde vai o desenho (a lâmina pode passar dos pés); .pe = linha dos pés.
  let fim = fundo;
  for (let y = im.h - 1; y > fundo; y--) { let tem = false; for (let x = cx - largura / 2; x < cx + largura / 2; x++) if (x >= 0 && x < im.w && im.p[y * im.w + x]) tem = true; if (tem) { fim = y; break; } }
  const s = recorte(im, cx - largura / 2, topo, largura, fim - topo + 1);
  s.pe = fundo - topo;
  return s;
}
function quadro(folha, i, lado, alt) { return recorte(folha, i * lado, 0, lado, alt); }
const copia = s => ({ w: s.w, h: s.h, p: s.p.slice(), pe: s.pe ?? s.h - 1 });
const px = (s, x, y) => (x >= 0 && y >= 0 && x < s.w && y < s.h) ? s.p[y * s.w + x] : null;
const pinta = (s, x, y, c) => { if (x >= 0 && y >= 0 && x < s.w && y < s.h) s.p[y * s.w + x] = c ? [...c.slice(0, 3), 255] : null; };

const andar = B.lerPNG(path.join(MC, 'Walking', 'MCF walking Right.png'));
const ataque = B.lerPNG(path.join(MC, 'Attack', 'MCF attack right.png'));

const DE_PE = centrar(quadro(andar, 0, 20, 36), 40);
const ESPADA = [0, 1, 2, 3, 4, 5].map(i => centrar(quadro(ataque, i, 96, 96), 64));

// Cores da roupa dela (do quadro de andar).
const COR = {
  contorno: [14, 7, 27], cabelo: [44, 42, 70], manto: [45, 64, 121], mantoClaro: [33, 111, 155],
  pele: [254, 235, 216], peleSombra: [217, 158, 134], peleMeio: [239, 199, 174],
  bota: [63, 26, 11], botaClara: [173, 121, 92], calca: [80, 39, 39],
};

// Tira a espada e o rastro: tudo que for claro/acinzentado à direita da mão.
function semEspada(s, xCorte) {
  const r = copia(s);
  for (let y = 0; y < r.h; y++) for (let x = xCorte; x < r.w; x++) {
    const c = r.p[y * r.w + x]; if (!c) continue;
    const claro = c[0] + c[1] + c[2] > 380, cinzaAzul = Math.abs(c[0] - c[1]) < 40 && c[2] > c[0];
    const pele = c[0] > 200 && c[1] > 140 && c[2] > 110 && c[0] > c[2] + 20;
    if ((claro || cinzaAzul) && !pele) r.p[y * r.w + x] = null;
  }
  // Cabo dourado e borla vermelha da espada (abaixo da faixa da cabeça).
  for (let y = 15; y < r.h; y++) for (let x = xCorte + 2; x < r.w; x++) {
    const c = r.p[y * r.w + x]; if (!c) continue;
    const ouro = c[0] > 150 && c[1] > 90 && c[1] < 170 && c[2] < 60, borla = c[0] > 150 && c[1] < 60 && c[2] < 80;
    if (ouro || borla) r.p[y * r.w + x] = null;
  }
  // Pixels soltos que sobraram da lâmina.
  for (let y = 0; y < r.h; y++) for (let x = xCorte; x < r.w; x++) {
    if (!r.p[y * r.w + x]) continue;
    let viz = 0; for (const [a, b] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) if (px(r, x + a, y + b)) viz++;
    if (viz === 0) r.p[y * r.w + x] = null;
  }
  return r;
}
// Ponta do braço esticado: o pixel de pele mais à direita.
function mao(s) {
  let mx = -1, my = -1;
  for (let y = 0; y < s.h; y++) for (let x = 0; x < s.w; x++) {
    const c = s.p[y * s.w + x]; if (!c) continue;
    const pele = c[0] > 200 && c[1] > 140 && c[2] > 110 && c[0] > c[2] + 20;
    if (pele && x > mx) { mx = x; my = y; }
  }
  return [mx, my];
}
// Manga esticada até x1 (o braço do quadro original é curto).
function manga(s, x0, x1, y) {
  for (let x = x0; x <= x1; x++) {
    pinta(s, x, y - 2, COR.contorno); pinta(s, x, y - 1, COR.mantoClaro); pinta(s, x, y, COR.manto); pinta(s, x, y + 1, COR.manto); pinta(s, x, y + 2, COR.contorno);
  }
}
// Punho fechado (4x4 com contorno e sombra, para não parecer um quadrado branco).
function punho(s, x, y) {
  for (let a = -1; a <= 4; a++) for (let b = -3; b <= 2; b++) pinta(s, x + a, y + b, COR.contorno);
  for (let a = 0; a <= 3; a++) for (let b = -2; b <= 1; b++) pinta(s, x + a, y + b, COR.peleMeio);
  for (let a = 0; a <= 2; a++) pinta(s, x + a, y - 2, COR.pele);
  pinta(s, x, y - 1, COR.pele); pinta(s, x + 3, y + 1, COR.peleSombra); pinta(s, x + 2, y + 1, COR.peleSombra); pinta(s, x + 3, y, COR.peleSombra);
  pinta(s, x + 2, y - 1, COR.peleSombra); // vão entre os dedos
}
// Palma aberta (mais alta que o punho, dedos para cima).
function palma(s, x, y) {
  for (let a = -1; a <= 3; a++) for (let b = -5; b <= 2; b++) pinta(s, x + a, y + b, COR.contorno);
  for (let a = 0; a <= 2; a++) for (let b = -4; b <= 1; b++) pinta(s, x + a, y + b, COR.peleMeio);
  for (let b = -4; b <= 0; b++) pinta(s, x, y + b, COR.pele);
  pinta(s, x + 2, y + 1, COR.peleSombra); pinta(s, x + 2, y, COR.peleSombra); pinta(s, x + 1, y - 4, COR.pele);
}

const BRACO = semEspada(ESPADA[2], 34);
const [MX, MY] = mao(BRACO);
const PONTA = MX + 4;   // onde fica a mão depois de esticar a manga
const SOCO = copia(BRACO); manga(SOCO, MX - 2, PONTA - 1, MY); punho(SOCO, PONTA, MY);
const PALMA = copia(BRACO); manga(PALMA, MX - 2, PONTA - 1, MY); palma(PALMA, PONTA, MY);
const LANCAR = copia(BRACO); manga(LANCAR, MX - 2, PONTA - 1, MY); punho(LANCAR, PONTA, MY);

// Chute: apaga as pernas do quadro de pé e desenha a de trás firme e a da frente esticada.
function chute(alto) {
  const base = centrar(quadro(andar, 0, 20, 36), 40);
  const s = { w: 40, h: base.h, p: base.p.slice(), pe: base.h - 1 };
  const pe = s.h - 1, cintura = pe - 8;
  for (let y = cintura + 1; y <= pe; y++) for (let x = 0; x < s.w; x++) s.p[y * s.w + x] = null;
  const cx = 19;
  // Perna de apoio (um pouco para trás).
  for (let y = cintura + 1; y <= pe - 2; y++) { pinta(s, cx - 3, y, COR.contorno); pinta(s, cx - 2, y, COR.calca); pinta(s, cx - 1, y, COR.calca); pinta(s, cx, y, COR.contorno); }
  for (let x = cx - 4; x <= cx + 1; x++) { pinta(s, x, pe - 1, COR.bota); pinta(s, x, pe, COR.contorno); }
  pinta(s, cx - 3, pe - 1, COR.botaClara);
  // Perna do chute: sai da cintura para a frente (alto = na altura do peito).
  const yk = alto ? cintura - 4 : cintura + 2;
  for (let x = cx; x <= cx + 10; x++) {
    const t = (x - cx) / 10, y = Math.round(cintura + 1 + (yk - cintura - 1) * t);
    pinta(s, x, y - 1, COR.contorno); pinta(s, x, y, COR.calca); pinta(s, x, y + 1, COR.calca); pinta(s, x, y + 2, COR.contorno);
  }
  for (let a = 0; a <= 3; a++) for (let b = -1; b <= 2; b++) pinta(s, cx + 11 + a, yk + b, b === -1 || b === 2 || a === 3 ? COR.contorno : COR.bota);
  pinta(s, cx + 12, yk, COR.botaClara);
  return s;
}
const CHUTE = chute(false), CHUTE_ALTO = chute(true);

// Cajado de madeira com a joia no topo, na mão (de pé) e apontando (lançar).
const MADEIRA = [120, 78, 40], MADEIRA_ESC = [70, 42, 20];
function cajadoEmPe(cor) {
  const s = copia(DE_PE); const x = 27, topo = 2, pe = s.h - 2;
  for (let y = topo + 4; y <= pe; y++) { pinta(s, x - 1, y, MADEIRA_ESC); pinta(s, x, y, MADEIRA); pinta(s, x + 1, y, MADEIRA_ESC); }
  joia(s, x, topo + 2, cor);
  // Mão segurando.
  for (const [a, b] of [[-1, 0], [0, 0], [1, 0], [-1, 1], [0, 1], [1, 1]]) pinta(s, x + a, Math.round(s.h * .55) + b, COR.pele);
  return s;
}
function cajadoApontando(cor) {
  const s = copia(LANCAR); const y = MY;
  for (let x = PONTA - 8; x <= PONTA + 12; x++) { pinta(s, x, y - 1, MADEIRA_ESC); pinta(s, x, y, MADEIRA); pinta(s, x, y + 1, MADEIRA_ESC); }
  punho(s, PONTA, y);
  joia(s, PONTA + 14, y, cor);
  return s;
}
function joia(s, x, y, cor) {
  const esc = cor.map(v => Math.round(v * .5));
  for (let a = -2; a <= 2; a++) for (let b = -2; b <= 2; b++) if (Math.abs(a) + Math.abs(b) <= 3) pinta(s, x + a, y + b, esc);
  for (let a = -1; a <= 1; a++) for (let b = -1; b <= 1; b++) pinta(s, x + a, y + b, cor);
  pinta(s, x - 1, y - 1, [255, 255, 255]);
}

module.exports = { DE_PE, ESPADA, BRACO, SOCO, PALMA, LANCAR, CHUTE, CHUTE_ALTO, cajadoEmPe, cajadoApontando, MAO: [PONTA + 2, MY], COR, copia, pinta };

// Rodando direto: grava uma folha ampliada para conferir as poses.
if (require.main === module) {
  const lista = [DE_PE, ...ESPADA, BRACO, SOCO, PALMA, CHUTE, CHUTE_ALTO, cajadoEmPe([255, 120, 60]), cajadoApontando([120, 200, 255])];
  const k = 6, W = lista.reduce((a, s) => a + s.w * k + 6, 0), H = 52 * k;
  const F = { w: W, h: H, p: new Array(W * H).fill([88, 110, 80, 255]) };
  let ox = 0;
  for (const s of lista) {
    for (let y = 0; y < s.h; y++) for (let x = 0; x < s.w; x++) { const c = s.p[y * s.w + x]; if (!c) continue;
      const yy = H - 4 - 40 * k + (y - s.pe + 30) * k;
      for (let a = 0; a < k; a++) for (let b = 0; b < k; b++) { const i = (yy + b) * W + ox + x * k + a; if (yy + b >= 0 && yy + b < H) F.p[i] = c; } }
    ox += s.w * k + 6;
  }
  B.gravar(process.argv[2], F); console.log('mao', MX, MY, 'ok');
}

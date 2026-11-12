// Prévia da cor da arma por reino interno: espada, punhos e cajado.
// Cada grande reino (Houtian, Xiantian, Divino) tem a sua cor; dentro dele, cada reino interno
// tem um tom próprio e o último reino do grande reino tem a cor mais forte.
// Por enquanto só o Houtian (reinos 1 a 5, azul). Saída: Docs/Escolas/previas/quadros/armas.png
const path = require('path');
const B = require('./base.js');
const P = require('./poses.js');
const { cena, por, brilho, anel, mix } = B;

B.CHAO.caverna = [[70, 64, 60], [82, 76, 70], [58, 52, 48]];

const FASES = [
  { nome: 'reino 1', c: [185, 205, 225], k: .22 },   // Condensação de Qi: aço quase sem cor
  { nome: 'reino 2', c: [150, 195, 240], k: .40 },   // Condensação de Sangue: azul claro
  { nome: 'reino 3', c: [110, 180, 255], k: .58 },   // Transformação de Tendões: azul
  { nome: 'reino 4', c: [70, 155, 255], k: .76 },    // Forjamento de Ossos: azul forte
  { nome: 'reino 5', c: [40, 130, 255], k: .95 },    // Abertura de Meridianos: o azul mais forte
];

// Pixels da arma = o que muda entre a pose com arma e a pose sem arma.
function pixelsArma(com, sem) {
  const r = [];
  for (let y = 0; y < com.h; y++) for (let x = 0; x < com.w; x++) {
    const a = com.p[y * com.w + x], b = (x < sem.w && y < sem.h) ? sem.p[y * sem.w + x] : null;
    if (a && (!b || a[0] !== b[0] || a[1] !== b[1] || a[2] !== b[2])) r.push([x, y]);
  }
  return r;
}
// Tinge só a arma: mistura a cor da fase e clareia o fio.
function tingir(pose, pix, c, k) {
  const s = P.copia(pose);
  for (const [x, y] of pix) {
    const o = s.p[y * s.w + x], lum = (o[0] + o[1] + o[2]) / 765;
    const escuro = lum < .2;                      // contorno fica escuro, só puxa a cor
    const kk = escuro ? k * .45 : k;
    s.p[y * s.w + x] = [o[0] + (c[0] * (.55 + lum * .6) - o[0]) * kk, o[1] + (c[1] * (.55 + lum * .6) - o[1]) * kk, o[2] + (c[2] * (.55 + lum * .6) - o[2]) * kk, 255].map(v => Math.max(0, Math.min(255, Math.round(v))));
  }
  return s;
}
function centro(pix) { let x = 0, y = 0; for (const p of pix) { x += p[0]; y += p[1]; } return [x / pix.length, y / pix.length]; }

const ARMAS = [
  { nome: 'Espada', pose: P.ESPADA[2], pix: pixelsArma(P.ESPADA[2], P.BRACO) },
  { nome: 'Punhos', pose: P.SOCO, pix: pixelsArma(P.SOCO, P.BRACO) },
  { nome: 'Cajado', pose: null, pix: null },
];

const W = 60, H = 62, GAP = 2;
const F = { w: FASES.length * (W + GAP) - GAP, h: ARMAS.length * (H + GAP) - GAP, p: null };
F.p = new Array(F.w * F.h).fill([20, 17, 16, 255]);
ARMAS.forEach((arma, li) => FASES.forEach((fase, ci) => {
  const f = cena(W, H, 'caverna'), g = H - 6;
  let pose, pix;
  if (arma.nome === 'Cajado') { pose = P.cajadoEmPe(fase.c); pix = pixelsArma(pose, P.DE_PE); }
  else { pose = arma.pose; pix = arma.pix; }
  const s = tingir(pose, pix, fase.c, fase.k);
  const ox = Math.round(W / 2 - 4), oy = g + (s.h - 1 - (s.pe ?? s.h - 1));
  // posição da arma no quadro (por() desenha com o meio da pose em ox e a base em oy)
  const [ax, ay] = centro(pix), wx = ox - s.w / 2 + ax, wy = oy - s.h + 1 + ay;
  brilho(f, wx, wy, 6 + fase.k * 10, fase.c, .25 + fase.k * .45);
  por(f, s, ox, oy);
  // faíscas de Qi em volta da arma, mais a cada fase
  const n = 2 + ci * 2;
  for (let i = 0; i < n; i++) { const a = i / n * Math.PI * 2 + li, r = 5 + (B.hash(i, ci + li * 9) % 7); mix(f, wx + Math.cos(a) * r, wy + Math.sin(a) * r * .8, i % 2 ? [255, 255, 255] : fase.c, .9); }
  if (ci === FASES.length - 1) { anel(f, wx, wy, 9, .7, [120, 200, 255], .7); brilho(f, wx, wy, 8, [200, 235, 255], .35); }
  for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) F.p[(li * (H + GAP) + y) * F.w + ci * (W + GAP) + x] = f.p[y * W + x];
}));
B.gravar(path.join(__dirname, '..', 'previas', 'quadros', 'armas.png'), F);
console.log('armas', F.w, F.h, ARMAS.map(a => a.pix ? a.pix.length : '-').join(' '));

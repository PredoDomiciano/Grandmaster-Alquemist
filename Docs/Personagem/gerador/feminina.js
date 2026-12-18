// Personagem feminina de cabelo prateado (discípula de seita), no molde da jogadora:
// 20x36 px por vista (frente, costas, lado). Uma letra = um pixel; cores na tabela NOVA.
// Só gera a prévia Prints/previa_feminina.png (10x, com a jogadora ao lado); não grava em Assets.
// Rodar na raiz do projeto: node Docs/Personagem/gerador/feminina.js
const fs = require('fs');
const zlib = require('zlib');

// ---------- Paleta da personagem nova ----------
const NOVA = {
  A: [58, 60, 88], B: [140, 148, 180], C: [200, 206, 224], D: [240, 243, 250],   // cabelo prateado
  R: [206, 48, 48], r: [136, 26, 34],                                             // fita vermelha
  j: [239, 199, 174], k: [254, 235, 216], l: [193, 118, 87], t: [232, 170, 150],  // pele
  i: [80, 39, 39], m: [63, 26, 11],                                               // contorno da pele / cílios
  G: [40, 124, 96], g: [120, 214, 166],                                           // olhos de jade
  O: [70, 14, 24], X: [122, 24, 36], Y: [176, 40, 48], Z: [220, 84, 70],          // manto carmesim
  u: [232, 190, 92], U: [160, 116, 40],                                           // friso dourado
  p: [250, 248, 240], q: [228, 222, 210], w: [180, 168, 160],                     // túnica clara
  n: [44, 36, 56], v: [96, 80, 110], e: [104, 196, 156],                          // cinto, sapatos, jade
};

const FRENTE = [
  '...........AAAA.....',
  '..........ADDCBA....',
  '..........ADCCBA....',
  '.....AAAAArRRrBA....',
  '....ADDDDDrCCrBA....',
  '...ADDDDCCCCCCCBA...',
  '...ADCCDDDDDCCCBA...',
  '..ADDCCCCCCCCCCCBA..',
  '..ADCCCCCCCCCCCCBA..',
  '..ADCCCCCCCCCCCCBA..',
  '..ADCCBCCCCCCBCCBA..',
  '..ADCCBCCjjCCBCCBA..',
  '..ADCjmmkkkkmmjCBA..',
  '..ADCmjGkkkkGjmCBA..',
  '..ADCjtgkjjkgtjCBA..',
  '..ADCijkkkkkkjiCBA..',
  '..ADCA.OwttwO.ACBA..',
  '..ACAOYYuttuYXOACA..',
  '..ABOZYYuqquYYXOBA..',
  '...AOZYYuqquYYXOA...',
  '....OZYYYuuYYYXO....',
  '....OZYYYYYYYYXO....',
  '...OZYOYYYYYYOYXO...',
  '...OYYXOneenOYXXO...',
  '...OuuuOYYYYOuuUO...',
  '...lkjOZYYYYXOjkl...',
  '...lkkOZYYYYXOkkl...',
  '...llOZYYYYYYXOll...',
  '.....OuuuuuuUUO.....',
  '.....mpqqmmpqwm.....',
  '.....mpqqmmpqwm.....',
  '......mqqmmqwm......',
  '......nvvnnvvn......',
  '......nvvnnvvn......',
  '....................',
  '....................',
];

const COSTAS = [
  '....................',
  '....................',
  '........AAAA........',
  '.....AAArRRrAAA.....',
  '....ADDDCRRCCCBA....',
  '...ADDDrDCCCrCCBA...',
  '...ADDCrDCCCrCCBA...',
  '..ADDCCBDCCCBCCCBA..',
  '..ADCCCBDCCCBCCCBA..',
  '..ADCCCBDCCCBCCCBA..',
  '..ADCCCBDCCCBCCCBA..',
  '..ADCCCBDCCCBCCCBA..',
  '..ADCCCBDCCCBCCBBA..',
  '..ABCCCBDCCCBCCBBA..',
  '..ABBCCBDCCCBCBBBA..',
  '..ADCBBBDCCCBBBCBA..',
  '..ADCA.ODCCCO.ACBA..',
  '..ACAOYADCCBAXOACA..',
  '..ABOZYADCCBAYXOBA..',
  '...AOZYADCCBAYXOA...',
  '....OZYADCCBAYXO....',
  '....OZYADCCBAYXO....',
  '...OZYOADCCBAOYXO...',
  '...OYYXOACBAOYXXO...',
  '...OuuuOYAAYOuuUO...',
  '...ljjOZYYYYXOjjl...',
  '...ljjOZYYYYXOjjl...',
  '...llOZYYYYYYXOll...',
  '.....OuuuuuuUUO.....',
  '.....mpqqmmpqwm.....',
  '.....mpqqmmpqwm.....',
  '......mqqmmqwm......',
  '......nvvnnvvn......',
  '......nvvnnvvn......',
  '....................',
  '....................',
];

// Lado: corpo com curva (18/12, Diogo e Pedro: "de frente ela tem curva e de lado parece um quadrado"):
// costas retas até o ombro, cintura fina no cinto (linhas 22–24), busto à frente (18–20) e saia abrindo até a barra (25–28).
const LADO = [
  '....................',
  '..AAA...............',
  '.ADDCA..............',
  '.ADCCBAAAAAAAAA.....',
  'ADDCCrRDDDDCCCCA....',
  'ADCBArDDDCCCCCCCA...',
  'ADCBADDCCCCCCCCBA...',
  'ADCBADCCCCCCCCCBA...',
  'ADCBADCCCCCCCCCBA...',
  'ADCBADCCCCCCCBCBA...',
  'ADCBADCCCCCCBCBBA...',
  'ADCBADCCCCCCBBBBA...',
  'ADCBADCCCBDCjmmkk...',
  'ADCBADCCCBDCmkGjk...',
  '.ACBADCCCBDCkkgkk...',
  '.ACBAABBBBDCkkkk....',
  '.ACBA.AAOBDCpjO.....',
  '.ACBA..OYBDCYpuO....',
  '.ADBA..OYACAYYuYO...',
  '.ADBA..OZYAYYYuXO...',
  '..ACA..OZYOZYXOXO...',
  '..ACA..OZYOZYXOO....',
  '...A....OYOZYXO.....',
  '........OnOZYXO.....',
  '........OYOuuUO.....',
  '.......OZYYljklO....',
  '.......OZYYYllXO....',
  '......OZYYYYYYYXO...',
  '......OuuuuuuuuUO...',
  '........mpqqqwm.....',
  '........mpqqwm......',
  '........mqqwmm......',
  '........nvvvvvn.....',
  '........nvvvvn......',
  '....................',
  '....................',
];

// ---------- A jogadora atual, para comparar (copiada dos pixels do jogo) ----------
const MC = {
  a: [14, 7, 27], b: [44, 42, 70], c: [45, 64, 121], d: [33, 111, 155], e: [35, 27, 50], f: [255, 242, 97],
  g: [222, 161, 18], h: [125, 147, 63], i: [80, 39, 39], j: [239, 199, 174], k: [254, 235, 216], l: [193, 118, 87],
  m: [63, 26, 11], n: [176, 110, 23], o: [149, 162, 193], p: [245, 254, 255], q: [194, 231, 235], r: [125, 156, 197],
  s: [173, 121, 92], t: [217, 158, 134],
};
const MC_FRENTE = [
  '....................', '....................', '...aaa........aaa...', '..abbacaaaaaacabba..', '..abbadeeeaeedabba..',
  '...aadefbbabfedaa...', '...cfefffgafffefc...', '..afffhfggghfhfffa..', '..igfheeegeaeeefgi..', '..ighebbbeajaeehgi..',
  '..ihebbbaajjjaeehi..', '..iaaaaajjkkkjaaai..', '..alajmmkkkkmmkala..', '...lamjnkkkknjmal...', '...aajkgkjjkgkjaa...',
  '...aa.jkkkkkkj.aa...', '..a.a.abojjoba.a.a..', '..a..abbpjjpbba..a..', '..aaabcbqppqbcbaaa..', '...aabcbqqqqbcbaa...',
  '....bdcbqqqqbcdb....', '....bdcbrrrrbcdb....', '...bddcbrrrrbcddb...', '...bcccbmmmmbcccb...', '...bbbcbrrrrbcbbb...',
  '...lkjbbrqqrbbjkl...', '...lkkrrqqqqrrkkl...', '...llmrqqqqqqrmll...', '.....mrqqqqqqrm.....', '.....miiimmiiim.....',
  '.....miiimmiiim.....', '......coommooc......', '......mkkmmkkm......', '......mssmmssm......', '....................',
  '....................',
];

// ---------- Montagem da folha ----------
const L = 20, A = 36;
function conferir(nome, g) {
  if (g.length !== A) throw new Error(`${nome}: ${g.length} linhas`);
  g.forEach((l, i) => { if (l.length !== L) throw new Error(`${nome} linha ${i}: ${l.length} colunas`); });
}
const quadros = [['frente', FRENTE, NOVA], ['costas', COSTAS, NOVA], ['lado', LADO, NOVA], ['mc', MC_FRENTE, MC]];
quadros.forEach(([n, g]) => conferir(n, g));

const Z = 10, MARGEM = 20, ESP = 30;
const largura = MARGEM * 2 + quadros.length * L * Z + (quadros.length - 1) * ESP + 40;
const altura = MARGEM * 2 + A * Z;
const px = Buffer.alloc(largura * altura * 4);
const fundo = [112, 150, 92];
for (let i = 0; i < largura * altura; i++) { px[i * 4] = fundo[0]; px[i * 4 + 1] = fundo[1]; px[i * 4 + 2] = fundo[2]; px[i * 4 + 3] = 255; }

function ponto(x, y, c) {
  if (x < 0 || y < 0 || x >= largura || y >= altura) return;
  const i = (y * largura + x) * 4;
  px[i] = c[0]; px[i + 1] = c[1]; px[i + 2] = c[2]; px[i + 3] = 255;
}
quadros.forEach(([nome, grade, paleta], n) => {
  // A jogadora fica separada à direita por um espaço maior.
  const x0 = MARGEM + n * (L * Z + ESP) + (nome === 'mc' ? 40 : 0);
  // Sombra de contato no chão.
  for (let sx = 5 * Z; sx < 15 * Z; sx++) for (let sy = 0; sy < Z; sy++) {
    const cx = (sx - 10 * Z) / (5 * Z), cy = (sy - Z / 2) / (Z / 2);
    if (cx * cx + cy * cy <= 1) ponto(x0 + sx, MARGEM + 33 * Z + Z / 2 + sy, [84, 118, 70]);
  }
  for (let y = 0; y < A; y++) for (let x = 0; x < L; x++) {
    const ch = grade[y][x];
    if (ch === '.') continue;
    const c = paleta[ch];
    if (!c) throw new Error(`${nome}: cor '${ch}' não existe`);
    for (let zx = 0; zx < Z; zx++) for (let zy = 0; zy < Z; zy++) ponto(x0 + x * Z + zx, MARGEM + y * Z + zy, c);
  }
});

// ---------- PNG ----------
function chunk(tipo, dados) {
  const t = Buffer.from(tipo, 'ascii');
  const len = Buffer.alloc(4); len.writeUInt32BE(dados.length);
  const crc = Buffer.alloc(4); crc.writeUInt32BE(zlib.crc32(Buffer.concat([t, dados])) >>> 0);
  return Buffer.concat([len, t, dados, crc]);
}
const ihdr = Buffer.alloc(13);
ihdr.writeUInt32BE(largura, 0); ihdr.writeUInt32BE(altura, 4); ihdr[8] = 8; ihdr[9] = 6;
const linhas = Buffer.alloc((largura * 4 + 1) * altura);
for (let y = 0; y < altura; y++) px.copy(linhas, y * (largura * 4 + 1) + 1, y * largura * 4, (y + 1) * largura * 4);
const png = Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', ihdr), chunk('IDAT', zlib.deflateSync(linhas)), chunk('IEND', Buffer.alloc(0))]);
const RAIZ = require('path').join(__dirname, '..', '..', '..');
fs.mkdirSync(RAIZ + '/Prints', { recursive: true });
fs.writeFileSync(RAIZ + '/Prints/previa_feminina.png', png);
console.log('ok', largura, altura);

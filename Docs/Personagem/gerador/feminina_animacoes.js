// Animações da personagem nova (feminina): parada, andar e correr, em 3 direções.
// Os quadros saem do modelo parado (feminina.js) deslocando partes por código.
// Gera só prévias: Prints/previa_feminina_animacoes.png (folha) e .gif. Não grava em Assets.
// Rodar na raiz do projeto: node Docs/Personagem/gerador/feminina_animacoes.js
const fs = require('fs');
const zlib = require('zlib');

// Pega a paleta e os quadros-base do feminina.js.
const RAIZ = require('path').join(__dirname, '..', '..', '..');
fs.mkdirSync(RAIZ + '/Prints', { recursive: true });
const fonte = fs.readFileSync(__dirname + '/feminina.js', 'utf8');
const trecho = fonte.slice(fonte.indexOf('const NOVA'), fonte.indexOf('// ---------- A jogadora atual'));
const { NOVA, FRENTE, COSTAS, LADO } = new Function(trecho + '; return { NOVA, FRENTE, COSTAS, LADO };')();

const L = 20, A = 36;
const G = g => g.map(l => l.split(''));          // texto -> matriz
const copia = m => m.map(l => l.slice());
const vazio = () => Array.from({ length: A }, () => Array(L).fill('.'));

// Desce (d > 0) ou sobe (d < 0) as linhas de..ate.
function moverLinhas(m, de, ate, d) {
  const r = copia(m);
  for (let y = de; y <= ate; y++) for (let x = 0; x < L; x++) r[y][x] = '.';
  for (let y = de; y <= ate; y++) { const ny = y + d; if (ny >= 0 && ny < A) r[ny] = m[y].slice(); }
  return r;
}
// Desloca um retângulo na horizontal, preenchendo o que ficou para trás.
function moverBloco(m, x0, x1, y0, y1, dx, fundo) {
  const r = copia(m);
  for (let y = y0; y <= y1; y++) {
    for (let x = x0; x <= x1; x++) r[y][x] = fundo;
    for (let x = x0; x <= x1; x++) { const nx = x + dx; if (nx >= 0 && nx < L && m[y][x] !== '.') r[y][nx] = m[y][x]; }
  }
  return r;
}
// Desce um bloco de colunas 1 px (braço que balança).
function descerColunas(m, x0, x1, y0, y1) {
  const r = copia(m);
  for (let y = y1 + 1; y > y0; y--) for (let x = x0; x <= x1; x++) if (m[y - 1][x] !== '.') r[y][x] = m[y - 1][x];
  return r;
}

// ---------------- Frente e costas ----------------
// Pernas: linhas 29-30 calça, 31 meia, 32-33 sapato. Perna esquerda = colunas 0-9, direita = 10-19.
function levantarPerna(m, esquerda, quanto) {
  const r = copia(m), x0 = esquerda ? 0 : 10, x1 = esquerda ? 9 : 19;
  const pecas = [29, 31, 32];   // calça, meia, sapato (perna dobrada fica mais curta)
  for (let y = 29; y <= 33; y++) for (let x = x0; x <= x1; x++) r[y][x] = '.';
  pecas.forEach((orig, i) => { const y = 29 + i - (quanto - 2); if (y >= 28) for (let x = x0; x <= x1; x++) if (m[orig][x] !== '.') r[y][x] = m[orig][x]; });
  return r;
}
// Corpo 1 px mais baixo (as pernas perdem uma linha de calça).
function abaixar(m) {
  const r = moverLinhas(m, 0, 28, 1);
  r[30] = m[30].slice();
  return r;
}
function andarFrenteCostas(base, costas, correr) {
  const b = G(base), quanto = correr ? 3 : 2;
  const passo = esq => {
    let f = levantarPerna(b, esq, quanto);
    // Braço do lado oposto à perna levantada desce 1 px.
    f = esq ? descerColunas(f, 14, 16, 22, 27) : descerColunas(f, 3, 5, 22, 27);
    if (costas) f = moverBloco(f, 7, 12, 19, 24, esq ? 1 : -1, 'Y');   // rabo de cavalo balança
    return correr ? moverLinhas(f, 0, 28, 0) : f;
  };
  const meio = correr ? abaixar(abaixar(b)) : abaixar(b);
  // Correndo, o corpo afunda 2 px no apoio (mais impulso); andando, 1 px.
  if (correr) { meio[31] = b[31].slice(); meio[30] = b[31].slice(); }
  return [passo(true), meio, passo(false), meio];
}

// ---------------- Lado ----------------
const PERNAS_PASSO = [   // passada aberta (linhas 29-33)
  '.......mpqmmqwm.....',
  '......mpqm..mqwm....',
  '.....mqqm....mqwm...',
  '....nvvvn....nvvvn..',
  '....nvvn......nvvvn.',
];
const PERNAS_CORRIDA = [  // passada de corrida: perna de trás dobrada para cima, a da frente esticada
  '.......mpqmmqqwm....',
  '....mmpqm...mqqwm...',
  '...nvmqm.....mqwm...',
  '...nvvn.......nvvvn.',
  '....nn.........nvvvn',
];
const PERNAS_NO_AR = [    // corrida, as duas pernas recolhidas (fase aérea)
  '........mpqqqwm.....',
  '.......mpqmmqwm.....',
  '......mqwm.mqwnn....',
  '.....nvvn..nvvvn....',
  '.....nvn............',
];
function comPernas(m, pernas, deslocY) {
  const r = copia(m);
  for (let y = 29; y <= 33; y++) r[y] = Array(L).fill('.');
  pernas.forEach((l, i) => { const y = 29 + i + deslocY; if (y < A) r[y] = l.split(''); });
  return r;
}
function andarLado(correr) {
  const b = G(LADO);
  const corpo = (dBraco, dRabo, inclina) => {
    let f = copia(b);
    f = moverBloco(f, 10, 14, 20, 26, dBraco, dBraco > 0 ? 'Y' : 'O');   // braço para a frente / para trás
    f = moverBloco(f, 0, 4, 17, 22, dRabo, '.');                          // ponta do rabo de cavalo fica para trás
    if (inclina) f = moverBloco(f, 0, 19, 0, 15, 1, '.');                 // cabeça à frente (corpo inclinado)
    return f;
  };
  if (!correr) {
    const aberto = d => abaixarLado(comPernas(corpo(d, -1, false), PERNAS_PASSO, 0));
    const junto = comPernas(corpo(0, 0, false), b.slice(29, 34).map(l => l.join('')), 0);
    return [aberto(1), junto, aberto(-1), junto];
  }
  const apoio = d => abaixarLado(comPernas(corpo(d, -1, true), PERNAS_CORRIDA, 0));
  const noAr = moverLinhas(comPernas(corpo(0, -1, true), PERNAS_NO_AR, 0), 0, 33, -1);
  return [apoio(1), noAr, apoio(-1), noAr];
}
function abaixarLado(m) {
  const r = moverLinhas(m, 0, 28, 1);
  for (let y = 30; y <= 33; y++) r[y] = m[y].slice();
  return r;
}

// ---------------- Parada (respira) ----------------
function parada(base) {
  const b = G(base);
  const f = moverLinhas(b, 0, 15, 1);   // a cabeça desce 1 px ao soltar o ar
  return [b, f];
}

// ---------------- Lista das animações ----------------
const anim = [
  { nome: 'parada', quadros: parada(FRENTE), ms: 600 },
  { nome: 'andar frente', quadros: andarFrenteCostas(FRENTE, false, false), ms: 150 },
  { nome: 'andar costas', quadros: andarFrenteCostas(COSTAS, true, false), ms: 150 },
  { nome: 'andar lado', quadros: andarLado(false), ms: 150 },
  { nome: 'correr frente', quadros: andarFrenteCostas(FRENTE, false, true), ms: 100 },
  { nome: 'correr costas', quadros: andarFrenteCostas(COSTAS, true, true), ms: 100 },
  { nome: 'correr lado', quadros: andarLado(true), ms: 100 },
];

// ---------------- Desenho ----------------
const CORES = [[112, 150, 92], [84, 118, 70], [70, 96, 60]];   // 0 fundo, 1 sombra, 2 divisória
const indice = {};
Object.entries(NOVA).forEach(([k, c]) => { indice[k] = CORES.length; CORES.push(c); });

function pintar(tela, larg, quadro, x0, y0, z) {
  for (let sx = 5 * z; sx < 15 * z; sx++) for (let sy = 0; sy < z; sy++) {
    const cx = (sx - 10 * z) / (5 * z), cy = (sy - z / 2) / (z / 2);
    if (cx * cx + cy * cy <= 1) tela[(y0 + 33 * z + Math.floor(z / 2) + sy) * larg + x0 + sx] = 1;
  }
  for (let y = 0; y < A; y++) for (let x = 0; x < L; x++) {
    const ch = quadro[y][x];
    if (ch === '.') continue;
    if (indice[ch] === undefined) throw new Error('cor ' + ch);
    for (let zy = 0; zy < z; zy++) for (let zx = 0; zx < z; zx++) tela[(y0 + y * z + zy) * larg + x0 + x * z + zx] = indice[ch];
  }
}

// Folha estática: uma linha por animação.
{
  const z = 5, m = 10, cel = L * z + m;
  const larg = m + 4 * cel, alt = m + anim.length * (A * z + m);
  const tela = new Uint8Array(larg * alt);
  anim.forEach((a, i) => a.quadros.forEach((q, j) => pintar(tela, larg, q, m + j * cel, m + i * (A * z + m), z)));
  const linhas = Buffer.alloc((larg * 4 + 1) * alt);
  for (let y = 0; y < alt; y++) for (let x = 0; x < larg; x++) {
    const c = CORES[tela[y * larg + x]], o = y * (larg * 4 + 1) + 1 + x * 4;
    linhas[o] = c[0]; linhas[o + 1] = c[1]; linhas[o + 2] = c[2]; linhas[o + 3] = 255;
  }
  const chunk = (t, d) => { const tt = Buffer.from(t, 'ascii'), len = Buffer.alloc(4), crc = Buffer.alloc(4); len.writeUInt32BE(d.length); crc.writeUInt32BE(zlib.crc32(Buffer.concat([tt, d])) >>> 0); return Buffer.concat([len, tt, d, crc]); };
  const ihdr = Buffer.alloc(13); ihdr.writeUInt32BE(larg, 0); ihdr.writeUInt32BE(alt, 4); ihdr[8] = 8; ihdr[9] = 6;
  fs.writeFileSync(RAIZ + '/Prints/previa_feminina_animacoes.png', Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', ihdr), chunk('IDAT', zlib.deflateSync(linhas)), chunk('IEND', Buffer.alloc(0))]));
}

// GIF animado: as 7 animações lado a lado, cada uma no seu ritmo.
{
  const z = 6, m = 12, cel = L * z + m;
  const larg = m + anim.length * cel, alt = m * 2 + A * z;
  const TIQUE = 50, total = 24;   // 24 tiques de 50 ms = 1,2 s (múltiplo de todos os ciclos)
  const partes = [];
  const pal = Buffer.alloc(768);
  CORES.forEach((c, i) => { pal[i * 3] = c[0]; pal[i * 3 + 1] = c[1]; pal[i * 3 + 2] = c[2]; });
  const cab = Buffer.alloc(13); cab.write('GIF89a', 0, 'ascii'); cab.writeUInt16LE(larg, 6); cab.writeUInt16LE(alt, 8); cab[10] = 0xF7;
  partes.push(cab, pal, Buffer.from([0x21, 0xFF, 0x0B, ...Buffer.from('NETSCAPE2.0', 'ascii'), 0x03, 0x01, 0x00, 0x00, 0x00]));

  function lzw(idx) {
    const min = 8, clear = 256, eoi = 257;
    let tam = min + 1, prox = eoi + 1, dic = new Map(), cur = 0, bits = 0;
    const out = [];
    const emitir = c => { cur |= c << bits; bits += tam; while (bits >= 8) { out.push(cur & 255); cur >>>= 8; bits -= 8; } };
    emitir(clear);
    let p = idx[0];
    for (let i = 1; i < idx.length; i++) {
      const k = idx[i], chave = (p << 8) | k;
      if (dic.has(chave)) { p = dic.get(chave); continue; }
      emitir(p);
      if (prox === 4096) { emitir(clear); dic = new Map(); tam = min + 1; prox = eoi + 1; }
      else { if (prox >= (1 << tam)) tam++; dic.set(chave, prox++); }
      p = k;
    }
    emitir(p); emitir(eoi);
    if (bits > 0) out.push(cur & 255);
    return Buffer.from(out);
  }

  for (let t = 0; t < total; t++) {
    const tela = new Uint8Array(larg * alt);
    anim.forEach((a, i) => {
      const q = a.quadros[Math.floor(t * TIQUE / a.ms) % a.quadros.length];
      pintar(tela, larg, q, m + i * cel, m, z);
      if (i > 0) for (let y = m; y < alt - m; y++) tela[y * larg + m + i * cel - m / 2] = 2;
    });
    const dados = lzw(tela);
    const blocos = [];
    for (let o = 0; o < dados.length; o += 255) { const s = dados.subarray(o, o + 255); blocos.push(Buffer.from([s.length]), s); }
    const desc = Buffer.alloc(10); desc[0] = 0x2C; desc.writeUInt16LE(larg, 5); desc.writeUInt16LE(alt, 7);
    partes.push(Buffer.from([0x21, 0xF9, 0x04, 0x00, TIQUE / 10, 0x00, 0x00, 0x00]), desc, Buffer.from([8]), ...blocos, Buffer.from([0]));
  }
  partes.push(Buffer.from([0x3B]));
  fs.writeFileSync(RAIZ + '/Prints/previa_feminina_animacoes.gif', Buffer.concat(partes));
}
console.log('ok');

// Folhas de andar para a tela de criação de personagem (só a prévia dela no menu; no jogo ela
// ainda usa a arte da jogadora atual). Saem em Assets/Sprites/MCFemPrata/MCFP walking
// Down|Right|Up|Left.png (80x36, 4 sprites de 20x36). O .meta copia o da folha de andar da
// jogadora atual (PPU 16, Point, sem compressão, pivô no meio) e só é criado na primeira vez.
{
  const path = require('path'), crypto = require('crypto');
  const sprites = path.join(RAIZ, 'Assets', 'Sprites'), destino = path.join(sprites, 'MCFemPrata');
  const novoGuid = () => crypto.randomBytes(16).toString('hex');
  fs.mkdirSync(destino, { recursive: true });
  if (!fs.existsSync(destino + '.meta')) fs.writeFileSync(destino + '.meta', fs.readFileSync(path.join(sprites, 'MCFem', 'Walking.meta'), 'utf8').replace(/^guid: .*$/m, 'guid: ' + novoGuid()));
  const espelhar = q => q.map(l => l.slice().reverse());
  const vistas = { Down: anim[1].quadros, Up: anim[2].quadros, Right: anim[3].quadros, Left: anim[3].quadros.map(espelhar) };
  const chunk = (t, d) => { const tt = Buffer.from(t, 'ascii'), len = Buffer.alloc(4), crc = Buffer.alloc(4); len.writeUInt32BE(d.length); crc.writeUInt32BE(zlib.crc32(Buffer.concat([tt, d])) >>> 0); return Buffer.concat([len, tt, d, crc]); };
  for (const [vista, quadros] of Object.entries(vistas)) {
    const larg = L * 4, linhas = Buffer.alloc((larg * 4 + 1) * A);
    quadros.forEach((q, j) => { for (let y = 0; y < A; y++) for (let x = 0; x < L; x++) {
      const ch = q[y][x]; if (ch === '.') continue;
      const c = NOVA[ch], o = y * (larg * 4 + 1) + 1 + (j * L + x) * 4;
      linhas[o] = c[0]; linhas[o + 1] = c[1]; linhas[o + 2] = c[2]; linhas[o + 3] = 255;
    } });
    const ihdr = Buffer.alloc(13); ihdr.writeUInt32BE(larg, 0); ihdr.writeUInt32BE(A, 4); ihdr[8] = 8; ihdr[9] = 6;
    const arquivo = path.join(destino, `MCFP walking ${vista}.png`);
    fs.writeFileSync(arquivo, Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', ihdr), chunk('IDAT', zlib.deflateSync(linhas)), chunk('IEND', Buffer.alloc(0))]));
    if (!fs.existsSync(arquivo + '.meta')) fs.writeFileSync(arquivo + '.meta', fs.readFileSync(path.join(sprites, 'MCFem', 'Walking', 'MCF walking Down.png.meta'), 'utf8')
      .replace(/^guid: .*$/m, 'guid: ' + novoGuid()).replace(/MCF walking Down/g, `MCFP walking ${vista}`));
  }
  console.log('ok: Assets/Sprites/MCFemPrata (4 folhas de andar para a tela de criação)');
}

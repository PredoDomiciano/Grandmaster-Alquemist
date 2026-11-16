// Prévia dos moradores refeitos A PARTIR DOS DOIS PERSONAGENS NOVOS (cabelo prateado): os homens saem do
// modelo masculino (Docs/Personagem/gerador/masculino.js) e as mulheres do feminino (feminina.js).
// Do modelo vêm o corpo, a roupa em camadas e o traço; o que muda em cada morador (para não parecerem
// irmãos): formato do cabelo e da franja, rosto (sobrancelha, olhos, bigode, barba), tipo de roupa
// (manto longo, túnica curta com calça, avental, sem manga), altura (criança e idosa mais baixas),
// chapéu/gorro/capuz/faixa e as cores. Só o personagem PARADO nas 3 vistas (sem andar ainda).
// Saídas: Docs/Moradores/previas/<id>.png (frente, lado, costas) e Prints/previa_moradores_novos.png.
// Também grava as folhas do andar em Assets/Resources/Moradores (o Vila/ArteNpc.cs usa essas no jogo). Rodar na raiz: node Docs/Moradores/gerador/moradores.js
const fs = require('fs'), path = require('path');
const RAIZ = path.join(__dirname, '..', '..', '..'), B = require(path.join(RAIZ, 'Docs/Escolas/gerador/base.js'));
const MASC = require(path.join(RAIZ, 'Docs/Personagem/gerador/masculino.js'));
const ANI = require(path.join(RAIZ, 'Docs/Personagem/gerador/animacoes.js'));   // pernas do andar do masculino
const fonteFem = fs.readFileSync(path.join(RAIZ, 'Docs/Personagem/gerador/feminina.js'), 'utf8');
const FEM = new Function(fonteFem.slice(fonteFem.indexOf('const NOVA'), fonteFem.indexOf('// ---------- A jogadora atual')) + '; return { NOVA, FRENTE, COSTAS, LADO };')();
const L = 20, A = 36;
const grade = linhas => linhas.map(l => [...l]);
// As letras da feminina passam para as do masculino (um alfabeto só): cabelo o s h H, pele 7 g k a, olhos e E,
// roupa u v V W, dourado Y y, gola c, calça clara q w, contorno 0/4, sapato B, jade J.
const F2U = { A: 'o', B: 's', C: 'h', D: 'H', R: 'R', r: 'r', j: 'g', k: '7', l: 'a', t: 'k', i: 'a', m: '4', G: 'e', g: 'E', O: 'u', X: 'v', Y: 'V', Z: 'W', u: 'Y', U: 'y',
  p: 'c', q: 'q', w: 'w', n: '0', v: 'B', e: 'J' };
const unificar = linhas => linhas.map(l => [...l].map(ch => ch === '.' ? '.' : F2U[ch] || '?'));
const CABELO = 'osHh';

// ---------- corpo (do pescoço para baixo), sem o cabelo do modelo ----------
function corpo(mulher, v) {
  const g = Array.from({ length: A }, () => new Array(L).fill('.'));
  const m = mulher ? unificar({ F: FEM.FRENTE, S: FEM.LADO, B: FEM.COSTAS }[v]) : grade({ F: MASC.FRENTE, S: MASC.DIREITA, B: MASC.COSTAS }[v]);
  for (let y = 16; y < A; y++) for (let x = 0; x < L; x++) {
    let ch = m[y][x]; if (ch === '.') continue;
    if (CABELO.includes(ch) || ch === 'R' || ch === 'r') {
      if (v === 'S' && mulher && x >= 8) ch = 'V'; else continue;   // mecha dela na frente do ombro vira roupa
    }
    g[y][x] = ch;
  }
  const linha = (y, s) => [...s].forEach((ch, x) => { g[y][x] = ch; });
  if (v === 'B' && !mulher) {   // costas dele: o manto por baixo do rabo de cavalo
    linha(16, '......uVVVVVVu......'); linha(17, '.....uVVVVVVVVu.....'); linha(18, '.....uVVVVVVVVu.....'); linha(19, '....uVVVVVVVVVVu....');
    for (let y = 20; y <= 24; y++) for (let x = 7; x <= 12; x++) g[y][x] = y === 23 ? (x === 9 || x === 10 ? 'Y' : 'y') : 'V';
  }
  if (v === 'B' && mulher) {
    linha(16, '.......uVVVVu.......'); linha(17, '.....uVVVVVVVvu.....'); for (let y = 18; y <= 21; y++) linha(y, '....uWVVVVVVVVvu....');
    linha(22, '...uWVuVVVVVVuVvu...'); linha(23, '...uVVvu0000uVvvu...'); linha(24, '...uYYYuVVVVuYYyu...');
  }
  return g;
}

// ---------- cabeça da personagem principal (desenhada à mão), para as mulheres ----------
// De lado: a cabeça dela sem o rabo de cavalo (colunas 0–3), com o rosto 2 linhas acima para bater com a
// vista de frente dos moradores. inteira = cabeça e cabelo dela como estão, nas 3 vistas (mestra da espada).
function cabecaModelo(g, v, inteira, testa, comprido, semSubir, homem) {
  const m = unificar({ F: FEM.FRENTE, S: FEM.LADO, B: FEM.COSTAS }[v]);
  if (inteira) { for (let y = 0; y < A; y++) for (let x = 0; x < L; x++) { const ch = m[y][x]; if (ch !== '.' && (y < 16 || CABELO.includes(ch) || ch === 'R' || ch === 'r')) g[y][x] = ch; } return; }
  for (let y = 3; y <= 19; y++) for (let x = 4; x < L; x++) {   // só a vista de lado
    let ch = m[y][x]; if (ch === '.') continue;
    if (y >= 16 && !(CABELO.includes(ch))) continue;                         // do pescoço para baixo, só a mecha da frente
    if (y >= 16 && (x < 8 || !comprido)) continue;
    if (ch === 'R' || ch === 'r') ch = x === 5 ? 'o' : 'H';                  // a fita vira cabelo
    if (y === 3 && x < 6) continue; if (y <= 4 && x === 4) continue;
    g[y][x] = ch;
  }
  if (semSubir) return;   // quem usa o rosto dela de frente mantém a altura original
  // rosto 2 linhas acima (olhos nas linhas 11–12, como de frente)
  const rosto = []; for (let y = 12; y <= 15; y++) rosto.push(m[y].slice(12, 17));
  for (let y = 10; y <= 15; y++) for (let x = 12; x <= 16; x++) g[y][x] = '.';
  rosto.forEach((l, i) => l.forEach((ch, j) => { if (ch !== '.') g[10 + i][12 + j] = ch; }));
  g[14][12] = 'g'; g[14][13] = '7'; g[14][14] = '7'; g[15][12] = 'k'; g[15][13] = 'g';   // queixo e pescoço
  if (homem) {   // sem cílios; no lugar da mecha, pele e uma orelha pequena
    g[10][13] = '7'; g[10][14] = '7'; g[11][12] = '7';
    if (!comprido) { g[12][9] = 'g'; g[12][10] = 'a'; g[12][11] = 'g'; g[13][9] = 'g'; g[13][10] = 'k'; g[13][11] = 'g'; }
    g[14][9] = 's'; g[14][10] = 'k'; g[14][11] = 'g'; g[15][9] = 'o'; g[15][10] = 'k'; g[15][11] = 'g';
  }
  if (testa) for (let y = 7; y <= 9; y++) for (let x = 12; x <= 16; x++) g[y][x] = x === 16 ? 'a' : '7';   // cabelo para trás: testa à mostra
}

// Só o rosto dela, de frente, com outro penteado: topo liso (sem o rabo de cavalo), franja reta cobrindo a testa,
// mechas compridas dos dois lados até a cintura e um enfeite azul no cabelo.
function rostoModeloFrente(g) {
  const linhas = FEM.FRENTE.slice();
  linhas[0] = linhas[1] = linhas[2] = '....................';
  linhas[3] = '.....AAAAAAAAAA.....'; linhas[4] = '....ADDDDDCCCCBA....'; linhas[11] = '..ADCCBCCBCCBCCCBA..';
  const m = unificar(linhas);
  for (let y = 3; y < A; y++) for (let x = 0; x < L; x++) { const ch = m[y][x]; if (ch !== '.' && (y < 16 || CABELO.includes(ch))) g[y][x] = ch; }
  for (let y = 16; y <= 24; y++) { const fim = y === 24; g[y][2] = 'o'; g[y][3] = fim ? 'o' : 'h'; g[y][16] = fim ? 'o' : 's'; g[y][17] = 'o'; }
  for (const p of [[4, 6], [5, 5], [6, 6], [5, 7]]) g[p[1]][p[0]] = 'R'; g[6][5] = 'Y';   // flor azul com miolo dourado
  g[15][9] = 'x'; g[15][10] = 'x'; g[14][5] = 'x'; g[14][14] = 'x';                         // boca e bochechas
}

// Cabeça de lado dos homens: a do personagem masculino sem o rabo de cavalo, com a orelha e o rosto 2 linhas
// acima (olhos nas linhas 11–12, como de frente). Mesmo padrão da cabeça de lado das mulheres.
function cabecaModeloMasc(g) {
  const m = grade(MASC.DIREITA), t = Array.from({ length: A }, () => new Array(L).fill('.'));
  for (let y = 3; y <= 15; y++) for (let x = 4; x < L; x++) { let ch = m[y][x]; if (ch === '.' || ch === '4') continue;
    if (ch === 'R' || ch === 'r') { if (y === 3 && x === 5) continue; ch = y === 3 ? 'o' : 'H'; }
    if (ch === 'n') ch = 'k';                                               // sem sobrancelha escura
    t[y][x] = ch; }
  for (let y = 9; y <= 13; y++) for (let x = 7; x <= 16; x++) t[y][x] = m[y + 2][x] === 'n' ? 'k' : m[y + 2][x] === '4' ? '.' : m[y + 2][x];
  for (let y = 14; y <= 15; y++) for (let x = 7; x <= 16; x++) t[y][x] = '.';
  t[14][10] = 'k'; t[14][11] = 'g'; t[14][12] = '7'; t[14][13] = '7'; t[15][10] = 'k'; t[15][11] = 'g'; t[15][12] = '7';   // queixo e pescoço
  for (let y = 3; y <= 15; y++) for (let x = 4; x < L; x++) if (t[y][x] !== '.') g[y][x] = t[y][x];
}
// Pernas do passo, de lado (linhas 29–33): as da personagem principal e as do masculino (animacoes.js).
const PASSO_FEM = unificar(['.......mpqmmqwm.....', '......mpqm..mqwm....', '.....mqqm....mqwm...', '....nvvvn....nvvvn..', '....nvvn......nvvvn.']);
const passoMasc = p => p.slice(1).map(l => [...('..' + l + '..').slice(0, L)].map(ch => ch === 'p' ? 'P' : ch === 'D' ? 'B' : ch));
const PASSO_MASC = { 1: passoMasc(ANI.PL_PASSO_A), '-1': passoMasc(ANI.PL_PASSO_B) };

// ---------- crânio e rosto (linhas 3 a 15) ----------
const CRANIO = {
  F: ['......aaaaaaaa......', '.....ag777777ga.....', '....ag77777777ga....', '....ag77777777ga....', '....ag77777777ga....', '....ag77777777ga....', '....ag77777777ga....', '...aag77777777gaa...', '...akg4e7777e4gka...', '...akg7e7gg7e7gka...', '....ag77777777ga....', '.....ag777777ga.....', '......ag7777ga......'],
  S: ['.......aaaaaaaa.....', '.....aagg777777a....', '....aggg77777777a...', '....aggg77777777a...', '....aggg77777777a...', '....aggg77777777a...', '....aggg77777777a...', '....aggggggg7777a...', '.....aggakgg74e77...', '.....aggkkgg77e77...', '......aggggg7777a...', '.......aggg7777a....', '........aagg77a.....'],
  B: ['......aaaaaaaa......', '.....agggggggka.....', '....agggggggggka....', '....agggggggggka....', '....agggggggggka....', '....agggggggggka....', '....agggggggggka....', '...aagggggggggkaa...', '...akgggggggggkka...', '...akgggggggggkka...', '....agggggggggka....', '.....aaggggkkaa.....', '.......aggkka.......'],
};
const ROSTO_MULHER = { 10: '...aag44777744gaa...', 11: '...ak4ge7777eg4ka...', 12: '...akgkE7gg7Ekgka...' };

// ---------- cabelo: uma região desenhada por regra, com contorno e luz automáticos ----------
const naElipse = (x, y) => ((x + 0.5 - 10) / 7.7) ** 2 + ((y + 0.5 - 8.5) / 7.2) ** 2 <= 1;
const disco = (x, y, cx, cy, r) => (x + 0.5 - cx) ** 2 + (y + 0.5 - cy) ** 2 <= r * r;
// até que linha o cabelo desce sobre a testa (frente), conforme a coluna
const FRANJA = {
  repartido: x => 7 + Math.abs(x + 0.5 - 10) * 0.8,      // repartido no meio, abre para os lados
  reta: () => 9,                                         // franja reta até a sobrancelha
  tras: x => 6.2 + (Math.abs(x + 0.5 - 10) ** 2) * 0.1,   // penteado para trás, testa à mostra
  lado: x => 5.8 + (x - 5) * 0.5,                         // repartido de lado
  pontas: x => 8 + (x % 2),                               // franja em pontas
};
const LINHA_LADO = { repartido: 8, reta: 9, tras: 7, lado: 7, pontas: 8 };
function regiaoCabelo(n, v, soAcrescimos) {
  const R = new Set(), k = (x, y) => x + ',' + y, c = n.cabeloForma;
  if (!c) return R;
  const f = FRANJA[c.franja], lado = c.lado || 12, nuca = c.nuca || 13;
  for (let y = 0; y < A; y++) for (let x = 0; x < L; x++) {
    let dentro = false;
    if (v === 'F') {
      dentro = naElipse(x, y) && y <= 15 && ((x >= 5 && x <= 14) ? y <= f(x) : y <= lado);
      if (lado > 15 && y >= 9 && y <= lado) {   // mechas compridas: descem da cabeça pelos ombros e afinam
        const t = (y - 9) / (lado - 9), dentroE = Math.round(2 + t * t * 2.2), d = x < 10 ? x : 19 - x;
        if (d >= dentroE && d <= 4 && !(y >= lado - 1 && d < 4)) dentro = true;
      }
      if (c.coque && disco(x, y, 10, 1.4, 2.4)) dentro = true;
      if (c.coques && (disco(x, y, 3.5, 3.5, 2.7) || disco(x, y, 16.5, 3.5, 2.7))) dentro = true;
      if (c.tranca && x >= 14 && x <= 15 && y >= 14 && y <= c.tranca) dentro = true;
    } else if (v === 'B') {
      dentro = naElipse(x, y) && y <= Math.min(15, nuca);
      if (nuca > 15 && y >= 12 && y <= nuca) {   // cabelo comprido de costas: cortina que estreita e termina arredondada
        const meia = 7.2 - (y - 12) * 0.22 - Math.max(0, y - (nuca - 2)) * 1.1; if (Math.abs(x + 0.5 - 10) <= meia) dentro = true;
      } else if (y >= 14 && y <= nuca && x >= 4 && x <= 15) dentro = true;
      if (c.coque && disco(x, y, 10, 1.4, 2.4)) dentro = true;
      if (c.coques && (disco(x, y, 3.5, 3.5, 2.7) || disco(x, y, 16.5, 3.5, 2.7))) dentro = true;
      if (c.tranca && x >= 9 && x <= 10 && y >= 12 && y <= c.tranca) dentro = true;
    } else {
      const sl = LINHA_LADO[c.franja];
      const lateral = y <= Math.min(lado, 13) && x <= 11.5 - Math.max(0, y - sl - 1) * 0.7;   // desce pela têmpora, recuando até a orelha
      dentro = naElipse(x, y) && x <= 16 && (y <= sl || lateral || (x <= 6 && y <= Math.min(15, lado)));
      if (soAcrescimos) dentro = x <= 5 && ((x + 0.5 - 6.2) / 4.2) ** 2 + ((y + 0.5 - 8.5) / 5.4) ** 2 <= 1;   // a cabeça vem do modelo: aqui entram a nuca redonda e, abaixo, cabelo comprido, coque e trança
      const fim = Math.max(lado, nuca);
      if (fim > 15 && y >= 9 && y <= fim) {   // cabelo comprido de lado: cai pelas costas, colado ao corpo, afinando
        const t = (y - 9) / (fim - 9), tras = 2 + t * t * 3.4; if (x + 0.5 >= tras && x <= 6) dentro = true;
      }
      if (c.coque && disco(x, y, 8, 1.4, 2.4)) dentro = true;
      if (c.coques && disco(x, y, 4, 3.5, 2.7)) dentro = true;
      if (c.tranca && x >= 5 && x <= 6 && y >= 11 && y <= c.tranca) dentro = true;
      if (!n.mulher && !n.capuz && x >= 8 && x <= 9 && y >= 11 && y <= 12) dentro = false;   // a orelha dos homens fica de fora
    }
    if (dentro) R.add(k(x, y));
  }
  return R;
}
// pinta uma região com contorno (onde encosta no vazio), sombra (onde encosta em outra coisa) e luz de cima/esquerda
function pintar(g, R, letras, semente) {
  const o = letras[0], s = letras[1], h = letras[2], H = letras[3], tem = (x, y) => R.has(x + ',' + y);
  for (const p of R) { const xy = p.split(',').map(Number), x = xy[0], y = xy[1]; if (x < 0 || y < 0 || x >= L || y >= A) continue;
    let borda = null;
    for (const d of [[1, 0], [-1, 0], [0, 1], [0, -1]]) { if (tem(x + d[0], y + d[1])) continue; const X = x + d[0], Y = y + d[1];
      const viz = (X < 0 || Y < 0 || X >= L || Y >= A) ? '.' : g[Y][X]; if (viz === '.') { borda = o; break; } borda = borda || s; }
    const r = ((x + 0.5 - 10) / 7.7) ** 2 + ((y + 0.5 - 8.5) / 7.2) ** 2;
    const brilho = y <= 6 && x >= 5 && x <= 11 && r > 0.4 && r < 0.62;                 // um arco de luz no alto, à esquerda
    const fio = y >= 8 && (x + semente) % 4 === 0 && tem(x, y + 2);                     // fios finos na parte que desce
    g[y][x] = borda || (brilho ? H : fio ? s : h);
  }
}
const set = (g, x, y, ch) => { if (x >= 0 && y >= 0 && x < L && y < A) g[y][x] = ch; };

// ---------- um morador numa vista ----------
// passo: 0 = parado, 1 e -1 = um pé e o outro (andar)
function morador(n, v, passo = 0) {
  const g = corpo(n.mulher, v), cx = v === 'S' ? 8 : 10;
  const roupa = ch => 'WVvuYy'.includes(ch);
  if (n.roupa === 'longo') {   // manto até os pés
    const xa = v === 'S' ? 8 : 5, xb = 14;
    for (let y = 29; y <= 32; y++) for (let x = xa; x <= xb; x++) g[y][x] = (x === xa || x === xb) ? 'u' : y === 32 ? (x % 3 ? 'y' : 'Y') : (v !== 'B' && x === Math.round((xa + xb) / 2)) ? 'v' : x === xa + 1 ? 'W' : x === xb - 1 ? 'v' : 'V';
    for (let x = 0; x < L; x++) g[33][x] = '.';
    for (const x of v === 'S' ? [10, 11, 12, 13] : [6, 7, 8, 11, 12, 13]) g[33][x] = (v === 'S' ? (x === 10 || x === 13) : (x === 6 || x === 8 || x === 11 || x === 13)) ? 'b' : 'B';
  }
  if (n.roupa === 'curto') {   // túnica curta: a calça aparece acima do joelho
    const xa = v === 'S' ? 9 : 6, xb = 13;
    for (let y = 25; y <= 28; y++) for (let x = xa; x <= xb; x++) { if (!roupa(g[y][x])) continue;
      g[y][x] = y === 25 ? 'y' : (x === xa || x === xb || (v !== 'S' && (x === 9 || x === 10))) ? '0' : 'P'; }
    for (let x = 0; x < L; x++) if ((x < xa || x > xb) && roupa(g[28][x])) g[28][x] = '.';
  }
  if (n.semManga) for (let y = 20; y <= 23; y++) for (let x = 0; x < L; x++) {   // braços de fora
    const braco = v === 'S' ? (x >= 9 && x <= 12) : (x <= 6 || x >= 13);
    if (braco) g[y][x] = { W: '7', V: 'g', v: 'k', u: 'a' }[g[y][x]] || g[y][x];
  }
  if (n.semCamisa) {   // peito de fora, com um colar de contas
    for (let y = 16; y <= 22; y++) for (let x = 0; x < L; x++) g[y][x] = { W: '7', V: 'g', v: 'k', u: 'a', Y: 'g', y: 'k', c: 'g' }[g[y][x]] || g[y][x];
    if (v === 'F') { for (const p of [[7, 20], [12, 20], [8, 21], [9, 21], [10, 21], [11, 21], [9, 22], [10, 22]]) set(g, p[0], p[1], 'k');
      [[7, 17, 'Y'], [8, 18, 'J'], [9, 19, 'Y'], [10, 19, 'J'], [11, 18, 'Y'], [12, 17, 'J']].forEach(p => set(g, p[0], p[1], p[2])); }
    if (v === 'B') for (let y = 17; y <= 22; y++) { set(g, 9, y, 'k'); set(g, 10, y, 'k'); }
  }
  if (n.avental) {   // avental por cima da roupa
    if (v === 'F') { for (let y = 19; y <= 27; y++) for (let x = 7; x <= 12; x++) if (g[y][x] !== '.') g[y][x] = (x === 7 || x === 12 || y === 27) ? 'Z' : 'Q'; for (const p of [[8, 17], [11, 17], [8, 18], [11, 18]]) set(g, p[0], p[1], 'Z'); }
    if (v === 'S') for (let y = 19; y <= 27; y++) for (let x = 13; x <= 14; x++) if (g[y][x] !== '.') g[y][x] = x === 14 ? 'Z' : 'Q';
    if (v === 'B') { for (let x = 6; x <= 13; x++) set(g, x, 22, 'Z'); set(g, 9, 23, 'Z'); set(g, 10, 24, 'Z'); }
  }
  // andar: de frente/costas uma perna encurta 1 px (pé levantado); de lado, pernas abertas (ou a barra do manto balança)
  if (passo && v !== 'S') { for (let y = 30; y <= 33; y++) for (let x = 0; x < L; x++) if (passo > 0 ? x <= 9 : x >= 10) { g[y - 1][x] = g[y][x]; if (y === 33) g[y][x] = '.'; } }
  if (passo && v === 'S') {
    if (n.roupa === 'longo') {
      for (const y of [31, 32]) { g[y][7] = 'u'; g[y][8] = y === 32 ? 'y' : 'W'; g[y][15] = 'u'; g[y][14] = y === 32 ? 'y' : 'v'; }   // a barra abre 1 px para cada lado
      for (let x = 0; x < L; x++) g[33][x] = '.';
      const tras = passo > 0 ? 7 : 9, frente = passo > 0 ? 13 : 12;                    // um passo largo e um passo curto
      for (let i = 0; i < 3; i++) { g[33][tras + i] = i === 1 ? 'B' : 'b'; g[33][frente + i] = i === 1 ? 'L' : i === 0 ? 'B' : 'b'; }
    }
    else { const p = n.mulher ? PASSO_FEM : PASSO_MASC[passo]; for (let y = 29; y <= 33; y++) for (let x = 0; x < L; x++) g[y][x] = p[y - 29][x];
      if (n.pernasCurtas) for (let y = 31; y <= 33; y++) { const l = g[y].slice(); for (let x = 0; x < L; x++) g[y][x] = x < 10 ? (l[x - 1] || '.') : (l[x + 1] || '.'); } }
  }
  // largura: repete as colunas do meio do corpo nas linhas pedidas (gordo, ombros largos); de lado, a barriga vai para a frente
  for (const [y0, y1, q] of n.largo || []) for (let y = y0; y <= y1; y++) {
    const l = g[y].slice();
    if (v === 'S') { const r = l.slice(0, 13).concat(new Array(q).fill(l[12]), l.slice(13)); g[y] = r.slice(0, L); }
    else { const r = l.slice(0, 9).concat(new Array(q).fill(l[8]), l.slice(9, 11), new Array(q).fill(l[11]), l.slice(11)); g[y] = r.slice(q, q + L); }
  }
  const doModelo = n.modeloInteiro || (n.rostoModelo && v === 'F') || (v === 'S' && !n.capuz && (n.mulher || !!n.cabeloForma));   // de lado, todos os de cabelo usam a cabeça do modelo
  // cabeça
  if (!doModelo) CRANIO[v].forEach((l, i) => [...l].forEach((ch, x) => { if (ch !== '.') g[3 + i][x] = ch; }));
  if (n.mulher && v === 'F' && !doModelo) for (const y of [10, 11, 12]) [...ROSTO_MULHER[y]].forEach((ch, x) => { if (ch !== '.') g[y][x] = ch; });
  if (v === 'F' && !doModelo) {   // sobrancelha na cor da sombra da pele (não escura), boca pequena
    for (const x of n.mulher ? [] : [6, 7, 12, 13]) g[10][x] = 'k';
    if (!n.bigode && !n.barba) { g[14][9] = n.mulher ? 'x' : 'k'; g[14][10] = n.mulher ? 'x' : 'k'; }   // quem tem bigode ou barba não mostra a boca
  }
  if (v === 'S' && !doModelo) { if (!n.mulher) { g[10][13] = 'k'; g[10][14] = 'k'; } }   // nariz e boca de perfil
  if (n.sobrancelha && v === 'F') for (const x of [6, 7, 12, 13]) g[10][x] = 's';
  if (n.olhosFechados && v === 'F') { for (const x of [6, 7, 12, 13]) g[11][x] = '7'; for (const x of [6, 7, 12, 13]) g[12][x] = 'a'; g[11][6] = 'a'; g[11][13] = 'a'; }

  if (n.rosado && v === 'F' && !doModelo) { g[13][5] = 'x'; g[13][14] = 'x'; }
  if (n.capuz && v !== 'B') for (let y = 8; y <= 9; y++) for (let x = 0; x < L; x++) g[y][x] = { 7: 'g', g: 'k' }[g[y][x]] || g[y][x];   // sombra do capuz na testa
  // cabelo (ou capuz, que é a mesma região pintada com as cores da roupa)
  if (!n.modeloInteiro && !(n.rostoModelo && v === 'F')) pintar(g, regiaoCabelo(n, v, doModelo), n.capuz ? ['u', 'v', 'V', 'W'] : ['o', 's', 'h', 'H'], n.id.length);
  if (n.rostoModelo && v === 'F') rostoModeloFrente(g);
  else if (doModelo) { cabecaModelo(g, v, n.modeloInteiro, n.cabeloForma && n.cabeloForma.franja === 'tras', n.cabeloForma && (n.cabeloForma.lado || 0) > 15, n.rostoModelo, !n.mulher);
    if (n.olhosFechados && v === 'S') { g[11][14] = '7'; g[12][14] = '4'; g[12][13] = '4'; g[11][13] = '7'; g[11][12] = '7'; g[10][13] = '7'; g[10][14] = '7'; }
    if (n.modeloInteiro && v === 'F') { g[15][9] = 'x'; g[15][10] = 'x'; g[14][5] = 'x'; g[14][14] = 'x'; } }
  // barba e bigode
  if (n.barba && v !== 'B') {
    const Rb = new Set(), len = n.barba, fim = 14 + len;
    for (let y = 13; y <= fim; y++) for (let x = 0; x < L; x++) {
      if (v === 'F') { const d = Math.abs(x + 0.5 - 10), t = (y - 14) / len;
        if (y === 13 ? (d > 3.6 && d < 5.2) : d <= 4.6 * (1 - t * t * 0.8) + (y === fim ? -0.6 : 0)) Rb.add(x + ',' + y); }
      else { const t = (y - 14) / len, xa = 11 + Math.max(0, t) * 2.6, xb = 16.6 - Math.max(0, t) * 1.2;
        if (y === 13 ? (x >= 10 && x <= 11) : (x + 0.5 >= xa && x + 0.5 <= xb + 0.5)) Rb.add(x + ',' + y); }
    }
    for (const p of Rb) { const q = p.split(',').map(Number), x = q[0], y = q[1]; if (x < 0 || x >= L || y >= A) continue;
      const fora = [[1, 0], [-1, 0], [0, 1]].some(d => !Rb.has((x + d[0]) + ',' + (y + d[1])) && (g[y + d[1]] || [])[x + d[0]] === '.');
      const meio = v === 'F' ? (x === 9 || x === 10) : (x === 14);
      g[y][x] = fora || y === fim ? 'o' : y === 14 && v === 'F' ? (meio ? 'k' : (x === 8 || x === 11) ? 's' : 'H')   // bigode claro com a boca no meio
        : meio ? 'H' : x % 3 === 0 && y % 4 !== 0 ? 's' : 'h';
    }
  }
  if (n.bigode && v === 'F') for (const x of [8, 9, 10, 11]) g[14][x] = 's';   // uma linha abaixo dos olhos, para não emendar com eles
  if (n.bigode && v === 'S') { g[14][14] = 's'; g[14][15] = 's'; }
  // acessórios da cabeça
  if (n.chapeu) for (let j = 0; j < 8; j++) { const half = 1.5 + j * 1.3;   // chapéu cônico de palha
    for (let x = Math.ceil(10 - half - 0.5); x <= Math.floor(10 + half - 0.5); x++) { const d = (x + 0.5 - 10) / half;
      set(g, x, j, (j === 7 || Math.abs(d) > 0.88) ? 'p' : d < -0.3 ? '1' : d > 0.45 ? '3' : (x + j) % 3 === 0 ? '3' : '2'); } }
  if (n.gorro) {   // gorro de pano (lojista: baixo e redondo, com botão; erudito: alto, com faixa dourada)
    const alto = n.gorro === 'alto', Rg = new Set(), c0 = v === 'S' ? 9.5 : 10;
    for (let y = alto ? 0 : 2; y <= 6; y++) for (let x = 0; x < L; x++) {
      const larg = alto ? (y <= 2 ? 3.6 : 5.6) : 5.8 * Math.sqrt(Math.max(0, 1 - ((y - 6.5) / 5) ** 2));
      if (Math.abs(x + 0.5 - c0) <= larg) Rg.add(x + ',' + y); }
    pintar(g, Rg, ['D', 'D', 'G', 'I'], 1);
    if (!alto) set(g, v === 'S' ? 9 : 10, 2, 'Y'); else for (let x = 0; x < L; x++) if (g[6][x] === 'G' || g[6][x] === 'I') g[6][x] = 'Y';
  }
  if (n.faixaTesta) { for (let x = 0; x < L; x++) if (g[7][x] !== '.') g[7][x] = (x % 5 === 4) ? 'r' : 'R';
    if (v === 'B') { set(g, 9, 8, 'R'); set(g, 10, 8, 'R'); set(g, 9, 9, 'r'); set(g, 10, 10, 'R'); }
    if (v === 'S') { set(g, 3, 8, 'R'); set(g, 2, 9, 'r'); set(g, 3, 10, 'R'); } }
  if (n.tiara) { const xa = v === 'S' ? 5 : 4, xb = v === 'S' ? 16 : 15; for (let x = xa; x <= xb; x++) if (g[7][x] !== '.') g[7][x] = 'Y';
    if (v === 'F') { set(g, 9, 7, 'J'); set(g, 10, 7, 'J'); } if (v === 'S') set(g, 16, 7, 'J'); }
  if (n.grampo) for (let x = cx - 3; x <= cx + 2; x++) set(g, x, 1, x === cx - 3 || x === cx + 2 ? 'J' : 'Y');
  if (n.fitas) { if (v === 'S') { set(g, 5, 5, 'R'); set(g, 6, 5, 'R'); set(g, 6, 6, 'r'); } else for (const x of [5, 6, 13, 14]) set(g, x, 5, 'R'); }
  if (n.fitaBaixa && v === 'B') for (let x = 0; x < L; x++) if (CABELO.includes(g[21][x]) && g[21][x] !== 'o') g[21][x] = x % 4 === 3 ? 'r' : 'R';
  if (n.fitaBaixa && v === 'S') for (let x = 0; x <= 6; x++) if (CABELO.includes(g[20][x]) && g[20][x] !== 'o') g[20][x] = 'R';
  if (n.fitaCoque) for (let x = cx - 2; x <= cx + 1; x++) set(g, x, 4, 'R');
  // objetos
  if (n.cajado) { const x = v === 'S' ? 17 : 18; for (let y = 6; y <= 33; y++) set(g, x, y, y % 6 === 0 ? 'b' : 'B'); set(g, x, 3, 'J'); set(g, x - 1, 4, 'J'); set(g, x + 1, 4, 'J'); set(g, x, 4, 'K'); set(g, x, 5, 'J'); }
  if (n.espada) { if (v === 'B') { for (let i = 0; i < 12; i++) { set(g, 4 + i, 28 - i, 'D'); set(g, 5 + i, 28 - i, 'G'); } set(g, 16, 16, 'Y'); set(g, 17, 15, 'R'); set(g, 16, 15, 'Y'); }
    else if (v === 'F') { set(g, 15, 15, 'Y'); set(g, 16, 14, 'R'); set(g, 17, 13, 'R'); set(g, 16, 15, 'D'); } }
  // altura: repete linhas (mais alto; a cabeça sobe) ...
  const alto = (n.alto || []).slice().sort((a, b) => b - a); for (const y of alto) g.splice(y, 0, g[y].slice());   // o quadro fica mais alto (os pés continuam embaixo)
  // ... ou tira linhas do tronco e das pernas e desce o resto (os pés continuam no chão)
  const tirar = (n.tirar || []).slice().sort((a, b) => b - a); for (const y of tirar) g.splice(y, 1); for (let i = 0; i < tirar.length; i++) g.unshift(new Array(L).fill('.'));
  const remendo = (n.remendo || {})[v];
  if (remendo) for (const y of Object.keys(remendo)) [...remendo[y]].forEach((ch, x) => { if (ch !== '.') g[y][x] = ch === '_' ? '.' : ch; });
  return g;
}

// ---------- cores ----------
const clarear = (c, t) => c.map(v => Math.round(v + (255 - v) * t)), escurecer = (c, f) => c.map(v => Math.round(v * f));
function paleta(n) {
  const cab = n.cabelo, esc = Math.max(...cab) < 90, pe = n.pele, gorro = n.corGorro || [40, 40, 48], fita = n.fita || [206, 48, 48];
  return {
    H: clarear(cab, esc ? 0.3 : 0.4), h: esc ? clarear(cab, 0.1) : cab, s: escurecer(cab, esc ? 0.8 : 0.72), o: escurecer(cab, esc ? 0.45 : 0.42),
    7: clarear(pe, pe[0] > 200 ? 0.45 : pe[0] > 150 ? 0.3 : 0.14), g: pe, k: pe[0] > 150 ? [Math.round(pe[0] * 0.9), Math.round(pe[1] * 0.8), Math.round(pe[2] * 0.76)] : [Math.round(pe[0] * 0.7), Math.round(pe[1] * 0.66), Math.round(pe[2] * 0.64)], a: [Math.round(pe[0] * 0.78), Math.round(pe[1] * 0.6), Math.round(pe[2] * 0.52)],
    4: [63, 26, 11], e: n.olho, E: clarear(n.olho, 0.45), n: escurecer(cab, esc ? 0.6 : 0.55), x: [236, 150, 140],
    W: clarear(n.cor, 0.2), V: n.cor, v: escurecer(n.cor, 0.72), u: escurecer(n.cor, 0.4), Y: clarear(n.barra, 0.15), y: escurecer(n.barra, 0.75),
    c: n.gola || [242, 238, 230], q: [228, 222, 210], w: [180, 168, 160], P: n.faixa, 0: escurecer(n.faixa, 0.45),
    b: [63, 26, 11], B: [104, 57, 24], L: [156, 100, 54], R: fita, r: escurecer(fita, 0.66), J: [104, 196, 156], K: [200, 240, 224],
    Q: [132, 92, 60], Z: [88, 58, 40], G: gorro, D: escurecer(gorro, 0.5), I: clarear(gorro, 0.25),
    1: [232, 198, 118], 2: [200, 158, 80], 3: [152, 112, 52], p: [94, 64, 30],
  };
}

// ---------- os moradores ----------
const CLARA = [239, 199, 174], MORENA = [206, 158, 118], ESCURA = [176, 126, 92];
const NPCS = [
  { id: 'mestre', nome: '??? (velho encapuzado)', cor: [58, 64, 84], barra: [150, 140, 110], faixa: [40, 40, 50], cabelo: [232, 232, 226], pele: CLARA, olho: [70, 90, 130],
    capuz: true, cabeloForma: { franja: 'reta', lado: 20, nuca: 21 }, barba: 6, roupa: 'longo' },
  { id: 'wang_fu', nome: 'Wang Fu, lojista (gordo)', cor: [150, 96, 44], barra: [232, 186, 90], faixa: [110, 30, 26], cabelo: [44, 32, 28], pele: CLARA, olho: [70, 44, 26],
    cabeloForma: { franja: 'lado', lado: 11, nuca: 12 }, gorro: 'baixo', corGorro: [96, 30, 30], bigode: true, rosado: true, roupa: 'longo', largo: [[17, 18, 1], [19, 28, 2], [29, 33, 1]] },
  { id: 'li_hua', nome: 'Li Hua, vovó', mulher: true, cor: [110, 70, 120], barra: [220, 200, 230], faixa: [70, 40, 80], cabelo: [198, 198, 204], pele: CLARA, olho: [60, 44, 40],
    cabeloForma: { franja: 'tras', lado: 11, nuca: 12, coque: true }, grampo: true, olhosFechados: true, roupa: 'longo', tirar: [20, 30] },
  { id: 'zhang_wei', nome: 'Zhang Wei, ferreiro', cor: [72, 82, 104], barra: [150, 120, 90], faixa: [56, 44, 40], cabelo: [36, 28, 26], pele: ESCURA, olho: [40, 28, 22],
    faixaTesta: true, bigode: true, semManga: true, avental: true, roupa: 'curto' },
  { id: 'chen_bo', nome: 'Chen Bo, pescador', cor: [60, 100, 140], barra: [180, 200, 220], faixa: [72, 62, 52], cabelo: [34, 30, 28], pele: MORENA, olho: [50, 40, 30],
    cabeloForma: { franja: 'pontas', lado: 12, nuca: 13 }, chapeu: true, bigode: true, roupa: 'curto' },
  { id: 'mei_lin', nome: 'Mei Lin, menina', mulher: true, cor: [232, 130, 150], barra: [255, 220, 230], faixa: [180, 60, 90], cabelo: [52, 34, 28], pele: CLARA, olho: [120, 70, 40],
    cabeloForma: { franja: 'reta', lado: 13, nuca: 13, coques: true }, fitas: true, rosado: true, tirar: [20, 21, 22, 30], fita: [220, 60, 90] },
  { id: 'liu_yang', nome: 'Liu Yang, erudito', cor: [70, 120, 90], barra: [220, 230, 200], faixa: [40, 70, 50], cabelo: [30, 26, 26], pele: CLARA, olho: [80, 90, 100],
    cabeloForma: { franja: 'repartido', lado: 19, nuca: 20 }, gorro: 'alto', corGorro: [34, 36, 46], roupa: 'longo' },
  { id: 'zhao_xiu', nome: 'Zhao Xiu, fazendeira', mulher: true, cor: [150, 160, 70], barra: [230, 220, 160], faixa: [100, 80, 40], cabelo: [96, 58, 34], pele: MORENA, olho: [70, 100, 50],
    cabeloForma: { franja: 'repartido', lado: 12, nuca: 13, tranca: 22 }, chapeu: true, rosado: true },
  { id: 'yun_feng', nome: 'Mestra da espada (moça)', mulher: true, rostoModelo: true, cor: [228, 230, 234], barra: [70, 110, 170], faixa: [36, 46, 76], cabelo: [40, 36, 54], pele: CLARA, olho: [60, 110, 190],
    cabeloForma: { franja: 'reta', lado: 24, nuca: 25 }, fitaBaixa: true, fita: [70, 130, 210], espada: true },
  { id: 'tie_shan', nome: 'Mestre do punho (anão barbudo)', cor: [158, 96, 50], barra: [214, 132, 52], faixa: [70, 44, 30], cabelo: [150, 92, 44], pele: MORENA, olho: [50, 34, 24],
    cabeloForma: { franja: 'pontas', lado: 13, nuca: 14, coque: true }, fitaCoque: true, fita: [214, 160, 60], sobrancelha: true, barba: 7, pernasCurtas: true, semManga: true, roupa: 'curto', largo: [[17, 28, 1]], tirar: [19, 20, 21, 22, 23, 30], rosado: false,
    remendo: {
      F: { 19: '....ag777kk777ga....', 20: '...ohhhHskksHhhho...', 21: '...ohhshhsshhshho...', 22: '...ohhshhhhhhshho...',
        23: '...oshhshhhhshhso...', 24: '....oshhshhshhso....', 25: '.....oYYossoYYo.....', 26: '..acwohho..ohhowca..', 27: '..acc.oo....oo.cca..' },
    } },
  { id: 'lan_yue', nome: 'Mestre dos elementos (alto e forte)', cor: [40, 96, 104], barra: [214, 178, 82], faixa: [52, 44, 40], cabelo: [24, 20, 20], pele: [116, 78, 54], olho: [40, 26, 20],
    cabeloForma: { franja: 'tras', lado: 10, nuca: 11 }, tiara: true, semManga: true, semCamisa: true, roupa: 'curto', cajado: true, largo: [[17, 25, 2], [26, 33, 1]], alto: [19, 21, 23, 30],
    remendo: {
      F: { 16: '.......agggga.....B.', 17: '...aa7gYggggYkaa..B.', 18: '.a77g777Jkk7J7ggkaB.', 19: '.a7gk77ggYYkggkgkaB.', 20: '.aggakkkkaakkkagkaB.',
        21: '.a7gaggkggggkgagkaB.', 22: '.a7gagkkgaagkkagkaB.', 23: '.aggaggkggggkgagkaB.', 24: '.aggakgkgaagkgagkaB.' },
      B: { 16: '.......agggga.....B.', 17: '...aa7gggggggkaa..B.', 18: '.a77g77ggkkgggggkaB.', 19: '.a7gk7gkgkkgkggkkaB.', 20: '.aggaggkgkkgkgagkaB.',
        21: '.a7gagggkkkkggagkaB.', 22: '.a7gakggkkkkgkagkaB.', 23: '.aggaggkgkkgkgagkaB.', 24: '.aggagggkkkkggagkaB.' },
    } },
];

for (const t of Object.values(CRANIO)) t.forEach((l, i) => { if (l.length !== L) throw new Error('crânio linha ' + i + ': ' + l.length + ' colunas'); });
const pasta = path.join(RAIZ, 'Docs/Moradores/previas'); fs.mkdirSync(pasta, { recursive: true });
const VISTAS = ['F', 'S', 'B'];
const cores = (n, g) => { const pal = paleta(n); return g.map(l => l.map(ch => { if (ch === '.') return null; if (!pal[ch]) throw new Error('letra ' + ch + ' sem cor (' + n.id + ')'); return pal[ch]; })); };
const folhaDe = gs => { const alt = gs[0].length, f = { w: L * gs.length, h: alt, p: new Array(L * gs.length * alt).fill(null) };
  gs.forEach((g, q) => g.forEach((l, y) => l.forEach((c, x) => { if (c) f.p[y * f.w + q * L + x] = [c[0], c[1], c[2], 255]; }))); return f; };
const prontos = NPCS.map(n => { const vs = VISTAS.map(v => cores(n, morador(n, v))); B.gravar(path.join(pasta, n.id + '.png'), folhaDe(vs)); return vs; });
// Andar: 4 quadros por vista (parado, um pé, parado, o outro pé), na ordem do ArteNpc do jogo.
// Folhas: Docs/Moradores/previas/<id> Down|Right|Up.png (80 px de largura; a esquerda é o espelho da direita).
const ANDAR = NPCS.map(n => VISTAS.map((v, i) => { const qs = [0, 1, 0, -1].map(p => cores(n, morador(n, v, p)));
  B.gravar(path.join(pasta, n.id + ' ' + ['Down', 'Right', 'Up'][i] + '.png'), folhaDe(qs));
  // no jogo: Assets/Resources/Moradores/<id> <vista>.png, lidas pelo Vila/ArteNpc.cs (o .meta só é criado na 1ª vez)
  const jogo = path.join(RAIZ, 'Assets/Resources/Moradores'); fs.mkdirSync(jogo, { recursive: true });
  const arq = path.join(jogo, n.id + ' ' + ['Down', 'Right', 'Up'][i] + '.png'); B.gravar(arq, folhaDe(qs));
  if (!fs.existsSync(arq + '.meta')) fs.writeFileSync(arq + '.meta', fs.readFileSync(path.join(RAIZ, 'Assets/Resources/Pesca/Poses/Lado_0.png.meta'), 'utf8')
    .replace(/^guid: .*$/m, 'guid: ' + require('crypto').randomBytes(16).toString('hex')).replace(/isReadable: 0/, 'isReadable: 1'));
  return qs; }));
// os dois personagens principais, para comparar
const pix = (linhas, cores) => linhas.map(l => [...l].map(ch => ch === '.' ? null : cores[ch]));
const PRINCIPAIS = [[pix(MASC.FRENTE, MASC.COR), pix(MASC.DIREITA, MASC.COR), pix(MASC.COSTAS, MASC.COR)], [pix(FEM.FRENTE, FEM.NOVA), pix(FEM.LADO, FEM.NOVA), pix(FEM.COSTAS, FEM.NOVA)]];
{
  // três colunas de personagens; em cada um: frente, lado, costas. Os dois primeiros são os principais.
  const K = 6, M = 4, todos = PRINCIPAIS.concat(prontos), colunas = 3, porCol = Math.ceil(todos.length / colunas);
  const bloco = 3 * (L + M) + M * 4, W = bloco * colunas * K, H = (porCol * (A + M) + M) * K, P = { w: W, h: H, p: new Array(W * H) };
  for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) P.p[y * W + x] = [(B.hash(x / K | 0, y / K | 0) % 9 === 0) ? 104 : 96, 128, 88, 255];
  todos.forEach((vs, n) => vs.forEach((g, i) => {
    const x0 = Math.floor(n / porCol) * bloco + M * 2 + i * (L + M), base = M + (n % porCol) * (A + M), y0 = base - (g.length - A);   // alinhado pelos pés
    for (let t = -5; t < 5; t++) for (let u = 0; u < K; u++) for (let w = 0; w < K; w++) P.p[((base + 34) * K + w) * W + (x0 + 10 + t) * K + u] = [72, 100, 66, 255];
    g.forEach((l, y) => l.forEach((c, x) => { if (!c || y0 + y < 0) return; for (let u = 0; u < K; u++) for (let w = 0; w < K; w++) P.p[((y0 + y) * K + w) * W + (x0 + x) * K + u] = [c[0], c[1], c[2], 255]; })); }));
  B.gravar(path.join(RAIZ, 'Prints', 'previa_moradores_novos.png'), P);
}
// GIF do andar: cada morador com frente, lado e costas; 4 por linha.
{
  const K = 4, M = 3, porLinha = 4, bloco = 3 * (L + M) + M * 3, AL = 44, linhas = Math.ceil(NPCS.length / porLinha);
  const W = bloco * porLinha * K, H = linhas * AL * K, paleta2 = [], idx = new Map();
  const cor = c => { const k = c.join(','); if (!idx.has(k)) { idx.set(k, paleta2.length); paleta2.push(c); } return idx.get(k); };
  const quadros = [];
  for (let t = 0; t < 4; t++) {
    const img = new Uint8Array(W * H);
    for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) img[y * W + x] = cor([(B.hash(x / K | 0, y / K | 0) % 9 === 0) ? 104 : 96, 128, 88]);
    ANDAR.forEach((vs, n) => vs.forEach((qs, i) => { const g = qs[t], x0 = (n % porLinha) * bloco + M * 2 + i * (L + M), y0 = Math.floor(n / porLinha) * AL + (AL - 2 - g.length);
      for (let u = -5; u < 5; u++) for (let a2 = 0; a2 < K; a2++) for (let b2 = 0; b2 < K; b2++) img[((y0 + g.length - 2) * K + b2) * W + (x0 + 10 + u) * K + a2] = cor([72, 100, 66]);
      g.forEach((l, y) => l.forEach((c, x) => { if (!c || y0 + y < 0) return; const k = cor([c[0], c[1], c[2]]); for (let a2 = 0; a2 < K; a2++) for (let b2 = 0; b2 < K; b2++) img[((y0 + y) * K + b2) * W + (x0 + x) * K + a2] = k; })); }));
    quadros.push(img);
  }
  fs.writeFileSync(path.join(RAIZ, 'Prints', 'previa_moradores_andar.gif'), ANI.gif(W, H, quadros, paleta2, 16));
  fs.copyFileSync(path.join(RAIZ, 'Prints', 'previa_moradores_andar.gif'), path.join(pasta, '_andar_todos.gif'));
  fs.copyFileSync(path.join(RAIZ, 'Prints', 'previa_moradores_novos.png'), path.join(pasta, '_folha_todos.png'));
}
console.log('ok', NPCS.length, 'moradores');

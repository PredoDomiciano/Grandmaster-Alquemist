// Meditação no mapa: pose sentada em lótus dos três personagens e os efeitos em volta (formação no chão, flor de luz,
// partículas de cada reino, coluna e onda do avanço). Rodar na raiz:
//   node Docs/Cultivo/gerador/meditacao.js            só a prévia (Docs/Cultivo/previas/meditacao.png)
//   node Docs/Cultivo/gerador/meditacao.js --assets   grava em Assets/Resources/Cultivo
// Pose: célula 32x40 com o pivô no meio (pés 1 unidade abaixo, como o resto). Da cabeça ao peito é o próprio desenho do
// personagem parado (assim nunca destoa); olhos fechados e pernas cruzadas são desenhados aqui. 2 quadros: respiração.
const fs = require('fs'), path = require('path'), crypto = require('crypto');
const RAIZ = path.resolve(__dirname, '../../..'), B = require('../../Escolas/gerador/base.js');
const hex = s => [0, 2, 4].map(k => parseInt(s.substr(k, 2), 16)).concat(255);
const nova = (w, h) => ({ w, h, p: new Array(w * h).fill(null) });
const set = (T, x, y, c) => { x = Math.round(x); y = Math.round(y); if (x >= 0 && y >= 0 && x < T.w && y < T.h) T.p[y * T.w + x] = c; };

// ---------- pose sentada ----------
// O contorno; R r l roupa (meio, sombra, luz); G g barra dourada/enfeite; K k pele; P p calça; B pé.
const PERNAS = [
  '.....ORRRRRRRRRRRRO.....',
  '....ORRlRRRRRRRRRrrO....',
  '...ORRrORGGGGGGGOrRrO...',
  '..OGKKOORRRRRRRROOKKGO..',
  '.OORKKRRRRRRRRRRRRKKrOO.',
  'OPPROORRRrOOOOrRRROORppO',
  'OPPPPPPPOOBBBBOOPPPPPppO',
  '.OPPPPPOBBBOOBBBOPPPppO.',
  '..OOOOOOOOOOOOOOOOOOOO..'];
const PERSONAGENS = [
  { pasta: 'MCFem', pre: 'MCF', saida: 'Poses', w: 20, dx: 6, dy: 2, corte: 23,
    cor: { O: '0e071b', R: '2d4079', r: '231b32', l: '216f9b', G: 'c2e7eb', g: '7d9cc5', K: 'feebd8', k: 'efc7ae', P: 'c2e7eb', p: '7d9cc5', B: '3f1a0b' } },
  { pasta: 'MCMasc', pre: 'MCM', saida: 'PosesMasc', w: 32, dx: 0, dy: 0, corte: 25,
    cor: { O: '460e1e', R: 'b2282c', r: '7c1826', l: 'd84a3e', G: 'f2c652', g: 'ba8226', K: 'feebd8', k: 'efc7ae', P: '4a4058', p: '383046', B: '683918' } },
  { pasta: 'MCFemPrata', pre: 'MCFP', saida: 'PosesFemPrata', w: 32, dx: 0, dy: 0, corte: 25,
    cor: { O: '460e18', R: 'b02830', r: '7a1824', l: 'dc5446', G: 'e8be5c', g: 'a07428', K: 'feebd8', k: 'efc7ae', P: 'faf8f0', p: 'b4a8a0', B: '60506e' } },
];
// Olhos fechados: tudo que é olho (linhas e colunas medidas no desenho) vira pele, com um traço de cílio embaixo.
function fecharOlhos(T, dy, linhas, colunas, escuro) {
  const pele = hex('feebd8');
  for (const [x0, x1] of colunas) { for (let y = linhas[0]; y <= linhas[1]; y++) for (let x = x0; x <= x1; x++) set(T, x, y + dy, pele); for (let x = x0; x <= x1; x++) set(T, x, linhas[1] + dy, escuro); }
}
const OLHOS = {   // na célula 32x40: linhas e colunas dos dois olhos
  MCFem: [[14, 16], [[12, 13], [18, 19]]], MCMasc: [[15, 16], [[12, 13], [18, 19]]], MCFemPrata: [[14, 16], [[12, 13], [18, 19]]] };
function sentado(p, quadro) {
  const folha = B.lerPNG(path.join(RAIZ, 'Assets/Sprites', p.pasta, 'Idle', `Animation ${p.pre} Idle.png`)), T = nova(32, 40);
  const desce = 37 - (p.corte + p.dy) - PERNAS.length, sobe = quadro ? 1 : 0;   // respirando o corpo sobe 1 px
  const cor = {}; for (const k in p.cor) cor[k] = hex(p.cor[k]);
  const topo = p.corte + p.dy + desce;   // linha do desenho onde começam as pernas
  // cabeça, cabelo e peito
  for (let y = 0; y < p.corte; y++) for (let x = 0; x < p.w; x++) { const c = folha.p[y * folha.w + x]; if (c) set(T, x + p.dx, y + p.dy + desce - sobe, c); }
  const [L, C] = OLHOS[p.pasta]; fecharOlhos(T, desce - sobe, L, C, hex(p.pasta === 'MCFem' ? '0e071b' : '6a4a52'));
  if (sobe) for (let x = 0; x < 32; x++) { const c = T.p[(topo - 2) * 32 + x]; if (c) set(T, x, topo - 1, c); }
  PERNAS.forEach((l, y) => [...l].forEach((ch, x) => { if (ch !== '.') set(T, x + 4, topo - 1 + y, cor[ch]); }));
  return T;
}

// ---------- efeitos (branco/cinza: o jogo pinta com a cor do reino) ----------
const BC = a => [255, 255, 255, a];
// Formação no chão: dois anéis, oito trigramas e a estrela de oito pontas girando, vista em 3/4 (achatada). 8 quadros = 45°.
const TRI = ['111', '110', '101', '100', '000', '001', '010', '011'];
function formacao(q) {
  const W = 72, H = 36, T = nova(W, H), giro = q * Math.PI / 32;
  for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) {
    const dx = x - 35.5, dy = (y - 17.5) * 2, r = Math.hypot(dx, dy); if (r > 35.5) continue;
    const a = ((Math.atan2(dy, dx) - giro) / (Math.PI / 4) + 16) % 8, i = Math.floor(a), f = (a - i - 0.5) * (Math.PI / 4) * r;
    let al = 0;
    if (r > 33.4) al = 255; else if (r > 20.4 && r < 22.2) al = 235;
    else if (r >= 23.6 && r < 32.4) { const k = Math.floor((r - 23.6) / 3), d = (r - 23.6) % 3; if (d < 1.7 && Math.abs(f) < 6.5 && !(TRI[i][Math.min(2, k)] === '0' && Math.abs(f) < 1.3)) al = 225; else al = 34; }
    else if (r <= 20.4) { const b = ((Math.atan2(dy, dx) + giro) / (Math.PI / 4) + 16) % 1, raio = 19.5 * (1 - Math.abs(b - 0.5) * 1.15); al = Math.abs(r - raio) < 1.1 ? 190 : r < 4 ? 160 : 30; }
    else al = 26;
    set(T, x, y, BC(al));
  }
  return T;
}
// Flor de luz por baixo de quem medita, abrindo em 4 quadros.
function flor(q, frente) {
  const T = nova(56, 24), ab = [0.35, 0.62, 0.85, 1][q], L = frente ? [[-1.3, 19, 4], [1.3, 19, 4], [-0.9, 15, 4.6], [0.9, 15, 4.6], [-0.32, 11, 4.8], [0.32, 11, 4.8]] : [[-1.15, 22, 4], [1.15, 22, 4], [-0.6, 18, 4.6], [0.6, 18, 4.6], [0, 16, 4.6]];
  for (const [ang, comp, larg] of L) { const a = ang * ab, cx = 27.5 + a * 6, by = frente ? 22 : 19; for (let y = 0; y < 24; y++) for (let x = 0; x < 56; x++) { const dx = x - cx, dy = by - y, u = dx * Math.sin(a) + dy * Math.cos(a), v = dx * Math.cos(a) - dy * Math.sin(a); if (u < 0 || u > comp) continue; const t = u / comp, w = larg * Math.sin(Math.PI * Math.pow(t, 0.7)); if (Math.abs(v) > w) continue; const borda = w - Math.abs(v) < 1; const g = frente ? 1 : 0.78, c = Math.round((borda ? 255 : 190 + t * 50) * g); set(T, x, y, [c, c, c, borda ? 255 : 150]); } }
  return T;
}
// Partícula de cada reino: folha de Qi, gota de sangue, fio de tendão, lasca de osso e estrela dos meridianos.
const PARTES = [
  ['...aa', '..aba', '.abba', 'aabb.', 'ca...'], ['..a..', '..a..', '.aba.', 'abbba', 'abbca', '.aca.'],
  ['a......', '.ab....', '..bab..', '....ba.', '......a'], ['...a.', '..ab.', '.abb.', 'abbc.', 'abc..', '.c...'],
  ['...a...', '...a...', '..aba..', 'aabbbaa', '..aba..', '...a...', '...a...']];
function parte(i) { const L = PARTES[i], T = nova(L[0].length, L.length), C = { a: [225, 225, 225, 255], b: [255, 255, 255, 255], c: [150, 150, 150, 255] }; L.forEach((l, y) => [...l].forEach((c, x) => { if (c !== '.') set(T, x, y, C[c]); })); return T; }
// Brilho macio em degraus, coluna de luz e onda no chão (6 quadros abrindo).
function brilho() { const T = nova(64, 64); for (let y = 0; y < 64; y++) for (let x = 0; x < 64; x++) { const d = Math.hypot(x - 31.5, y - 31.5) / 32, v = Math.max(0, 1 - d) ** 1.3 * 6, m = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]][y % 4][x % 4] / 16, q = Math.floor(v + m * 0.9); if (q > 0) set(T, x, y, BC(q * 26)); } return T; }
function coluna() { const T = nova(40, 112); for (let y = 0; y < 112; y++) for (let x = 0; x < 40; x++) { const a = 1 - Math.abs(x - 19.5) / 20, sobe = Math.min(1, y / 46), m = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]][y % 4][x % 4] / 16, q = Math.floor(a * sobe * 6 + m * 0.9); if (q > 0) set(T, x, y, BC(Math.min(255, q * 38))); } return T; }
function onda(q) { const T = nova(96, 48), R = 10 + q * 7.4, al = [255, 240, 214, 176, 128, 70][q]; for (let y = 0; y < 48; y++) for (let x = 0; x < 96; x++) { const r = Math.hypot(x - 47.5, (y - 23.5) * 2), d = Math.abs(r - R); if (d < 1.4) set(T, x, y, BC(al)); else if (r < R && d < 6) set(T, x, y, BC(Math.round(al * (1 - d / 6) * 0.4))); } return T; }

// ---------- gravar ----------
const tira = L => { const T = nova(L[0].w * L.length, L[0].h); L.forEach((q, i) => q.p.forEach((c, k) => { if (c) T.p[Math.floor(k / q.w) * T.w + i * q.w + k % q.w] = c; })); return T; };
const N = (n, f) => Array.from({ length: n }, (_, i) => f(i));
const poses = []; for (const p of PERSONAGENS) for (const q of [0, 1]) poses.push([`${p.saida}/Medita_${q}`, sentado(p, q)]);
const pecas = [['Formacao', tira(N(8, formacao))], ['Flor_Tras', tira(N(4, q => flor(q, false)))], ['Flor_Frente', tira(N(4, q => flor(q, true)))], ['Brilho', brilho()], ['Coluna', coluna()], ['Onda', tira(N(6, onda))], ...N(5, i => ['Parte_' + (i + 1), parte(i)])];
if (process.argv.includes('--assets')) {
  const D = path.join(RAIZ, 'Assets/Resources/Cultivo'), guid = () => crypto.randomBytes(16).toString('hex'), pasta = fs.readFileSync(path.join(RAIZ, 'Assets/Resources/Pesca.meta'), 'utf8');
  const molde = fs.readFileSync(path.join(RAIZ, 'Assets/Resources/Escolas/Poses/Baixo_Palma.png.meta'), 'utf8');
  for (const d of [D, ...PERSONAGENS.map(p => path.join(D, p.saida))]) { fs.mkdirSync(d, { recursive: true }); if (!fs.existsSync(d + '.meta')) fs.writeFileSync(d + '.meta', pasta.replace(/^guid: \w+/m, 'guid: ' + guid())); }
  for (const [n, T] of [...poses, ...pecas]) { const a = path.join(D, n + '.png'); B.gravar(a, T); if (!fs.existsSync(a + '.meta')) fs.writeFileSync(a + '.meta', molde.replace(/^guid: \w+/m, 'guid: ' + guid()).replace(/Baixo_Palma/g, path.basename(n)).replace(/spritePivot: \{x: 0\.5, y: 0\.48\d+\}/, 'spritePivot: {x: 0.5, y: 0.5}')); }
  console.log(poses.length + pecas.length, 'peças gravadas em Resources/Cultivo');
}
// prévia ampliada sobre a grama
const todas = [...poses, ...pecas].map(x => x[1]), E = 4, W = 330 * E, F = { w: W, h: 250 * E, p: new Array(W * 250 * E).fill([70, 110, 66, 255]) }; let ox = 2, oy = 2, alt = 0;
for (const s of todas) { if (ox + s.w > 328) { ox = 2; oy += alt + 3; alt = 0; } for (let y = 0; y < s.h * E; y++) for (let x = 0; x < s.w * E; x++) { const c = s.p[Math.floor(y / E) * s.w + Math.floor(x / E)], k = (oy * E + y) * W + ox * E + x; if (c && k < F.p.length && x + ox * E < W) { const b = F.p[k], a = c[3] / 255; F.p[k] = [0, 1, 2].map(i => Math.round(b[i] + (c[i] - b[i]) * a)).concat(255); } } ox += s.w + 3; alt = Math.max(alt, s.h); }
fs.mkdirSync(path.join(RAIZ, 'Docs/Cultivo/previas'), { recursive: true }); B.gravar(path.join(RAIZ, 'Docs/Cultivo/previas/meditacao.png'), F);

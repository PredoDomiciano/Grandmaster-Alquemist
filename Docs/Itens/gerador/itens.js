// Materiais da mochila (gemas, minérios, partes dos bichos, colheitas, sementes e mutantes).
//   node Docs/Itens/gerador/itens.js            só a prévia (Docs/Itens/previas/itens.png)
//   node Docs/Itens/gerador/itens.js --assets   grava por cima dos PNGs do jogo e a lista Docs/Itens/lista.txt
//   (os menus Arte*.cs consultam a lista pela ArteItens.Nova e não redesenham estes)
const fs = require('fs'), path = require('path');
const RAIZ = path.resolve(__dirname, '../../..'), B = require('../../Escolas/gerador/base.js');
const { P, I, SEMENTES, SACO } = require('./desenhos.js');
const pal = n => P[n].split(' ').map(h => [0, 2, 4].map(k => parseInt(h.substr(k, 2), 16)));
const escuro = c => [Math.round(c[0] * .42 + 8), Math.round(c[1] * .36 + 5), Math.round(c[2] * .44 + 12)];

function desenhar(it) {
  const R = { 1: pal(it.r || 'pedra'), a: pal(it.s || 'ouro'), A: pal(it.t || 'folha') };
  const cor = ch => ch === '.' ? null : ch === 'w' ? [255, 255, 255] : /\d/.test(ch) ? R[1][ch - 1] : /[a-e]/.test(ch) ? R.a[ch.charCodeAt(0) - 97] : R.A[ch.charCodeAt(0) - 65];
  const L = Math.max(...it.m.map(l => l.length)), A = it.m.length, T = { w: 16, h: 16, p: new Array(256).fill(null) };
  if (L > 14 || A > 14) it.aviso = `${L}x${A}`;
  const ox = Math.max(0, Math.floor((16 - L) / 2)), oy = Math.max(0, Math.ceil((16 - A) / 2));
  it.m.forEach((l, y) => [...l].forEach((ch, x) => { const c = cor(ch); if (c && x + ox < 16 && y + oy < 16) T.p[(y + oy) * 16 + x + ox] = [...c, 255]; }));
  return contornar(T);
}
// Contorno no tom escuro da parte vizinha (a mais escura das encostadas).
function contornar(T) {
  const o = T.p.slice(), soma = c => c[0] + c[1] + c[2];
  for (let y = 0; y < 16; y++) for (let x = 0; x < 16; x++) {
    if (T.p[y * 16 + x]) continue;
    let v = null;
    for (const [a, b] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) {
      const X = x + a, Y = y + b; if (X < 0 || Y < 0 || X > 15 || Y > 15) continue;
      const c = T.p[Y * 16 + X]; if (c && (!v || soma(c) < soma(v))) v = c;
    }
    if (v && soma(v) < 765) o[y * 16 + x] = [...escuro(v), 255];
  }
  return { w: 16, h: 16, p: o };
}
// Planta mutante: as mesmas formas em carmim/roxo, com veios acesos e faíscas.
const TONS_MUTANTE = [[34, 6, 36], [84, 10, 62], [152, 20, 78], [222, 52, 92], [255, 170, 168]];
function mutante(T) {
  const o = T.p.map((c, i) => {
    if (!c) return null;
    const l = (c[0] * .35 + c[1] * .45 + c[2] * .2) / 255, x = i % 16, y = i >> 4, k = Math.min(3.999, l * l * 2.1 + l * 2), a = Math.floor(k), f = k - a;
    if (l > .3 && (x * 2 + y * 3 + ((x * y) >> 2)) % 17 === 0) return [255, 150, 236, 255];
    return [...TONS_MUTANTE[a].map((v, j) => Math.round((v + (TONS_MUTANTE[a + 1][j] - v) * f) * .84 + c[j] * .16)), 255];
  });
  for (const [x, y] of [[1, 2], [14, 4], [2, 13], [13, 12]]) if (!o[y * 16 + x]) o[y * 16 + x] = [255, 120, 190, 255];
  return { w: 16, h: 16, p: o };
}

const BASICAS = /^(ArrozJade|ErvaLua|Ginseng|LingzhiPurpura|LotusCarmesim|Bambu)_Icone/;
function lugar(n) {
  if (n === 'Pedra' || n === 'Madeira') return 'Assets/Sprites/Ferramentas/Icone_' + n;
  if (n === 'Madeira_Antiga') return 'Assets/Sprites/Reinos/' + n;
  if (/^(Cristal|Cristal_Maior|Nucleo_[12]|Essencia_Sangue)$/.test(n)) return 'Assets/Sprites/Inimigos/Icones/' + n;
  if (BASICAS.test(n)) return 'Assets/Tiles/Art/Natureza Chinesa/Plantas/' + n;
  if (/_Icone_/.test(n)) return 'Assets/Tiles/Art/Rompimento/Icones/' + n;
  return 'Assets/Tiles/Art/Mina Xianxia/Drops/' + n;
}
const todos = [];
for (const n in I) { todos.push([lugar(n), desenhar(I[n])]); if (I[n].aviso) console.log('passou de 14x14:', n, I[n].aviso); }
for (const n in SEMENTES) { const [r, s, t] = SEMENTES[n]; todos.push([lugar(n + '_Icone_Semente'), desenhar({ r, s, t, m: SACO })]); }
for (const n in I) if (/_Icone_Colheita$/.test(n)) todos.push([`Assets/Sprites/Reinos/Mutantes/Item_${n.replace('_Icone_Colheita', '')}_Mutante`, mutante(desenhar(I[n]))]);

const E = 5, C = 14, cel = 18 * E, W = C * cel, H = Math.ceil(todos.length / C) * cel, f = { w: W, h: H, p: new Array(W * H).fill([44, 30, 26, 255]) };
todos.forEach(([, s], i) => {
  const ox = (i % C) * cel + E, oy = Math.floor(i / C) * cel + E;
  for (let y = 0; y < 16 * E; y++) for (let x = 0; x < 16 * E; x++) { const c = s.p[Math.floor(y / E) * 16 + Math.floor(x / E)]; if (c) f.p[(oy + y) * W + ox + x] = c; }
});
fs.mkdirSync(path.join(RAIZ, 'Docs/Itens/previas'), { recursive: true });
B.gravar(path.join(RAIZ, 'Docs/Itens/previas/itens.png'), f);
if (process.argv.includes('--assets')) {
  for (const [a, s] of todos) {
    const arq = path.join(RAIZ, a + '.png');
    if (!fs.existsSync(arq)) { console.log('não existe:', a); continue; }
    B.gravar(arq, s);
  }
  fs.writeFileSync(path.join(RAIZ, 'Docs/Itens/lista.txt'), todos.map(t => t[0] + '.png').join('\n') + '\n');
}
console.log(todos.length, 'ícones', process.argv.includes('--assets') ? 'gravados' : '(prévia)');

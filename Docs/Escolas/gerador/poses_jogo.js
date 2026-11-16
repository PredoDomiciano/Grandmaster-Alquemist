// Poses das escolas para o jogo (dela e dele), nas 3 vistas (Baixo, Cima, Lado; o lado
// esquerdo é o direito espelhado no jogo). Parte dos quadros do ataque com a espada
// (Assets/Sprites/<MCFem|MCMasc>/Attack, células 96x96) e:
//  - tira a espada: some toda cor que só existe nas folhas de ataque (lâmina, rastro,
//    cabo dourado e borla) e não nas de andar/parado;
//  - acha a mão (o pixel de pele mais longe do corpo, para o lado do braço esticado);
//  - desenha o que a pose pede: punho (Soco1/Soco2), palma aberta (Palma), as pernas
//    do chute (Chute) ou o cajado com a joia (Cajado).
// Os quadros ficam no mesmo lugar da célula do ataque, então o pivô é o mesmo
// (0,5; 0,4896) e ela não "pula" ao trocar de animação.
//
// Uso (na raiz do projeto):  node Docs/Escolas/gerador/poses_jogo.js
// Saída: Assets/Resources/Escolas/Poses/<Vista>_<Pose>.png (dela), .../PosesMasc/ (dele), .../PosesFemPrata/ (feminina nova)
//        e a prévia Prints/previa_poses_escolas.png (linha de cima ela, de baixo ele;
//        em cada vista: Soco1, Soco2, Palma, Chute, Cajado).
// O .meta de cada quadro só é criado na primeira vez (não apagar: o guid é a ligação).
const fs = require('fs'), path = require('path'), crypto = require('crypto');
const B = require('./base.js');
const RAIZ = path.join(__dirname, '..', '..', '..');
const SPR = path.join(RAIZ, 'Assets', 'Sprites');

const PERSONAGENS = [
  { pasta: 'MCFem', pre: 'MCF', saida: 'Poses' },
  { pasta: 'MCMasc', pre: 'MCM', saida: 'PosesMasc' },
  { pasta: 'MCFemPrata', pre: 'MCFP', saida: 'PosesFemPrata' },   // feminina de cabelo prateado (folhas do feminina_acoes.js)
];
// Vista do jogo -> folha de ataque e quadros com o braço esticado (soco 1 e soco 2).
const VISTAS = {
  Baixo: { folha: 'down', s1: 1, s2: 5 },
  Cima: { folha: 'up', s1: 5, s2: 1 },
  Lado: { folha: 'right', s1: 2, s2: 2 },
};
const POSES = ['Soco1', 'Soco2', 'Palma', 'Chute', 'Cajado'];
const C = 96;

const CONTORNO = [14, 7, 27];
const PELE = [254, 235, 216], PELE_MEIO = [239, 199, 174], PELE_SOMBRA = [217, 158, 134];
const MADEIRA = [122, 80, 42], MADEIRA_CLARA = [168, 116, 64], MADEIRA_ESC = [64, 38, 20];
const JOIA = [150, 205, 255], JOIA_ESC = [52, 92, 160];

const chave = c => c.slice(0, 3).join(',');
const ehPele = c => c && c[0] > 185 && c[1] > 110 && c[2] > 80 && c[0] > c[2] + 20 && c[0] - c[1] < 80;
const px = (s, x, y) => (x >= 0 && y >= 0 && x < s.w && y < s.h) ? s.p[y * s.w + x] : null;
const pinta = (s, x, y, c) => { if (x >= 0 && y >= 0 && x < s.w && y < s.h) s.p[y * s.w + x] = c ? [c[0], c[1], c[2], 255] : null; };
const copia = s => ({ w: s.w, h: s.h, p: s.p.slice() });

function acharArquivo(dir, nome) {
  const f = fs.readdirSync(dir).find(a => a.toLowerCase() === nome.toLowerCase());
  if (!f) throw new Error('não achei ' + nome + ' em ' + dir);
  return path.join(dir, f);
}
function recorte(im, x0, y0, w, h) {
  const s = { w, h, p: new Array(w * h).fill(null) };
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) {
    const xx = x0 + x, yy = y0 + y;
    if (xx >= 0 && yy >= 0 && xx < im.w && yy < im.h) s.p[y * w + x] = im.p[yy * im.w + xx];
  }
  return s;
}

// Cores do corpo = tudo o que aparece andando ou parado.
function coresDoCorpo(p) {
  const cores = new Set();
  for (const sub of ['Walking', 'Idle']) {
    const dir = path.join(SPR, p.pasta, sub);
    for (const f of fs.readdirSync(dir)) if (f.endsWith('.png')) for (const c of B.lerPNG(path.join(dir, f)).p) if (c) cores.add(chave(c));
  }
  return cores;
}

function semEspada(q, corpo) {
  const s = copia(q);
  for (let i = 0; i < s.p.length; i++) if (s.p[i] && !corpo.has(chave(s.p[i]))) s.p[i] = null;
  // Pixels soltos (pontinhas de rastro que tinham cor do corpo).
  for (let k = 0; k < 2; k++) for (let y = 0; y < s.h; y++) for (let x = 0; x < s.w; x++) {
    if (!px(s, x, y)) continue;
    let viz = 0; for (const [a, b] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) if (px(s, x + a, y + b)) viz++;
    if (viz === 0) pinta(s, x, y, null);
  }
  // Ilhas pequenas separadas do corpo (pedaços do rastro): fica só a maior mancha.
  const marca = new Int32Array(s.w * s.h).fill(-1); const tamanhos = [];
  for (let i = 0; i < s.p.length; i++) {
    if (!s.p[i] || marca[i] >= 0) continue;
    const id = tamanhos.length; let n = 0; const pilha = [i]; marca[i] = id;
    while (pilha.length) {
      const j = pilha.pop(); n++; const x = j % s.w, y = (j / s.w) | 0;
      for (const [a, b] of [[1, 0], [-1, 0], [0, 1], [0, -1], [1, 1], [-1, -1], [1, -1], [-1, 1]]) {
        const xx = x + a, yy = y + b; if (xx < 0 || yy < 0 || xx >= s.w || yy >= s.h) continue;
        const k = yy * s.w + xx; if (s.p[k] && marca[k] < 0) { marca[k] = id; pilha.push(k); }
      }
    }
    tamanhos.push(n);
  }
  const maior = tamanhos.indexOf(Math.max(...tamanhos));
  for (let i = 0; i < s.p.length; i++) if (s.p[i] && marca[i] !== maior) s.p[i] = null;
  return s;
}

// Linha dos pés e meio dos pés.
function pes(s) {
  let fundo = -1;
  for (let y = s.h - 1; y >= 0 && fundo < 0; y--) for (let x = 0; x < s.w; x++) if (px(s, x, y)) { fundo = y; break; }
  let soma = 0, n = 0;
  for (let y = fundo - 2; y <= fundo; y++) for (let x = 0; x < s.w; x++) if (px(s, x, y)) { soma += x; n++; }
  return { pe: fundo, cx: Math.round(soma / n) };
}
function meioCorpo(s) {
  let soma = 0, n = 0;
  for (let y = 0; y < s.h; y++) for (let x = 0; x < s.w; x++) if (px(s, x, y)) { soma += x; n++; }
  return soma / n;
}
// A mão: o pixel de pele mais longe do meio do corpo.
function mao(s) {
  const meio = meioCorpo(s); let melhor = null, dist = -1;
  for (let y = 0; y < s.h; y++) for (let x = 0; x < s.w; x++) {
    if (!ehPele(px(s, x, y))) continue;
    const d = Math.abs(x - meio) + y * 0.01;
    if (d > dist) { dist = d; melhor = [x, y]; }
  }
  return { x: melhor[0], y: melhor[1], lado: melhor[0] >= meio ? 1 : -1 };
}

// Punho fechado 4x4 com contorno, luz em cima/esquerda.
function punho(s, cx, cy) {
  for (let a = -3; a <= 2; a++) for (let b = -3; b <= 2; b++) pinta(s, cx + a, cy + b, CONTORNO);
  for (let a = -2; a <= 1; a++) for (let b = -2; b <= 1; b++) pinta(s, cx + a, cy + b, PELE_MEIO);
  for (let a = -2; a <= 0; a++) pinta(s, cx + a, cy - 2, PELE);
  pinta(s, cx - 2, cy - 1, PELE);
  pinta(s, cx + 1, cy + 1, PELE_SOMBRA); pinta(s, cx, cy + 1, PELE_SOMBRA); pinta(s, cx + 1, cy, PELE_SOMBRA);
  pinta(s, cx, cy - 1, PELE_SOMBRA);   // vão entre os dedos
}
// Palma aberta: mais alta, dedos para cima.
function palma(s, cx, cy) {
  for (let a = -2; a <= 2; a++) for (let b = -5; b <= 2; b++) pinta(s, cx + a, cy + b, CONTORNO);
  for (let a = -1; a <= 1; a++) for (let b = -4; b <= 1; b++) pinta(s, cx + a, cy + b, PELE_MEIO);
  for (let b = -4; b <= 0; b++) pinta(s, cx - 1, cy + b, PELE);
  pinta(s, cx + 1, cy + 1, PELE_SOMBRA); pinta(s, cx + 1, cy, PELE_SOMBRA); pinta(s, cx, cy - 4, PELE);
  pinta(s, cx + 2, cy - 1, CONTORNO); pinta(s, cx - 2, cy - 1, CONTORNO);
}

// Cores das pernas tiradas do próprio quadro (calça e bota).
function corMaisComum(s, y0, y1, x0, x1) {
  const conta = {};
  for (let y = y0; y <= y1; y++) for (let x = x0; x <= x1; x++) {
    const c = px(s, x, y); if (!c) continue; const k = chave(c);
    if (k === chave(CONTORNO)) continue; conta[k] = (conta[k] || 0) + 1;
  }
  const k = Object.keys(conta).sort((a, b) => conta[b] - conta[a])[0];
  return k ? k.split(',').map(Number) : [80, 40, 40];
}
const claro = (c, t) => c.map(v => Math.round(v + (255 - v) * t));
const escuro = (c, k) => c.map(v => Math.round(v * k));

function perna(s, x, y0, y1, calca) {   // perna em pé, 2 px de largura com contorno
  for (let y = y0; y <= y1; y++) { pinta(s, x - 1, y, CONTORNO); pinta(s, x, y, calca); pinta(s, x + 1, y, escuro(calca, 0.8)); pinta(s, x + 2, y, CONTORNO); }
}
function bota(s, x0, y0, w, h, cor) {
  for (let a = -1; a <= w; a++) for (let b = -1; b <= h; b++) pinta(s, x0 + a, y0 + b, CONTORNO);
  for (let a = 0; a < w; a++) for (let b = 0; b < h; b++) pinta(s, x0 + a, y0 + b, b === 0 ? claro(cor, 0.35) : a === w - 1 ? escuro(cor, 0.75) : cor);
}

function chute(base, vista) {
  const s = copia(base);
  const { pe, cx } = pes(s);
  const calca = corMaisComum(s, pe - 5, pe - 3, cx - 5, cx + 5);
  const corBota = corMaisComum(s, pe - 1, pe, cx - 5, cx + 5);
  // Apaga as pernas (da barra da roupa até o chão).
  for (let y = pe - 5; y <= pe; y++) for (let x = cx - 9; x <= cx + 9; x++) pinta(s, x, y, null);
  const cintura = pe - 6;
  if (vista === 'Lado') {
    // Perna de apoio um pouco para trás, a do chute esticada para a frente na altura da cintura.
    perna(s, cx - 3, cintura, pe - 2, calca); bota(s, cx - 5, pe - 1, 5, 2, corBota);
    for (let x = cx; x <= cx + 10; x++) { pinta(s, x, cintura - 2, CONTORNO); pinta(s, x, cintura - 1, calca); pinta(s, x, cintura, escuro(calca, 0.85)); pinta(s, x, cintura + 1, CONTORNO); }
    bota(s, cx + 11, cintura - 2, 3, 4, corBota);
  } else if (vista === 'Baixo') {
    // De frente: uma perna no chão e a outra levantada vindo na direção de quem olha (bota maior e mais alta).
    perna(s, cx - 3, cintura, pe - 2, calca); bota(s, cx - 5, pe - 1, 4, 2, corBota);
    perna(s, cx + 2, cintura, cintura + 2, calca);
    bota(s, cx + 1, cintura + 2, 6, 4, corBota);
    for (let a = 1; a <= 4; a++) pinta(s, cx + 1 + a, cintura + 5, claro(corBota, 0.5));   // sola aparecendo
  } else {
    // De costas: a perna do chute sobe e a bota some atrás do corpo; fica a de apoio.
    perna(s, cx - 3, cintura, pe - 2, calca); bota(s, cx - 5, pe - 1, 4, 2, corBota);
    perna(s, cx + 2, cintura, cintura + 1, calca); bota(s, cx + 1, cintura + 2, 4, 2, corBota);
  }
  return s;
}

function joia(s, x, y) {
  for (let a = -2; a <= 2; a++) for (let b = -2; b <= 2; b++) if (Math.abs(a) + Math.abs(b) <= 3) pinta(s, x + a, y + b, CONTORNO);
  for (let a = -1; a <= 1; a++) for (let b = -1; b <= 1; b++) pinta(s, x + a, y + b, Math.abs(a) + Math.abs(b) <= 1 ? JOIA : JOIA_ESC);
  pinta(s, x - 1, y - 1, [255, 255, 255]); pinta(s, x + 1, y + 1, JOIA_ESC);
}
function cajado(base, m, vista) {
  const s = copia(base);
  if (vista === 'Lado') {
    // Apontando para a frente na altura da mão.
    for (let x = m.x - 7; x <= m.x + 13; x++) { pinta(s, x, m.y - 2, CONTORNO); pinta(s, x, m.y - 1, MADEIRA_CLARA); pinta(s, x, m.y, MADEIRA); pinta(s, x, m.y + 1, CONTORNO); }
    // Garras de madeira segurando a joia.
    pinta(s, m.x + 14, m.y - 3, MADEIRA_ESC); pinta(s, m.x + 14, m.y + 2, MADEIRA_ESC);
    punho(s, m.x + 1, m.y);
    joia(s, m.x + 16, m.y - 0);
  } else {
    // De frente/de costas: o cajado em pé na mão do braço esticado.
    const x = m.x + m.lado;
    for (let y = m.y - 15; y <= m.y + 9; y++) { pinta(s, x - 1, y, CONTORNO); pinta(s, x, y, MADEIRA_CLARA); pinta(s, x + 1, y, MADEIRA); pinta(s, x + 2, y, CONTORNO); }
    pinta(s, x - 1, m.y - 16, MADEIRA_ESC); pinta(s, x + 2, m.y - 16, MADEIRA_ESC);
    joia(s, x, m.y - 18);
    punho(s, x, m.y);
  }
  return s;
}

function novoGuid() { return crypto.randomBytes(16).toString('hex'); }
function garantirPasta(dir, metaModelo) {
  if (!fs.existsSync(dir)) fs.mkdirSync(dir, { recursive: true });
  if (!fs.existsSync(dir + '.meta')) fs.writeFileSync(dir + '.meta', fs.readFileSync(metaModelo, 'utf8').replace(/^guid: .*$/m, 'guid: ' + novoGuid()));
}
const META_PASTA = path.join(RAIZ, 'Assets', 'Resources', 'Pesca.meta');
const META_QUADRO = path.join(RAIZ, 'Assets', 'Resources', 'Pesca', 'Poses', 'Baixo_0.png.meta');
function gravarQuadro(arquivo, nome, s) {
  B.gravar(arquivo, s);
  if (fs.existsSync(arquivo + '.meta')) return;
  const meta = fs.readFileSync(META_QUADRO, 'utf8')
    .replace(/^guid: .*$/m, 'guid: ' + novoGuid())
    .replace(/Baixo_0/g, nome)
    .replace(/spritePivot: \{x: 0\.5, y: 0\.5\}/, 'spritePivot: {x: 0.5, y: 0.489583}');
  fs.writeFileSync(arquivo + '.meta', meta);
}

const todas = [];   // [personagem][vista][pose]
const raizEscolas = path.join(RAIZ, 'Assets', 'Resources', 'Escolas');
garantirPasta(raizEscolas, META_PASTA);
for (const p of PERSONAGENS) {
  const corpo = coresDoCorpo(p);
  const dirSaida = path.join(raizEscolas, p.saida);
  garantirPasta(dirSaida, META_PASTA);
  const linha = [];
  for (const [vista, v] of Object.entries(VISTAS)) {
    const folha = B.lerPNG(acharArquivo(path.join(SPR, p.pasta, 'Attack'), `${p.pre} attack ${v.folha}.png`));
    const q1 = semEspada(recorte(folha, v.s1 * C, 0, C, C), corpo);
    const q2 = semEspada(recorte(folha, v.s2 * C, 0, C, C), corpo);
    const m1 = mao(q1), m2 = mao(q2);
    const soco1 = copia(q1); punho(soco1, m1.x + m1.lado, m1.y);
    const soco2 = copia(q2);
    if (vista === 'Lado') punho(soco2, m2.x + 2, m2.y + 2);   // de lado, o 2º soco sai mais baixo e mais longe
    else punho(soco2, m2.x + m2.lado, m2.y);
    const pal = copia(q1); palma(pal, m1.x + m1.lado, m1.y);
    const quadros = { Soco1: soco1, Soco2: soco2, Palma: pal, Chute: chute(q1, vista), Cajado: cajado(q1, m1, vista) };
    for (const nome of POSES) gravarQuadro(path.join(dirSaida, `${vista}_${nome}.png`), `${vista}_${nome}`, quadros[nome]);
    linha.push(POSES.map(n => quadros[n]));
    console.log(p.pasta, vista, 'mão', m1.x, m1.y, m1.lado > 0 ? 'direita' : 'esquerda');
  }
  todas.push(linha);
}

// Prévia: cada quadro recortado em volta do corpo, ampliado 4x.
const K = 4, CW = 52, CH = 50, X0 = 22, Y0 = 22;
const W = 3 * POSES.length * CW * K + 2 * 10 * K, H = todas.length * CH * K;
const F = { w: W, h: H, p: new Array(W * H).fill([88, 110, 80, 255]) };
todas.forEach((linha, r) => linha.forEach((vista, vi) => vista.forEach((s, i) => {
  const ox = (vi * POSES.length + i) * CW * K + vi * 10 * K, oy = r * CH * K;
  for (let y = 0; y < CH; y++) for (let x = 0; x < CW; x++) {
    const c = px(s, X0 + x, Y0 + y); const fundo = (x === 0 || y === 0) ? [70, 90, 64, 255] : null;
    if (!c && !fundo) continue;
    for (let a = 0; a < K; a++) for (let b = 0; b < K; b++) F.p[(oy + y * K + b) * W + ox + x * K + a] = c || fundo;
  }
})));
B.gravar(path.join(RAIZ, 'Prints', 'previa_poses_escolas.png'), F);
console.log('ok: Prints/previa_poses_escolas.png');

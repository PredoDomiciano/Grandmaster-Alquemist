// Todas as animações da personagem feminina de cabelo prateado (prévia, nada vai para Assets):
// parada, andar, correr, segurando item (parada e andando), dano, queda, machado, enxada,
// picareta, regador e ataque de espada, nas vistas frente (Down), lado (Right) e costas (Up);
// a esquerda é o espelho do lado.
//
// Como é feito: o modelo parado do feminina.js é desmontado em peças (cabeça com o cabelo,
// tronco sem braços, braços, pernas). Os braços das poses novas e as ferramentas são
// desenhados por código a partir de pontos (ombro → cotovelo → mão; mão + direção da
// ferramenta), com contorno na cor escura de cada material e luz vindo de cima/esquerda.
// Assim cada quadro é só uma lista de números (ver as tabelas ANDAR, MACHADO, ESPADA...).
//
// Saídas:
//   Docs/Personagem/feminina/FEM <animação> <Down|Right|Up|Left>.png   folhas no tamanho de célula da jogadora
//   Prints/previa_feminina_movimento.gif e .png   parada, andar, correr, segurando, dano, queda
//   Prints/previa_feminina_ferramentas.gif e .png machado, enxada, picareta, regador, espada
// Rodar na raiz do projeto: node Docs/Personagem/gerador/feminina_acoes.js
const fs = require('fs'), path = require('path');
const B = require('../../Escolas/gerador/base.js');
const RAIZ = path.join(__dirname, '..', '..', '..');

// ---------- modelo (lido do feminina.js, que não é um módulo) ----------
const fonte = fs.readFileSync(path.join(__dirname, 'feminina.js'), 'utf8');
const trecho = fonte.slice(fonte.indexOf('const NOVA'), fonte.indexOf('// ---------- A jogadora atual'));
const { NOVA, FRENTE, COSTAS, LADO } = new Function(trecho + '; return { NOVA, FRENTE, COSTAS, LADO };')();
const COR = {
  ...NOVA,
  M: [156, 100, 52], N: [86, 50, 26],                    // cabo de madeira e contorno
  P: [128, 134, 164],                                       // metal escuro da picareta vista de frente
  S: [190, 198, 216], T: [246, 248, 252], K: [80, 86, 112], // metal, fio brilhante, contorno
  E: [96, 150, 156], F: [160, 210, 208], H: [44, 80, 92],   // regador
  b: [80, 170, 230], c: [196, 236, 252],                 // água
  Q: [236, 244, 255],                                    // rastro do golpe
  W: [255, 255, 255],                                    // piscar branco do dano
  L: [150, 132, 168], d: [70, 58, 86],                   // brilho do sapato e sapato da perna de trás (corrida do Pedro)
};

// ---------- camadas: Map "x,y" -> letra, em coordenadas do modelo (20x36) ----------
const K_ = (x, y) => x + ',' + y;
const xy = k => k.split(',').map(Number);
function deTexto(linhas, filtro, dx = 0, dy = 0) {
  const c = new Map();
  linhas.forEach((s, y) => [...s].forEach((ch, x) => { if (ch !== '.' && (!filtro || filtro(x, y, ch))) c.set(K_(x + dx, y + dy), ch); }));
  return c;
}
function mover(c, dx, dy) { const r = new Map(); for (const [k, v] of c) { const [x, y] = xy(k); r.set(K_(x + dx, y + dy), v); } return r; }
function juntar(...cs) { const r = new Map(); for (const c of cs) if (c) for (const [k, v] of c) r.set(k, v); return r; }
function contornar(c, ch) {
  const novos = [];
  for (const k of c.keys()) { const [x, y] = xy(k); for (const [i, j] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) if (!c.has(K_(x + i, y + j))) novos.push(K_(x + i, y + j)); }
  for (const k of novos) c.set(k, ch);
  return c;
}
function disco(c, cx, cy, r, ch) {
  for (let y = Math.floor(cy - r - 1); y <= Math.ceil(cy + r); y++) for (let x = Math.floor(cx - r - 1); x <= Math.ceil(cx + r); x++)
    if ((x + 0.5 - cx) ** 2 + (y + 0.5 - cy) ** 2 <= r * r) c.set(K_(x, y), ch);
}
function tubo(c, pts, r, ch) {
  for (let i = 0; i + 1 < pts.length; i++) {
    const [x0, y0] = pts[i], [x1, y1] = pts[i + 1], n = Math.max(1, Math.ceil(Math.hypot(x1 - x0, y1 - y0) * 4));
    for (let s = 0; s <= n; s++) disco(c, x0 + (x1 - x0) * s / n, y0 + (y1 - y0) * s / n, r, ch);
  }
}
// Luz de cima/esquerda: borda de cima/esquerda clara, de baixo/direita escura.
function sombrear(c, claro, meio, escuro) {
  const r = new Map();
  for (const k of c.keys()) {
    const [x, y] = xy(k);
    const cima = !c.has(K_(x, y - 1)) || !c.has(K_(x - 1, y)), baixo = !c.has(K_(x, y + 1)) || !c.has(K_(x + 1, y));
    r.set(k, cima ? claro : baixo ? escuro : meio);
  }
  return r;
}
// Gira uma camada em volta de (cx, cy), vizinho mais próximo (pixel art não borra).
function girar(c, cx, cy, graus) {
  const t = graus * Math.PI / 180, co = Math.cos(t), si = Math.sin(t), r = new Map();
  let x0 = 1e9, y0 = 1e9, x1 = -1e9, y1 = -1e9;
  for (const k of c.keys()) { const [x, y] = xy(k);
    for (const [a, b] of [[x, y], [x + 1, y], [x, y + 1], [x + 1, y + 1]]) {
      const X = cx + (a - cx) * co - (b - cy) * si, Y = cy + (a - cx) * si + (b - cy) * co;
      x0 = Math.min(x0, X); x1 = Math.max(x1, X); y0 = Math.min(y0, Y); y1 = Math.max(y1, Y); } }
  for (let y = Math.floor(y0); y <= Math.ceil(y1); y++) for (let x = Math.floor(x0); x <= Math.ceil(x1); x++) {
    const qx = x + 0.5 - cx, qy = y + 0.5 - cy, v = c.get(K_(Math.floor(cx + qx * co + qy * si), Math.floor(cy - qx * si + qy * co)));
    if (v) r.set(K_(x, y), v);
  }
  return r;
}
// Rabo de cavalo ao vento: a tira que pende (colunas 0–4 a partir da linha 5) é redesenhada ao longo de
// uma curva que sai da fita inclinada "graus" para trás e vai caindo até a ponta (pixel art, sem borrar).
function curvar(c, graus) {
  const r = new Map(), PASSO = 0.2; let x = 2.5, y = 5;
  for (let d = 0; d <= 18; d += PASSO) {
    const t = d / 18, ang = graus * (1.15 - 0.75 * t * t) * Math.PI / 180;   // perto da fita mais deitado, a ponta cai
    const dx = -Math.sin(ang), dy = Math.cos(ang);                          // direção ao longo do cabelo
    for (let u = -2.5; u <= 2.5; u += PASSO) {
      const v = c.get(K_(Math.floor(2.5 + u), Math.floor(5 + d)));
      if (v) r.set(K_(Math.floor(x + dy * u), Math.floor(y - dx * u)), v);
    }
    x += dx * PASSO; y += dy * PASSO;
  }
  return r;
}
const norm = d => { const l = Math.hypot(d[0], d[1]); return [d[0] / l, d[1] / l]; };

// =====================================================================
// PEÇAS DO MODELO
// =====================================================================
// Frente e costas: nas linhas 22–27 o tronco ocupa só estas colunas; o resto são os braços.
const FAIXA = { 22: [6, 13], 23: [7, 12], 24: [7, 12], 25: [6, 13], 26: [6, 13], 27: [5, 14] };
const ehBraco = (x, y) => !!FAIXA[y] && (x < FAIXA[y][0] || x > FAIXA[y][1]);
const ehCabeca = (x, y, ch) => y <= 15 || (y <= 24 && 'ABCD'.includes(ch));   // cabeça + cabelo que desce pelas costas/ombros
// De lado, o braço (linhas 20–26, colunas 10–14) cobre o tronco; este é o tronco por baixo dele.
const LADO_SEM_BRACO = LADO.map((s, y) => {
  const novo = { 20: 'OZYYYYYYXO', 21: 'OZYYYYYXO', 22: '.OYYYYXO', 23: '.OnneenO', 24: '.OYYYYXO', 25: 'OZYYYYYXO', 26: 'OZYYYYYXO' }[y];
  return novo ? s.slice(0, 7) + novo + '.'.repeat(20 - 7 - novo.length) : s;
});
const ehRabo = (x, y, ch) => x <= 4 && y >= 5 && y <= 24 && 'ABCD'.includes(ch);
// De costas o cabelo cobre o manto; preenche o manto por baixo para o cabelo poder balançar sem abrir buraco.
function preencher(tronco, costas) {
  if (!costas) return tronco;
  for (let y = 16; y <= 24; y++) { const xs = [...tronco.keys()].map(xy).filter(p => p[1] === y).map(p => p[0]); if (!xs.length) continue;
    for (let x = Math.min(...xs); x <= Math.max(...xs); x++) if (!tronco.has(K_(x, y))) tronco.set(K_(x, y), y === 23 ? 'n' : 'Y'); }
  return tronco;
}
function pecas(modelo, lado) {
  const corpo = lado ? LADO_SEM_BRACO : modelo;
  return {
    cabeca: deTexto(corpo, (x, y, ch) => y <= 28 && ehCabeca(x, y, ch) && !(lado && ehRabo(x, y, ch))),
    rabo: lado ? deTexto(corpo, ehRabo) : null,   // parte que pende do rabo de cavalo (gira e balança)
    tronco: preencher(deTexto(corpo, (x, y, ch) => y <= 28 && !ehCabeca(x, y, ch) && (lado || !ehBraco(x, y))), modelo === COSTAS),
    bracoE: lado ? deTexto(LADO, (x, y) => y >= 20 && y <= 26 && x >= 10 && x <= 14) : deTexto(modelo, (x, y) => ehBraco(x, y) && x < 10),
    bracoD: lado ? null : deTexto(modelo, (x, y) => ehBraco(x, y) && x >= 10),
    pernas: deTexto(corpo, (x, y) => y >= 29),
  };
}
const PECAS = { frente: pecas(FRENTE, false), costas: pecas(COSTAS, false), lado: pecas(LADO, true) };
const OLHOS_FECHADOS = {
  frente: [[6, 12, 'k'], [7, 12, 'k'], [12, 12, 'k'], [13, 12, 'k'], [6, 13, 'm'], [7, 13, 'm'], [12, 13, 'm'], [13, 13, 'm'], [7, 14, 'k'], [12, 14, 'k']],
  lado: [[13, 12, 'k'], [14, 12, 'k'], [13, 13, 'm'], [14, 13, 'm'], [14, 14, 'k']],
  costas: [],
};
// Ombros (onde nascem os braços desenhados por código).
const OMBRO = { e: [5, 21.5], d: [15, 21.5], f: [12, 20.5], t: [9.5, 20.5] };

// Pernas de lado (linhas 29–33), desenhadas por quadro.
const PL_PASSO = ['.......mpqmmqwm.....', '......mpqm..mqwm....', '.....mqqm....mqwm...', '....nvvvn....nvvvn..', '....nvvn......nvvvn.'];
const PL_CORRE = ['.......mpqmmqqwm....', '....mmpqm...mqqwm...', '...nvmqm.....mqwm...', '...nvvn.......nvvvn.', '....nn.........nvvvn'];
const PL_NO_AR = ['........mpqqqwm.....', '.......mpqmmqwm.....', '......mqwm.mqwnn....', '.....nvvn..nvvvn....', '.....nvn............'];

// =====================================================================
// BRAÇO E FERRAMENTAS DESENHADOS POR CÓDIGO
// =====================================================================
// pts = ombro, (cotovelo), mão. escuro = braço do outro lado do corpo (mais na sombra).
// Devolve a manga e a mão separadas (a mão pode ficar por cima da cabeça com a manga por trás).
function braco(pts, escuro) {
  const H = pts[pts.length - 1], P = pts[pts.length - 2], u = norm([H[0] - P[0], H[1] - P[1]]);
  const pulso = [H[0] - u[0] * 1.3, H[1] - u[1] * 1.3], linha = [...pts.slice(0, -1), pulso];
  const m = new Map(); tubo(m, linha, 0.85, 'Y');
  // Luz pelo lado do tubo: a metade virada para cima/esquerda clareia, a outra escurece.
  const manga = new Map();
  for (const k of m.keys()) {
    const [x, y] = xy(k), cx = x + 0.5, cy = y + 0.5; let melhor = null;
    for (let i = 0; i + 1 < linha.length; i++) {
      const [ax, ay] = linha[i], [bx, by] = linha[i + 1], vx = bx - ax, vy = by - ay;
      const t = Math.max(0, Math.min(1, ((cx - ax) * vx + (cy - ay) * vy) / (vx * vx + vy * vy || 1)));
      const ox = cx - (ax + vx * t), oy = cy - (ay + vy * t), d = Math.hypot(ox, oy);
      if (!melhor || d < melhor.d) melhor = { d, luz: -(ox + oy) / Math.SQRT2 };
    }
    const luz = melhor.luz;
    manga.set(k, escuro ? (luz > 0.3 ? 'Y' : 'X') : luz > 0.3 ? 'Z' : luz < -0.3 ? 'X' : 'Y');
  }
  for (const k of manga.keys()) { const [x, y] = xy(k); if (Math.hypot(x + 0.5 - pulso[0], y + 0.5 - pulso[1]) < 1.1) manga.set(k, escuro ? 'U' : 'u'); }
  contornar(manga, 'O');
  const mao = new Map(); disco(mao, H[0], H[1], 1.05, escuro ? 'l' : 'j');
  if (!escuro) { let topo = null; for (const k of mao.keys()) { const [x, y] = xy(k); if (!topo || x + y < topo[0] + topo[1]) topo = [x, y]; } mao.set(K_(...topo), 'k'); }
  contornar(mao, escuro ? 'i' : 'l');
  return { manga, mao };
}
// Ferramentas desenhadas pixel a pixel em duas posições: de pé (ponta para cima) e na diagonal (ponta para
// cima/direita). As outras 6 direções saem girando de 90 em 90 graus, que não deforma o desenho.
// 'a' = pixel onde fica a mão. A lâmina fica do lado horário do cabo (lado: -1 espelha).
const FERR_PE = {
  machado: { a: [2, 10], p: ['.NNKKK..', '.NMSSTK.', '.NMSSSTK', '.NMSSSTK', '.NMSSTK.', '.NMKKK..', ...Array(6).fill('.NMN....'), '..N.....'] },
  enxada: { a: [2, 10], p: ['.NKKKKK.', '.NMSSSTK', '.NMKKKK.', ...Array(9).fill('.NMN....'), '..N.....'] },
  picareta: { a: [5, 10], p: ['..KKKKKKK..', '.KTSSSSSTK.', 'KTKKNMNKKTK', 'KK..NMN..KK', ...Array(8).fill('....NMN....'), '.....N.....'] },
  espada: { a: [2, 11], p: ['..KK..', ...Array(9).fill('.KTSK.'), 'UuuuuU', '.UrrU.', '.UrrU.', '..uu..'] },
};
// As mesmas ferramentas vistas de frente (batendo na direção de quem olha ou para longe), usadas ao sul e ao
// norte, no mesmo desenho das ferramentas da jogadora atual (Assets/Sprites/MCFem/Axe|Pick|Hoe Down e Up):
// altas, estreitas e de cabo comprido. Machado = lâmina alta vista pelo fio; picareta = espigão comprido e mais
// escuro, com o olho mais largo na base; enxada = trapézio, larga na ponta e afinando até o cabo.
// Só a cabeça é desenhada aqui, apontando para cima (c = coluna do cabo); o cabo é montado por código.
// Cabeças baixas e largas em cabo curto foram recusadas (pareciam martelo e mangual).
const FERR_FRENTE = {
  machado: { c: 2, p: ['..K..', '.KTK.', 'KSTSK', 'KSTSK', 'KSTSK', 'KSTSK', 'KSTSK', '.KKK.'] },
  picareta: { c: 2, p: ['..K..', '.KTK.', '.KPK.', '.KPK.', '.KPK.', '.KPK.', 'KKPKK', 'KPPPK', '.KKK.'] },
  enxada: { c: 3, p: ['KKKKKKK', 'KTTTTTK', 'KSSSSSK', '.KSSSK.', '..KSK..', '..KKK..'] },
};
function ferramentaFrente(f) {
  const base = FERR_FRENTE[f.tipo], larg = base.p[0].length, n = 10 - (f.curto || 0), cima = f.dir[1] < 0;
  const cabo = Array(n).fill('.'.repeat(base.c - 1) + 'NMN' + '.'.repeat(larg - base.c - 2)), ponta = '.'.repeat(base.c) + 'N' + '.'.repeat(larg - base.c - 1);
  // para cima: cabeça, cabo, ponta do cabo (mão 2 px acima da ponta); para baixo é o mesmo desenho de cabeça para baixo
  const emPe = [...base.p, ...cabo, ponta], linhas = cima ? emPe : emPe.slice().reverse(), ay = cima ? base.p.length + n - 2 : 2;
  return deTexto(linhas, null, Math.floor(f.mao[0]) - base.c, Math.floor(f.mao[1]) - ay);
}
const FERR_DIAG = {
  machado: { a: [2, 6], p: ['.......NK...', '......NMSK..', '.....NMSSSK.', '....NMNSSSTK', '...NMN.KSTTK', '..NMN...KTK.', '.NMN.....K..', 'NMN.........', 'NN..........'] },
  enxada: { a: [2, 6], p: ['.......NK...', '......NMSK..', '.....NMKSSK.', '....NMN.KSTK', '...NMN...KTK', '..NMN.....K.', '.NMN........', 'NMN.........', 'NN..........'] },
  picareta: { a: [2, 9], p: ['.....KK......', '....KTSK.....', '....KKSSK....', '......KSSK...', '......NMSSK..', '.....NMNKSSK.', '....NMN..KSTK',
    '...NMN....KTK', '..NMN......K.', '.NMN.........', 'NMN..........', 'NN...........'] },
  espada: { a: [2, 11], p: (() => {   // lâmina de 2 px na diagonal, guarda dourada atravessada, cabo vermelho
    const lam = new Map(); for (let i = 0; i <= 8; i++) { lam.set(K_(4 + i, 9 - i), 'T'); lam.set(K_(5 + i, 9 - i), 'S'); } contornar(lam, 'K');
    const cabo = new Map([[K_(2, 11), 'r'], [K_(1, 12), 'r']]); contornar(cabo, 'U'); cabo.set(K_(0, 13), 'u');
    const guarda = new Map([[K_(2, 8), 'u'], [K_(2, 9), 'u'], [K_(3, 10), 'u'], [K_(4, 11), 'u'], [K_(5, 11), 'u']]);
    return juntar(cabo, lam, guarda); })() },
};
// f = { tipo: machado|enxada|picareta|espada, mao: [x,y], dir: [dx,dy] (vai para a mais próxima das 8 direções),
//       lado: -1 espelha a lâmina, curto: n tira n px do cabo (ferramenta vindo na direção de quem olha) }
function ferramenta(f) {
  const d = ((Math.round(Math.atan2(f.dir[0], -f.dir[1]) / (Math.PI / 4)) % 8) + 8) % 8, diag = d % 2 === 1, giros = d >> 1;
  if (f.frente && FERR_FRENTE[f.tipo]) return ferramentaFrente(f);
  const base = (diag ? FERR_DIAG : FERR_PE)[f.tipo]; let [ax, ay] = base.a, linhas = base.p;
  if (!diag && f.curto) { linhas = linhas.slice(); linhas.splice(ay - f.curto, f.curto); ay -= f.curto; }
  const origem = linhas instanceof Map ? linhas : deTexto(linhas), c = new Map(), mx = Math.floor(f.mao[0]), my = Math.floor(f.mao[1]);
  for (const [k, ch] of origem) {
    let [x, y] = xy(k); x -= ax; y -= ay;
    if (f.lado === -1) { if (diag) [x, y] = [-y, -x]; else x = -x; }
    for (let g = 0; g < giros; g++) [x, y] = [-y, x];
    c.set(K_(mx + x, my + y), ch);
  }
  return c;
}
// Regador desenhado de lado (bico para a direita); a alça (2,1) fica na mão.
const REGADOR = ['.HHH.......', 'H...H......', 'HHHHHH.....', 'HFFFEEH...H', 'HFEEEEHH.HH', 'HFEEEEEHHH.', 'HFEEEEEH...', '.HHHHHH....'];
function regador(mao, graus, agua) {
  let c = deTexto(REGADOR, null, Math.floor(mao[0]) - 2, Math.floor(mao[1]) - 1);   // posição inteira (a camada usa pixels inteiros)
  c = girar(c, mao[0], mao[1], graus);
  if (agua) {   // gotas saindo do bico e caindo
    const t = graus * Math.PI / 180, bx = 10.5 - 2, by = 3.5 - 1;
    const sx = mao[0] + bx * Math.cos(t) - by * Math.sin(t), sy = mao[1] + bx * Math.sin(t) + by * Math.cos(t);
    const ux = Math.cos(t), uy = Math.sin(t);
    for (let s = 1; s <= agua; s++) {
      const x = sx + ux * s * 0.8, y = sy + uy * s * 0.8 + s * s * 0.12;
      if (s % 3 !== 0) c.set(K_(Math.floor(x), Math.floor(y)), s % 2 ? 'c' : 'b');
      if (s > 3 && s % 2 === 0) c.set(K_(Math.floor(x) + (s % 4 ? 1 : -1), Math.floor(y) + 1), 'b');
    }
  }
  return c;
}
// Regador visto de frente (bico virado para quem olha) ou por trás; a alça (4,0) fica na mão.
const REGADOR_FRENTE = ['..HHHHH..', '.H.....H.', '.HHHHHHH.', 'HFFEEEEEH', 'HFEHHHEEH', 'HFEHcHEEH', 'HFEHHHEEH', '.HHHHHHH.'];
const REGADOR_COSTAS = ['..HHHHH..', '.H.....H.', '.HHHHHHH.', 'HFFEEEEEH', 'HFEEEEEEH', 'HFEEEEEEH', 'HFEEEEEEH', '.HHHHHHH.'];
function regadorFrente(mao, agua, costas) {   // a água cai para baixo (frente) ou some para cima, adiante dela (costas)
  const mx = Math.floor(mao[0]), my = Math.floor(mao[1]), c = deTexto(costas ? REGADOR_COSTAS : REGADOR_FRENTE, null, mx - 4, my);
  for (let n = 1; n <= agua; n++) { if (n % 3 === 0) continue;
    c.set(K_(mx + (n % 4 === 1 ? -1 : n % 4 === 2 ? 1 : 0), costas ? my - 1 - n : my + 7 + n), n % 2 ? 'c' : 'b'); }
  return c;
}
// Rastro do golpe: arco em volta de (cx, cy) do ângulo a0 (fim fino) até a1 (ponta grossa, junto da ferramenta).
function rastro({ cx, cy, r0, r1, a0, a1 }) {
  const c = new Map();
  for (let y = Math.floor(cy - r1 - 1); y <= cy + r1 + 1; y++) for (let x = Math.floor(cx - r1 - 1); x <= cx + r1 + 1; x++) {
    const dx = x + 0.5 - cx, dy = y + 0.5 - cy, d = Math.hypot(dx, dy), a = Math.atan2(dy, dx) * 180 / Math.PI;
    const t = (a - a0) / (a1 - a0); if (t < 0 || t > 1) continue;
    if (d <= r1 && d >= r1 - (r1 - r0) * (0.25 + 0.75 * t)) c.set(K_(x, y), 'Q');
  }
  return c;
}

// =====================================================================
// MONTAGEM DE UM QUADRO
// =====================================================================
// o = { dy (corpo inteiro sobe/desce, + desce), cdx/cdy (só a cabeça), olhos: 'fechados',
//       pe/pd (frente/costas: quanto a perna esquerda/direita sobe), pernas (lado: desenho das linhas 29–33),
//       e/d (frente/costas) ou f/t (lado, braço de cá e de lá): número = braço do modelo deslocado (+ desce),
//         [dx, dy] = deslocado nas duas direções, lista de pontos = braço desenhado (ombro, cotovelo, mão), null = escondido;
//       ferr (ferramenta), atras (ferramenta atrás da cabeça), rastro, regador: {mao, graus, agua, atras} }
// Braço caído que balança v px (frente/costas). A manga continua presa no ombro: descendo, a linha de cima dela se
// repete até o ombro; e a coluna entre o braço e a cintura é fechada com o contorno (senão abria um buraco ali e o
// braço parecia solto do corpo, visto pelo Diogo em 17/12).
function balancar(peca, v, dy) {
  const r = mover(peca, 0, dy + v), xs = [...peca.keys()].map(k => xy(k)[0]), dentro = Math.min(...xs) < 10 ? 6 : 13;
  for (const [k, ch] of peca) { const [x, y] = xy(k); if (y === 22) for (let n = 0; n < v; n++) r.set(K_(x, y + n + dy), ch); }
  for (const y of [23, 24]) if (!r.has(K_(dentro, y + dy))) r.set(K_(dentro, y + dy), 'O');
  return r;
}
function quadro(vista, o = {}) {
  const P = PECAS[vista], lado = vista === 'lado', dy = o.dy || 0;
  let cabeca = P.cabeca;
  if (o.olhos === 'fechados') { cabeca = new Map(cabeca); for (const [x, y, ch] of OLHOS_FECHADOS[vista]) cabeca.set(K_(x, y), ch); }
  // Cabelo solto: abre = mechas da frente abrem n px; balanco = cabelo das costas vai n px para o lado (a ponta mais).
  if (!lado && (o.abre || o.balanco)) cabeca = new Map([...cabeca].map(([k, v]) => { const [x, y] = xy(k); if (y < 16) return [k, v];
    const b = o.balanco || 0, dx = o.abre ? (x < 10 ? -o.abre : o.abre) : y >= 20 ? b : Math.abs(b) > 1 ? Math.sign(b) : 0;
    return [K_(x + dx, y), v]; }));
  const inc = lado ? (o.inclina || 0) : 0, cdx = (o.cdx || 0) + inc;   // inclina (lado): cabeça n px à frente, peito a metade
  cabeca = mover(cabeca, cdx, dy + (o.cdy || 0));
  // Rabo de cavalo (lado): gira para trás em volta da fita (graus) e acompanha a cabeça.
  const rabo = lado ? mover(o.rabo ? curvar(P.rabo, o.rabo) : P.rabo, cdx, dy + (o.cdy || 0)) : null;
  const tronco = inc ? new Map([...mover(P.tronco, 0, dy)].map(([k, v]) => { const [x, y] = xy(k); return [K_(x + (y - dy <= 19 ? Math.ceil(inc / 2) : 0), y), v]; })) : mover(P.tronco, 0, dy);
  const esticar = m => { const r = new Map(m); let topo = 1e9; for (const k of m.keys()) topo = Math.min(topo, xy(k)[1]);
    for (const [k, v] of m) { const [x, y] = xy(k); if (y === topo) for (let n = 1; n <= 3; n++) r.set(K_(x, y - n), v); } return r; };
  let pernas;
  if (o.baixo) pernas = deTexto(o.baixo, null, 1, 24 + dy);                        // lado: manto de baixo + pernas desenhados por quadro
  else if (o.pernasFC) pernas = deTexto(o.pernasFC.p, null, 4, o.pernasFC.y);      // frente/costas: pernas desenhadas
  else if (lado) pernas = o.pernas ? deTexto(o.pernas, null, 0, 29) : P.pernas;
  else if (!o.pernasFC) pernas = juntar(esticar(mover(new Map([...P.pernas].filter(([k]) => xy(k)[0] <= 9)), 0, -(o.pe || 0))),
    esticar(mover(new Map([...P.pernas].filter(([k]) => xy(k)[0] >= 10)), 0, -(o.pd || 0))));
  // As pernas continuam por baixo do manto quando o corpo sobe (senão abre um vão); no ar (o.ar) sobem junto.
  if (lado && !o.baixo) pernas = esticar(o.ar ? mover(pernas, 0, dy) : pernas);
  const desloca = p => p.map(([x, y], i) => [x + (i === 0 ? Math.ceil(inc / 2) : 0), y + dy]);
  // Cada braço vira { manga, mao }. o.maos: 'sobre' = mangas atrás da cabeça e mãos por cima dela
  // (braços erguidos, como a jogadora segurando algo); 'escondidas' = mãos também atrás da cabeça.
  const umBraco = (v, peca, escuro) => {
    if (v === null) return null;
    if (v === undefined || typeof v === 'number') return { manga: lado || !v ? mover(peca, 0, dy + (v || 0)) : balancar(peca, v, dy) };
    if (v.p) return { manga: deTexto(v.p, null, v.x + inc, v.y + dy) };             // braço em peça desenhada (corrida)
    if (typeof v[0] === 'number') return { manga: mover(peca, v[0], dy + v[1]) };
    return braco(desloca(v), escuro);
  };
  const bracos = lado ? [Array.isArray(o.t) ? braco(desloca(o.t), true) : null, umBraco(o.f, P.bracoE, false)]
    : [umBraco(o.e, P.bracoE, vista === 'costas'), umBraco(o.d, P.bracoD, false)];
  let mangas = juntar(...bracos.map(b => b && b.manga)), maos = juntar(...bracos.map(b => b && b.mao));
  if (o.semMaos) maos = new Map();   // costas: o antebraço e a mão ficam escondidos na frente do corpo
  let troncoF = o.baixo ? new Map([...tronco].filter(([k]) => xy(k)[1] - dy < 24)) : tronco;
  if (!lado && o.dx) {   // o corpo pende para o lado; a barra do manto não acompanha
    mangas = mover(mangas, o.dx, 0); maos = mover(maos, o.dx, 0); cabeca = mover(cabeca, o.dx, 0);
    troncoF = new Map([...troncoF].map(([k, v]) => { const [x, y] = xy(k); return y - dy >= 26 ? [k, v] : [K_(x + o.dx, y), v]; }));
  }
  const ferr = o.ferr ? ferramenta({ ...o.ferr, mao: [o.ferr.mao[0], o.ferr.mao[1] + dy] }) : null;
  const ras = o.rastro ? mover(rastro(o.rastro), 0, dy) : null;
  const reg = !o.regador ? null : o.regador.frente ? regadorFrente([o.regador.mao[0], o.regador.mao[1] + dy], o.regador.agua, vista === 'costas')
    : regador([o.regador.mao[0], o.regador.mao[1] + dy], o.regador.graus, o.regador.agua);
  const regAtras = o.regador && o.regador.atras;
  const antesCabeca = o.maos === 'sobre' ? [mangas] : o.maos === 'escondidas' ? [mangas, maos] : [];
  const depois = o.maos === 'sobre' ? [maos] : o.maos === 'escondidas' ? [] : [mangas, maos];
  if (lado) {   // o braço de lá (t) fica sempre atrás do corpo, menos a mão erguida; o rastro passa por trás dela
    const t = bracos[0], f = bracos[1];
    const fAntes = o.maos ? [f && f.manga, o.maos === 'escondidas' && f && f.mao] : [];
    const fDepois = o.maos === 'sobre' ? [f && f.mao, t && t.mao] : o.maos ? [] : [f && f.manga, f && f.mao];
    const outraMao = o.mao ? deTexto(dele(o.mao.p), null, o.mao.x + inc, o.mao.y + dy) : null;
    return juntar(ras, rabo, outraMao, t && t.manga, !o.maos && t && t.mao, o.atras && ferr, regAtras && reg, pernas, troncoF, ...fAntes, cabeca,
      !o.atras && ferr, !regAtras && reg, ...fDepois);
  }
  return juntar(o.atras && ras, o.atras && ferr, regAtras && reg, pernas, troncoF, ...antesCabeca, cabeca,
    !o.atras && ras, !o.atras && ferr, !regAtras && reg, ...depois);
}
const branco = c => { const r = new Map(); for (const k of c.keys()) r.set(k, 'W'); return r; };

// =====================================================================
// AS ANIMAÇÕES (cada quadro é uma lista de números)
// =====================================================================
const V = ['frente', 'lado', 'costas'];
const por3 = fn => Object.fromEntries(V.map(v => [v, fn(v)]));
const CORPO = { w: 24, h: 46, ox: 2, oy: 10 };   // célula das animações sem ferramenta (folga para braço e cabelo)
const FERR = { w: 96, h: 96, ox: 38, oy: 30 };   // mesma célula 96x96 das ferramentas da jogadora
const CORRIDA = { w: 48, h: 46, ox: 14, oy: 10 };   // folga atrás para o rabo de cavalo esticado
const QUEDA = { w: 56, h: 46, ox: 13, oy: 10 };

// Braços erguidos segurando algo em cima da cabeça.
const ERGUIDOS = {
  frente: { maos: 'sobre', e: [OMBRO.e, [3, 13], [7.5, 2.5]], d: [OMBRO.d, [17, 13], [12.5, 2.5]] },
  costas: { maos: 'sobre', e: [OMBRO.e, [3, 13], [7.5, 2.5]], d: [OMBRO.d, [17, 13], [12.5, 2.5]] },
  lado: { maos: 'sobre', f: [OMBRO.f, [13, 12], [11.5, 2]], t: [OMBRO.t, [8, 12], [8.5, 2]] },
};
const ANDAR = {
  frente: [{ pe: 2, e: -1, d: 1 }, { dy: 1 }, { pd: 2, e: 1, d: -1 }, { dy: 1 }],
  costas: [{ pe: 2, e: -1, d: 1, balanco: 1 }, { dy: 1 }, { pd: 2, e: 1, d: -1, balanco: -1 }, { dy: 1 }],
  lado: [{ pernas: PL_PASSO, dy: 1, f: [1, 0], rabo: 7 }, { rabo: 3 }, { pernas: PL_PASSO, dy: 1, f: [-1, 0], rabo: 7 }, { rabo: 3 }],
};
// Correr: a corrida do personagem masculino do Pedro (Docs/Personagem/gerador/animacoes.js) com as cores dela.
// Os desenhos abaixo são os dele, letra por letra; DO_PEDRO troca as letras dele pelas dela.
// Frente/costas: joelho no alto (corpo sobe 2 e pende para o lado do pé de apoio), depois o pé bate no chão.
// Lado: cada perna pousa à frente, passa embaixo do corpo empurrando, levanta atrás e volta no ar; manto
// desenhado quadro a quadro; braço dobrado indo e vindo; corpo inclinado; rabo de cavalo esticado (o dela).
const DO_PEDRO = { '0': 'm', P: 'q', p: 'w', b: 'n', B: 'v', L: 'L', D: 'd', u: 'O', W: 'Z', V: 'Y', v: 'X', y: 'u', Y: 'U', a: 'l', '7': 'k', g: 'j', k: 'j' };
const dele = p => p.map(l => [...l].map(ch => ch === '.' ? '.' : DO_PEDRO[ch] || ch).join(''));
const virarP = p => p.map(l => [...l].reverse().join(''));
const BRACO_SOCO = ['.uWV', 'uWVV', 'yYyV', 'a7gu', 'aagu'], BRACO_RECUA = ['.uWV', '.uWV', 'uWVV', 'uVVV', '.uuu'];
const outroLado = p => p.map(l => [...l].reverse().map(ch => ch === 'W' ? 'v' : ch).join(''));
const P_PISA = ['.0PPP00PPP0.', '.0PPP0bDDb..', '..bBBbbDDb..', '.bLBBbbbbb..', '.bBBBb......'];
const P_JOELHO = ['.0PPP00PPP0.', '.0PPP00ppp0.', '..bBBb0pp0..', '.bLBBb0pp0..', '.bBBBbbDDb..', '......bDDb..', '......bbbb..'];
const SAIA_ABERTA = ['.......uvVVVVu....', '......uvvVVVVVu...', '.....uvvvVVVVVu...', '....uyyyyyyyyYu...'];
const SAIA_JOELHO = ['.......uvVVVVu....', '......uvvVVVVVu...', '......uvvVVVVVuu..', '......uvvVVVVVVVu.', '......uyyyyyyyyYu.'];
const CORRE_PISA_A = [...SAIA_ABERTA, '.bbb00ppp00PPP0...', 'bDDDpppp0.0PPPP0..', 'bDDb0000...0PPP0..', '.bb........bBBbbbb', '...........bBBLBBb', '...........bbbbbbb'];
const CORRE_PISA_B = [...SAIA_ABERTA, '.bbb00PPP00ppp0...', 'bBBBPPPP0.0pppp0..', 'bBLb0000...0ppp0..', '.bb........bDDbbbb', '...........bDDDDDb', '...........bbbbbbb'];
const CORRE_SOBE_A = [...SAIA_JOELHO, '.......0PPP0bDDbb.', '.......0PPP0bDDDDb', '......0PPP0.bbbbbb', '......0PPP0.......', '.....bBBbbbb......', '.....bBBLBBb......', '.....bbbbbbb......'];
const CORRE_SOBE_B = [...SAIA_JOELHO, '.......0ppp0bBBbb.', '.......0ppp0bBLBBb', '......0ppp0.bbbbbb', '......0ppp0.......', '.....bDDbbbb......', '.....bDDDDDb......', '.....bbbbbbb......'];
const BR_DOBRA_F = { x: 8, p: ['uVWu.....', 'uVWu..aa.', '.uVWuy77a', '.uVWWYgga', '..uVVyaa.', '...uuu...'] };
const BR_DOBRA_M = { x: 8, p: ['uVWu....', 'uVWu....', 'uVWWuuu.', 'uVVVVy7a', '.uuVVyga', '...uuuaa'] };
const BR_DOBRA_T = { x: 4, p: ['....uVWu', '..uuVWu.', 'ayYVVu..', 'a7yuu...', 'aga.....'] };
const MAO_ALTA = { x: 14, y: 19, p: ['.vu.', '.vka', '..aa'] }, MAO_TRAS = { x: 6, y: 21, p: ['uv.', 'uv.', 'ak.', 'aa.'] };
// sobe: quanto o corpo sobe; virado: a outra perna; soco: o braço que mostra o punho ('e' ou 'd').
function correFC(costas, { sobe, pernas, virado = false, dx = 0, soco = null }) {
  let p = virado ? virarP(pernas) : pernas; if (costas) p = p.map(l => l.replace(/L/g, 'B'));
  const peca = lado => {
    if (soco === null) return -1;   // pé no chão: braços caídos, 1 px acima
    const v = soco === lado ? BRACO_SOCO : BRACO_RECUA;
    return { p: dele(lado === 'd' ? outroLado(v) : v), x: lado === 'd' ? 13 : 3, y: 20 };
  };
  return { dy: -sobe, cdy: 1, dx, abre: !costas && soco ? 1 : 0, balanco: costas && soco ? (soco === 'e' ? 2 : -2) : 0,
    pernasFC: { p: dele(p), y: 29 - sobe }, e: peca('e'), d: peca('d') };
}
const CORRER = {
  frente: [correFC(false, { sobe: 2, pernas: P_JOELHO, dx: 1, soco: 'd' }), correFC(false, { sobe: 0, pernas: P_PISA }),
    correFC(false, { sobe: 2, pernas: P_JOELHO, virado: true, dx: -1, soco: 'e' }), correFC(false, { sobe: 0, pernas: P_PISA, virado: true })],
  costas: [correFC(true, { sobe: 2, pernas: P_JOELHO, dx: 1, soco: 'e' }), correFC(true, { sobe: 0, pernas: P_PISA }),
    correFC(true, { sobe: 2, pernas: P_JOELHO, virado: true, dx: -1, soco: 'd' }), correFC(true, { sobe: 0, pernas: P_PISA, virado: true })],
  lado: [
    { dy: 0, inclina: 2, rabo: 50, baixo: dele(CORRE_PISA_A), f: { p: dele(BR_DOBRA_T.p), x: BR_DOBRA_T.x, y: 19 }, mao: MAO_ALTA },
    { dy: -2, inclina: 2, rabo: 64, baixo: dele(CORRE_SOBE_A), f: { p: dele(BR_DOBRA_M.p), x: BR_DOBRA_M.x, y: 19 } },
    { dy: 0, inclina: 2, rabo: 52, baixo: dele(CORRE_PISA_B), f: { p: dele(BR_DOBRA_F.p), x: BR_DOBRA_F.x, y: 19 }, mao: MAO_TRAS },
    { dy: -2, inclina: 2, rabo: 66, baixo: dele(CORRE_SOBE_B), f: { p: dele(BR_DOBRA_M.p), x: BR_DOBRA_M.x, y: 19 } }],
};
// Golpe de machado/picareta/enxada, 5 quadros: ergue acima da cabeça, estica, desce, acerta o chão à frente, fica.
// A cabeça da ferramenta termina no chão da célula à frente: adiante dos pés (lado), abaixo dos pés (frente)
// e logo acima da cabeça dela (costas, onde o corpo esconde o cabo). Nunca bate no ar na altura da cintura.
function golpe(tipo) {
  const cima = [0, -1], baixo = [0, 1], frente = true;   // frente = ferramenta desenhada de frente (FERR_FRENTE)
  const erguidos = (x, y) => ({ maos: 'sobre', e: [OMBRO.e, [3, 13], [x - 1, y]], d: [OMBRO.d, [17, 13], [x + 1, y]] });
  return {
    lado: [
      { cdx: -1, maos: 'sobre', f: [OMBRO.f, [14, 12], [12.5, 3.5]], t: [OMBRO.t, [9, 12], [11, 3.5]], ferr: { tipo, mao: [12, 3.5], dir: [-1, -1] } },
      { cdx: -1, dy: -1, maos: 'sobre', f: [OMBRO.f, [14, 12], [12, 3]], t: [OMBRO.t, [9, 12], [10.5, 3]], ferr: { tipo, mao: [11.5, 3], dir: [-1, -1] } },
      { rabo: 10, f: [OMBRO.f, [14.5, 16], [16, 12.5]], t: [OMBRO.t, [12, 15], [15, 13]], ferr: { tipo, mao: [16, 12.5], dir: [1, -1] },
        rastro: { cx: 12, cy: 20, r0: 12, r1: 18, a0: -140, a1: -50 } },
      { dy: 1, inclina: 1, rabo: 30, f: [OMBRO.f, [17, 23]], t: [OMBRO.t, [15.5, 23.5]], ferr: { tipo, mao: [17, 23], dir: [1, 1] },
        rastro: { cx: 12, cy: 20, r0: 11, r1: 17.5, a0: -55, a1: 38 } },
      { dy: 1, inclina: 1, rabo: 12, f: [OMBRO.f, [17, 23.5]], t: [OMBRO.t, [15.5, 24]], ferr: { tipo, mao: [17, 23.5], dir: [1, 1] } }],
    frente: [
      { ...erguidos(10, 3), ferr: { tipo, frente, mao: [10, 3], dir: cima } },
      { ...erguidos(10, 1), dy: -1, ferr: { tipo, frente, mao: [10, 1], dir: cima } },
      { ...erguidos(10, 4), ferr: { tipo, frente, mao: [10, 4], dir: cima, curto: 3 }, rastro: { cx: 10, cy: 10, r0: 14, r1: 19, a0: -112, a1: -68 } },
      { dy: 1, cdy: 1, abre: 1, e: [OMBRO.e, [9, 24]], d: [OMBRO.d, [11, 24]], ferr: { tipo, frente, mao: [10, 24], dir: baixo },
        rastro: { cx: 10, cy: 12, r0: 15, r1: 24, a0: 76, a1: 104 } },
      { dy: 1, cdy: 1, e: [OMBRO.e, [9, 24.5]], d: [OMBRO.d, [11, 24.5]], ferr: { tipo, frente, mao: [10, 24.5], dir: baixo } }],
    costas: [
      { ...erguidos(10, 2), ferr: { tipo, frente, mao: [10, 2], dir: cima } },
      { ...erguidos(10, 0), dy: -1, ferr: { tipo, frente, mao: [10, 0], dir: cima } },
      { ...erguidos(10, 3), ferr: { tipo, frente, mao: [10, 3], dir: cima }, rastro: { cx: 10, cy: 10, r0: 17, r1: 23, a0: -112, a1: -68 } },
      { atras: true, maos: 'escondidas', dy: 1, e: [OMBRO.e, [9, 7]], d: [OMBRO.d, [11, 7]], ferr: { tipo, frente, mao: [10, 7], dir: cima },
        rastro: { cx: 10, cy: 10, r0: 11, r1: 19, a0: -104, a1: -76 } },
      { atras: true, maos: 'escondidas', dy: 1, e: [OMBRO.e, [9, 7.5]], d: [OMBRO.d, [11, 7.5]], ferr: { tipo, frente, mao: [10, 7.5], dir: cima } }],
  };
}
// Espada: 6 quadros, corte de cima para baixo de lado e varrida na frente/atrás.
const ESPADA = {
  lado: [
    { cdx: -1, maos: 'sobre', f: [OMBRO.f, [14, 12], [13, 3.5]], ferr: { tipo: 'espada', mao: [13, 3.5], dir: [-0.6, -0.8], len: 10 } },
    { maos: 'sobre', f: [OMBRO.f, [15, 12], [14.5, 3.5]], ferr: { tipo: 'espada', mao: [14.5, 3.5], dir: [0.25, -1], len: 10 } },
    { f: [OMBRO.f, [15, 17.5], [16.5, 16]], ferr: { tipo: 'espada', mao: [16.5, 16], dir: [0.8, -0.6], len: 10 },
      rabo: 12, rastro: { cx: 12, cy: 20, r0: 9, r1: 16, a0: -115, a1: -40 } },
    { dy: 1, cdx: 1, f: [OMBRO.f, [17.5, 20.5]], ferr: { tipo: 'espada', mao: [17.5, 20.5], dir: [1, 0.05], len: 10 },
      rabo: 32, inclina: 1, rastro: { cx: 12, cy: 20, r0: 8, r1: 15.5, a0: -95, a1: 3 } },
    { dy: 1, cdx: 1, f: [OMBRO.f, [16, 23.5]], ferr: { tipo: 'espada', mao: [16, 23.5], dir: [0.7, 0.7], len: 10 },
      rabo: 20, rastro: { cx: 12, cy: 20, r0: 8, r1: 15, a0: -30, a1: 42 } },
    { f: [OMBRO.f, [14.5, 24.5]], ferr: { tipo: 'espada', mao: [14.5, 24.5], dir: [0.25, 0.97], len: 10 } }],
  frente: [
    { d: [OMBRO.d, [17, 23]], ferr: { tipo: 'espada', mao: [17, 23], dir: [1, -0.1], len: 10 } },
    { d: [OMBRO.d, [17.5, 20]], ferr: { tipo: 'espada', mao: [17.5, 20], dir: [0.9, -0.45], len: 10 } },
    { d: [OMBRO.d, [14.5, 25]], ferr: { tipo: 'espada', mao: [14.5, 25], dir: [0.6, 0.8], len: 10 },
      rastro: { cx: 10, cy: 23, r0: 7, r1: 13.5, a0: -15, a1: 45 } },
    { dy: 1, d: [OMBRO.d, [11, 26]], ferr: { tipo: 'espada', mao: [11, 26], dir: [0, 1], len: 10 },
      abre: 1, rastro: { cx: 10, cy: 23, r0: 6, r1: 12.5, a0: 0, a1: 88 } },
    { dy: 1, d: [OMBRO.d, [11, 25], [7, 24.5]], ferr: { tipo: 'espada', mao: [7, 24.5], dir: [-0.7, 0.7], len: 10 },
      rastro: { cx: 10, cy: 23, r0: 7, r1: 13, a0: 60, a1: 140 } },
    { d: [OMBRO.d, [10, 24], [4.5, 22.5]], ferr: { tipo: 'espada', mao: [4.5, 22.5], dir: [-1, 0.05], len: 10 } }],
  costas: [
    { d: [OMBRO.d, [17, 20]], ferr: { tipo: 'espada', mao: [17, 20], dir: [1, 0.2], len: 10 } },
    { d: [OMBRO.d, [17.5, 18]], ferr: { tipo: 'espada', mao: [17.5, 18], dir: [0.95, -0.3], len: 10 } },
    { atras: true, maos: 'escondidas', d: [OMBRO.d, [17, 17], [14.5, 14]], ferr: { tipo: 'espada', mao: [14.5, 14], dir: [0.6, -0.8], len: 10 },
      balanco: 1, rastro: { cx: 10, cy: 19, r0: 10, r1: 16.5, a0: 5, a1: -52 } },
    { atras: true, maos: 'escondidas', d: [OMBRO.d, [15, 15], [10.5, 12]], ferr: { tipo: 'espada', mao: [10.5, 12], dir: [0, -1], len: 10 },
      rastro: { cx: 10, cy: 19, r0: 10, r1: 17, a0: -10, a1: -90 } },
    { atras: true, maos: 'escondidas', d: [OMBRO.d, [13, 14], [6.5, 14]], ferr: { tipo: 'espada', mao: [6.5, 14], dir: [-0.7, -0.7], len: 10 },
      balanco: -1, rastro: { cx: 10, cy: 19, r0: 10, r1: 16.5, a0: -55, a1: -132 } },
    { d: [OMBRO.d, [11, 17], [4.5, 18.5]], ferr: { tipo: 'espada', mao: [4.5, 18.5], dir: [-1, -0.1], len: 10 } }],
};
// Regador: segura à frente, inclina, rega.
const REGAR = {
  lado: [0, 25, 40].map((g, i) => ({ f: [OMBRO.f, [15, 22.5]], regador: { mao: [15.5, 22.5], graus: g, agua: i ? 4 + i * 2 : 0 } })),
  // De frente segura com as duas mãos diante do corpo, bico para quem olha, e abaixa para regar; de costas o corpo esconde
  // o regador, então ele aparece ao lado e a água some adiante dela.
  frente: [0, 1, 2].map(i => ({ dy: i ? 1 : 0, e: [OMBRO.e, [9, 22.5 + i]], d: [OMBRO.d, [11, 22.5 + i]], regador: { frente: true, mao: [10, 22 + i], agua: i ? 2 + i * 2 : 0 } })),
  costas: [0, 1, 2].map(i => ({ dy: i ? 1 : 0, d: [OMBRO.d, [18.5, 19 - i]], regador: { frente: true, atras: true, mao: [19, 19 - i], agua: i ? 2 + i * 2 : 0 } })),
};

function animar(defs) { return por3(v => defs[v].map(o => quadro(v, o))); }
function segurando(v, andar) {
  const base = andar ? ANDAR[v] : [{}, { cdy: 1 }];
  return base.map(o => { const r = { ...o, ...ERGUIDOS[v] }; delete r.olhos; return quadro(v, r); });
}
// Queda: pisca, encolhe, tomba para a frente (de lado) / para a direita (frente e costas) e fica deitada.
function queda(v) {
  const fechado = { olhos: 'fechados' }, ferido = quadro(v, { ...fechado, cdx: v === 'lado' ? -1 : 0, cdy: v === 'lado' ? 0 : -1 });
  const deitar = (graus, solo) => { let c = girar(quadro(v, { ...fechado, dy: 2 }), 10, 30, graus); let maxY = -1e9; for (const k of c.keys()) maxY = Math.max(maxY, xy(k)[1]); return mover(c, 0, solo - maxY); };
  return [ferido, branco(ferido), ferido, branco(ferido), quadro(v, { ...fechado, dy: 1 }), quadro(v, { ...fechado, dy: 2 }),
    deitar(35, 33), deitar(65, 33), deitar(90, 32), deitar(90, 33)];
}
function dano(v) {
  const f = quadro(v, { olhos: 'fechados', cdx: v === 'lado' ? -1 : 0, cdy: v === 'lado' ? 0 : -1, rabo: 6, abre: 1 });
  return [f, branco(f), f, branco(f), quadro(v, {})];
}

// =====================================================================
// FERRAMENTAS, REGADOR E ESPADA NO MÉTODO DO PEDRO (Docs/Personagem/gerador/animacoes_acoes.js)
// =====================================================================
// A folha da jogadora atual (Assets/Sprites/MCFem) é o guia de cada quadro: a faixa dourada da cabeça dela diz
// quanto o corpo desce ou inclina, a pele perto da ferramenta diz onde ficam as mãos, e a ferramenta, o regador,
// a espada e os riscos brancos do golpe são copiados como estão (os mesmos do jogo). O corpo é o desta personagem,
// com os braços desenhados do ombro até as mãos dela. As funções de leitura são as do gerador do Pedro.
const FEM_SPR = path.join(RAIZ, 'Assets', 'Sprites', 'MCFem');
const chaveCor = c => c ? c.slice(0, 3).join(',') : '';
const FAIXA_DELA = new Set(['255,242,97', '222,161,18', '125,147,63']);
const PELE_DELA = new Set(['254,235,216', '239,199,174', '217,158,134', '193,118,87']);
const CORPO_DELA = new Set(['44,42,70', '45,64,121', '33,111,155', '35,27,50', '80,39,39', '194,231,235', '125,156,197', '173,121,92', '176,110,23', '116,65,57', ...FAIXA_DELA, ...PELE_DELA]);
const AMBIGUAS = new Set(['14,7,27', '149,162,193', '245,254,255', '63,26,11']);
const DA_FERRAMENTA = new Set(['177,197,216', '172,109,27', '255,255,255', '226,151,29', '104,57,24', '172,22,45', '83,82,122', '139,80,24', '115,119,160',
  '58,61,89', '134,180,187', '96,127,144', '173,219,236', '31,171,224']);
// Cores copiadas da folha dela ganham uma letra nova na tabela COR.
const letraDaCor = new Map(Object.entries(COR).map(([ch, c]) => [c.join(','), ch]));
function letraCor(rgb) { const k = chaveCor(rgb); if (!letraDaCor.has(k)) { const ch = String.fromCharCode(0x3a0 + letraDaCor.size); letraDaCor.set(k, ch); COR[ch] = rgb.slice(0, 3); } return letraDaCor.get(k); }
const folhasDela = new Map();
function quadroDela(arq, cw, ch, i) {
  if (!folhasDela.has(arq)) folhasDela.set(arq, B.lerPNG(path.join(FEM_SPR, arq)));
  const im = folhasDela.get(arq), q = [];
  for (let y = 0; y < ch; y++) { const l = []; for (let x = 0; x < cw; x++) { const p = im.p[y * im.w + i * cw + x]; l.push(p && p[3] ? p : null); } q.push(l); }
  return q;
}
function analisar(q) {
  const h = q.length, w = q[0].length, k = (x, y) => x + ',' + y, ferr = new Set();
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) if (q[y][x] && DA_FERRAMENTA.has(chaveCor(q[y][x]))) ferr.add(k(x, y));
  for (let passo = 0; passo < 3; passo++) {
    const novos = [];
    for (const t of ferr) { const [x, y] = t.split(',').map(Number);
      for (const [a, b] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) { const X = x + a, Y = y + b;
        if (X < 0 || Y < 0 || X >= w || Y >= h || !q[Y][X] || ferr.has(k(X, Y)) || !AMBIGUAS.has(chaveCor(q[Y][X]))) continue;
        let encosta = false; for (const [c, d] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) { const P = q[Y + d] && q[Y + d][X + c]; if (P && CORPO_DELA.has(chaveCor(P))) encosta = true; }
        if (!encosta) novos.push(k(X, Y)); } }
    novos.forEach(t => ferr.add(t));
  }
  let faixa = null;
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) if (q[y][x] && FAIXA_DELA.has(chaveCor(q[y][x]))) {
    if (!faixa) faixa = { x0: x, y0: y, x1: x, y1: y };
    faixa.x0 = Math.min(faixa.x0, x); faixa.x1 = Math.max(faixa.x1, x); faixa.y0 = Math.min(faixa.y0, y); faixa.y1 = Math.max(faixa.y1, y);
  }
  return { ferr, faixa };
}
function maosDela(q, ferr, rosto) {
  const h = q.length, w = q[0].length, k = (x, y) => x + ',' + y;
  const ehPele = (x, y) => x >= 0 && y >= 0 && x < w && y < h && q[y][x] && PELE_DELA.has(chaveCor(q[y][x]))
    && !(x >= rosto.x0 && x <= rosto.x1 && y >= rosto.y0 && y <= rosto.y1);
  const pele = new Set();
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) if (ehPele(x, y)) {
    let perto = false; for (let b = -2; b <= 2 && !perto; b++) for (let a = -2; a <= 2; a++) if (ferr.has(k(x + a, y + b))) { perto = true; break; }
    if (perto) pele.add(k(x, y));
  }
  for (let passo = 0; passo < 2; passo++) for (const t of [...pele]) { const [x, y] = t.split(',').map(Number);
    for (let b = -1; b <= 1; b++) for (let a = -1; a <= 1; a++) if (ehPele(x + a, y + b)) pele.add(k(x + a, y + b)); }
  const grupos = [], visto = new Set();
  for (const t of pele) { if (visto.has(t)) continue;
    const pts = [], fila = [t]; visto.add(t);
    while (fila.length) { const u = fila.pop(); const [x, y] = u.split(',').map(Number); pts.push([x, y]);
      for (let b = -1; b <= 1; b++) for (let a = -1; a <= 1; a++) { const z = k(x + a, y + b); if (pele.has(z) && !visto.has(z)) { visto.add(z); fila.push(z); } } }
    if (pts.length < 2) continue;
    grupos.push({ pts, cx: pts.reduce((a, p) => a + p[0], 0) / pts.length + 0.5, cy: pts.reduce((a, p) => a + p[1], 0) / pts.length + 0.5,
      x0: Math.min(...pts.map(p => p[0])), x1: Math.max(...pts.map(p => p[0])) + 1 });
  }
  return grupos;
}
// Um quadro guiado: monta o corpo dela com quadro() e cola por cima a ferramenta e as mãos da folha da jogadora.
// (ox, oy) = onde fica o (0,0) do modelo na célula de 96x96 (o mesmo da jogadora).
function quadroGuiado(arq, i, vista, ox = 38, oy = 30, semFerramenta = false) {
  const ela = quadroDela(arq, 96, 96, i), an = analisar(ela), refY = vista === 'costas' ? 9 : 5;
  let dx = 0, dy = 0;
  if (an.faixa && an.faixa.y1 - an.faixa.y0 >= 3) { dx = an.faixa.x0 - (ox + 3); dy = an.faixa.y0 - (oy + refY); }
  const rosto = vista === 'frente' ? { x0: 4, y0: 8, x1: 15, y1: 16 } : vista === 'lado' ? { x0: 8, y0: 8, x1: 18, y1: 16 } : { x0: 2, y0: 11, x1: 17, y1: 16 };
  const grupos = maosDela(ela, an.ferr, { x0: rosto.x0 + ox + dx, x1: rosto.x1 + ox + dx, y0: rosto.y0 + oy + dy, y1: rosto.y1 + oy + dy });
  const m = ([x, y]) => [x - ox, y - oy - dy];   // célula -> modelo (quadro() soma o dy de volta)
  const o = { dy };
  if (vista === 'lado') {
    o.inclina = Math.max(-1, Math.min(2, dx));
    if (grupos.length) {
      const perto = [12, 20.5 + dy], dist = g => Math.hypot(g.cx - ox - perto[0], g.cy - oy - perto[1]);
      const [a, b] = grupos.slice().sort((p, q) => dist(p) - dist(q)), alvoPerto = m([a.cx, a.cy]), alvoLonge = m(b ? [b.cx, b.cy] : [a.cx, a.cy]);
      o.f = [OMBRO.f, alvoPerto]; o.t = [OMBRO.t, alvoLonge];
      if (alvoPerto[1] + dy < 6) o.maos = 'sobre';
      o.rabo = alvoPerto[1] + dy < 14 ? 8 : 20;
    }
  } else {
    o.dx = dx;
    if (grupos.length) {
      const sorted = grupos.slice().sort((p, q) => p.cx - q.cx), g0 = sorted[0], g1 = sorted[sorted.length - 1];
      const alvoE = m(grupos.length === 1 ? [Math.min(g0.x0 + 1, g0.cx), g0.cy] : [g0.cx, g0.cy]);
      const alvoD = m(grupos.length === 1 ? [Math.max(g0.x1 - 1, g0.cx), g0.cy] : [g1.cx, g1.cy]);
      const alto = alvoE[1] + dy < 12;
      o.e = alto ? [OMBRO.e, [3, 13], [alvoE[0] - dx, alvoE[1]]] : [OMBRO.e, [alvoE[0] - dx, alvoE[1]]];
      o.d = alto ? [OMBRO.d, [17, 13], [alvoD[0] - dx, alvoD[1]]] : [OMBRO.d, [alvoD[0] - dx, alvoD[1]]];
      if (alto) o.maos = 'sobre';
      if (!alto && alvoE[1] + dy > 22) o.abre = 1;
    }
  }
  const c = quadro(vista, o);
  // mãos e ferramenta como estão na folha dela
  for (const g of grupos) for (const [x, y] of g.pts) c.set(K_(x - ox, y - oy), letraCor(ela[y][x]));
  if (!semFerramenta) for (const t of an.ferr) { const [x, y] = t.split(',').map(Number); c.set(K_(x - ox, y - oy), letraCor(ela[y][x])); }
  return c;
}
function guiada(arq, n, oyPor = {}) {
  return por3(v => { const a = { frente: 'Down', lado: 'Right', costas: 'Up' }[v];
    return Array.from({ length: n }, (_, i) => quadroGuiado(arq(a), i, v, 38, oyPor[v] || 30)); });
}

const ANIM = [
  { nome: 'idle', titulo: 'parada', grupo: 'movimento', cel: CORPO, ticks: [12, 12], q: por3(v => [quadro(v, {}), quadro(v, { cdy: 1 })]) },
  { nome: 'walking', titulo: 'andar', grupo: 'movimento', cel: CORPO, ticks: [3, 3, 3, 3], q: animar(ANDAR) },
  { nome: 'running', titulo: 'correr', grupo: 'movimento', cel: CORRIDA, ticks: [2, 2, 2, 2], q: animar(CORRER) },
  { nome: 'holding idle', titulo: 'segurando parada', grupo: 'movimento', cel: CORPO, ticks: [12, 12], q: por3(v => segurando(v, false)) },
  { nome: 'holding walking', titulo: 'segurando andando', grupo: 'movimento', cel: CORPO, ticks: [3, 3, 3, 3], q: por3(v => segurando(v, true)) },
  { nome: 'damage', titulo: 'dano', grupo: 'movimento', cel: CORPO, ticks: [2, 2, 2, 2, 8], q: por3(dano) },
  { nome: 'die', titulo: 'queda', grupo: 'movimento', cel: QUEDA, ticks: [3, 2, 3, 2, 4, 4, 3, 3, 4, 20], q: por3(queda) },
  { nome: 'axe', titulo: 'machado', grupo: 'ferramentas', cel: FERR, ticks: [6, 4, 2, 3, 9], q: guiada(v => `Axe/MCF Axe ${v}.png`, 5) },
  { nome: 'hoe', titulo: 'enxada', grupo: 'ferramentas', cel: FERR, ticks: [6, 4, 2, 3, 9], q: guiada(v => `Hoe/MCF Hoe ${v}.png`, 5) },
  { nome: 'pick', titulo: 'picareta', grupo: 'ferramentas', cel: FERR, ticks: [6, 4, 2, 3, 9], q: guiada(v => `Pick/MCF Pick ${v}.png`, 5) },
  { nome: 'watering', titulo: 'regador', grupo: 'ferramentas', cel: FERR, ticks: [6, 8, 10], q: guiada(v => `Watering/MCF Watering ${v}.png`, 3) },
  { nome: 'attack', titulo: 'espada', grupo: 'ferramentas', cel: FERR, ticks: [5, 3, 2, 2, 3, 9], q: guiada(v => `Attack/MCF attack ${v.toLowerCase()}.png`, 6, { frente: 31, costas: 31 }) },
];
const ORDEM = [['Down', 'frente'], ['Right', 'lado'], ['Up', 'costas'], ['Left', 'lado']];

// ---------- desenho numa célula ----------
function celula(c, cel, nome) {
  const g = Array.from({ length: cel.h }, () => new Array(cel.w).fill(null));
  let fora = 0;
  for (const [k, ch] of c) { const [x, y] = xy(k), X = x + cel.ox, Y = y + cel.oy;
    if (!COR[ch]) throw new Error(`letra '${ch}' sem cor (${nome})`);
    if (X < 0 || Y < 0 || X >= cel.w || Y >= cel.h) { fora++; continue; } g[Y][X] = COR[ch]; }
  if (fora) console.log(`aviso: ${nome} tem ${fora} pixels fora da célula`);
  return g;
}
const pasta = path.join(RAIZ, 'Docs', 'Personagem', 'feminina'); fs.mkdirSync(pasta, { recursive: true });
const PRONTO = {};
for (const a of ANIM) for (const [vista] of ORDEM) {
  // A esquerda é a direita espelhada na célula inteira.
  const gs = vista === 'Left' ? PRONTO[a.nome + 'Right'].map(g => g.map(l => l.slice().reverse()))
    : a.q[{ Down: 'frente', Right: 'lado', Up: 'costas' }[vista]].map((c, i) => celula(c, a.cel, `${a.nome} ${vista} ${i}`));
  PRONTO[a.nome + vista] = gs;
  const f = { w: a.cel.w * gs.length, h: a.cel.h, p: new Array(a.cel.w * gs.length * a.cel.h).fill(null) };
  gs.forEach((g, q) => g.forEach((l, y) => l.forEach((c, x) => { if (c) f.p[y * f.w + q * a.cel.w + x] = [...c, 255]; })));
  B.gravar(path.join(pasta, `FEM ${a.nome} ${vista}.png`), f);
}

// ---------- prévias ----------
const grama = (x, y) => [(B.hash(x, y) % 9 === 0) ? 96 : 88, 118, 84];
const SOMBRA = [72, 100, 66];
function previas(grupo, K, caixa, arquivo) {
  const anims = ANIM.filter(a => a.grupo === grupo);
  // Folha parada: uma linha por animação e vista, todos os quadros.
  {
    const linhas = []; for (const a of anims) for (const [v] of ORDEM.slice(0, 3)) linhas.push({ a, gs: PRONTO[a.nome + v] });
    const W = Math.max(...linhas.map(l => l.gs.length * l.a.cel.w)) * K, H = linhas.reduce((s, l) => s + l.a.cel.h * K, 0);
    const P = { w: W, h: H, p: new Array(W * H) };
    for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) P.p[y * W + x] = [...grama(x / K | 0, y / K | 0), 255];
    let y0 = 0;
    for (const { a, gs } of linhas) { gs.forEach((g, i) => g.forEach((l, y) => l.forEach((c, x) => { if (!c) return;
      for (let s = 0; s < K; s++) for (let t = 0; t < K; t++) P.p[(y0 + y * K + t) * W + (i * a.cel.w + x) * K + s] = [...c, 255]; }))); y0 += a.cel.h * K; }
    B.gravar(path.join(RAIZ, 'Prints', arquivo + '.png'), P);
  }
  // GIF: linhas = animações, colunas = frente, direita, costas, esquerda; cada uma no próprio ritmo (tique de 50 ms).
  {
    const W = 4 * caixa.w * K, H = anims.length * caixa.h * K, paleta = [], indice = new Map();
    const cor = c => { const k = c.join(','); if (!indice.has(k)) { indice.set(k, paleta.length); paleta.push(c); } return indice.get(k); };
    const quadros = [];
    for (let t = 0; t < 48; t++) {
      const img = new Uint8Array(W * H);
      for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) img[y * W + x] = cor(grama(x / K | 0, y / K | 0));
      anims.forEach((a, j) => ORDEM.forEach(([v], i) => {
        const ciclo = a.ticks.reduce((s, n) => s + n, 0); let r = t % ciclo, q = 0; while (r >= a.ticks[q]) r -= a.ticks[q++];
        const g = PRONTO[a.nome + v][q], dx = (caixa.w - a.cel.w) >> 1, dy = caixa.h - a.cel.h - (caixa.pe - (a.cel.oy + 33));
        // sombra de contato embaixo dos pés
        for (let s = -5; s < 5; s++) { const X = i * caixa.w + dx + a.cel.ox + 10 + s, Y = j * caixa.h + dy + a.cel.oy + 34;
          for (let u = 0; u < K; u++) for (let w = 0; w < K; w++) img[(Y * K + w) * W + X * K + u] = cor(SOMBRA); }
        g.forEach((l, y) => l.forEach((c, x) => { if (!c) return; const X = i * caixa.w + dx + x, Y = j * caixa.h + dy + y;
          if (X < i * caixa.w || X >= (i + 1) * caixa.w || Y < j * caixa.h || Y >= (j + 1) * caixa.h) return;
          const n = cor(c); for (let u = 0; u < K; u++) for (let w = 0; w < K; w++) img[(Y * K + w) * W + X * K + u] = n; }));
      }));
      quadros.push(img);
    }
    fs.writeFileSync(path.join(RAIZ, 'Prints', arquivo + '.gif'), gif(W, H, quadros, paleta, 5));
  }
}
previas('movimento', 3, { w: 56, h: 50, pe: 44 }, 'previa_feminina_movimento');
previas('ferramentas', 2, { w: 80, h: 76, pe: 60 }, 'previa_feminina_ferramentas');

// Gravador de GIF animado (o mesmo do animacoes.js).
function gif(w, h, quadros, paleta, centesimos) {
  const partes = [], u16 = n => [n & 255, n >> 8];
  const tabela = Buffer.alloc(768); paleta.forEach((c, i) => tabela.set(c, i * 3));
  partes.push(Buffer.from('GIF89a'), Buffer.from([...u16(w), ...u16(h), 0xF7, 0, 0]), tabela,
    Buffer.from([0x21, 0xFF, 11, ...Buffer.from('NETSCAPE2.0'), 3, 1, 0, 0, 0]));
  for (const img of quadros) {
    partes.push(Buffer.from([0x21, 0xF9, 4, 0, ...u16(centesimos), 0, 0, 0x2C, 0, 0, 0, 0, ...u16(w), ...u16(h), 0, 8]));
    const saida = []; let acum = 0, bits = 0;
    const emite = (codigo, tam) => { acum |= codigo << bits; bits += tam; while (bits >= 8) { saida.push(acum & 255); acum >>>= 8; bits -= 8; } };
    let dic = new Map(), prox = 258, tam = 9, pref = img[0];
    emite(256, tam);
    for (let i = 1; i < img.length; i++) {
      const b = img[i], k = pref * 256 + b;
      if (dic.has(k)) { pref = dic.get(k); continue; }
      emite(pref, tam); dic.set(k, prox++);
      if (prox > (1 << tam) && tam < 12) tam++;
      if (prox >= 4095) { emite(256, tam); dic = new Map(); prox = 258; tam = 9; }
      pref = b;
    }
    emite(pref, tam); emite(257, tam); if (bits > 0) saida.push(acum & 255);
    for (let i = 0; i < saida.length; i += 255) { const bloco = saida.slice(i, i + 255); partes.push(Buffer.from([bloco.length, ...bloco])); }
    partes.push(Buffer.from([0]));
  }
  partes.push(Buffer.from([0x3B]));
  return Buffer.concat(partes);
}
// =====================================================================
// NO JOGO: as mesmas folhas da jogadora atual (Assets/Sprites/MCFem), com os mesmos nomes (MCF -> MCFP),
// a mesma quantidade de quadros e o corpo no mesmo lugar (pivô no meio da célula), como o Pedro fez com o
// masculino. A skin "feminina" (Editor/ArteSkins.cs) troca cada quadro dela pelo de mesmo lugar destas folhas.
// Células: as de 20 px de largura viram 32x40 (andar, parado, dano) e 32x50 (segurando item), com o corpo
// no mesmo centro; queda 56x46 e ferramentas 96x96 ficam do tamanho dela.
// Saídas: Assets/Sprites/MCFemPrata/<pasta>/MCFP ....png (o .meta copia o dela e só é criado na 1ª vez)
//         Assets/Resources/Pesca/PosesFemPrata/<Lado|Baixo|Cima>_N.png + maos.json (poses de pesca, pesca_poses.js)
// =====================================================================
{
  const FEM_SPR2 = path.join(RAIZ, 'Assets', 'Sprites', 'MCFem'), DEST = path.join(RAIZ, 'Assets', 'Sprites', 'MCFemPrata');
  const C40 = { w: 32, h: 40, ox: 6, oy: 2 }, C50 = { w: 32, h: 50, ox: 6, oy: 12 }, C56 = { w: 56, h: 46, ox: 16, oy: 9 };
  const V3 = { Down: 'frente', Right: 'lado', Up: 'costas' }, CH = { Down: 'down', Right: 'right', Up: 'up' };
  const lista = [];   // { arq (relativo a MCFem), cel, quadros (camadas), espelho }
  const por4 = (arq, cel, fn) => { for (const v of ['Down', 'Right', 'Up']) lista.push({ arq: arq(v), cel, quadros: fn(V3[v], v) });
    lista.push({ arq: arq('Left'), espelho: arq('Right') }); };
  por4(v => 'Walking/MCF walking ' + v + '.png', C40, vv => ANDAR[vv].map(o => quadro(vv, o)));
  lista.push({ arq: 'Idle/Animation MCF Idle.png', cel: C40, quadros: [quadro('frente', {}), quadro('frente', { cdy: 1 })] });
  lista.push({ arq: 'Idle/MCF Respira Right.png', cel: C40, quadros: [quadro('lado', { cdy: 1 })] });
  lista.push({ arq: 'Idle/MCF Respira Up.png', cel: C40, quadros: [quadro('costas', { cdy: 1 })] });
  por4(v => 'Damage/MCF Damage ' + v.toLowerCase() + '.png', C40, vv => dano(vv));
  por4(v => 'Dead/MCF Die ' + v + '.png', C56, vv => queda(vv));
  lista.push({ arq: 'Holding iten/MCF Holding Idle.png', cel: C50, quadros: segurando('frente', false) });
  por4(v => 'Holding iten/MCF Holding Walking ' + v + '.png', C50, vv => segurando(vv, true));
  for (const [pasta, n] of [['Axe', 5], ['Hoe', 5], ['Pick', 5], ['Watering', 3]])
    por4(v => pasta + '/MCF ' + pasta + ' ' + v + '.png', null, (vv, v) => ({ guia: pasta + '/MCF ' + pasta + ' ' + v + '.png', n, oy: 30 }));
  por4(v => 'Attack/MCF attack ' + v.toLowerCase() + '.png', null, (vv, v) => ({ guia: 'Attack/MCF attack ' + CH[v] + '.png', n: 6, oy: v === 'Right' ? 30 : 31 }));
  // "MCF Pick left.png" está em minúscula na pasta dela
  for (const it of lista) if (!fs.existsSync(path.join(FEM_SPR2, it.arq))) { const alt = it.arq.replace(/ Left\.png$/, ' left.png'); if (fs.existsSync(path.join(FEM_SPR2, alt))) it.arq = alt; }

  const novoGuid = () => require('crypto').randomBytes(16).toString('hex');
  const grades = {};
  function gravar(arqDela, gs, cel) {
    const n = gs.length, folha = { w: cel.w * n, h: cel.h, p: new Array(cel.w * n * cel.h).fill(null) };
    gs.forEach((g, q) => g.forEach((l, y) => l.forEach((c, x) => { if (c) folha.p[y * folha.w + q * cel.w + x] = [c[0], c[1], c[2], 255]; })));
    const destino = path.join(DEST, path.dirname(arqDela)), nome = path.basename(arqDela).replace('MCF', 'MCFP');
    fs.mkdirSync(destino, { recursive: true });
    const pastaDela = path.join(FEM_SPR2, path.dirname(arqDela));
    if (!fs.existsSync(destino + '.meta')) fs.writeFileSync(destino + '.meta', fs.readFileSync(pastaDela + '.meta', 'utf8').replace(/^guid: .*$/m, 'guid: ' + novoGuid()));
    const arquivo = path.join(destino, nome);
    B.gravar(arquivo, folha);
    if (fs.existsSync(arquivo + '.meta')) return;
    const im = B.lerPNG(path.join(FEM_SPR2, arqDela)), cwDela = Math.round(im.w / n), chDela = im.h;
    let meta = fs.readFileSync(path.join(FEM_SPR2, arqDela) + '.meta', 'utf8').replace(/^guid: .*$/m, 'guid: ' + novoGuid()).replace(/MCF/g, 'MCFP');
    if (cel.w !== cwDela || cel.h !== chDela) meta = meta
      .replace(/^(\s+)x: (\d+)(\r?)$/gm, (_, e, x, r) => e + 'x: ' + (x / cwDela * cel.w) + r)
      .replace(new RegExp('^(\\s+)width: ' + cwDela + '(\\r?)$', 'gm'), '$1width: ' + cel.w + '$2')
      .replace(new RegExp('^(\\s+)height: ' + chDela + '(\\r?)$', 'gm'), '$1height: ' + cel.h + '$2')
      .replace('"gridSpriteSize":{"x":' + cwDela + '.0,"y":' + chDela + '.0}', '"gridSpriteSize":{"x":' + cel.w + '.0,"y":' + cel.h + '.0}');
    fs.writeFileSync(arquivo + '.meta', meta);
  }
  for (const it of lista) {
    if (it.espelho) continue;
    let gs, cel = it.cel;
    if (it.quadros.guia) { const gq = it.quadros; cel = { w: 96, h: 96, ox: 38, oy: gq.oy };
      gs = Array.from({ length: gq.n }, (_, i) => celula(quadroGuiado(gq.guia, i, V3[Object.keys(V3).find(k => gq.guia.includes(' ' + k) || gq.guia.includes(' ' + CH[k]))], 38, gq.oy), cel, it.arq)); }
    else gs = it.quadros.map((c, i) => celula(c, cel, it.arq + ' ' + i));
    grades[it.arq] = { gs, cel };
    gravar(it.arq, gs, cel);
  }
  for (const it of lista) if (it.espelho) { const d = grades[it.espelho]; gravar(it.arq, d.gs.map(g => g.map(l => l.slice().reverse())), d.cel); }

  // poses de pesca: desenhadas de propósito (pesca_poses.js, 18/12), mesmos nomes e pivôs de Resources/Pesca/Poses;
  // maos.json diz à Pescaria de onde sai a vara em cada pose.
  const POSES = path.join(RAIZ, 'Assets', 'Resources', 'Pesca', 'Poses'), POSES_F = path.join(RAIZ, 'Assets', 'Resources', 'Pesca', 'PosesFemPrata');
  fs.mkdirSync(POSES_F, { recursive: true });
  if (!fs.existsSync(POSES_F + '.meta')) fs.writeFileSync(POSES_F + '.meta', fs.readFileSync(POSES + '.meta', 'utf8').replace(/^guid: .*$/m, 'guid: ' + novoGuid()));
  const cel96 = { w: 96, h: 96, ox: 38, oy: 30 };
  const PP = require('./pesca_poses.js'), poses = [], maosDesenho = {};
  // Desenhadas à mão (PP.DESENHADAS), no estilo do braço parado dela: de lado o braço vai 1–2 px para a frente
  // e a mão fica à frente do quadril; de frente as mangas dobram e as mãos se juntam na frente do manto; de costas
  // os braços dobram para a frente e as mãos somem; armando = os braços erguidos do "segurando item".
  const BRACO_PESCA = { x: 10, y: 20, p: ['OZYXO..', 'OZYXO..', 'OZYXO..', '.OZYXO.', '.OZYXO.', '..OuuUO', '..ljkl.', '...ll..'] };
  const LINHAS = {
    frente: { 22: '...OZYOYYYYYYOYXO...', 23: '...OZYYOneenOYYXO...', 24: '...OYZYYOYYOYYYXO...', 25: '....OYZYYOOYYYXO....',
      26: '.....OUulkklUuO.....', 27: '.....OXYljjlYXO.....', 28: '.....OuuullUUUO.....' },
    costas: { 24: '...OYYXOYAAYOYXXO...', 25: '....OXOZYYYYXOXO....', 26: '.....OZYYYYYYXO.....', 27: '.....OZYYYYYYXO.....' },
  };
  const comLinhas = (m, L) => { const r = new Map([...m].filter(([k]) => !L[xy(k)[1]]));
    for (const [y, s] of Object.entries(L)) [...s].forEach((ch, x) => { if (ch !== '.') r.set(K_(x, +y), ch); }); return r; };
  for (const [v, lista] of Object.entries(PP.POSES)) lista.forEach((p, i) => {
    const nome = PP.NOMES[v] + '_' + i;
    if (PP.DESENHADAS.includes(nome)) {
      let c;
      if (i === 0) { c = quadro(v, ERGUIDOS[v]); maosDesenho[nome] = v === 'lado' ? ERGUIDOS.lado.f[2] : ERGUIDOS[v].d[2]; }
      else if (v === 'lado') { const inc = p.inclina || 0;
        c = quadro(v, { f: BRACO_PESCA, t: null, inclina: inc, rabo: p.rabo, olhos: p.fechados ? 'fechados' : undefined }); maosDesenho[nome] = [13.5 + inc, 26.5]; }
      else { c = comLinhas(quadro(v, { olhos: p.fechados ? 'fechados' : undefined }), LINHAS[v]); maosDesenho[nome] = v === 'frente' ? [10, 27] : [10, 24]; }
      poses.push([nome, celula(c, cel96, nome)]);
      return;
    }
    const o = { olhos: p.fechados ? 'fechados' : undefined };
    if (v === 'lado') Object.assign(o, { f: [OMBRO.f, ...p.f], t: [OMBRO.t, ...p.t], inclina: p.inclina || 0, rabo: p.rabo });
    else Object.assign(o, { e: [OMBRO.e, ...p.e], d: [OMBRO.d, ...p.d], maos: p.sobre ? 'sobre' : undefined, semMaos: p.semMao });
    poses.push([PP.NOMES[v] + '_' + i, celula(quadro(v, o), cel96, PP.NOMES[v] + i)]);
  });
  fs.writeFileSync(path.join(POSES_F, 'maos.json'), PP.maosJson(maosDesenho));
  for (const [nome, g] of poses) {
    if (!fs.existsSync(path.join(POSES, nome + '.png'))) continue;
    const folha = { w: 96, h: 96, p: new Array(96 * 96).fill(null) };
    g.forEach((l, y) => l.forEach((c, x) => { if (c) folha.p[y * 96 + x] = [c[0], c[1], c[2], 255]; }));
    const arquivo = path.join(POSES_F, nome + '.png'); B.gravar(arquivo, folha);
    if (!fs.existsSync(arquivo + '.meta')) fs.writeFileSync(arquivo + '.meta', fs.readFileSync(path.join(POSES, nome + '.png.meta'), 'utf8').replace(/^guid: .*$/m, 'guid: ' + novoGuid()));
  }
  console.log('ok: ' + lista.length + ' folhas em Assets/Sprites/MCFemPrata e ' + poses.length + ' poses de pesca em Resources/Pesca/PosesFemPrata');
}
console.log('ok: Docs/Personagem/feminina (folhas) e Prints/previa_feminina_movimento|ferramentas (.png e .gif)');

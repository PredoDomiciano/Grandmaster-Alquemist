// Demais animações do personagem masculino: as mesmas que a jogadora tem hoje, nenhuma a mais, com o
// mesmo número de quadros e o corpo no mesmo lugar de cada folha dela (a skin troca quadro por quadro):
//   parado (frente respirando + respiração de lado e de costas), dano, queda, segurando item (parado e
//   andando), machado, enxada, picareta, regador e ataque com espada.
// Como é feito: o corpo dele vem das peças do animacoes.js (cabeça, tronco, pernas, rabo de cavalo,
// braços). A folha dela serve só de guia da pose: em cada quadro mede o quanto a cabeça e o tronco
// descem ou inclinam (pela faixa dourada da cabeça dela) e onde ficam as mãos; os braços dele são
// desenhados do ombro até a mão. A ferramenta, o regador, a espada e os riscos brancos do golpe são
// os mesmos do jogo e são copiados da folha dela como estão.
// Quadros brancos (piscada do dano e da queda) = a silhueta dele em branco.
// Saídas:
//   Docs/Personagem/animacoes/MCM <animação> <vista>.png      as folhas
//   Assets/Sprites/MCMasc/<pasta>/MCM ....png                 as mesmas folhas para o Unity (o .meta só na 1ª vez)
//   Prints/previa_masculino_acoes_*.png e .gif                 prévias ampliadas
// Rodar: node Docs/Personagem/gerador/animacoes_acoes.js
const fs = require('fs'), path = require('path');
const G = require('./animacoes.js');
const { B, COR, OX, OY, RAIZ, nova, por, trocar, espelharGrade, F, C, C_RABO, quadroFC, P_PARADO, P_PARADO_COSTAS, P_PASSO,
  PL_PARADO, PL_PASSO_A, PL_PASSO_B, D_CABECA, D_TRONCO, D_RABO, BR_CAIDO, BR_FRENTE } = G;
const FEM = path.join(RAIZ, 'Assets', 'Sprites', 'MCFem'), MASC = path.join(RAIZ, 'Assets', 'Sprites', 'MCMasc');

// ---------- cores: as dele + as copiadas da folha dela (ferramentas, efeitos) ----------
const CORES = { ...COR }, porCor = new Map(Object.entries(COR).map(([ch, c]) => [c.join(','), ch]));
function letra(rgb) {
  const k = rgb.slice(0, 3).join(',');
  if (!porCor.has(k)) { const ch = String.fromCharCode(0x3a0 + porCor.size); porCor.set(k, ch); CORES[ch] = rgb.slice(0, 3); }
  return porCor.get(k);
}
const BRANCO = letra([255, 255, 255]);

// ---------- grades ----------
const grade = (w, h) => Array.from({ length: h }, () => new Array(w).fill('.'));
function colar(dst, src, x0, y0) {
  src.forEach((l, y) => l.forEach((ch, x) => { const X = x0 + x, Y = y0 + y;
    if (ch === '.' || X < 0 || Y < 0 || Y >= dst.length || X >= dst[0].length) return; dst[Y][X] = ch; }));
}
// Quadro das peças (32x40, modelo em (OX, OY)) colado numa célula com o (0,0) do modelo em (ox, oy).
const noLugar = (dst, g, ox, oy) => colar(dst, g, ox - OX, oy - OY);
const embranquecer = g => g.map(l => l.map(ch => ch === '.' ? '.' : BRANCO));
// Desloca as linhas y0..y1 do modelo (na grade de 32x40) d px para baixo (d < 0 = para cima).
function deslocarLinhas(g, y0, y1, d) {
  const r = g.map(l => l.slice()), lin = y => OY + y;
  if (d > 0) for (let y = y1; y >= y0; y--) r[lin(y) + d] = g[lin(y)].slice();
  else for (let y = y0; y <= y1; y++) r[lin(y) + d] = g[lin(y)].slice();
  if (d > 0) for (let y = y0; y < y0 + d; y++) r[lin(y)] = new Array(g[0].length).fill('.');
  return r;
}

// ---------- rosto de dor (olhos fechados): troca as peças da cabeça só enquanto monta o quadro ----------
function olhosFechados(fazer) {
  const f = F.cabeca.slice(), d = D_CABECA.slice();
  F.cabeca[13] = trocar(trocar(F.cabeca[13], 7, '7'), 12, '7');
  F.cabeca[14] = trocar(trocar(F.cabeca[14], 6, 'ee'), 12, 'ee');
  D_CABECA[10] = trocar(D_CABECA[10], 11, '7');   // olho de lado: (15,13) e (14,14) do modelo
  D_CABECA[11] = trocar(D_CABECA[11], 10, 'ee');
  try { return fazer(); } finally { F.cabeca.splice(0, F.cabeca.length, ...f); D_CABECA.splice(0, D_CABECA.length, ...d); }
}

// ---------- corpo ----------
// De frente/costas. dx = tronco e cabeça para o lado; dy = quanto descem (agachado; negativo = esticado,
// com a calça mais comprida). bracos: false = sem braços (desenhados depois), true = caídos (be/bd como no quadroFC).
function corpoFC(costas, { dx = 0, dy = 0, bracos = false, be = 0, bd = 0, fechados = false, cabeca = 0, pernas = null, rabo = 0, virado = false } = {}) {
  const sobe = -dy;
  if (!pernas) pernas = sobe > 0 ? [...Array(sobe).fill(P_PARADO[0]), ...(costas ? P_PARADO_COSTAS : P_PARADO)] : P_PARADO;
  const op = { sobe, pernas, dx, cabeca, rabo, virado, be: bracos ? be : [], bd: bracos ? bd : [] };
  return fechados && !costas ? olhosFechados(() => quadroFC(costas, op)) : quadroFC(costas, op);
}
// De costas a cabeça fica na frente dos braços levantados: redesenha cabeça e rabo de cavalo por cima.
function cabecaPorCima(g, { dx = 0, dy = 0, cabeca = 0, rabo = 0 } = {}) {
  const sobe = -dy;
  por(g, C.cabeca, dx, cabeca - sobe);
  C_RABO.forEach((l, j) => por(g, [l], 7 + dx + (j >= 6 ? rabo : j >= 3 ? Math.sign(rabo) * Math.max(0, Math.abs(rabo) - 1) : 0), 16 - sobe + j));
}
// De lado (virado para a direita), como o quadroLado do animacoes.js, mas o rabo de cavalo acompanha a
// cabeça quando ele inclina. inclina = cabeça e peito para a frente (negativo = para trás); dy como acima.
function corpoLado({ dy = 0, inclina = 0, pernas = PL_PARADO, linha = 29, braco = null, mao = null, fechados = false, atraso = 0, sobe: sobeAndar = 0, rabo = true, cabeca = true } = {}) {
  let sobe = -dy + sobeAndar;
  if (-dy > 0 && pernas === PL_PARADO) { pernas = [...Array(-dy).fill(PL_PARADO[0]), ...PL_PARADO]; linha = 29 + dy; }
  const fazer = () => {
    const g = nova(), meio = Math.floor(inclina / 2);
    if (rabo) D_RABO.forEach((s, j) => por(g, [s], (j < 12 ? inclina : j < 18 ? meio : Math.floor(meio / 2)) + (j >= 18 ? -2 : j >= 10 ? -1 : 0) * atraso, 1 - sobe + j));
    if (mao) por(g, mao.p, mao.x + inclina, mao.y - sobe);
    por(g, pernas, 2, linha);
    D_TRONCO.forEach((l, j) => por(g, [l], 7 + (j < 4 ? inclina : j < 7 ? meio : 0), 16 - sobe + j));
    if (cabeca) por(g, D_CABECA, 4 + inclina, 3 - sobe);
    if (braco) por(g, braco.p, braco.x + inclina, 19 - sobe);
    return g;
  };
  return fechados ? olhosFechados(fazer) : fazer();
}

// ---------- braços desenhados do ombro até a mão ----------
// Manga de 3 px com contorno, luz do lado de cima/esquerda e punho dourado perto da mão.
// longe = braço do outro lado do corpo (mais escuro). Coordenadas da célula.
function manga(g, sx, sy, hx, hy, longe = false, { punho = true, encurta = true } = {}) {
  const vx = hx - sx, vy = hy - sy, comp = Math.hypot(vx, vy);
  if (comp < 1.5) return;
  const ux = vx / comp, uy = vy / comp, fim = encurta ? comp - 1.2 : comp;
  let nx = -uy, ny = ux; if (nx + ny > 0) { nx = -nx; ny = -ny; }
  const membro = new Map(), proj = (x, y) => (x - sx) * ux + (y - sy) * uy;
  for (let y = Math.floor(Math.min(sy, hy) - 3); y <= Math.ceil(Math.max(sy, hy) + 3); y++)
    for (let x = Math.floor(Math.min(sx, hx) - 3); x <= Math.ceil(Math.max(sx, hx) + 3); x++) {
      const t = Math.max(0, Math.min(fim, proj(x, y))), ex = x - sx - t * ux, ey = y - sy - t * uy;
      if (Math.hypot(ex, ey) > 1.25) continue;
      const lado = ex * nx + ey * ny;
      let ch = punho && t > fim - 1.6 ? (lado > 0.3 ? 'Y' : 'y') : (lado > 0.5 ? 'W' : lado < -0.5 ? 'v' : 'V');
      if (longe) ch = { W: 'V', V: 'v', v: 'v', Y: 'y', y: 'y' }[ch];
      membro.set(x + ',' + y, ch);
    }
  const dentro = (x, y) => y >= 0 && x >= 0 && y < g.length && x < g[0].length;
  for (const [k, ch] of membro) { const [x, y] = k.split(',').map(Number); if (dentro(x, y)) g[y][x] = ch; }
  for (const k of membro.keys()) { const [x, y] = k.split(',').map(Number);
    for (const [a, b] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) { const X = x + a, Y = y + b;
      if (membro.has(X + ',' + Y) || !dentro(X, Y) || proj(X, Y) < 1.5) continue;   // no ombro não contorna (emenda no tronco)
      g[Y][X] = 'u'; } }
}
// Mão simples (quando a mão dela não aparece no quadro): 2x2 de pele com contorno.
function maoSimples(g, hx, hy) {
  const x = Math.round(hx - 0.5), y = Math.round(hy - 0.5);
  [[0, 0, '7'], [1, 0, 'g'], [0, 1, 'g'], [1, 1, 'k'], [-1, 0, 'a'], [2, 0, 'a'], [-1, 1, 'a'], [2, 1, 'a'], [0, 2, 'a'], [1, 2, 'a'], [0, -1, 'a'], [1, -1, 'a']]
    .forEach(([a, b, ch]) => { if (g[y + b] && g[y + b][x + a] !== undefined) g[y + b][x + a] = ch; });
}

// ---------- leitura da folha dela (só como guia) ----------
const chave = c => c ? c.slice(0, 3).join(',') : '';
const FAIXA = new Set(['255,242,97', '222,161,18', '125,147,63']);
const PELE = new Set(['254,235,216', '239,199,174', '217,158,134', '193,118,87']);
const CORPO_DELA = new Set(['44,42,70', '45,64,121', '33,111,155', '35,27,50', '80,39,39', '194,231,235', '125,156,197', '173,121,92', '176,110,23', '116,65,57', ...FAIXA, ...PELE]);
const AMBIGUAS = new Set(['14,7,27', '149,162,193', '245,254,255', '63,26,11']);   // contorno e cinzas que aparecem no corpo e na ferramenta
const DA_FERRAMENTA = new Set(['177,197,216', '172,109,27', '255,255,255', '226,151,29', '104,57,24', '172,22,45', '83,82,122', '139,80,24', '115,119,160',
  '58,61,89', '134,180,187', '96,127,144', '173,219,236', '31,171,224']);
const cacheFolhas = new Map();
function quadroDela(arq, cw, ch, i) {
  if (!cacheFolhas.has(arq)) cacheFolhas.set(arq, B.lerPNG(path.join(FEM, arq)));
  const im = cacheFolhas.get(arq), q = [];
  for (let y = 0; y < ch; y++) { const l = []; for (let x = 0; x < cw; x++) { const p = im.p[y * im.w + i * cw + x]; l.push(p && p[3] ? p : null); } q.push(l); }
  return q;
}
// Faixa da cabeça (caixa), camada da ferramenta (cores dela + contorno encostado nelas) e se o quadro é a piscada branca.
function analisar(q) {
  const h = q.length, w = q[0].length, k = (x, y) => x + ',' + y;
  let n = 0, nb = 0; for (const l of q) for (const p of l) if (p) { n++; if (chave(p) === '255,255,255') nb++; }
  const branco = nb > n * 0.5, ferr = new Set();
  if (!branco) {
    for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) if (q[y][x] && DA_FERRAMENTA.has(chave(q[y][x]))) ferr.add(k(x, y));
    for (let passo = 0; passo < 3; passo++) {
      const novos = [];
      for (const s of ferr) { const [x, y] = s.split(',').map(Number);
        for (const [a, b] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) { const X = x + a, Y = y + b;
          if (X < 0 || Y < 0 || X >= w || Y >= h || !q[Y][X] || ferr.has(k(X, Y)) || !AMBIGUAS.has(chave(q[Y][X]))) continue;
          let encosta = false; for (const [c, d] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) { const P = q[Y + d] && q[Y + d][X + c]; if (P && CORPO_DELA.has(chave(P))) encosta = true; }
          if (!encosta) novos.push(k(X, Y)); } }
      novos.forEach(s => ferr.add(s));
    }
  }
  let faixa = null;
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) if (q[y][x] && FAIXA.has(chave(q[y][x]))) {
    if (!faixa) faixa = { x0: x, y0: y, x1: x, y1: y };
    faixa.x0 = Math.min(faixa.x0, x); faixa.x1 = Math.max(faixa.x1, x); faixa.y0 = Math.min(faixa.y0, y); faixa.y1 = Math.max(faixa.y1, y);
  }
  return { branco, ferr, faixa };
}
// Mãos dela: pele a até 2 px da ferramenta, fora do rosto, crescendo pela pele; devolve os grupos (8-conexos).
function maosDela(q, ferr, rosto) {
  const h = q.length, w = q[0].length, k = (x, y) => x + ',' + y;
  const ehPele = (x, y) => x >= 0 && y >= 0 && x < w && y < h && q[y][x] && PELE.has(chave(q[y][x]))
    && !(x >= rosto.x0 && x <= rosto.x1 && y >= rosto.y0 && y <= rosto.y1);
  const pele = new Set();
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) if (ehPele(x, y)) {
    let perto = false; for (let b = -2; b <= 2 && !perto; b++) for (let a = -2; a <= 2; a++) if (ferr.has(k(x + a, y + b))) { perto = true; break; }
    if (perto) pele.add(k(x, y));
  }
  for (let passo = 0; passo < 2; passo++) for (const s of [...pele]) { const [x, y] = s.split(',').map(Number);
    for (let b = -1; b <= 1; b++) for (let a = -1; a <= 1; a++) if (ehPele(x + a, y + b)) pele.add(k(x + a, y + b)); }
  const grupos = [], visto = new Set();
  for (const s of pele) { if (visto.has(s)) continue;
    const pts = [], fila = [s]; visto.add(s);
    while (fila.length) { const t = fila.pop(); const [x, y] = t.split(',').map(Number); pts.push([x, y]);
      for (let b = -1; b <= 1; b++) for (let a = -1; a <= 1; a++) { const u = k(x + a, y + b); if (pele.has(u) && !visto.has(u)) { visto.add(u); fila.push(u); } } }
    if (pts.length < 2) continue;
    grupos.push({ pts, cx: pts.reduce((s, p) => s + p[0], 0) / pts.length + 0.5, cy: pts.reduce((s, p) => s + p[1], 0) / pts.length + 0.5,
      x0: Math.min(...pts.map(p => p[0])), x1: Math.max(...pts.map(p => p[0])) + 1 });
  }
  return grupos;
}

// ---------- quadro guiado pela folha dela (ferramentas, regador, ataque) ----------
// vista: 'frente' | 'lado' | 'costas'; (ox, oy) = onde fica o (0,0) do modelo dele na célula (o mesmo dela).
function quadroGuiado(ela, vista, ox, oy, extra = {}) {
  const cw = ela[0].length, ch = ela.length, an = analisar(ela);
  const refY = vista === 'costas' ? 9 : 5;
  let dx = 0, dy = 0;
  if (an.faixa && an.faixa.y1 - an.faixa.y0 >= 3) { dx = an.faixa.x0 - (ox + 3); dy = an.faixa.y0 - (oy + refY); }
  if (extra.dx !== undefined) dx = extra.dx; if (extra.dy !== undefined) dy = extra.dy;
  const rosto = vista === 'frente' ? { x0: 4, y0: 8, x1: 15, y1: 16 } : vista === 'lado' ? { x0: 8, y0: 8, x1: 18, y1: 16 } : { x0: 2, y0: 11, x1: 17, y1: 16 };
  const r = { x0: rosto.x0 + ox + dx, x1: rosto.x1 + ox + dx, y0: rosto.y0 + oy + dy, y1: rosto.y1 + oy + dy };
  const grupos = maosDela(ela, an.ferr, r);
  const g = grade(cw, ch);
  if (vista === 'lado') {
    // ombro de cá (por cima do corpo) e de lá (por baixo)
    const perto = [ox + dx + 10, oy + dy + 20.5], longe = [ox + dx + 8, oy + dy + 20.5];
    let alvoPerto = null, alvoLonge = null;
    if (grupos.length === 1) alvoPerto = alvoLonge = [grupos[0].cx, grupos[0].cy];
    else if (grupos.length >= 2) {
      const dist = (gp, o) => Math.hypot(gp.cx - o[0], gp.cy - o[1]);
      const [a, b] = grupos.slice().sort((p, q) => dist(p, perto) - dist(q, perto));
      alvoPerto = [a.cx, a.cy]; alvoLonge = [b.cx, b.cy];
    }
    if (alvoLonge) manga(g, longe[0], longe[1], alvoLonge[0], alvoLonge[1], true);
    noLugar(g, corpoLado({ dy, inclina: dx, braco: alvoPerto ? null : BR_CAIDO }), ox, oy);
    if (alvoPerto) manga(g, perto[0], perto[1], alvoPerto[0], alvoPerto[1]);
  } else {
    const costas = vista === 'costas', E = [ox + dx + 5.5, oy + dy + 21], D = [ox + dx + 14.5, oy + dy + 21];
    let alvoE = null, alvoD = null;
    if (grupos.length === 1) { const p = grupos[0]; alvoE = [Math.min(p.x0 + 1, p.cx), p.cy]; alvoD = [Math.max(p.x1 - 1, p.cx), p.cy]; }
    else if (grupos.length >= 2) { const s = grupos.slice().sort((p, q) => p.cx - q.cx); alvoE = [s[0].cx, s[0].cy]; alvoD = [s[s.length - 1].cx, s[s.length - 1].cy]; }
    noLugar(g, corpoFC(costas, { dx, dy, bracos: !alvoE }), ox, oy);   // sem mãos à vista: braços caídos
    // mão acima da cabeça: o braço sobe pelo lado da cabeça (cotovelo na altura dos olhos) em vez de cruzar o rosto
    const braco = (S, alvo, lado) => {
      if (alvo[1] < oy + dy + 12) { const cx = ox + dx + (lado < 0 ? 2.5 : 16.5), cy = oy + dy + 12;
        manga(g, S[0], S[1], cx, cy, false, { punho: false, encurta: false }); manga(g, cx, cy, alvo[0], alvo[1]); }
      else manga(g, S[0], S[1], alvo[0], alvo[1]);
    };
    if (alvoE) { braco(E, alvoE, -1); braco(D, alvoD, 1); }
    if (costas) { const t = grade(32, 40); cabecaPorCima(t, { dx, dy }); noLugar(g, t, ox, oy); }
  }
  // mãos e ferramenta como estão na folha dela
  for (const gp of grupos) for (const [x, y] of gp.pts) g[y][x] = letra(ela[y][x]);
  if (!extra.semFerramenta) for (const s of an.ferr) { const [x, y] = s.split(',').map(Number); g[y][x] = letra(ela[y][x]); }
  return g;
}

// =====================================================================
// ANIMAÇÕES
// =====================================================================
// Células: as de 20 px de largura dela viram 32 (o corpo no mesmo centro, com folga para o rabo de cavalo);
// as de 56 (queda) e 96 (ferramentas, ataque) ficam do mesmo tamanho, com o corpo onde está o dela.
const ANIM = [];   // { pasta, arqDela, arqDele, cwDela, chDela, cw, ch, quadros }
function folha(pasta, dela, dele, cwDela, chDela, cw, ch, quadros) { ANIM.push({ pasta, arqDela: dela, arqDele: dele, cwDela, chDela, cw, ch, quadros }); }

// ---- Parado: frente (2 quadros, o 2º respira: cabeça e peito sobem 1 px); de lado e de costas o jogo usa
// o quadro parado do andar + um quadro de respiração (cabeça e peito descem 1 px), como os dela.
{
  const frente = corpoFC(false, { bracos: true });
  folha('Idle', 'Idle/Animation MCF Idle.png', 'Animation MCM Idle', 20, 36, 32, 40, [frente, deslocarLinhas(frente, 1, 19, -1)]);
  folha('Idle', 'Idle/MCF Respira Right.png', 'MCM Respira Right', 20, 36, 32, 40, [deslocarLinhas(corpoLado({ braco: BR_CAIDO }), 0, 18, 1)]);
  folha('Idle', 'Idle/MCF Respira Up.png', 'MCM Respira Up', 20, 36, 32, 40, [deslocarLinhas(corpoFC(true, { bracos: true }), 0, 18, 1)]);
}

// ---- Dano (5 quadros): susto, piscada branca, recuo com os olhos fechados (o corpo pula 1 px; de lado
// inclina para trás e vai 1 px para trás), piscada, recuo.
const deslocar = (g, dx, dy) => { const r = grade(g[0].length, g.length); colar(r, g, dx, dy); return r; };
function dano(vista) {
  const parado = vista === 'lado' ? corpoLado({ braco: BR_CAIDO }) : corpoFC(vista === 'costas', { bracos: true });
  const recuo = vista === 'lado' ? deslocar(corpoLado({ inclina: -1, braco: BR_FRENTE, fechados: true }), -1, -1)
    : deslocar(corpoFC(vista === 'costas', { bracos: true, be: -1, bd: -1, fechados: true }), 0, -1);
  return [parado, embranquecer(recuo), recuo, embranquecer(recuo), recuo];
}
for (const [v, arq] of [['frente', 'down'], ['lado', 'right'], ['costas', 'up']]) folha('Damage', `Damage/MCF Damage ${arq}.png`, `MCM Damage ${arq}`, 20, 36, 32, 40, dano(v));

// ---- Segurando item (célula dela 20x46 → 32x50; o corpo 10 px abaixo do topo, como o dela):
// os dois braços levantados com as mãos nos cantos de cima da cabeça. Parado (2 quadros, respira) e andando (4).
const LEV_E = ['.aaaa.', '.a77a.', '.a7ga.', '.aaaa.', 'uyYYyu', 'uWVVu.', 'uWVVu.', 'uWVVu.', 'uWVVu.', 'uWVVu.', 'uWVVu.', 'uWVVu.', 'uWVVu.',
  'uWVVu.', 'uWVVu.', '.uWVu.', '.uWVu.', '.uWVVu'];                                          // canto em (1,4): mão em cima, manga descendo até o ombro
const LEV_D = LEV_E.map(l => [...l].reverse().map(ch => ch === 'W' ? 'v' : ch).join(''));   // canto em (13,4)
const LEV_LADO = ['aaaa..', 'a77a..', 'a7ga..', 'aaaa..', 'uyYyu.', 'uWVvu.', 'uWVvu.', 'uWVvu.', 'uWVvu.', 'uWVvu.', 'uWVvu.', '.uWVvu', '.uWVvu',
  '.uWVvu', '..uWVu', '..uWVu'];                                                             // canto em (6,4)
function segurando(vista, { sobe = 0, pernas = null, virado = false, rabo = 0, atraso = 0, pernasLado = PL_PARADO, linha = 29 } = {}) {
  let g;
  if (vista === 'lado') { g = corpoLado({ sobe, pernas: pernasLado, linha, atraso }); por(g, LEV_LADO, 6, 4 - sobe); }
  else {
    g = corpoFC(vista === 'costas', { dy: -sobe, pernas: pernas || P_PARADO, virado, rabo });
    if (pernas && pernas !== P_PARADO) { /* pernas do passo já sobem com o corpo no quadroFC */ }
    por(g, LEV_E, 1, 4 - sobe); por(g, LEV_D, 13, 4 - sobe);
    if (vista === 'costas') cabecaPorCima(g, { dy: -sobe, rabo });
  }
  const c = grade(32, 50); colar(c, g, 0, 10); return c;
}
{
  const p = segurando('frente');
  folha('Holding iten', 'Holding iten/MCF Holding Idle.png', 'MCM Holding Idle', 20, 46, 32, 50, [p, (() => { const c = grade(32, 50);
    colar(c, deslocarLinhas(p.slice(10), 0, 19, -1), 0, 10); return c; })()]);
  // andando: os mesmos passos do andar dele (passo, parado, passo, parado)
  const fc = c => [segurando(c, { sobe: 1, pernas: P_PASSO, rabo: 1 }), segurando(c), segurando(c, { sobe: 1, pernas: P_PASSO, virado: true, rabo: -1 }), segurando(c)];
  const lado = [segurando('lado', { sobe: 1, pernasLado: PL_PASSO_A, linha: 28, atraso: 1 }), segurando('lado'), segurando('lado', { sobe: 1, pernasLado: PL_PASSO_B, linha: 28, atraso: 1 }), segurando('lado')];
  folha('Holding iten', 'Holding iten/MCF Holding Walking Down.png', 'MCM Holding Walking Down', 20, 46, 32, 50, fc('frente'));
  folha('Holding iten', 'Holding iten/MCF Holding Walking Right.png', 'MCM Holding Walking Right', 20, 46, 32, 50, lado);
  folha('Holding iten', 'Holding iten/MCF Holding Walking Up.png', 'MCM Holding Walking Up', 20, 46, 32, 50, fc('costas'));
}

// ---- Queda (10 quadros de 56x46, corpo com o (0,0) do modelo em (16, 9), os pés no mesmo chão dos dela):
// susto, piscada, olhos fechados, piscada, olhos fechados e cai: de frente ajoelha e tomba para a frente,
// de lado dobra o tronco e deita de bruços, de costas cai para a frente (para longe).
const QX = 16, QY = 9;
// Tira linhas do modelo (de baixo para cima, começando pelas pernas) para o corpo "afundar" ajoelhando.
function afundar(g, n, ordem) {
  let r = g.map(l => l.slice());
  for (const y of ordem.slice(0, n).sort((a, b) => a - b)) {   // de cima para baixo: as linhas de baixo não mudam de lugar
    // a linha y sai e tudo o que está acima desce 1
    const lin = OY + y; r.splice(lin, 1); r.unshift(new Array(r[0].length).fill('.'));
  }
  return r;
}
// Gira um desenho (pixel a pixel, vizinho mais próximo) em volta de (cx, cy), ângulo em graus (horário).
function girar(g, cx, cy, graus) {
  const a = graus * Math.PI / 180, cs = Math.cos(a), sn = Math.sin(a), h = g.length, w = g[0].length, r = grade(w, h);
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) {
    const px = x + 0.5 - cx, py = y + 0.5 - cy, sx = Math.floor(cx + px * cs + py * sn), sy = Math.floor(cy - px * sn + py * cs);
    if (sx >= 0 && sy >= 0 && sx < w && sy < h) r[y][x] = g[sy][sx];
  }
  return r;
}
function queda(vista) {
  const q = () => grade(56, 46), em = (g, dx = 0, dy = 0) => { const c = q(); noLugar(c, g, QX + dx, QY + dy); return c; };
  const costas = vista === 'costas', lado = vista === 'lado';
  const susto = em(lado ? corpoLado({ braco: BR_CAIDO }) : corpoFC(costas, { bracos: true }));
  const fechado = em(lado ? corpoLado({ braco: BR_CAIDO, fechados: true }) : corpoFC(costas, { bracos: true, fechados: true }), 0, -1);
  const fim = [];
  if (vista === 'frente') {
    const ordem = [30, 31, 29, 32, 27, 26, 25, 24, 23, 22, 21, 20, 19, 18, 17, 28];
    const base = corpoFC(false, { bracos: true, fechados: true });
    fim.push(em(afundar(corpoFC(false, { bracos: true, be: 1, bd: 1, fechados: true, cabeca: 1 }), 1, ordem), 0, 1));
    fim.push(em(afundar(base, 4, ordem), 0, 2));
    fim.push(em(afundar(corpoFC(false, { bracos: true, be: 1, bd: 1, fechados: true, cabeca: 1 }), 8, ordem), 0, 1));
    fim.push(em(afundar(corpoFC(false, { bracos: true, be: 2, bd: 2, fechados: true, cabeca: 2 }), 11, ordem), 0, 1));
    // de bruços, a cabeça no chão e as costas do manto aparecendo atrás
    fim.push(olhosFechados(() => { const g = nova();
      por(g, ['....uuuuuuuu....', '..uuVVVVVVVVuu..', '.uVVWVVVVVVVVvu.', '.uVWVVVyyVVVVvu.', '.uVVVVVVVVVVVvu.'], 2, 16);
      por(g, F.cabeca.slice(0, 16), 0, 17); return em(g); }));
  } else if (costas) {
    const ordem = [30, 31, 29];
    fim.push(em(corpoFC(true, { bracos: true }), 0, -1));
    fim.push(em(corpoFC(true, { bracos: true, be: -1, bd: -1 }), 0, -2));
    fim.push(em(afundar(corpoFC(true, { bracos: true, be: -1, bd: -1 }), 3, ordem), 0, -1));
    fim.push(em(afundar(corpoFC(true, { bracos: true, be: -2, bd: -2, cabeca: 1 }), 3, ordem), 0, -1));
    fim.push(em(afundar(corpoFC(true, { bracos: true, be: -2, bd: -2, cabeca: 2 }), 3, ordem), 0, -1));
  } else {
    // de lado: a parte de cima gira em volta do quadril; no fim o corpo inteiro deita de bruços
    // (o giro é feito já na célula de 56x46, para a cabeça não sair da grade de 32x40)
    // Dobrando: só o tronco (com o braço) gira em volta do quadril; a cabeça continua em pé, levada até o
    // pescoço girado, com o rabo de cavalo pendurado (cortado no chão). Girar o rosto deixava o desenho embolado.
    const tronco = em(corpoLado({ braco: BR_FRENTE, pernas: [], rabo: false, cabeca: false }));
    const cabeca = olhosFechados(() => em(corpoLado({ pernas: [], linha: 29 }).map((l, y) => y >= OY + 16 ? l.map((ch, x) => x < OX + 6 ? ch : '.') : l)));
    const pernas = em(corpoLado({ pernas: PL_PARADO, rabo: false }).map((l, y) => y < OY + 29 ? l.map(() => '.') : l));
    const PIV = [QX + 11, QY + 29];
    const ponto = (x, y, graus) => { const a = graus * Math.PI / 180, px = x - PIV[0], py = y - PIV[1];
      return [PIV[0] + px * Math.cos(a) - py * Math.sin(a), PIV[1] + px * Math.sin(a) + py * Math.cos(a)]; };
    const dobra = (graus, ajoelha = 0) => { const g = q(), [nx, ny] = ponto(QX + 11, QY + 16, graus);
      colar(g, pernas, 0, 0); colar(g, girar(tronco, PIV[0], PIV[1], graus), 0, ajoelha);
      colar(g, deslocar(cabeca, Math.round(nx - QX - 11), Math.round(ny - QY - 16) + ajoelha).map((l, y) => y > QY + 33 ? l.map(() => '.') : l), 0, 0);
      return g; };
    fim.push(em(corpoLado({ braco: BR_FRENTE, fechados: true, inclina: 2, dy: 1 })));
    fim.push(dobra(30, 1));
    fim.push(dobra(50, 2));
    // deitado de bruços: o corpo inteiro gira em volta do pé; o rabo de cavalo gira junto e encosta nas costas.
    // O penúltimo quadro é o mesmo deitado 2 px acima (o corpo bate no chão).
    const rabo = q(); D_RABO.forEach((l, j) => por(rabo, [l], QX - OX, QY - OY + 1 + j));
    const todo = em(corpoLado({ braco: BR_FRENTE, fechados: true, rabo: false }));
    const deitar = (graus, ex, ey) => { const a = graus * Math.PI / 180, c = deslocar(girar(todo, QX + 10, QY + 33, graus), ex, ey);
      colar(c, deslocar(girar(rabo, QX + 10, QY + 33, graus), ex + Math.round(Math.cos(a) * 3), ey + Math.round(Math.sin(a) * 3)), 0, 0); return c; };
    fim.push(deitar(90, -8, -9));
    fim.push(deitar(90, -7, -7));
  }
  return [susto, embranquecer(fechado), fechado, embranquecer(fechado), fechado, ...fim];
}
for (const [v, arq] of [['frente', 'Down'], ['lado', 'Right'], ['costas', 'Up']]) folha('Dead', `Dead/MCF Die ${arq}.png`, `MCM Die ${arq}`, 56, 46, 56, 46, queda(v));

// ---- Ferramentas, regador e ataque: guiados quadro a quadro pela folha dela (célula 96x96).
function guiada(pasta, arqDela, arqDele, n, vista, ox, oy) {
  const qs = []; for (let i = 0; i < n; i++) qs.push(quadroGuiado(quadroDela(arqDela, 96, 96, i), vista, ox, oy));
  folha(pasta, arqDela, arqDele, 96, 96, 96, 96, qs);
}
for (const s of ['Axe', 'Hoe', 'Pick']) for (const [v, arq] of [['frente', 'Down'], ['lado', 'Right'], ['costas', 'Up']])
  guiada(s, `${s}/MCF ${s} ${arq}.png`, `MCM ${s} ${arq}`, 5, v, 38, 30);
for (const [v, arq] of [['frente', 'Down'], ['lado', 'Right'], ['costas', 'Up']]) guiada('Watering', `Watering/MCF Watering ${arq}.png`, `MCM Watering ${arq}`, 3, v, 38, 30);
for (const [v, arq, oy] of [['frente', 'down', 31], ['lado', 'right', 30], ['costas', 'up', 31]]) guiada('Attack', `Attack/MCF attack ${arq}.png`, `MCM attack ${arq}`, 6, v, 38, oy);

// ---- Poses de pesca (18/12): desenhadas de propósito pela lista de pesca_poses.js (a mesma da feminina):
// cotovelo dobrado e mãos juntas no cabo; de costas só aparece o braço até o cotovelo. Mesmos nomes e pivôs de
// Resources/Pesca/Poses; maos.json diz à Pescaria de onde sai a vara. Antes eram o machado sem a ferramenta.
const PP = require('./pesca_poses.js'), POSES = [], MAOS_DESENHO = {};
// Esperando/puxando desenhados à mão a partir do braço parado dele (linhas inteiras da grade 32x40):
// de frente as mangas dobram para dentro e as mãos se juntam na frente do manto; de costas os braços
// dobram para a frente e as mãos somem atrás do corpo; de lado é o braço BR_FRENTE (mão à frente do quadril).
const PESCA_FRENTE = {
  23: '.........uWVVuyYYyuVVvu.........',
  24: '.........uVWVVuYVuVVVvu.........',
  25: '..........uVWVuYYuVVvu..........',
  26: '...........uyYa77gyyu...........',
  27: '...........uvVaggkVvu...........',
  28: '...........uyyyaayyyu...........',
};
const PESCA_COSTAS = {
  24: '.........uVVuVVooVVuVVu.........',
  25: '..........uVuVVVVVVuVu..........',
  26: '...........uvVVVVVVvu...........',
  27: '...........uvVVVVVVvu...........',
  28: '...........uyyyyyyyyu...........',
};
const comLinhas = (g, L) => { for (const [y, s] of Object.entries(L)) g[OY + +y] = [...s]; return g; };
{
  const ox = 38, oy = 30, c = ([x, y]) => [ox + x, oy + y];
  // braço do ombro S até o cotovelo e a mão (ou só até o cotovelo, semMao)
  const bracoPesca = (g, S, b, longe, semMao) => {
    const [cx, cy] = c(b[0]);
    if (b.length < 2 || semMao) { manga(g, S[0], S[1], cx, cy, longe, { punho: false, encurta: false }); return; }
    const [hx, hy] = c(b[1]);
    manga(g, S[0], S[1], cx, cy, longe, { punho: false, encurta: false }); manga(g, cx, cy, hx, hy, longe); maoSimples(g, hx, hy);
  };
  for (const [v, lista] of Object.entries(PP.POSES)) lista.forEach((p, i) => {
    const g = grade(96, 96), nome = `${PP.NOMES[v]}_${i}`;
    if (PP.DESENHADAS.includes(nome)) {
      if (i === 0) { noLugar(g, segurando(v).slice(10), ox, oy); MAOS_DESENHO[nome] = { lado: [7.5, 5.5], frente: [15.5, 5.5], costas: [16.5, 5] }[v]; }
      else if (v === 'lado') { noLugar(g, corpoLado({ braco: BR_FRENTE, inclina: p.inclina || 0, fechados: !!p.fechados }), ox, oy); MAOS_DESENHO[nome] = [13 + (p.inclina || 0), 26]; }
      else if (v === 'frente') { noLugar(g, comLinhas(corpoFC(false, { bracos: true, fechados: !!p.fechados }), PESCA_FRENTE), ox, oy); MAOS_DESENHO[nome] = [10, 27]; }
      else { noLugar(g, comLinhas(corpoFC(true, { bracos: true }), PESCA_COSTAS), ox, oy); MAOS_DESENHO[nome] = [10, 24]; }
      POSES.push({ nome, g });
      return;
    }
    if (v === 'lado') {
      bracoPesca(g, [ox + 8, oy + 20.5], p.t, true);
      noLugar(g, corpoLado({ inclina: p.inclina || 0, fechados: !!p.fechados }), ox, oy);
      bracoPesca(g, [ox + 10, oy + 20.5], p.f, false);
    } else {
      const costas = v === 'costas';
      noLugar(g, corpoFC(costas, { fechados: !!p.fechados }), ox, oy);
      if (costas && !p.sobre) { bracoPesca(g, c([5.5, 21]), p.e, true, p.semMao); bracoPesca(g, c([14.5, 21]), p.d, false, p.semMao);
        const tc = grade(32, 40); cabecaPorCima(tc, {}); noLugar(g, tc, ox, oy); }
      else { bracoPesca(g, c([5.5, 21]), p.e, false, p.semMao); bracoPesca(g, c([14.5, 21]), p.d, false, p.semMao); }
    }
    POSES.push({ nome: `${PP.NOMES[v]}_${i}`, g });
  });
}

// Esquerda = espelho da direita (as dela também são).
for (const a of ANIM.slice()) {
  if (!/Right|right/.test(a.arqDele)) continue;
  const troca = s => s.replace('Right', 'Left').replace('right', 'left');
  let arqDela = troca(a.arqDela);
  if (!fs.existsSync(path.join(FEM, arqDela))) arqDela = arqDela.replace(' Left', ' left');   // MCF Pick left.png
  ANIM.push({ ...a, arqDela, arqDele: path.basename(arqDela, '.png').replace('MCF', 'MCM'), quadros: a.quadros.map(espelharGrade) });
}
// A respiração de lado é só da direita (o jogo espelha); a esquerda gerada acima não existe nela.
for (let i = ANIM.length - 1; i >= 0; i--) if (!fs.existsSync(path.join(FEM, ANIM[i].arqDela))) ANIM.splice(i, 1);

// =====================================================================
// SAÍDAS
// =====================================================================
const pixels = g => g.map(l => l.map(ch => { if (ch === '.') return null; if (!CORES[ch]) throw new Error(`letra '${ch}' sem cor`); return CORES[ch]; }));
function montarFolha(a) {
  const n = a.quadros.length, f = { w: a.cw * n, h: a.ch, p: new Array(a.cw * n * a.ch).fill(null) };
  a.quadros.forEach((g, q) => {
    if (g.length !== a.ch || g[0].length !== a.cw) throw new Error(`${a.arqDele} quadro ${q}: ${g[0].length}x${g.length} (precisa de ${a.cw}x${a.ch})`);
    pixels(g).forEach((l, y) => l.forEach((c, x) => { if (c) f.p[y * f.w + q * a.cw + x] = [...c, 255]; }));
  });
  return f;
}
// Para o Unity: o .meta copia o da folha dela (mesmos recortes, nomes e pivôs; PPU 16, Point, sem compressão),
// trocando o guid, MCF por MCM e o tamanho do recorte quando a célula muda. Só é criado na primeira vez.
const novoGuid = () => require('crypto').randomBytes(16).toString('hex');
function noJogo(a, f) {
  const destino = path.join(MASC, a.pasta), pastaDela = path.join(FEM, a.pasta);
  fs.mkdirSync(destino, { recursive: true });
  if (!fs.existsSync(destino + '.meta')) fs.writeFileSync(destino + '.meta', fs.readFileSync(pastaDela + '.meta', 'utf8').replace(/^guid: .*$/m, 'guid: ' + novoGuid()));
  const arquivo = path.join(destino, a.arqDele + '.png');
  B.gravar(arquivo, f);
  if (fs.existsSync(arquivo + '.meta')) return;
  let meta = fs.readFileSync(path.join(FEM, a.arqDela + '.meta'), 'utf8').replace(/^guid: .*$/m, 'guid: ' + novoGuid()).replace(/MCF/g, 'MCM');
  if (a.cw !== a.cwDela || a.ch !== a.chDela) meta = meta
    .replace(/^(\s+)x: (\d+)(\r?)$/gm, (_, e, x, r) => `${e}x: ${x / a.cwDela * a.cw}${r}`)
    .replace(new RegExp(`^(\\s+)width: ${a.cwDela}(\\r?)$`, 'gm'), `$1width: ${a.cw}$2`)
    .replace(new RegExp(`^(\\s+)height: ${a.chDela}(\\r?)$`, 'gm'), `$1height: ${a.ch}$2`)
    .replace(`"gridSpriteSize":{"x":${a.cwDela}.0,"y":${a.chDela}.0}`, `"gridSpriteSize":{"x":${a.cw}.0,"y":${a.ch}.0}`);
  fs.writeFileSync(arquivo + '.meta', meta);
}
const pastaDocs = path.join(RAIZ, 'Docs', 'Personagem', 'animacoes'); fs.mkdirSync(pastaDocs, { recursive: true });
for (const a of ANIM) { const f = montarFolha(a); B.gravar(path.join(pastaDocs, a.arqDele + '.png'), f); noJogo(a, f); }

// Poses de pesca em Resources/Pesca/PosesMasc (o .meta copia o da pose dela, só na 1ª vez).
{
  const dela = path.join(RAIZ, 'Assets', 'Resources', 'Pesca', 'Poses'), dele = path.join(RAIZ, 'Assets', 'Resources', 'Pesca', 'PosesMasc');
  fs.mkdirSync(dele, { recursive: true });
  if (!fs.existsSync(dele + '.meta')) fs.writeFileSync(dele + '.meta', fs.readFileSync(dela + '.meta', 'utf8').replace(/^guid: .*$/m, 'guid: ' + novoGuid()));
  fs.writeFileSync(path.join(dele, 'maos.json'), PP.maosJson(MAOS_DESENHO));
  for (const p of POSES) {
    const f = { w: 96, h: 96, p: new Array(96 * 96).fill(null) };
    pixels(p.g).forEach((l, y) => l.forEach((c, x) => { if (c) f.p[y * 96 + x] = [...c, 255]; }));
    const arquivo = path.join(dele, p.nome + '.png');
    B.gravar(arquivo, f);
    if (!fs.existsSync(arquivo + '.meta')) fs.writeFileSync(arquivo + '.meta', fs.readFileSync(path.join(dela, p.nome + '.png.meta'), 'utf8').replace(/^guid: .*$/m, 'guid: ' + novoGuid()));
  }
}

// ---------- prévias: uma linha por folha (frente, direita, costas), sobre grama ----------
const grama = (x, y) => [(B.hash(x, y) % 9 === 0) ? 96 : 88, 118, 84];
function previa(nome, folhas, K, recorte) {
  const linhas = folhas.map(a => ({ a, r: recorte(a) }));
  const W = Math.max(...linhas.map(({ a, r }) => a.quadros.length * r.w)) * K, H = linhas.reduce((s, { r }) => s + r.h, 0) * K;
  const P = { w: W, h: H, p: new Array(W * H) };
  for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) P.p[y * W + x] = [...grama(x / K | 0, y / K | 0), 255];
  let y0 = 0;
  for (const { a, r } of linhas) {
    a.quadros.forEach((g, i) => pixels(g).forEach((l, y) => l.forEach((c, x) => {
      if (!c || x < r.x || y < r.y || x >= r.x + r.w || y >= r.y + r.h) return;
      for (let u = 0; u < K; u++) for (let v = 0; v < K; v++) P.p[((y0 + y - r.y) * K + v) * W + (i * r.w + x - r.x) * K + u] = [...c, 255]; })));
    for (let x = 0; x < W; x++) P.p[((y0 + r.h) * K - 1) * W + x] = [40, 60, 40, 255];
    y0 += r.h;
  }
  B.gravar(path.join(RAIZ, 'Prints', `previa_masculino_${nome}.png`), P);
}
const so = re => ANIM.filter(a => re.test(a.arqDele) && !/Left|left/.test(a.arqDele));
const inteiro = a => ({ x: 0, y: 0, w: a.cw, h: a.ch });
previa('parado_dano_segurando', so(/Idle|Respira|Damage|Holding/), 6, inteiro);
previa('queda', so(/Die/), 5, inteiro);
previa('ferramentas', so(/Axe|Hoe|Pick|Watering/), 4, () => ({ x: 6, y: 6, w: 84, h: 66 }));
previa('ataque', so(/attack/), 4, () => ({ x: 6, y: 10, w: 84, h: 66 }));
previa('pesca', ['Lado', 'Baixo', 'Cima'].map(n => ({ quadros: POSES.filter(p => p.nome.startsWith(n)).map(p => p.g), cw: 96, ch: 96 })), 4, () => ({ x: 6, y: 6, w: 84, h: 66 }));
console.log(`ok: ${ANIM.length} folhas em Docs/Personagem/animacoes e Assets/Sprites/MCMasc; prévias em Prints/previa_masculino_*.png`);

// Animações de andar e correr do personagem masculino, 4 quadros cada, nas 4 vistas.
// Como é feito: o modelo aprovado (masculino.js) é desmontado em peças (cabeça, tronco,
// braços, pernas, rabo de cavalo) e cada quadro é remontado com as peças deslocadas ou
// trocadas por poses desenhadas aqui (uma letra = um pixel, mesmas cores do modelo).
//   Andar:  passo A, parado, passo B, parado (o corpo sobe 1 px no passo, como o dela).
//   Correr: de frente/costas, joelho no alto e pé batendo no chão; de lado, cada perna pousa à
//           frente, passa embaixo do corpo, levanta atrás e volta no ar (o corpo sobe 2 px,
//           braços dobrados, tronco inclinado, rabo de cavalo esticado para trás).
// Célula de 32x40 com o corpo no meio (o mesmo centro da célula 20x36 do modelo, com
// 6 px de folga de cada lado e 2 em cima e embaixo para o cabelo e o pulo caberem).
// Saídas:
//   Docs/Personagem/animacoes/MCM walking|running Down|Right|Up|Left.png   folhas 128x40
//   Assets/Sprites/MCMasc/Walking e Running   as mesmas folhas, já recortadas para o Unity (aprovadas em 14/11)
//   Prints/previa_masculino_andar_correr.png   todos os quadros ampliados
//   Prints/previa_masculino_andar_correr.gif   animado: andar em cima, correr embaixo
// Rodar: node Docs/Personagem/gerador/animacoes.js
const fs = require('fs'), path = require('path');
const B = require('../../Escolas/gerador/base.js');
const M = require('./masculino.js');
const RAIZ = path.join(__dirname, '..', '..', '..');
const COR = { ...M.COR, 'p': [42, 36, 54], 'D': [84, 44, 18] };   // calça e bota da perna de trás (mais escuras)
const L = 32, A = 40, OX = 6, OY = 2;                             // célula e onde cai o (0,0) do modelo

// ---------- grade de letras ----------
const nova = () => Array.from({ length: A }, () => new Array(L).fill('.'));
// Põe uma peça com o canto em (x, y) do modelo; '.' não desenha, '_' apaga.
function por(g, peca, x, y) {
  peca.forEach((s, j) => [...s].forEach((ch, i) => { const cx = OX + x + i, cy = OY + y + j;
    if (ch === '.' || cx < 0 || cy < 0 || cx >= L || cy >= A) return; g[cy][cx] = ch === '_' ? '.' : ch; }));
}
const recorte = (linhas, x0, x1, y0, y1) => linhas.slice(y0, y1 + 1).map(s => s.slice(x0, x1 + 1));
const trocar = (s, x, txt) => s.slice(0, x) + txt + s.slice(x + txt.length);
const virar = peca => peca.map(s => [...s].reverse().join(''));
function espelharGrade(g) { return g.map(l => l.slice().reverse()); }

// =====================================================================
// FRENTE e COSTAS: cabeça, tronco sem braços, braços soltos e pernas por pose
// =====================================================================
function semBracos(linhas) {
  const r = linhas.slice(0, 29);
  const apaga = (y, a, b) => { r[y] = trocar(r[y], a, '.'.repeat(b - a + 1)); };
  // as linhas 20 e 21 (ombros) ficam no corpo: o braço é desenhado por cima e não abre buraco ao descer
  for (const y of [22, 23, 24]) { apaga(y, 3, 6); apaga(y, 13, 16); }
  apaga(25, 3, 5); apaga(25, 14, 16);
  return r;
}
// Separa a cabeça (linhas 0–15 mais as pontas das mechas, que descem até a 18) do tronco (16–28).
function separar(corpo, mechas) {
  const cabeca = corpo.slice(0, 16), tronco = corpo.slice(16);
  if (mechas) for (let j = 0; j < 3; j++) {
    cabeca.push(corpo[16 + j].slice(0, 5) + '..........' + corpo[16 + j].slice(15));
    tronco[j] = '.....' + corpo[16 + j].slice(5, 15) + '.....';
  }
  return { cabeca, tronco };
}
const F = separar((() => { const r = semBracos(M.FRENTE); r[26] = trocar(trocar(r[26], 3, '...'), 14, '...'); r[27] = trocar(trocar(r[27], 3, '..'), 15, '..'); return r; })(), true);
const F_BRACO_E = ['.uWV', '.uWV', 'uWVV', 'uVVV', 'yYyV', 'a7gu', 'a77v', 'aauv'];   // caído, canto em (3,20)
const F_BRACO_D = ['Vvu.', 'Vvu.', 'VVvu', 'VVvu', 'VyYy', 'ug7a', 'v77a', 'vuaa'];   // caído, canto em (13,20)

// Costas: além dos braços, a parte de baixo do rabo de cavalo sai do corpo (ela balança).
const C = separar((() => {
  const r = semBracos(M.COSTAS);
  r[26] = trocar(trocar(r[26], 3, '..'), 15, '..'); r[27] = trocar(trocar(r[27], 3, '..'), 15, '..');
  r[16] = '......uVVVVVVu......'; r[17] = '.....uVVVVVVVVu.....'; r[18] = '.....uVVVVVVVVu.....';
  r[19] = '....uVVVVVVVVVVu....'; r[20] = trocar(r[20], 7, 'VVVVVV'); r[21] = trocar(r[21], 7, 'VVVVVV');
  r[22] = trocar(r[22], 7, 'VVVVVV'); r[23] = trocar(r[23], 7, 'yyYYyy'); r[24] = trocar(r[24], 7, 'VVVVVV');
  return r;
})(), false);
const C_BRACO_E = ['.uWV', '.uWV', 'uWVu', 'uWVu', 'yYyu', 'aggu', 'aguv', 'aauv'];
const C_BRACO_D = ['Vvu.', 'Vvu.', 'uVvu', 'uVvu', 'uyYy', 'ugga', 'vuga', 'vuaa'];
const C_RABO = ['oHHhso', 'oHHhso', 'oHHhso', 'oHHhso', 'oHHhso', '.oHhso', '.oHhso', '.oHso.', '..oo..'];   // canto em (7,16)

// Braços da corrida (lado esquerdo de quem olha; o direito é o espelho, com a luz trocada por sombra).
const BRACO_SOCO = ['.uWV', 'uWVV', 'yYyV', 'a7gu', 'aagu'];   // dobrado, punho na altura da cintura
const BRACO_RECUA = ['.uWV', '.uWV', 'uWVV', 'uVVV', '.uuu'];  // jogado para trás: só a manga aparece
const doOutroLado = p => p.map(l => [...l].reverse().map(ch => ch === 'W' ? 'v' : ch).join(''));

// Pernas de frente/costas, canto em (4, linha). As botas têm sempre a largura das do modelo.
const P_PARADO = ['.0PPP00PPP0.', '.0PPP00PPP0.', '..bBBbbBBb..', '.bLBBbbBBLb.', '.bBBBbbBBBb.'];                               // linha 29
const P_PARADO_COSTAS = ['.0PPP00PPP0.', '.0PPP00PPP0.', '..bBBbbBBb..', '..bBBbbBBb..', '..bbbbbbbb..'];
const P_PASSO = ['.0PPP00PPP0.', '.0PPP00ppp0.', '.0PPP0bDDb..', '..bBBbbDDb..', '.bLBBbbbbb..', '.bBBBb......'];              // linha 28: pé da esquerda no chão à frente, o outro levantado atrás
const P_PISA = ['.0PPP00PPP0.', '.0PPP0bDDb..', '..bBBbbDDb..', '.bLBBbbbbb..', '.bBBBb......'];                               // linha 29: o mesmo passo com o corpo embaixo (corrida, pé batendo no chão)
const P_JOELHO = ['.0PPP00PPP0.', '.0PPP00ppp0.', '..bBBb0pp0..', '.bLBBb0pp0..', '.bBBBbbDDb..', '......bDDb..', '......bbbb..'];   // linha 27: joelho da esquerda no alto, a outra perna empurra o chão

// Quadro de frente ou de costas.
//   sobe = quanto o corpo sobe; dx = balanço do tronco para o lado; cabeca = quanto a cabeça desce (inclinado para a frente);
//   be/bd = braço esquerdo/direito: número = braço caído deslocado (+ desce, − sobe); lista = pose (BRACO_SOCO/BRACO_RECUA).
function quadroFC(costas, { sobe = 0, pernas = P_PARADO, virado = false, be = 0, bd = 0, rabo = 0, mechas = 0, dx = 0, cabeca = 0 }) {
  const g = nova(), parado = pernas === P_PARADO, pecas = costas ? C : F;
  if (costas) pernas = parado ? P_PARADO_COSTAS : pernas.map(l => l.replace(/L/g, 'B'));   // de costas a bota não tem brilho
  por(g, virado ? virar(pernas) : pernas, 4, parado ? 29 : 29 - sobe);
  pecas.tronco.forEach((l, j) => por(g, [l], j >= 10 ? 0 : dx, 16 - sobe + j));   // a barra do manto (3 últimas linhas) não acompanha o balanço
  let cab = pecas.cabeca;
  if (!costas && mechas) cab = cab.map((l, y) => y < 16 ? l : l.slice(1, 5) + '.' + l.slice(5, 15) + '.' + l.slice(15, 19));   // pontas das mechas abrem
  por(g, cab, dx, cabeca - sobe);
  if (costas) {   // rabo de cavalo: a ponta vai para o lado contrário do passo
    C_RABO.forEach((l, j) => por(g, [l], 7 + dx + (j >= 6 ? rabo : j >= 3 ? Math.sign(rabo) * Math.max(0, Math.abs(rabo) - 1) : 0), 16 - sobe + j));
  }
  const braco = (v, direito) => typeof v === 'number'
    ? { p: costas ? (direito ? C_BRACO_D : C_BRACO_E) : (direito ? F_BRACO_D : F_BRACO_E), y: 20 + v }
    : { p: direito ? doOutroLado(v) : v, y: 20 };
  const e = braco(be, false), d = braco(bd, true);
  por(g, e.p, 3 + dx, e.y - sobe); por(g, d.p, 13 + dx, d.y - sobe);
  por(g, [pecas.tronco[12]], 0, 28 - sobe);   // a barra dourada fica por cima da mão que desce
  return g;
}
const andarFC = c => [
  quadroFC(c, { sobe: 1, pernas: P_PASSO, be: -1, bd: 1, rabo: 1 }),
  quadroFC(c, {}),
  quadroFC(c, { sobe: 1, pernas: P_PASSO, virado: true, be: 1, bd: -1, rabo: -1 }),
  quadroFC(c, {})];
// Correndo: joelho no alto (corpo sobe 2 e pende para o lado do pé de apoio), depois o pé bate no chão (corpo desce).
// De frente o braço contrário ao joelho mostra o punho; de costas é o braço do mesmo lado que aparece.
const correrFC = c => [
  quadroFC(c, { sobe: 2, pernas: P_JOELHO, dx: 1, cabeca: 1, be: c ? BRACO_SOCO : BRACO_RECUA, bd: c ? BRACO_RECUA : BRACO_SOCO, rabo: 2, mechas: 1 }),
  quadroFC(c, { sobe: 0, pernas: P_PISA, cabeca: 1, be: -1, bd: -1, rabo: 1 }),
  quadroFC(c, { sobe: 2, pernas: P_JOELHO, virado: true, dx: -1, cabeca: 1, be: c ? BRACO_RECUA : BRACO_SOCO, bd: c ? BRACO_SOCO : BRACO_RECUA, rabo: -2, mechas: 1 }),
  quadroFC(c, { sobe: 0, pernas: P_PISA, virado: true, cabeca: 1, be: -1, bd: -1, rabo: -1 })];

// =====================================================================
// DIREITA: cabeça, tronco, braço da frente, pernas e rabo de cavalo
// =====================================================================
const D_CABECA = (() => { const r = recorte(M.DIREITA, 4, 17, 3, 15); r[12] = '.' + r[12].slice(1); return r; })();   // canto em (4,3)
const D_TRONCO = ['uuVVcgu.', '.uVVVcYu', '.uVvVVYu', '.uVVVVYu', '.uVVVVYu', '.uvVVVYu', '.uvVVVYu', '.uyyyyYu',
  '.uvVVVVu', '.uvVVVVu', '.uvVVVVu', '.uvVVVVu', '.uyyyyYu'];                                                      // canto em (7,16)
const D_RABO = ['..ooo.', '.oHHho', 'oHHhs.', ...Array(17).fill('oHhso.'), '.oHhso', '.oHhso', '..oHso', '..oHso', '...oso', '....o.'];   // canto em (0,1)
// Braço da frente: caído, para a frente e para trás (andar); dobrado à frente, no meio e atrás (correr).
const BR_CAIDO = { x: 8, p: ['uVWu.', 'uVWu.', 'uVWu.', 'uVWu.', 'uVWu.', 'yYYyu', 'ua77a', 'uagga', '.aaaa'] };
const BR_FRENTE = { x: 8, p: ['uVWu....', 'uVWu....', '.uVWu...', '.uVWu...', '..uVWu..', '..yYYy..', '...a77a.', '...agga.'] };
const BR_TRAS = { x: 5, p: ['...uVWu', '...uVWu', '..uVWu.', '..uVWu.', '.uVWu..', '.yYYy..', 'a77a...', 'agga...'] };
const BR_DOBRA_F = { x: 8, p: ['uVWu.....', 'uVWu..aa.', '.uVWuy77a', '.uVWWYgga', '..uVVyaa.', '...uuu...'] };
const BR_DOBRA_M = { x: 8, p: ['uVWu....', 'uVWu....', 'uVWWuuu.', 'uVVVVy7a', '.uuVVyga', '...uuuaa'] };
const BR_DOBRA_T = { x: 4, p: ['....uVWu', '..uuVWu.', 'ayYVVu..', 'a7yuu...', 'aga.....'] };
// Mão do outro braço aparecendo do lado contrário.
const MAO_FRENTE = { x: 14, y: 21, p: ['.vu', '.vu', '.ka', '.aa'] }, MAO_TRAS = { x: 6, y: 21, p: ['uv.', 'uv.', 'ak.', 'aa.'] };
const MAO_ALTA = { x: 14, y: 19, p: ['.vu.', '.vka', '..aa'] };

// Pernas de lado, canto em (2, linha). A bota é sempre a do modelo (salto atrás, bico para a frente, sola reta);
// a perna de trás (a do outro lado do corpo) é mais escura. A perna da frente da passada aponta para onde ele vai.
const PL_PARADO = ['......0PPPPP0...', '......0PPPP0....', '......bBBbbbb...', '......bBBLBBb...', '......bbbbbbb...'];                                  // linha 29
// Andar (linha 28): as duas botas no chão, uma adiante e outra atrás.
const PL_PASSO_A = ['......0PPPPP0...', '.....0ppPPPPP0..', '....0pp0.0PPP0..', '...bDDb..bBBbbb.', '...bDDDb.bBBLBBb', '....bbbb.bbbbbbb'];   // a perna de cá adiante
const PL_PASSO_B = ['......0PPPPP0...', '.....0PPPPppp0..', '....0PP0.0ppp0..', '..bBBbb..bDDbb..', '..bBLBBb.bDDDDb.', '..bbbbbb.bbbbbb.'];   // a perna de lá adiante
// Corrida de lado: da faixa para baixo (barra do manto + pernas) cada quadro é desenhado inteiro, canto em (1, 24 − sobe).
// A bota é sempre a do modelo; a perna do outro lado do corpo é mais escura.
const SAIA_ABERTA = ['.......uvVVVVu....', '......uvvVVVVVu...', '.....uvvvVVVVVu...', '....uyyyyyyyyYu...'];                       // pisando: o manto abre para trás e sobe 1 px
const SAIA_JOELHO = ['.......uvVVVVu....', '......uvvVVVVVu...', '......uvvVVVVVuu..', '......uvvVVVVVVVu.', '......uyyyyyyyyYu.'];   // no alto: o joelho que vem empurra a frente do manto
// O ciclo de cada perna: pousa à frente (PISA), passa embaixo do corpo empurrando o chão (SOBE),
// levanta dobrada atrás (PISA da outra perna) e vem à frente no ar (SOBE da outra perna). As duas pisam, uma de cada vez.
// PISA (corpo embaixo): uma bota pousa no chão à frente e a outra perna está dobrada atrás, com o pé no alto.
const CORRE_PISA_A = [...SAIA_ABERTA, '.bbb00ppp00PPP0...', 'bDDDpppp0.0PPPP0..', 'bDDb0000...0PPP0..', '.bb........bBBbbbb', '...........bBBLBBb', '...........bbbbbbb'];
const CORRE_PISA_B = [...SAIA_ABERTA, '.bbb00PPP00ppp0...', 'bBBBPPPP0.0pppp0..', 'bBLb0000...0ppp0..', '.bb........bDDbbbb', '...........bDDDDDb', '...........bbbbbbb'];
// SOBE (corpo 2 px acima): a mesma bota agora está embaixo do corpo, empurrando o chão, e o joelho da outra sobe à frente.
const CORRE_SOBE_A = [...SAIA_JOELHO, '.......0PPP0bDDbb.', '.......0PPP0bDDDDb', '......0PPP0.bbbbbb', '......0PPP0.......', '.....bBBbbbb......', '.....bBBLBBb......', '.....bbbbbbb......'];
const CORRE_SOBE_B = [...SAIA_JOELHO, '.......0ppp0bBBbb.', '.......0ppp0bBLBBb', '......0ppp0.bbbbbb', '......0ppp0.......', '.....bDDbbbb......', '.....bDDDDDb......', '.....bbbbbbb......'];

// Rabo de cavalo andando: a ponta atrasa para trás em vez de fechar para o corpo.
function raboAndando(g, sobe, atraso) { D_RABO.forEach((s, j) => por(g, [s], (j >= 18 ? -2 : j >= 10 ? -1 : 0) * atraso, 1 - sobe + j)); }
// Rabo de cavalo correndo: sai da fita quase deitado para trás e vai caindo, grosso como o do modelo,
// afinando só na ponta; a fase faz a curva ondular de um quadro para o outro.
function raboCorrendo(g, sobe, fase, inclina) {
  const px = new Map(), chave = (x, y) => x + ',' + y, PASSO = 0.5;
  let x = 5.5 + inclina, y = 4;
  for (let s = 0; s <= 17; s += PASSO) {
    const ang = (12 + s * 3.4 + Math.sin(s * 0.38 + fase) * 20) * Math.PI / 180;
    const r = s < 12 ? 2.1 : 2.1 - (s - 12) * 0.32, nx = -Math.sin(ang), ny = -Math.cos(ang);   // (nx, ny) aponta para o lado da luz
    for (let b = Math.floor(y - r); b <= Math.ceil(y + r); b++) for (let a = Math.floor(x - r); a <= Math.ceil(x + r); a++) {
      const d = Math.hypot(a - x, b - y); if (d > r) continue;
      const k = chave(a, b), antes = px.get(k);
      if (!antes || d < antes.d) px.set(k, { d, t: ((a - x) * nx + (b - y) * ny) / r });
    }
    x -= Math.cos(ang) * PASSO; y += Math.sin(ang) * PASSO;
  }
  const camada = new Map();
  for (const [k, v] of px) camada.set(k, v.t > 0.3 ? 'H' : v.t > -0.3 ? 'h' : 's');
  for (const k of [...camada.keys()]) { const [a, b] = k.split(',').map(Number);
    for (const [i, j] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) if (!camada.has(chave(a + i, b + j))) camada.set(chave(a + i, b + j), 'o'); }
  for (const [k, ch] of camada) { const [a, b] = k.split(',').map(Number); por(g, [ch], a, b - sobe); }
}
// Quadro de lado. inclina = quantos px a cabeça e o peito vão para a frente (o meio do tronco vai a metade
// e a faixa fica no lugar, então o corpo pende para a frente por cima das pernas).
// baixo = desenho inteiro da faixa para baixo (corrida); sem ele, usa o manto reto do modelo e as pernas dadas.
function quadroLado({ sobe = 0, pernas = PL_PARADO, linha = 29, braco = BR_CAIDO, mao = null, atraso = 0, fase = null, inclina = 0, baixo = null }) {
  const g = nova(), meio = Math.floor(inclina / 2);
  if (fase === null) raboAndando(g, sobe, atraso); else raboCorrendo(g, sobe, fase, inclina);
  if (mao) por(g, mao.p, mao.x + inclina, mao.y - sobe);
  if (baixo) por(g, baixo, 1, 24 - sobe); else por(g, pernas, 2, linha);
  D_TRONCO.forEach((l, j) => { if (baixo && j > 7) return; por(g, [l], 7 + (j < 4 ? inclina : j < 7 ? meio : 0), 16 - sobe + j); });
  por(g, D_CABECA, 4 + inclina, 3 - sobe);
  por(g, braco.p, braco.x + inclina, 19 - sobe);
  return g;
}
const andarLado = () => [
  quadroLado({ sobe: 1, pernas: PL_PASSO_A, linha: 28, braco: BR_TRAS, mao: MAO_FRENTE, atraso: 1 }),
  quadroLado({}),
  quadroLado({ sobe: 1, pernas: PL_PASSO_B, linha: 28, braco: BR_FRENTE, mao: MAO_TRAS, atraso: 1 }),
  quadroLado({})];
const correrLado = () => [
  quadroLado({ sobe: 0, baixo: CORRE_PISA_A, braco: BR_DOBRA_T, mao: MAO_ALTA, fase: 0, inclina: 2 }),
  quadroLado({ sobe: 2, baixo: CORRE_SOBE_A, braco: BR_DOBRA_M, fase: 1.6, inclina: 2 }),
  quadroLado({ sobe: 0, baixo: CORRE_PISA_B, braco: BR_DOBRA_F, mao: MAO_TRAS, fase: 3.1, inclina: 2 }),
  quadroLado({ sobe: 2, baixo: CORRE_SOBE_B, braco: BR_DOBRA_M, fase: 4.7, inclina: 2 })];

// ---------- conferência: as peças remontadas paradas têm de dar o modelo ----------
function confere(nome, g, linhas) {
  const dif = []; for (let y = 0; y < 36; y++) for (let x = 0; x < 20; x++) if (g[OY + y][OX + x] !== linhas[y][x]) dif.push(`(${x},${y}) ${linhas[y][x]}>${g[OY + y][OX + x]}`);
  if (dif.length) console.log(`aviso: ${nome} parado difere do modelo em ${dif.length} pixels: ${dif.join(' ')}`);
}
confere('frente', quadroFC(false, {}), M.FRENTE); confere('costas', quadroFC(true, {}), M.COSTAS); confere('direita', quadroLado({}), M.DIREITA);

// As peças e as funções de montar quadros também servem ao animacoes_acoes.js (parado, dano,
// queda, segurando item, ferramentas e ataque); daqui para baixo só roda chamando este arquivo direto.
module.exports = { B, M, COR, L, A, OX, OY, RAIZ, nova, por, trocar, espelharGrade, F, C, C_RABO, quadroFC, quadroLado,
  P_PARADO, P_PARADO_COSTAS, P_PASSO, PL_PARADO, PL_PASSO_A, PL_PASSO_B, D_CABECA, D_TRONCO, D_RABO,
  BR_CAIDO, BR_FRENTE, BR_TRAS, MAO_FRENTE, MAO_TRAS, gif };
if (require.main !== module) return;

// ---------- saídas ----------
const pixels = g => g.map(l => l.map(ch => { if (ch === '.') return null; if (!COR[ch]) throw new Error(`letra '${ch}' sem cor`); return COR[ch]; }));
const ANIM = {
  walking: { Down: andarFC(false), Right: andarLado(), Up: andarFC(true) },
  running: { Down: correrFC(false), Right: correrLado(), Up: correrFC(true) },
};
for (const a of Object.values(ANIM)) a.Left = a.Right.map(espelharGrade);
// Conferência do ciclo de lado: as duas pernas precisam encostar no chão em algum quadro. Olha a linha 32
// do modelo (a do meio da bota no chão): a perna de cá tem a bota 'B'/'L' e a de lá, 'D'.
for (const [nome, a] of Object.entries(ANIM)) {
  const noChao = a.Right.map(g => g[OY + 32].join(''));
  if (!noChao.some(l => /[BL]/.test(l)) || !noChao.some(l => /D/.test(l))) console.log(`aviso: ${nome} de lado tem uma perna que nunca pisa no chão`);
}

const pasta = path.join(RAIZ, 'Docs', 'Personagem', 'animacoes'); fs.mkdirSync(pasta, { recursive: true });
for (const [nome, vistas] of Object.entries(ANIM)) for (const [vista, quadros] of Object.entries(vistas)) {
  const f = { w: L * 4, h: A, p: new Array(L * 4 * A).fill(null) };
  quadros.forEach((g, q) => pixels(g).forEach((l, y) => l.forEach((c, x) => { if (c) f.p[y * f.w + q * L + x] = [...c, 255]; })));
  B.gravar(path.join(pasta, `MCM ${nome} ${vista}.png`), f);
  noJogo(nome, vista, f);
}
// Aprovadas em 14/11: as folhas vão para o jogo, cada uma recortada em 4 sprites de 32x40
// (MCM walking Down_0..3 etc.). O .meta copia o da folha de andar dela (PPU 16, Point, sem
// compressão, pivô no meio), trocando o tamanho do recorte, e só é criado na primeira vez.
function noJogo(nome, vista, folha) {
  const sprites = path.join(RAIZ, 'Assets', 'Sprites'), novoGuid = () => require('crypto').randomBytes(16).toString('hex');
  const subpasta = nome === 'walking' ? 'Walking' : 'Running', destino = path.join(sprites, 'MCMasc', subpasta);
  fs.mkdirSync(destino, { recursive: true });
  if (!fs.existsSync(destino + '.meta')) fs.writeFileSync(destino + '.meta', fs.readFileSync(path.join(sprites, 'MCFem', 'Walking.meta'), 'utf8').replace(/^guid: .*$/m, 'guid: ' + novoGuid()));
  const arquivo = path.join(destino, `MCM ${nome} ${vista}.png`);
  B.gravar(arquivo, folha);
  if (fs.existsSync(arquivo + '.meta')) return;
  const meta = fs.readFileSync(path.join(sprites, 'MCFem', 'Walking', 'MCF walking Down.png.meta'), 'utf8')
    .replace(/^guid: .*$/m, 'guid: ' + novoGuid())
    .replace(/MCF walking Down/g, `MCM ${nome} ${vista}`)
    .replace(/^(\s+)x: (\d+)(\r?)$/gm, (_, e, x, r) => `${e}x: ${x / 20 * L}${r}`)   // o (\r?) aceita .meta com quebra de linha do Windows
    .replace(/^(\s+)width: 20(\r?)$/gm, `$1width: ${L}$2`).replace(/^(\s+)height: 36(\r?)$/gm, `$1height: ${A}$2`)
    .replace('"gridSpriteSize":{"x":20.0,"y":36.0}', `"gridSpriteSize":{"x":${L}.0,"y":${A}.0}`);
  fs.writeFileSync(arquivo + '.meta', meta);
}

const grama = (x, y) => [(B.hash(x, y) % 9 === 0) ? 96 : 88, 118, 84];
// Prévia parada: uma linha por animação e vista (andar frente/direita/costas, correr frente/direita/costas).
{
  const K = 6, linhas = [ANIM.walking.Down, ANIM.walking.Right, ANIM.walking.Up, ANIM.running.Down, ANIM.running.Right, ANIM.running.Up];
  const W = 4 * L * K, H = linhas.length * A * K, P = { w: W, h: H, p: new Array(W * H) };
  for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) P.p[y * W + x] = [...grama(x / K | 0, y / K | 0), 255];
  linhas.forEach((qs, j) => qs.forEach((g, i) => pixels(g).forEach((l, y) => l.forEach((c, x) => { if (!c) return;
    for (let a = 0; a < K; a++) for (let b = 0; b < K; b++) P.p[((j * A + y) * K + b) * W + (i * L + x) * K + a] = [...c, 255]; }))));
  B.gravar(path.join(RAIZ, 'Prints', 'previa_masculino_andar_correr.png'), P);
}

// Prévia animada (GIF): andar na linha de cima (120 ms por quadro), correr na de baixo (80 ms);
// colunas: frente, direita, costas, esquerda.
{
  const K = 6, W = 4 * L * K, H = 2 * A * K, paleta = [], indice = new Map();
  const cor = c => { const k = c.join(','); if (!indice.has(k)) { indice.set(k, paleta.length); paleta.push(c); } return indice.get(k); };
  const ordem = ['Down', 'Right', 'Up', 'Left'], quadros = [];
  for (let t = 0; t < 24; t++) {   // passos de 40 ms; 24 passos fecham os dois ciclos
    const img = new Uint8Array(W * H);
    for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) img[y * W + x] = cor(grama(x / K | 0, y / K | 0));
    [['walking', 3], ['running', 2]].forEach(([nome, passos], j) => ordem.forEach((v, i) => {
      pixels(ANIM[nome][v][Math.floor(t / passos) % 4]).forEach((l, y) => l.forEach((c, x) => { if (!c) return; const n = cor(c);
        for (let a = 0; a < K; a++) for (let b = 0; b < K; b++) img[((j * A + y) * K + b) * W + (i * L + x) * K + a] = n; })); }));
    quadros.push(img);
  }
  fs.writeFileSync(path.join(RAIZ, 'Prints', 'previa_masculino_andar_correr.gif'), gif(W, H, quadros, paleta, 4));
}

// Gravador de GIF animado (paleta de até 256 cores, compressão LZW, repete para sempre).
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
console.log('ok: Docs/Personagem/animacoes e Assets/Sprites/MCMasc (8 folhas), Prints/previa_masculino_andar_correr.png e .gif');

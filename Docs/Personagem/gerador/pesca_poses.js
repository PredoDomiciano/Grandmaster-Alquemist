// Poses de pesca da feminina (feminina_acoes.js) e do masculino (animacoes_acoes.js), 18/12.
// Antes eram os quadros do machado sem a ferramenta: de lado passava, mas de frente e de costas os braços
// ficavam esticados retos ("horríveis para norte e sul", Diogo). Agora cada pose é desenhada de propósito:
// cotovelo dobrado, mãos juntas segurando o cabo. A andarilha (skin clássica) continua com as antigas.
//
// Coordenadas do modelo 20x36 (x para a direita, y para baixo; na célula 96x96 o (0,0) do modelo fica em (38, 30)).
// Cada braço = [cotovelo, mão]; o ombro é o de cada personagem. mao = onde a vara sai (a Pescaria lê do maos.json).
// semMao (costas): o antebraço fica escondido na frente do corpo; só aparece o braço até o cotovelo.
// Quadros (os mesmos nomes de Resources/Pesca/Poses): 0 armando, 1 subindo, 2 arremesso, 3 mordida (puxando,
// olhos fechados), 4 esperando (frente/costas), Lado_4 = Lado_3 e Lado_5 = esperando de lado.
const LADO = [
  { f: [[13.5, 23], [14.5, 17.5]], t: [[11, 23], [13.5, 18]], mao: [14.5, 17.5], rabo: 5 },                       // 0 vara por cima do ombro
  { f: [[14.5, 21], [16.5, 17]], t: [[12, 22], [15.5, 17.5]], mao: [16.5, 17], rabo: 8 },                          // 1
  { f: [[15, 19.5], [18, 17.5]], t: [[13, 20.5], [17, 18]], mao: [18, 17.5], rabo: 12, inclina: 1 },               // 2 braços para a frente
  { f: [[12, 24], [15, 20.5]], t: [[10, 24], [14, 21]], mao: [15, 20.5], inclina: -1, fechados: true, rabo: 3 },   // 3 puxando para trás
  { f: [[12, 24], [15, 20.5]], t: [[10, 24], [14, 21]], mao: [15, 20.5], inclina: -1, fechados: true, rabo: 3 },   // 4 = 3
  { f: [[12.5, 24.5], [16, 23]], t: [[10.5, 25], [15, 23.5]], mao: [16, 23], rabo: 3 },                            // 5 esperando
];
const FRENTE = [
  { e: [[8, 24], [14, 18]], d: [[18, 20], [16, 16]], mao: [15.5, 17], sobre: true },   // 0 vara erguida sobre o ombro direito
  { e: [[7, 24], [12, 21]], d: [[17, 23], [13.5, 19.5]], mao: [13, 20] },              // 1
  { e: [[6, 25], [9.5, 27]], d: [[14, 25], [11, 27]], mao: [10.5, 27] },               // 2 braços para a frente, para a água
  { e: [[5, 25], [9.5, 22.5]], d: [[15, 25], [11, 22.5]], mao: [10.5, 22.5], fechados: true },   // 3 puxa até o peito
  { e: [[5.5, 25.5], [10, 25]], d: [[15, 25.5], [11.5, 25]], mao: [11, 25] },          // 4 esperando, mãos juntas na barriga
];
const COSTAS = [
  { e: [[3, 13], [9, 5]], d: [[17, 13], [11, 5]], mao: [10, 5], sobre: true },          // 0 vara erguida acima da cabeça
  { e: [[3.5, 16]], d: [[16.5, 16]], mao: [10, 10], semMao: true },                    // 1
  { e: [[4.5, 19]], d: [[15.5, 19]], mao: [10, 14], semMao: true },                    // 2 braços para a frente (escondidos)
  { e: [[5, 24]], d: [[15, 24]], mao: [11, 21], semMao: true },                    // 3 cotovelos para trás, puxando
  { e: [[6, 24.5]], d: [[14, 24.5]], mao: [11, 23], semMao: true },                // 4 esperando
];
const POSES = { lado: LADO, frente: FRENTE, costas: COSTAS };
const NOMES = { lado: 'Lado', frente: 'Baixo', costas: 'Cima' };
// As poses que o jogo usa (0 armando, 2 arremesso de frente/costas, 3 puxando, 4/5 esperando) são desenhadas à mão
// por cada gerador, no estilo do braço parado de cada um (manga de 3 px, punho dourado, mão pequena), em vez do
// braço calculado ("esquisito", 18/12): armando = os braços erguidos do "segurando item"; arremesso de frente/costas
// = as mãos juntas da espera (quem mostra o movimento é a vara). Ficam calculados só Lado_1, Lado_2 e os _1.
const DESENHADAS = ['Lado_0', 'Lado_3', 'Lado_4', 'Lado_5', 'Baixo_0', 'Baixo_2', 'Baixo_3', 'Baixo_4', 'Cima_0', 'Cima_2', 'Cima_3', 'Cima_4'];

// maos.json para a Pescaria: a mão em unidades a partir do pivô (meio da célula 96x96), y para cima.
// ajustes = { 'Lado_5': [x, y], ... }: mão das poses que cada gerador desenha à mão (DESENHADAS).
function maosJson(ajustes = {}) {
  const u = ([x, y]) => [+((38 + x - 48) / 16).toFixed(4), +((48 - (30 + y)) / 16).toFixed(4)];
  const r = {};
  for (const [v, lista] of Object.entries(POSES)) r[NOMES[v].toLowerCase()] = lista.flatMap((p, i) => u(ajustes[NOMES[v] + '_' + i] || p.mao));
  return JSON.stringify(r);
}
module.exports = { POSES, NOMES, DESENHADAS, maosJson };

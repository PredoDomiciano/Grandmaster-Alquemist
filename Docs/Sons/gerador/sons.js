// Gera todos os sons do jogo por síntese (nada baixado): efeitos, ambientes em loop e músicas
// na escala pentatônica chinesa. Rodar na raiz do projeto:
//   node Docs/Sons/gerador/sons.js            -> todos
//   node Docs/Sons/gerador/sons.js ui_clique  -> só os ids pedidos
// Saída: Docs/Sons/previas/<id>.wav e Docs/Sons/previas/lista.json (para a página de prévia).
// Cada som é uma entrada da lista SONS: id, grupo, nome, onde toca no jogo e a receita.
const fs = require('fs'), path = require('path');
const S = require('./sintese');
const { SR, semear, rnd, entre, buf, somar, mixar, ganho, oscilador, ruido, sinoFM, metal, baque, bolha, expo, adsr,
  lp, hp, bp, saturar, reverb, eco, corda, flauta, normalizar, bordas, emLoop, aparar } = S;

const SAIDA = path.join(__dirname, '..', 'previas');
const midi = n => 440 * Math.pow(2, (n - 69) / 12);

// ---------- peças reaproveitadas ----------
function sopro(seg, f0, f1, q = 1.5, vol = 1) { // "vush" de golpe
  return bp(ruido(seg, 'branco', t => Math.sin(Math.PI * Math.min(1, t / seg)) ** 2 * vol), t => f0 + (f1 - f0) * (t / seg), q);
}
function passo(f, q, seg = 0.12, grave = 0) {
  const n = bp(ruido(seg, 'branco', expo(38, 0.003)), f, q);
  const b = grave ? baque(seg, grave * 1.6, grave, 40, 60) : buf(seg);
  return mixar(seg, [n, 0, 1], [b, 0, 0.6]);
}
function farfalhar(seg, f = 4000, densidade = 0.35) { // folhas e mato
  const n = ruido(seg, 'branco');
  let amp = 0;
  for (let i = 0; i < n.length; i++) { if (rnd() < densidade * 0.004) amp = entre(0.4, 1); amp *= 0.9985; n[i] *= amp * Math.sin(Math.PI * i / n.length); }
  return hp(bp(n, f, 0.8), 1500);
}
function lascas(seg, n, f0, f1) { // pedrinhas ou lascas caindo
  const b = buf(seg);
  for (let k = 0; k < n; k++) somar(b, metal(0.12, entre(f0, f1), [1, 2.3, 3.9], 40, 0.5), entre(0.02, seg - 0.12), entre(0.15, 0.5));
  return b;
}
function moedas(seg, n = 4, em = 0) {
  const b = buf(seg);
  for (let k = 0; k < n; k++) somar(b, sinoFM(0.5, entre(2400, 3600), 1.41, 2, 9, 12), em + k * entre(0.05, 0.09), 0.5);
  return b;
}
const pent = [0, 2, 4, 7, 9]; // escala pentatônica (gong)
function notaPent(base, grau) { const o = Math.floor(grau / 5), g = ((grau % 5) + 5) % 5; return base + 12 * o + pent[g]; }
function arpejo(base, graus, passoSeg, seg, sino = false) {
  const b = buf(seg);
  graus.forEach((g, k) => somar(b, sino ? sinoFM(1.6, midi(notaPent(base, g)), 3.5, 2.5, 3, 5) : corda(1.8, midi(notaPent(base, g)), 0.5, 0.997), k * passoSeg, 0.6));
  return b;
}

// ---------- músicas ----------
function musicaVila() {
  semear(77);
  const bpm = 80, bt = 60 / bpm, compassos = 16, dur = compassos * 4 * bt, cauda = 4;
  const b = buf(dur + cauda);
  const tom = 55; // sol
  // acordes por compasso (graus da escala pentatônica a partir do sol)
  const acordes = [[0, 2, 3], [4, 0, 2], [3, 0, 1], [0, 2, 3], [4, 1, 2], [3, 0, 4], [1, 3, 4], [0, 2, 3]];
  // melodia: frases de 2 compassos; a e b se alternam como A A B A
  const ritmos = [[1, 0.5, 0.5, 1, 1], [0.5, 0.5, 1, 2], [1.5, 0.5, 1, 1], [1, 1, 0.5, 0.5, 1]];
  function frase(inicio, fimGrau) {
    const notas = []; let g = inicio;
    for (let c = 0; c < 2; c++) for (const d of ritmos[Math.floor(rnd() * ritmos.length)]) { g += [-2, -1, -1, 1, 1, 2, 0][Math.floor(rnd() * 7)]; g = Math.max(4, Math.min(11, g)); notas.push([g, d]); }
    notas[notas.length - 1][0] = fimGrau;
    return notas;
  }
  const A = frase(7, 5), B = frase(9, 8), C = frase(8, 5);
  const melodia = [...A, ...B, ...A, ...C, ...A, ...B, ...C, ...A];
  // guzheng da melodia (com um "gliss" de 3 notas antes das notas longas)
  let t = 0;
  for (const [g, d] of melodia) {
    const f = midi(notaPent(tom, g));
    if (d >= 1.5 && t > 0) for (let k = 3; k >= 1; k--) somar(b, corda(0.6, midi(notaPent(tom, g - k)), 0.6, 0.99), t * bt - k * 0.045, 0.25);
    somar(b, corda(Math.max(1.2, d * bt + 0.8), f, 0.55, 0.9975), t * bt, 0.55);
    t += d;
  }
  // acompanhamento: baixo no 1 e no 3 e arpejo suave nas colcheias
  for (let c = 0; c < compassos; c++) {
    const ac = acordes[c % acordes.length], c0 = c * 4 * bt;
    somar(b, corda(2.5, midi(notaPent(tom - 12, ac[0])), 0.3, 0.998), c0, 0.5);
    somar(b, corda(2, midi(notaPent(tom - 12, ac[1])), 0.3, 0.998), c0 + 2 * bt, 0.35);
    [0, 1, 2, 1, 0, 1, 2, 1].forEach((k, j) => somar(b, corda(1, midi(notaPent(tom, ac[k])), 0.35, 0.995), c0 + j * bt / 2, 0.16));
  }
  // flauta nas notas longas da segunda metade
  t = 0;
  for (const [g, d] of melodia) {
    if (t >= 32 && d >= 1) somar(b, flauta(d * bt * 1.1, midi(notaPent(tom + 12, g)), 1), t * bt, 0.13);
    t += d;
  }
  // pequeno sino a cada 4 compassos
  for (let c = 0; c < compassos; c += 4) somar(b, sinoFM(3, midi(notaPent(tom + 24, 0)), 3.5, 2, 1.5, 3), c * 4 * bt, 0.12);
  return fecharLoop(reverb(b, 0.84, 0.32, 0.35, 0), dur);
}
function musicaMasmorra() {
  semear(91);
  const bpm = 70, bt = 60 / bpm, compassos = 12, dur = compassos * 4 * bt, cauda = 5;
  const b = buf(dur + cauda), tom = 40; // mi grave
  // zumbido grave (mi e si) com filtro que respira
  const zum = mixar(dur + cauda, [oscilador(dur + cauda, midi(tom), 'serra'), 0, 0.5], [oscilador(dur + cauda, midi(tom + 7) * 1.002, 'serra'), 0, 0.35], [oscilador(dur + cauda, midi(tom - 12), 'sen'), 0, 0.6]);
  lp(zum, t => 220 + 140 * Math.sin(2 * Math.PI * t / (bt * 8)), 1.4);
  somar(b, zum, 0, 0.22);
  // tambores (taiko): forte no 1, fraco no "e" do 3
  for (let c = 0; c < compassos; c++) {
    const c0 = c * 4 * bt;
    somar(b, mixar(1, [baque(1, 110, 48, 6, 30), 0, 1], [lp(ruido(0.2, 'branco', expo(30)), 900), 0, 0.3]), c0, 0.55);
    somar(b, baque(0.6, 130, 60, 9, 35), c0 + 2.5 * bt, 0.3);
    if (c % 2 === 1) { somar(b, baque(0.6, 130, 60, 9, 35), c0 + 3 * bt, 0.25); somar(b, baque(0.6, 130, 60, 9, 35), c0 + 3.5 * bt, 0.3); }
  }
  // cordas graves esparsas (mi menor pentatônico: mi sol lá si ré)
  const menor = [0, 3, 5, 7, 10];
  const nota = g => tom + 12 + 12 * Math.floor(g / 5) + menor[((g % 5) + 5) % 5];
  let g = 5;
  for (let k = 0; k < compassos * 2; k++) {
    if (rnd() < 0.75) { g = Math.max(2, Math.min(9, g + [-2, -1, 1, 2, 0][Math.floor(rnd() * 5)])); somar(b, corda(2.4, midi(nota(g)), 0.4, 0.9975), k * 2 * bt + (rnd() < 0.3 ? bt : 0), 0.35); }
  }
  // sino distante e um sopro de vento
  for (let c = 2; c < compassos; c += 4) somar(b, sinoFM(4, midi(nota(10)), 2.76, 3, 1, 2), c * 4 * bt + bt, 0.1);
  somar(b, bp(ruido(dur + cauda, 'rosa', t => 0.5 + 0.5 * Math.sin(2 * Math.PI * t / 11)), 600, 0.7), 0, 0.06);
  return fecharLoop(reverb(b, 0.9, 0.4, 0.25, 0), dur);
}
function fecharLoop(b, dur) { // a cauda depois do fim volta por cima do começo
  const n = Math.round(dur * SR), out = b.slice(0, n);
  for (let i = n; i < b.length; i++) out[i - n] += b[i];
  return out;
}

// ---------- ambientes (loops de 20 s) ----------
function passarinho(t0, b) {
  const f = entre(2800, 4200), notas = 2 + Math.floor(rnd() * 4);
  for (let k = 0; k < notas; k++) somar(b, oscilador(0.09, t => f * (1 + 0.35 * Math.sin(2 * Math.PI * 28 * t)) * (1 + t * 2), 'sen', t => Math.sin(Math.PI * t / 0.09)), t0 + k * 0.11, 0.18);
}
function vento(seg, f = 500, vol = 1) { // brisa leve: grave, baixa e quase sem rajadas (a primeira versão parecia ventania)
  return lp(bp(ruido(seg, 'rosa', t => vol * (0.8 + 0.2 * Math.sin(2 * Math.PI * t / 10))), t => f + 60 * Math.sin(2 * Math.PI * t / 13), 0.5), 800);
}

// ---------- a lista ----------
const SONS = [
  // Interface
  { id: 'ui_clique', grupo: 'Interface', nome: 'Clique', onde: 'Botões e abas', gerar: () => mixar(0.08, [bp(ruido(0.05, 'branco', expo(90)), 2600, 3), 0, 1], [oscilador(0.06, 1500, 'sen', expo(70)), 0, 0.4]) },
  { id: 'ui_abrir', grupo: 'Interface', nome: 'Abrir janela', onde: 'Mochila, loja, baú, caldeirão', gerar: () => mixar(0.35, [sopro(0.22, 900, 2600, 1.2, 0.6), 0, 1], [corda(0.4, midi(79), 0.6, 0.99), 0.12, 0.5], [corda(0.4, midi(86), 0.6, 0.99), 0.17, 0.4]) },
  { id: 'ui_fechar', grupo: 'Interface', nome: 'Fechar janela', onde: 'Esc ou botão X', gerar: () => mixar(0.3, [sopro(0.18, 2400, 800, 1.2, 0.6), 0, 1], [corda(0.35, midi(81), 0.6, 0.99), 0.06, 0.4], [corda(0.35, midi(74), 0.6, 0.99), 0.11, 0.4]) },
  { id: 'ui_erro', pico: -7, grupo: 'Interface', nome: 'Não pode', onde: 'Falta Qi, sem item, inventário cheio', gerar: () => lp(mixar(0.3, [oscilador(0.11, 220, 'quad', expo(14)), 0, 0.5], [oscilador(0.14, 175, 'quad', expo(12)), 0.12, 0.5]), 1200) },
  { id: 'ui_pegar_item', grupo: 'Interface', nome: 'Pegar item', onde: 'Item do chão entra na mochila', gerar: () => mixar(0.3, [oscilador(0.12, t => 600 + 4000 * t, 'sen', expo(25)), 0, 0.7], [sinoFM(0.25, 2093, 2, 1, 14, 20), 0.05, 0.35]) },
  { id: 'ui_moedas', grupo: 'Interface', nome: 'Pedras Espirituais', onde: 'Vender e comprar na loja', gerar: () => mixar(0.7, [moedas(0.7, 5), 0, 1], [bp(ruido(0.1, 'branco', expo(40)), 4000, 2), 0, 0.3]) },
  { id: 'ui_camada', grupo: 'Interface', nome: 'Subir camada', onde: 'Cultivo passa de camada', gerar: () => reverb(arpejo(72, [0, 1, 2, 3, 5], 0.07, 1.6, true), 0.8, 0.35) },
  { id: 'ui_rompimento', grupo: 'Interface', nome: 'Romper reino', onde: 'Rompimento concluído', gerar: () => {
    const gongo = mixar(4, [metal(4, 92, [1, 1.47, 2.09, 2.56, 3.1, 4.2], 1.2, 0.75), 0, 1], [lp(ruido(0.3, 'branco', expo(14)), 1500), 0, 0.4]);
    return reverb(mixar(4.5, [gongo, 0, 0.9], [arpejo(79, [0, 2, 4, 5, 7, 9], 0.09, 2.5, true), 0.6, 0.5], [sopro(1.4, 300, 4000, 0.8, 0.5), 0.2, 0.35]), 0.88, 0.35);
  } },
  { id: 'ui_aprender', grupo: 'Interface', nome: 'Aprender', onde: 'Tomo, técnica nova, receita nova', gerar: () => reverb(mixar(1.5, [arpejo(67, [0, 2, 4, 5], 0.12, 1.5), 0, 1], [sinoFM(1.2, midi(91), 3.5, 2, 3, 5), 0.48, 0.4]), 0.8, 0.3) },
  { id: 'ui_dormir', grupo: 'Interface', nome: 'Dormir', onde: 'Deitar na cama (novo dia)', gerar: () => reverb(arpejo(67, [9, 7, 5, 4, 2, 0], 0.32, 3.2), 0.86, 0.4) },

  // Personagem
  { id: 'passo_terra', grupo: 'Personagem', nome: 'Passo na terra', onde: 'Fazenda, caminhos', gerar: () => passo(900, 0.9, 0.12, 90) },
  { id: 'passo_grama', grupo: 'Personagem', nome: 'Passo na grama', onde: 'Floresta, mato', gerar: () => mixar(0.15, [passo(3000, 0.7, 0.12), 0, 0.8], [farfalhar(0.14, 5000, 2), 0, 0.4]) },
  { id: 'passo_pedra', grupo: 'Personagem', nome: 'Passo na pedra', onde: 'Vila, pedreira, mina', gerar: () => mixar(0.12, [passo(1800, 2.5, 0.08), 0, 1], [metal(0.05, 1300, [1, 2.4], 80, 0.4), 0, 0.15]) },
  { id: 'passo_madeira', grupo: 'Personagem', nome: 'Passo na madeira', onde: 'Dentro das casas', gerar: () => mixar(0.16, [passo(450, 4, 0.14, 110), 0, 1], [bp(baque(0.12, 260, 180, 30, 50), 300, 3), 0, 0.6]) },
  { id: 'golpe_espada', grupo: 'Personagem', nome: 'Golpe de espada', onde: 'Clique com a espada', gerar: () => mixar(0.3, [sopro(0.24, 700, 3200, 2.5), 0, 1], [oscilador(0.25, t => 4200 - 2500 * t, 'sen', t => 0.08 * Math.sin(Math.PI * t / 0.25)), 0, 1]) },
  { id: 'acerto', grupo: 'Personagem', nome: 'Acerto no bicho', onde: 'Golpe que acerta', gerar: () => saturar(mixar(0.2, [baque(0.18, 180, 70, 22, 40), 0, 1], [bp(ruido(0.08, 'branco', expo(45)), 1800, 0.9), 0, 0.8]), 2) },
  { id: 'dano_jogador', grupo: 'Personagem', nome: 'Tomar dano', onde: 'Jogador apanha', gerar: () => saturar(mixar(0.3, [baque(0.25, 140, 55, 14, 20), 0, 1], [lp(ruido(0.15, 'branco', expo(25)), 1400), 0, 0.7], [oscilador(0.2, t => 400 - 600 * t, 'tri', expo(14)), 0.02, 0.3]), 1.8) },
  { id: 'queda', grupo: 'Personagem', nome: 'Desmaiar', onde: 'Vida chega a zero', gerar: () => reverb(mixar(1.4, [oscilador(0.9, t => 330 * Math.pow(0.4, t), 'tri', expo(3)), 0, 0.4], [baque(0.5, 120, 40, 8, 20), 0.75, 1], [lp(ruido(0.3, 'marrom', expo(10)), 500), 0.75, 0.6]), 0.8, 0.3) },
  { id: 'meditar', grupo: 'Personagem', nome: 'Meditar', onde: 'Tecla M (começar a meditar)', gerar: () => reverb(mixar(2.5, [metal(2.5, 520, [1, 2.71, 5.03], 1.6, 0.4), 0, 0.8], [sopro(2.2, 300, 900, 0.7, 0.4), 0.1, 0.3]), 0.85, 0.4) },
  { id: 'pilula', grupo: 'Personagem', nome: 'Comer pílula', onde: 'Consumir pílula, núcleo ou cristal', gerar: () => mixar(0.9, [bolha(0.08, 300, 4, 35), 0, 0.7], [bolha(0.08, 260, 4, 35), 0.12, 0.6], [reverb(sinoFM(0.6, 1568, 3.5, 2, 6, 9), 0.7, 0.3, 0.3, 0.2), 0.25, 0.5]) },

  // Ferramentas e fazenda
  { id: 'enxada', grupo: 'Fazenda', nome: 'Enxada na terra', onde: 'Arar o solo', gerar: () => mixar(0.35, [baque(0.2, 110, 60, 18, 40), 0, 1], [lp(ruido(0.25, 'marrom', expo(12)), 1200), 0, 0.8], [lascas(0.3, 4, 800, 1600), 0.04, 0.4]) },
  { id: 'regador', grupo: 'Fazenda', nome: 'Regador', onde: 'Regar', gerar: () => { const b = mixar(0.9, [hp(bp(ruido(0.8, 'branco', adsr(0.06, 0.1, 0.7, 0.2, 0.6)), 3200, 0.6), 900), 0, 0.5]); for (let k = 0; k < 14; k++) somar(b, bolha(0.05, entre(900, 1800), 5, 60), entre(0.05, 0.75), 0.25); return b; } },
  { id: 'regador_qi', grupo: 'Fazenda', nome: 'Regar com Qi', onde: 'Regador com Qi (3×3)', gerar: () => { const b = mixar(1.2, [hp(bp(ruido(0.9, 'branco', adsr(0.06, 0.1, 0.6, 0.2, 0.7)), 3200, 0.6), 900), 0, 0.4], [arpejo(79, [0, 2, 4, 7], 0.08, 1.1, true), 0.05, 0.4]); for (let k = 0; k < 14; k++) somar(b, bolha(0.05, entre(900, 1800), 5, 60), entre(0.05, 0.85), 0.2); return reverb(b, 0.7, 0.25); } },
  { id: 'plantar', grupo: 'Fazenda', nome: 'Plantar semente', onde: 'Semente na terra arada', gerar: () => mixar(0.25, [lp(ruido(0.12, 'marrom', expo(20)), 900), 0, 1], [baque(0.1, 160, 100, 30, 40), 0.06, 0.5]) },
  { id: 'colher', grupo: 'Fazenda', nome: 'Colher', onde: 'Colher planta madura', gerar: () => mixar(0.45, [farfalhar(0.3, 4500, 3), 0, 0.6], [oscilador(0.1, t => 500 + 3000 * t, 'sen', expo(30)), 0.15, 0.6], [sinoFM(0.3, 1760, 2, 1, 10, 16), 0.2, 0.3]) },
  { id: 'adubar', grupo: 'Fazenda', nome: 'Adubar com sangue', onde: 'Essência de Sangue na planta', gerar: () => { const b = buf(0.8); for (let k = 0; k < 6; k++) somar(b, bolha(0.1, entre(180, 320), 3, 25), k * 0.09, 0.5); return mixar(0.8, [b, 0, 1], [lp(ruido(0.6, 'marrom', expo(5)), 600), 0, 0.4]); } },
  { id: 'machado', grupo: 'Fazenda', nome: 'Machado na árvore', onde: 'Cortar árvore ou tronco', gerar: () => mixar(0.4, [bp(baque(0.3, 400, 230, 14, 30), 350, 2), 0, 1], [bp(ruido(0.06, 'branco', expo(50)), 2200, 1.5), 0, 0.7], [lascas(0.35, 3, 900, 1500), 0.03, 0.25]) },
  { id: 'arvore_cai', grupo: 'Fazenda', nome: 'Árvore caindo', onde: 'Árvore tomba', gerar: () => { const range = mixar(1, [bp(oscilador(1, t => 90 + 30 * Math.sin(t * 17) + rnd() * 40, 'serra', t => Math.min(1, t * 4) * (1 - t)), 500, 4), 0, 0.5]); return reverb(mixar(2.4, [range, 0, 1], [sopro(0.7, 300, 1200, 0.7), 0.6, 0.6], [baque(0.8, 80, 35, 6, 15), 1.25, 1.2], [lp(ruido(0.6, 'marrom', expo(6)), 700), 1.25, 0.6], [farfalhar(0.9, 4000, 3), 1.25, 0.5]), 0.75, 0.2); } },
  { id: 'picareta', grupo: 'Fazenda', nome: 'Picareta na pedra', onde: 'Quebrar pedra ou minério', gerar: () => mixar(0.45, [metal(0.4, 1850, [1, 1.83, 2.9, 4.1], 14, 0.55), 0, 0.6], [bp(ruido(0.05, 'branco', expo(60)), 3000, 1), 0, 0.8], [baque(0.12, 220, 120, 30, 50), 0, 0.5]) },
  { id: 'pedra_quebra', grupo: 'Fazenda', nome: 'Pedra quebrando', onde: 'Último golpe na pedra/minério', gerar: () => mixar(0.8, [saturar(lp(ruido(0.4, 'branco', expo(9)), 2500), 1.5), 0, 0.8], [baque(0.3, 160, 60, 12, 25), 0, 0.9], [lascas(0.7, 9, 900, 2600), 0.05, 0.5]) },
  { id: 'mato', grupo: 'Fazenda', nome: 'Cortar mato', onde: 'Mato cortável', gerar: () => mixar(0.4, [sopro(0.15, 1500, 4500, 1.5, 0.7), 0, 1], [farfalhar(0.3, 5000, 3), 0.08, 0.8]) },
  { id: 'tronco_antigo', grupo: 'Fazenda', nome: 'Tronco antigo', onde: 'Machado 3+ no tronco antigo', gerar: () => reverb(mixar(0.6, [bp(baque(0.5, 260, 140, 8, 20), 220, 2.5), 0, 1], [bp(ruido(0.08, 'branco', expo(40)), 1600, 1.5), 0, 0.6]), 0.75, 0.25) },
  { id: 'canalizador', grupo: 'Fazenda', nome: 'Canalizador de Qi', onde: 'Regar da manhã / recarregar', gerar: () => reverb(mixar(1.6, [oscilador(1.5, t => 220 + 220 * t, 'tri', adsr(0.2, 0.3, 0.6, 0.6, 0.9)), 0, 0.3], [arpejo(74, [0, 2, 4, 5, 7], 0.1, 1.5, true), 0.2, 0.5]), 0.8, 0.35) },

  // Pesca
  { id: 'lancar_vara', grupo: 'Pesca', nome: 'Lançar a vara', onde: 'Clique com a vara', gerar: () => mixar(1, [sopro(0.35, 600, 2800, 2), 0, 1], [bolha(0.15, 280, 5, 22), 0.6, 0.8], [hp(bp(ruido(0.25, 'branco', expo(18)), 2500, 0.8), 800), 0.6, 0.4]) },
  { id: 'boia', grupo: 'Pesca', nome: 'Boia mexendo', onde: 'Peixe beliscando', gerar: () => mixar(0.3, [bolha(0.1, 520, 4, 40), 0, 0.6], [bolha(0.1, 620, 4, 40), 0.12, 0.4]) },
  { id: 'fisgada', grupo: 'Pesca', nome: 'Fisgou!', onde: 'Aparece o "!"', gerar: () => mixar(0.5, [corda(0.5, midi(84), 0.9, 0.99), 0, 0.7], [corda(0.5, midi(91), 0.9, 0.99), 0.06, 0.6], [hp(bp(ruido(0.3, 'branco', expo(14)), 2000, 0.7), 600), 0, 0.5]) },
  { id: 'molinete', grupo: 'Pesca', nome: 'Molinete (loop)', onde: 'Segurando no minijogo', loop: true, gerar: () => { const b = buf(1); for (let k = 0; k < 24; k++) somar(b, bp(ruido(0.012, 'branco', expo(300)), 3500, 4), k / 24, 0.8); return b; } },
  { id: 'peixe_pego', grupo: 'Pesca', nome: 'Peixe pego', onde: 'Captura completa', gerar: () => reverb(mixar(1.4, [hp(bp(ruido(0.35, 'branco', expo(10)), 1800, 0.6), 500), 0, 0.6], [arpejo(72, [0, 2, 4, 5, 7], 0.06, 1.2), 0.1, 0.8]), 0.75, 0.3) },
  { id: 'peixe_escapou', grupo: 'Pesca', nome: 'Peixe escapou', onde: 'Captura zerou', gerar: () => mixar(0.8, [bolha(0.15, 300, 4, 25), 0, 0.7], [corda(0.6, midi(64), 0.5, 0.99), 0.1, 0.5], [corda(0.6, midi(59), 0.5, 0.99), 0.25, 0.5]) },

  // Alquimia
  { id: 'caldeirao_loop', grupo: 'Alquimia', nome: 'Fogo do caldeirão (loop)', onde: 'Minijogo da alquimia', loop: true, gerar: () => { const b = lp(ruido(6.5, 'marrom'), 400); ganho(b, 0.7); for (let k = 0; k < 70; k++) somar(b, hp(ruido(0.01, 'branco', expo(400)), 2000), entre(0, 6.4), entre(0.1, 0.5)); for (let k = 0; k < 16; k++) somar(b, bolha(0.12, entre(120, 240), 3, 20), entre(0, 6.3), 0.3); return emLoop(b, 0.5); } },
  { id: 'ingrediente', grupo: 'Alquimia', nome: 'Adicionar ingrediente', onde: 'Teclas 1 e 2 no minijogo', gerar: () => mixar(0.6, [bolha(0.12, 240, 4, 22), 0, 0.8], [bolha(0.12, 330, 4, 22), 0.08, 0.6], [hp(ruido(0.4, 'branco', expo(8)), 3000), 0.05, 0.15]) },
  { id: 'pilula_pronta_a', grupo: 'Alquimia', nome: 'Pílula pronta A: tampa e brilho', onde: 'Refino concluído', gerar: () => { const b = mixar(1.8, [bp(baque(0.15, 700, 380, 25, 40), 600, 2), 0, 0.9], [bolha(0.1, 500, 5, 30), 0.03, 0.4]); [0, 2, 4, 5, 7, 9].forEach((g, k) => somar(b, sinoFM(0.9, midi(notaPent(84, g)), 2, 1.2, 5, 9), 0.12 + k * 0.045, 0.35)); somar(b, hp(ruido(1, 'branco', t => Math.min(1, t * 8) * Math.exp(-t * 4)), 6000), 0.12, 0.12); return reverb(b, 0.8, 0.35); } },
  { id: 'pilula_pronta_b', grupo: 'Alquimia', nome: 'Pílula pronta B: guzheng', onde: 'Refino concluído', gerar: () => { const b = buf(2.4); [0, 1, 2, 3, 4, 5, 6, 7].forEach((g, k) => somar(b, corda(1.2, midi(notaPent(67, g)), 0.6, 0.995), k * 0.04, 0.4)); somar(b, corda(2, midi(notaPent(67, 10)), 0.55, 0.9985), 0.4, 0.8); somar(b, flauta(1.3, midi(notaPent(79, 10)), 1), 0.42, 0.12); return reverb(b, 0.84, 0.35); } },
  { id: 'pilula_pronta_c', grupo: 'Alquimia', nome: 'Pílula pronta C: sino de templo', onde: 'Refino concluído', gerar: () => reverb(mixar(3, [sinoFM(2.8, midi(76), 1.4, 2.2, 1.4, 2.5), 0, 0.8], [sinoFM(2.4, midi(83), 1.4, 1.5, 1.8, 3), 0.25, 0.45], [sopro(0.8, 600, 2400, 0.6, 0.4), 0, 0.25]), 0.86, 0.4) },
  { id: 'explosao', grupo: 'Alquimia', nome: 'Caldeirão explode', onde: 'Temperatura no topo (e explosões na mina)', gerar: () => reverb(saturar(mixar(1.6, [lp(ruido(1.4, 'branco', expo(3.5)), t => 3000 * Math.exp(-t * 3) + 200), 0, 1], [baque(1.2, 90, 30, 3.5, 8), 0, 1.2], [lascas(1, 6, 500, 1500), 0.1, 0.3]), 2.2), 0.7, 0.25) },

  // Combate
  { id: 'inimigo_morre', grupo: 'Combate', nome: 'Bicho derrotado', onde: 'Inimigo morre', gerar: () => mixar(0.7, [oscilador(0.4, t => 500 * Math.pow(0.2, t / 0.4), 'tri', expo(6)), 0, 0.4], [sopro(0.5, 2000, 400, 1, 0.6), 0.05, 0.6], [sinoFM(0.4, 1320, 3.5, 1.5, 9, 12), 0.1, 0.25]) },
  { id: 'guardiao_rugido', grupo: 'Combate', nome: 'Rugido do guardião', onde: 'Guardião aparece / fúria', gerar: () => { const s = 1.6, v = oscilador(s, t => 75 + 25 * Math.sin(t * 2) + 8 * Math.sin(2 * Math.PI * 31 * t), 'serra', adsr(0.15, 0.3, 0.8, 0.5, 1.1)); const n = ruido(s, 'branco', adsr(0.15, 0.3, 0.7, 0.5, 1.1)); const m = mixar(s, [v, 0, 1], [n, 0, 0.35]); const f = mixar(s, [bp(Float32Array.from(m), 500, 3), 0, 1], [bp(Float32Array.from(m), 1100, 4), 0, 0.6], [lp(Float32Array.from(m), 250), 0, 0.8]); return reverb(saturar(f, 3), 0.8, 0.3); } },
  { id: 'aviso', pico: -7, grupo: 'Combate', nome: 'Aviso de ataque', onde: 'Marca de aviso no chão', gerar: () => mixar(0.35, [lp(oscilador(0.12, 880, 'quad', expo(12)), 2500), 0, 0.3], [lp(oscilador(0.15, 1175, 'quad', expo(10)), 2500), 0.13, 0.3]) },
  { id: 'bloqueio', grupo: 'Combate', nome: 'Golpe bloqueado', onde: 'Casco, carapaça, invulnerável', gerar: () => mixar(0.6, [metal(0.6, 820, [1, 1.65, 2.6, 3.7, 5.1], 7, 0.7), 0, 0.7], [bp(ruido(0.04, 'branco', expo(80)), 3500, 1), 0, 0.6]) },
  { id: 'fogo', grupo: 'Combate', nome: 'Fogo / brasa', onde: 'Bola de fogo, brasa, queimadura', gerar: () => { const b = mixar(0.9, [sopro(0.8, 300, 1500, 0.6), 0, 1], [lp(ruido(0.8, 'marrom', adsr(0.05, 0.2, 0.6, 0.4, 0.4)), 500), 0, 0.8]); for (let k = 0; k < 18; k++) somar(b, hp(ruido(0.01, 'branco', expo(400)), 2500), entre(0, 0.8), 0.4); return b; } },
  { id: 'veneno', grupo: 'Combate', nome: 'Veneno', onde: 'Envenenado, poça tóxica', gerar: () => { const b = mixar(0.9, [hp(ruido(0.7, 'branco', adsr(0.05, 0.2, 0.5, 0.3, 0.5)), 5000), 0, 0.3]); for (let k = 0; k < 7; k++) somar(b, bolha(0.12, entre(150, 280), 2.5, 18), entre(0, 0.7), 0.5); return b; } },
  { id: 'raio', grupo: 'Combate', nome: 'Raio', onde: 'Céu Estrelado, Qilin, dragão', gerar: () => reverb(saturar(mixar(2.2, [hp(ruido(0.12, 'branco', expo(25)), 1500), 0, 1], [lp(ruido(2, 'marrom', expo(2)), t => 900 * Math.exp(-t * 1.5) + 120), 0.05, 1.4], [baque(1.2, 70, 30, 3, 6), 0.05, 0.8]), 2), 0.85, 0.3) },
  { id: 'agua_magia', grupo: 'Combate', nome: 'Onda d\'água', onde: 'Técnica Onda (Cinco Elementos)', gerar: () => { const b = mixar(1.1, [bp(ruido(1, 'rosa', t => Math.sin(Math.PI * t)), t => 300 + 900 * Math.sin(Math.PI * t), 0.8), 0, 1]); for (let k = 0; k < 12; k++) somar(b, bolha(0.06, entre(500, 1100), 5, 40), entre(0.2, 0.9), 0.3); return b; } },

  // Técnicas das escolas
  { id: 'tec_soco', grupo: 'Técnicas', nome: 'Soco / chute', onde: 'Escola do Corpo', gerar: () => saturar(mixar(0.35, [sopro(0.1, 500, 1500, 1.2, 0.6), 0, 0.7], [baque(0.25, 200, 60, 14, 30), 0.08, 1], [lp(ruido(0.1, 'branco', expo(35)), 2500), 0.08, 0.6]), 2) },
  { id: 'tec_trovao', grupo: 'Técnicas', nome: 'Punho Trovejante', onde: 'Escola do Corpo (Z)', gerar: () => reverb(saturar(mixar(0.9, [baque(0.6, 180, 45, 6, 15), 0, 1], [hp(ruido(0.15, 'branco', expo(20)), 2000), 0, 0.6], [lp(ruido(0.7, 'marrom', expo(5)), 600), 0.02, 0.9]), 2.5), 0.75, 0.25) },
  { id: 'tec_espada_voadora', grupo: 'Técnicas', nome: 'Espada Voadora', onde: 'Escola da Espada (Z)', gerar: () => reverb(mixar(1, [sopro(0.6, 800, 4000, 3), 0, 0.8], [oscilador(0.9, t => 3000 + 800 * Math.sin(2 * Math.PI * 7 * t), 'sen', adsr(0.05, 0.2, 0.4, 0.4, 0.5)), 0, 0.12], [metal(0.8, 2400, [1, 2.4, 3.9], 4, 0.5), 0.02, 0.2]), 0.7, 0.3) },
  { id: 'tec_corte_lua', grupo: 'Técnicas', nome: 'Corte Lua Crescente', onde: 'Escola da Espada (X)', gerar: () => reverb(mixar(0.8, [sopro(0.45, 400, 5000, 1.5), 0, 1], [metal(0.6, 1600, [1, 2.76, 5.4], 5, 0.6), 0.1, 0.3]), 0.75, 0.3) },
  { id: 'tec_qi', grupo: 'Técnicas', nome: 'Tiro de Qi', onde: 'Clique com o cajado', gerar: () => mixar(0.4, [oscilador(0.3, t => 1400 * Math.pow(0.35, t / 0.3), 'sen', expo(10)), 0, 0.6], [sinoFM(0.3, 2637, 2, 1.5, 12, 18), 0, 0.3], [sopro(0.2, 2000, 600, 1.5, 0.4), 0, 0.5]) },
  { id: 'tec_terra', grupo: 'Técnicas', nome: 'Espinhos da Terra', onde: 'Cinco Elementos (Z)', gerar: () => mixar(0.9, [lp(ruido(0.8, 'marrom', expo(4)), 400), 0, 1], [baque(0.4, 150, 50, 8, 20), 0, 0.7], [lascas(0.8, 8, 600, 1800), 0.15, 0.5]) },
  { id: 'tec_fenix', grupo: 'Técnicas', nome: 'Fênix do Grande Ciclo', onde: 'Cinco Elementos (B)', gerar: () => { const b = mixar(2.6, [sopro(1.6, 200, 3000, 0.7), 0, 1], [arpejo(67, [0, 2, 4, 5, 7, 9, 10], 0.1, 2, true), 0.4, 0.5], [baque(1, 100, 40, 4, 10), 1.3, 0.9]); for (let k = 0; k < 30; k++) somar(b, hp(ruido(0.01, 'branco', expo(400)), 2500), entre(0.2, 2.2), 0.35); return reverb(b, 0.85, 0.35); } },

  // Mundo
  { id: 'porta', grupo: 'Mundo', nome: 'Porta', onde: 'Entrar e sair das casas', gerar: () => mixar(0.9, [bp(oscilador(0.5, t => 140 + 60 * Math.sin(t * 9) + rnd() * 30, 'serra', t => Math.sin(Math.PI * t / 0.5)), 900, 5), 0, 0.5], [bp(baque(0.3, 220, 140, 14, 30), 300, 2), 0.55, 1]) },
  { id: 'bau', grupo: 'Mundo', nome: 'Baú', onde: 'Abrir baú', gerar: () => mixar(0.8, [metal(0.15, 1900, [1, 2.4], 30, 0.5), 0, 0.5], [bp(oscilador(0.45, t => 110 + 50 * Math.sin(t * 13) + rnd() * 25, 'serra', t => Math.sin(Math.PI * t / 0.45)), 700, 5), 0.1, 0.45], [bp(baque(0.2, 200, 130, 18, 30), 280, 2), 0.55, 0.6]) },
  { id: 'portal', grupo: 'Mundo', nome: 'Portal da masmorra', onde: 'Entrar / descer de andar', gerar: () => reverb(mixar(2.2, [oscilador(2, t => 80 + 200 * t, 'serra', adsr(0.3, 0.5, 0.6, 0.8, 1.2)), 0, 0.15], [sopro(2, 200, 2500, 0.6, 0.8), 0, 0.8], [sinoFM(1.8, 330, 2.76, 4, 2, 3), 0.4, 0.4]), 0.88, 0.4) },
  { id: 'checkpoint', grupo: 'Mundo', nome: 'Checkpoint', onde: 'Andar 5, 10, 15...', gerar: () => reverb(mixar(1.5, [metal(1.3, 784, [1, 2.71, 5.03], 3, 0.5), 0, 0.6], [metal(1.3, 1175, [1, 2.71, 5.03], 3, 0.5), 0.15, 0.5]), 0.8, 0.35) },

  // Ambientes
  { id: 'amb_fazenda', grupo: 'Ambiente', nome: 'Fazenda de dia (loop)', onde: 'Fazenda e vila, de dia', loop: true, gerar: () => { semear(5); const s = 21.5, b = ganho(vento(s, 350), 0.07); for (let k = 0; k < 14; k++) passarinho(entre(0, s - 0.6), b); return emLoop(b, 1.5); } },
  { id: 'amb_noite', grupo: 'Ambiente', nome: 'Noite (loop)', onde: 'Fazenda, vila e floresta à noite', loop: true, gerar: () => { semear(6); const s = 21.5, b = ganho(vento(s, 300), 0.05); for (let g = 0; g < 3; g++) { const f = entre(4200, 5200), fase = rnd() * 6; for (let i = 0; i < b.length; i++) { const t = i / SR, pulso = (Math.sin(2 * Math.PI * (2.2 + g * 0.4) * t + fase) > 0.3 ? 1 : 0) * (0.5 + 0.5 * Math.sin(2 * Math.PI * t / (5 + g) + fase)); b[i] += 0.05 * pulso * Math.sin(2 * Math.PI * f * t) * Math.sin(2 * Math.PI * 30 * t); } } return emLoop(b, 1.5); } },
  { id: 'amb_floresta', grupo: 'Ambiente', nome: 'Floresta (loop)', onde: 'Cena Floresta, de dia', loop: true, gerar: () => { semear(8); const s = 21.5, b = mixar(s, [vento(s, 450), 0, 0.08], [farfalhar(s, 3500, 0.12), 0, 0.12]); for (let k = 0; k < 20; k++) passarinho(entre(0, s - 0.6), b); return emLoop(b, 1.5); } },
  { id: 'amb_caverna', grupo: 'Ambiente', nome: 'Mina (loop)', onde: 'Masmorra e pedreira por dentro', loop: true, gerar: () => { semear(9); const s = 21.5, b = ganho(lp(ruido(s, 'marrom', t => 0.85 + 0.15 * Math.sin(2 * Math.PI * t / 10)), 110), 0.3); const gotas = buf(s); for (let k = 0; k < 11; k++) somar(gotas, bolha(0.08, entre(900, 1600), 4, 35), entre(0, s - 0.5), entre(0.2, 0.4)); somar(b, reverb(gotas, 0.92, 0.6, 0.2, 0), 0, 1); return emLoop(b, 1.5); } },
  { id: 'amb_agua', grupo: 'Ambiente', nome: 'Rio / lago (loop)', onde: 'Perto da água', loop: true, gerar: () => { semear(10); const s = 21.5, b = ganho(lp(ruido(s, 'rosa', t => 0.7 + 0.3 * Math.sin(2 * Math.PI * t / 2.7)), 700), 0.18); for (let k = 0; k < 220; k++) somar(b, bolha(0.05, entre(350, 1100), 5, 45), entre(0, s - 0.1), entre(0.06, 0.2)); return emLoop(b, 1.5); } },

  // Músicas
  { id: 'musica_vila', grupo: 'Música', nome: 'Vila e fazenda (loop)', onde: 'MainFarm, MainVillage, Floresta', loop: true, musica: true, gerar: musicaVila },
  { id: 'musica_masmorra', grupo: 'Música', nome: 'Mina (loop)', onde: 'Masmorra', loop: true, musica: true, gerar: musicaMasmorra },
];

// ---------- gerar ----------
fs.mkdirSync(SAIDA, { recursive: true });
const pedidos = process.argv.slice(2);
const lista = [];
for (const s of SONS) {
  if (pedidos.length && !pedidos.includes(s.id)) continue;
  semear([...s.id].reduce((h, c) => (h * 31 + c.charCodeAt(0)) >>> 0, 7));
  let b = s.gerar();
  if (!s.loop) b = aparar(b);
  b = hp(b, 25, 0.7);   // tira o desvio do centro (DC), que as cordas deixam
  normalizar(b, s.pico != null ? s.pico : s.musica ? -2 : s.grupo === 'Ambiente' ? -6 : -1);
  if (!s.loop) bordas(b, 0.001, 0.03);
  S.gravarWav(path.join(SAIDA, s.id + '.wav'), b);
  lista.push({ id: s.id, grupo: s.grupo, nome: s.nome, onde: s.onde, loop: !!s.loop, seg: +(b.length / SR).toFixed(2) });
  console.log(s.id.padEnd(22), (b.length / SR).toFixed(2) + ' s');
}
if (!pedidos.length) fs.writeFileSync(path.join(SAIDA, 'lista.json'), JSON.stringify(lista, null, 1));

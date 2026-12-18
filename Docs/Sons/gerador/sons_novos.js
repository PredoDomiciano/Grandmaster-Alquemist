// Sons novos (18/12) feitos com instrumentos gravados de verdade (FluidSynth + SoundFont GeneralUser GS,
// ver fluid.js) misturados com a síntese do sintese.js: ferramentas, passos, caverna e duas músicas
// (menu e jogo). Rodar na raiz do projeto:
//   node Docs/Sons/gerador/sons_novos.js               -> todos
//   node Docs/Sons/gerador/sons_novos.js musica_menu   -> só os ids pedidos (ou o começo do id: passo_)
// Saída: Docs/Sons/novos/<id>.wav e Docs/Sons/novos/ouvir.html (abrir no navegador para escutar).
// Sons com variações (passos, ferramentas) saem como <id>_1.wav, <id>_2.wav...: o jogo sorteia uma a cada vez.
const fs = require('fs'), path = require('path');
const F = require('./fluid');
const S = require('./sintese');
const { SR } = F;
const SAIDA = path.join(__dirname, '..', 'novos');

// ---------- amostras do SoundFont (guardadas para não tocar duas vezes) ----------
const guardadas = new Map();
// nota do kit de percussão (canal 10), seca, em mono
function kit(nota, kitNome = 'efeitos', vel = 110, seg = 4) {
  const chave = `k${nota}_${kitNome}_${vel}_${seg}`;
  if (!guardadas.has(chave)) {
    const t = new F.Trilha(9, kitNome, { reverb: 0 });
    t.nota(0, nota, seg * 0.9, vel);
    guardadas.set(chave, F.mono(F.aparar(F.tocar([t], 60, seg, { nivelReverb: 0 }), 0.002)));
  }
  return Float32Array.from(guardadas.get(chave));
}
// nota de um instrumento, seca, em mono
function inst(nome, nota, vel = 100, segNota = 1, seg = 3) {
  const chave = `i${nome}_${nota}_${vel}_${segNota}_${seg}`;
  if (!guardadas.has(chave)) {
    const t = new F.Trilha(0, nome, { reverb: 0 });
    t.nota(0, nota, segNota, vel);
    guardadas.set(chave, F.mono(F.aparar(F.tocar([t], 60, seg, { nivelReverb: 0 }), 0.002)));
  }
  return Float32Array.from(guardadas.get(chave));
}
// muda a altura de um som mono (semitons > 0 = mais agudo e mais curto)
function tom(m, semitons) {
  const r = Math.pow(2, semitons / 12), n = Math.floor(m.length / r), o = new Float32Array(n);
  for (let i = 0; i < n; i++) { const p = i * r, k = Math.floor(p), f = p - k; o[i] = m[k] * (1 - f) + (m[k + 1] || 0) * f; }
  return o;
}
const trecho = (m, ini, seg) => m.slice(Math.round(ini * SR), Math.round((ini + seg) * SR));
function envelope(m, f) { for (let i = 0; i < m.length; i++) m[i] *= f(i / SR); return m; }
// grãozinhos (terra, cascalho, lascas): estalos curtos espalhados
function graos(seg, n, f0, f1, g = 1, ini = 0) {
  const b = S.buf(seg);
  for (let k = 0; k < n; k++) S.somar(b, S.bp(S.ruido(0.008, 'branco', S.expo(450)), S.entre(f0, f1), 1.8), S.entre(ini, seg - 0.01), S.entre(0.25, 1) * g);
  return b;
}
// pedrinhas quicando: batidas que ficam mais fracas e mais juntas
function pedrinhas(seg, f0, f1, n = 5, ini = 0.05) {
  const b = S.buf(seg); let t = ini, d = S.entre(0.07, 0.11), g = 1;
  for (let k = 0; k < n && t < seg - 0.05; k++) {
    S.somar(b, S.metal(0.05, S.entre(f0, f1), [1, 2.3, 3.7], 70, 0.4), t, g * 0.6);
    S.somar(b, S.bp(S.ruido(0.01, 'branco', S.expo(300)), S.entre(f0, f1) * 1.5, 2), t, g * 0.4);
    t += d; d *= S.entre(0.6, 0.85); g *= S.entre(0.55, 0.8);
  }
  return b;
}

// ---------- passos ----------
// base: passo gravado (sapato no chão duro, notas 56 e 57 do kit de efeitos), com altura sorteada
function pisada(k) { return tom(kit(k % 2 ? 57 : 56), S.entre(-1.3, 1.3)); }
// 2ª versão (18/12): a 1ª usava o passo gravado inteiro (sapato duro, "tac-tac") e o Diogo achou muito ruim.
// Agora é pé de pano: só o "tum" abafado do passo gravado (sem o estalo do salto) + a textura do chão, bem baixinha.
function pe(k, corte = 600) { return S.lp(S.lp(tom(pisada(k), -6), corte), corte); }
function tum() { return S.baque(0.07, S.entre(95, 120), 65, 50, 70); }
const PASSOS = {
  pedra: k => S.mixar(0.16, [pe(k, 900), 0, 0.8], [tum(), 0, 0.35], [S.lp(graos(0.05, 3, 1500, 3500, 0.12), 4000), 0.005, 1]),
  madeira: k => {
    const p = pe(k, 700), corpo = S.bp(Float32Array.from(p), S.entre(220, 280), 1.6);
    return S.mixar(0.18, [p, 0, 0.6], [corpo, 0, 0.9], [tum(), 0, 0.45]);
  },
  terra: k => S.mixar(0.18, [pe(k, 600), 0, 0.7], [tum(), 0, 0.4],
    [S.lp(graos(0.12, 8, 500, 1500, 0.22), 1800), 0.01, 1], [S.lp(S.ruido(0.08, 'marrom', S.expo(40)), 500), 0, 0.35]),
  grama: k => {
    const roca = S.lp(S.bp(S.ruido(0.14, 'branco', t => Math.min(1, t / 0.025) * Math.exp(-t * 22)), S.entre(2200, 3000), 0.8), 4000);
    return S.mixar(0.18, [pe(k, 500), 0, 0.55], [tum(), 0, 0.3], [roca, 0, 0.18]);
  },
  caverna: k => {
    const seco = S.mixar(0.16, [pe(k, 1000), 0, 0.8], [tum(), 0, 0.35], [S.lp(graos(0.05, 3, 1500, 3500, 0.12), 4000), 0.005, 1]);
    return S.reverb(S.eco(seco, 0.16, 0.18, 2), 0.86, 0.3, 0.55, 1);
  },
};

// ---------- ferramentas ----------
const FERRAMENTAS = {
  // machado na madeira: pancada surda gravada (soco) + "toc" do bloco de madeira + estalo + lascas
  machado: k => {
    const pancada = tom(kit(54), -3 + S.entre(-0.8, 0.8));
    const toc = tom(inst('woodblock', 48, 120, 0.3, 1.2), S.entre(-1.5, 1));
    const estalo = S.bp(S.ruido(0.05, 'branco', S.expo(70)), S.entre(2000, 2800), 1.2);
    const lascas = graos(0.3, 6, 900, 2200, 0.35, 0.04);
    return S.reverb(S.mixar(0.5, [pancada, 0, 0.8], [toc, 0, 0.75], [estalo, 0, 0.5], [lascas, 0, 1]), 0.5, 0.12, 0.4, 0.4);
  },
  // picareta na pedra: ponta de metal (agogô gravado, bem curto) + batida + pedra esfarelando + pedrinhas
  picareta: k => {
    const ting = envelope(tom(inst('agogo', 79, 115, 0.2, 1), S.entre(-1, 1)), t => Math.exp(-t * 9));
    const pancada = tom(kit(54), 1 + S.entre(-1, 1));
    const metal = S.metal(0.35, S.entre(1700, 2100), [1, 1.83, 2.9, 4.1], 16, 0.5);
    const pedra = S.lp(S.ruido(0.18, 'branco', S.expo(22)), 2600);
    return S.reverb(S.mixar(0.7, [ting, 0, 0.45], [metal, 0, 0.25], [pancada, 0, 0.6], [pedra, 0, 0.45],
      [graos(0.2, 8, 2500, 6000, 0.3), 0.01, 1], [pedrinhas(0.6, 1500, 2600, 4, 0.1), 0, 0.5]), 0.55, 0.14, 0.4, 0.4);
  },
  // enxada na terra: pancada grave + terra se abrindo + torrões caindo
  enxada: k => {
    const pancada = tom(kit(54), -7 + S.entre(-1, 1));
    const terra = S.lp(S.ruido(0.3, 'marrom', S.expo(11)), 900);
    const rasgo = S.bp(S.ruido(0.12, 'branco', t => Math.min(1, t / 0.01) * Math.exp(-t * 25)), 1400, 0.8);
    return S.mixar(0.55, [pancada, 0, 0.85], [terra, 0, 0.7], [rasgo, 0.01, 0.4], [S.lp(graos(0.45, 18, 600, 2200, 0.45, 0.05), 2600), 0, 1]);
  },
  // regador: chuva gravada (bico do regador) + riacho gravado (fio d'água) + gotas
  regador: k => {
    const chuva = S.hp(trecho(kit(79), 0.4 + k * 0.7, 1.1), 1200);
    const fio = S.lp(S.hp(trecho(kit(83), 0.3 + k * 0.9, 1.1), 400), 4000);
    const b = S.mixar(1.2, [chuva, 0, 0.7], [fio, 0, 0.45]);
    envelope(b, t => Math.min(1, t / 0.08) * (t < 0.85 ? 1 : Math.max(0, 1 - (t - 0.85) / 0.3)));
    for (let j = 0; j < 8; j++) S.somar(b, S.bolha(0.05, S.entre(900, 1700), 5, 60), S.entre(0.1, 1), 0.12);
    return b;
  },
};

// ---------- árvore caindo (18/12): dois sons, no começo da queda e quando bate no chão ----------
// range: porta rangendo gravada (nota 59 do kit de efeitos) bem mais grave + vento das folhas crescendo (1 s = 0,2 range + 0,8 queda)
function arvoreRange(k) {
  const rangido = S.lp(tom(trecho(kit(59), S.entre(0, 0.3), 0.7), -7 + S.entre(-1, 1)), 1800);
  envelope(rangido, t => Math.min(1, t / 0.05) * Math.max(0, 1 - t / 0.7));
  const vento = S.lp(S.bp(S.ruido(1, 'rosa', t => Math.pow(Math.min(1, t / 0.95), 2.5)), t => 600 + 1800 * t, 0.7), 3500);
  const folhas = S.buf(1);
  for (let j = 0; j < 30; j++) S.somar(folhas, S.bp(S.ruido(0.02, 'branco', S.expo(120)), S.entre(2500, 5000), 1.5), Math.pow(S.rnd(), 0.5) * 0.95, S.entre(0.1, 0.35) * 0.6);
  return S.mixar(1.05, [rangido, 0, 0.9], [vento, 0.05, 0.5], [folhas, 0, 0.7]);
}
// tomba: taiko gravado bem grave + pancada + galhos estalando + folhagem chacoalhando
function arvoreTomba(k) {
  const boom = tom(inst('taiko', 36, 127, 0.8, 2.5), -3 + S.entre(-1, 1));
  const pancada = tom(kit(54), -9);
  const galhos = graos(0.5, 22, 800, 3500, 0.5, 0.02);
  const copa = S.hp(S.bp(S.ruido(1.1, 'branco', t => Math.min(1, t / 0.02) * Math.exp(-t * 4.5)), 3200, 0.6), 1200);
  const terra = S.lp(S.ruido(0.5, 'marrom', S.expo(9)), 400);
  return S.reverb(S.mixar(1.6, [boom, 0, 0.9], [pancada, 0, 0.6], [terra, 0, 0.6], [galhos, 0.01, 0.8], [copa, 0.02, 0.45]), 0.6, 0.12, 0.45, 0.5);
}

// ---------- caverna ----------
function gotaCaverna(k) {
  const g = S.mixar(0.2, [S.bolha(0.045, S.entre(1000, 1500), 14, 70), 0, 1], [S.bp(S.ruido(0.01, 'branco', S.expo(300)), 3000, 2), 0, 0.3]);
  return S.reverb(S.eco(g, S.entre(0.2, 0.28), 0.25, 2), 0.86, 0.45, 0.6, 1.6);
}
function pedrinhasCaverna(k) {
  const b = S.buf(1.6);
  for (let j = 0; j < 3; j++) S.somar(b, pedrinhas(1, 700, 1800, 6, 0), j * S.entre(0.08, 0.2), 0.7);
  S.somar(b, S.lp(S.ruido(0.8, 'marrom', S.expo(5)), 300), 0, 0.5);
  return S.reverb(b, 0.85, 0.4, 0.6, 1.5);
}
// ambiente de 40 s em loop: vento gravado grave, riacho distante, zumbido, gotas, pedrinhas e um ronco
function ambienteCaverna() {
  S.semear(91);
  const dur = 40, cauda = 4, bat = dur + cauda;
  const vento = new F.Trilha(0, 'vento', { reverb: 70, vol: 90 });
  vento.nota(0, 43, bat, 80).nota(9, 48, 20, 60).nota(26, 41, 16, 70);
  vento.rampa(11, 0, 10, 70, 110).rampa(11, 10, 22, 110, 75).rampa(11, 22, 34, 75, 105).rampa(11, 34, bat, 105, 70);
  const riacho = new F.Trilha(1, 'riacho', { reverb: 90, vol: 45, pan: 30 });
  riacho.nota(0, 50, bat, 70);
  const zumbido = new F.Trilha(2, 'padHalo', { reverb: 100, vol: 38 });
  zumbido.nota(0, 38, bat, 60).nota(0, 45, bat, 45).rampa(11, 0, 20, 60, 100).rampa(11, 20, bat, 100, 60);
  const fundo = F.tocar([vento, riacho, zumbido], 60, bat + 1, { sala: 0.9, nivelReverb: 0.9, amortece: 0.5 });
  const E = F.cada(fundo, m => S.lp(m, 1400));
  // gotas espalhadas no estéreo, às vezes duas seguidas
  const gotas = { E: S.buf(bat), D: S.buf(bat) };
  for (let j = 0; j < 16; j++) {
    const em = S.entre(0, dur), lado = S.rnd(), g = gotaCaverna(j);
    S.somar(gotas.E, g, em, 0.3 * (1 - lado) + 0.05); S.somar(gotas.D, g, em, 0.3 * lado + 0.05);
    if (S.rnd() < 0.3) { S.somar(gotas.E, g, em + 0.35, 0.15 * (1 - lado)); S.somar(gotas.D, g, em + 0.35, 0.15 * lado); }
  }
  // pedrinhas e um ronco grave distante
  for (const em of [13, 31]) { const p = pedrinhasCaverna(em); S.somar(gotas.E, p, em, 0.12); S.somar(gotas.D, p, em + 0.02, 0.1); }
  const ronco = S.lp(S.ruido(4, 'marrom', t => Math.sin(Math.PI * t / 4) ** 2), 110);
  S.somar(gotas.E, ronco, 21, 0.14); S.somar(gotas.D, ronco, 21, 0.14);
  const tudo = F.mixar(bat, [E, 0, 1], [gotas, 0, 1]);
  return F.nivelar(F.fecharLoop(tudo, dur), -24, -3);
}

// ---------- músicas ----------
// partitura: listas de [nota MIDI ou null (pausa), duração em batidas, opções]
// opções: d = deslize (a nota começa n semitons abaixo e sobe, ornamento chinês), v = velocidade, vib = vibrato
function tocarLinha(tr, inicio, notas, opc = {}) {
  let t = inicio;
  for (const [n, dur, o = {}] of notas) {
    if (n != null) {
      const solto = opc.humano ?? 0.012, tt = Math.max(0, t + S.entre(-solto, solto));
      const vel = (o.v ?? opc.vel ?? 90) + S.entre(-6, 6);
      if (o.d) { tr.curva(tt, -o.d); for (let k = 1; k <= 8; k++) tr.curva(tt + 0.22 * k / 8, -o.d * (1 - k / 8)); }
      if (o.vib || (opc.vibLongas && dur >= 2)) { tr.ctrl(tt, 1, 0); tr.rampa(1, tt + dur * 0.35, tt + dur * 0.9, 0, 50, 6); tr.ctrl(tt + dur, 1, 0); }
      tr.nota(tt, n, dur * (opc.legato ?? 0.95), vel);
    }
    t += dur;
  }
  return t;
}
// arpejo de um acorde (4 notas) em colcheias, num padrão
function arpejar(tr, inicio, acorde, compassos = 1, padrao = [0, 1, 2, 3, 2, 1, 2, 1], vel = 60, passo = 0.5) {
  for (let c = 0; c < compassos; c++) padrao.forEach((i, j) => {
    if (i == null) return;
    const tt = Math.max(0, inicio + c * 4 + j * passo + S.entre(-0.01, 0.01));
    tr.nota(tt, acorde[i], passo * 2.2, vel + S.entre(-8, 6) + (j === 0 ? 8 : 0));
  });
}
const ARP = { // acordes em 4 notas (grave → agudo) para arpejos
  Dm: [50, 57, 62, 65], Bb: [46, 53, 58, 62], F: [53, 60, 65, 69], C: [48, 55, 60, 64], Gm: [55, 62, 67, 70],
  A: [57, 64, 69, 74], G: [55, 62, 67, 71], Em: [52, 59, 64, 67], D: [50, 57, 62, 66], Am: [57, 64, 69, 72], Bm: [47, 54, 59, 62],
};
const PAD = { Dm: [62, 65, 69], Bb: [58, 62, 65], F: [60, 65, 69], C: [60, 64, 67], Gm: [58, 62, 67], A: [57, 62, 64],
  G: [59, 62, 67], Em: [59, 64, 67], D: [57, 62, 66], Am: [60, 64, 69], Bm: [59, 62, 66] };
const RAIZ = { Dm: 38, Bb: 34, F: 41, C: 36, Gm: 43, A: 45, G: 43, Em: 40, D: 38, Am: 45, Bm: 35 };

// Menu: "Portão das Nuvens" — calmo e misterioso, ré menor pentatônico, 66 bpm, 24 compassos em loop.
function musicaMenu() {
  S.semear(2026);
  const bpm = 66, comp = 24, fim = comp * 4;
  const acordes = ['Dm', 'Bb', 'Dm', 'C', /* A */ 'Dm', 'Bb', 'F', 'C', 'Dm', 'Bb', 'Gm', 'A',
    /* B */ 'F', 'C', 'Dm', 'Bb', 'F', 'C', 'Gm', 'A', /* A' */ 'Dm', 'Bb', 'C', 'Dm'];
  const koto = new F.Trilha(0, 'koto', { reverb: 70, pan: 50, vol: 92 });
  const sopro = new F.Trilha(1, 'shakuhachi', { reverb: 75, pan: 72, vol: 100 });
  const cordas = new F.Trilha(2, 'cordasLentas', { reverb: 80, vol: 70 });
  const baixo = new F.Trilha(3, 'contrabaixo', { reverb: 50, vol: 80 });
  const melCordas = new F.Trilha(4, 'cordas', { reverb: 80, pan: 76, vol: 88 });
  const harpa = new F.Trilha(5, 'harpa', { reverb: 80, pan: 40, vol: 75 });
  const taiko = new F.Trilha(6, 'taiko', { reverb: 70, vol: 95 });
  const sinos = new F.Trilha(7, 'sinos', { reverb: 100, pan: 84, vol: 55 });
  const vento = new F.Trilha(8, 'sinosVento', { reverb: 100, pan: 30, vol: 45 });

  acordes.forEach((a, c) => {
    const t = c * 4;
    // koto: na abertura toca devagar (semínimas); nas outras partes, colcheias; mais leve no B
    if (c < 4) arpejar(koto, t, ARP[a], 1, [0, 2, 3, 2], c === 0 ? 55 : 62, 1);
    else if (c >= 12 && c < 20) arpejar(koto, t, ARP[a], 1, [0, null, 2, 3, null, 2, 1, null], 50);
    else arpejar(koto, t, ARP[a], 1, [0, 1, 2, 3, 2, 1, 2, 1], 58);
    // cordas de fundo e baixo
    if (c >= 1) PAD[a].forEach(n => cordas.nota(t, n, 4, c < 4 ? 40 : 52));
    if (c >= 2) baixo.nota(t, RAIZ[a] + 12, 3.8, 70);
  });
  cordas.rampa(11, 4, 8, 60, 110).rampa(11, 88, 96, 110, 70);

  // melodia A (shakuhachi), compassos 5–12
  tocarLinha(sopro, 4 * 4, [
    [69, 2, { d: 2 }], [72, 1], [74, 1],          [74, 1.5], [72, 0.5], [69, 2],
    [65, 1], [67, 1], [69, 1], [72, 1],          [67, 4, { vib: 1 }],
    [69, 1, { d: 2 }], [74, 1], [77, 1.5], [79, 0.5], [77, 1], [74, 1], [72, 2],
    [74, 1], [72, 0.5], [69, 0.5], [67, 2],       [69, 4, { vib: 1 }],
  ], { vel: 92, legato: 0.98 });
  // melodia B (cordas, uma oitava acima), compassos 13–20
  tocarLinha(melCordas, 12 * 4, [
    [81, 2], [79, 1], [77, 1],   [79, 2], [81, 1], [84, 1],   [86, 3], [84, 1],   [81, 2], [79, 1], [77, 1],
    [77, 2], [79, 1], [81, 1],   [79, 2], [77, 1], [74, 1],   [74, 2], [77, 1], [79, 1],   [81, 4],
  ], { vel: 80, legato: 1.0, humano: 0 });
  melCordas.rampa(11, 48, 52, 50, 105).rampa(11, 76, 80, 105, 60);
  // koto dobra o B com deslizes, uma oitava abaixo e mais baixinho
  tocarLinha(koto, 12 * 4, [
    [69, 2, { d: 2, v: 70 }], [null, 2], [67, 2, { d: 2, v: 66 }], [null, 2], [74, 3, { d: 2, v: 72 }], [null, 1], [69, 2, { d: 2, v: 66 }], [null, 2],
  ]);
  // A' (shakuhachi volta e fecha em ré)
  tocarLinha(sopro, 20 * 4, [
    [69, 2, { d: 2 }], [72, 1], [74, 1],   [74, 1.5], [72, 0.5], [69, 2],   [67, 2], [69, 1], [72, 1],   [74, 4, { vib: 1 }],
  ], { vel: 86, legato: 0.98 });
  // harpa: glissando subindo para o B e descendo para o A'
  const pent = [62, 65, 67, 69, 72, 74, 77, 79, 81, 84, 86];
  pent.forEach((n, k) => harpa.nota(11 * 4 + 2 + k * 0.18, n, 2, 55 + k * 3));
  [...pent].reverse().forEach((n, k) => harpa.nota(19 * 4 + 2 + k * 0.18, n, 2, 80 - k * 3));
  // harpa em arpejo lento no B
  for (let c = 12; c < 20; c++) arpejar(harpa, c * 4, ARP[acordes[c]].map(n => n + 12), 1, [0, null, null, 2, null, null, 3, null], 48);
  // taiko: batidas grandes no começo das partes e um rufo antes do A'
  for (const c of [4, 12, 14, 16, 18, 20]) taiko.nota(c * 4, 41, 2, c === 4 || c === 20 ? 85 : 70);
  [0, 0.5, 1, 1.5, 2, 2.5, 3, 3.25, 3.5, 3.75].forEach((b, k) => taiko.nota(19 * 4 + b, 45, 0.4, 35 + k * 5));
  // sino de templo e sininhos de vento
  for (const c of [0, 12, 20]) sinos.nota(c * 4, 62, 4, 60);
  for (const c of [0, 8, 16]) vento.nota(c * 4 + 0.5, 72, 6, 50);

  const s = F.tocar([koto, sopro, cordas, baixo, melCordas, harpa, taiko, sinos, vento], bpm, fim + 8, { sala: 0.8, nivelReverb: 0.8, largura: 1, chorus: true });
  const durSeg = fim * 60 / bpm;
  return F.nivelar(F.fecharLoop(s, durSeg), -19, -1);
}

// Jogo (fazenda e vila de dia): "Dias de Jade" — alegre e tranquilo, sol pentatônico, 96 bpm, 32 compassos.
function musicaJogo() {
  S.semear(1812);
  const bpm = 96, comp = 32, fim = comp * 4;
  const acordes = [/* A */ 'G', 'Em', 'C', 'D', 'G', 'Em', 'Am', 'D', /* A2 */ 'G', 'Em', 'C', 'D', 'G', 'Em', 'D', 'G',
    /* B */ 'C', 'D', 'Bm', 'Em', 'Am', 'D', 'G', 'D', /* A3 */ 'G', 'Em', 'C', 'D', 'G', 'Em', 'Am', 'D'];
  const flauta = new F.Trilha(0, 'flauta', { reverb: 60, pan: 70, vol: 96 });
  const koto = new F.Trilha(1, 'koto', { reverb: 55, pan: 48, vol: 92 });
  const pizz = new F.Trilha(2, 'pizzicato', { reverb: 45, vol: 92 });
  const cordas = new F.Trilha(3, 'cordasLentas', { reverb: 70, vol: 62 });
  const harpa = new F.Trilha(4, 'harpa', { reverb: 65, pan: 36, vol: 72 });
  const perc = new F.Trilha(9, 'padrao', { reverb: 30, vol: 70 });
  const marimba = new F.Trilha(5, 'marimba', { reverb: 50, pan: 88, vol: 60 });

  acordes.forEach((a, c) => {
    const t = c * 4, parte = c < 8 ? 'A' : c < 16 ? 'A2' : c < 24 ? 'B' : 'A3';
    // koto acompanha em colcheias com respiros; no B quem acompanha é a harpa
    if (parte !== 'B') arpejar(koto, t, ARP[a], 1, [0, 2, 3, 2, null, 2, 3, 1], parte === 'A' ? 55 : 60);
    else arpejar(harpa, t, ARP[a].map(n => n + 12), 1, [0, 1, 2, 3, 2, 1, 2, 1], 52);
    // baixo em pizzicato: tônica no 1 e quinta no 3
    pizz.nota(t, RAIZ[a], 1.2, 82); pizz.nota(t + 2, RAIZ[a] + 7, 1.2, 70);
    if (parte !== 'A') { pizz.nota(t + 3.5, RAIZ[a] + 12, 0.4, 55); }
    // cordas de fundo a partir do A2
    if (parte !== 'A') PAD[a].forEach(n => cordas.nota(t, n, 4, parte === 'B' ? 55 : 42));
    // percussão leve: bloco de madeira grave no 1 e no 3, maracas nas colcheias (menos no A)
    perc.nota(t, 77, 0.3, 50); perc.nota(t + 2, 77, 0.3, 40);
    if (parte !== 'A') for (let j = 0; j < 8; j++) perc.nota(t + j * 0.5 + S.entre(-0.01, 0.01), 70, 0.2, (j % 2 ? 22 : 32) + S.entre(-4, 4));
    if (parte === 'B' && c % 2 === 1) perc.nota(t + 3, 76, 0.3, 38);
  });
  const fraseA = [
    [74, 1], [76, 0.5], [74, 0.5], [71, 1], [69, 1],   [67, 1.5], [69, 0.5], [71, 2],
    [76, 1], [74, 1], [71, 1], [74, 1],                [69, 3, { vib: 1 }], [null, 1],
    [74, 1], [76, 0.5], [79, 0.5], [76, 1], [74, 1],   [71, 1], [74, 1], [76, 2],
  ];
  const fimA = [[79, 1], [76, 1], [74, 1], [71, 1], [69, 2], [71, 1], [69, 1]];
  const fimA2 = [[76, 1], [74, 1], [71, 1], [69, 1], [67, 4, { vib: 1 }]];
  tocarLinha(flauta, 0, [...fraseA, ...fimA], { vel: 88 });
  tocarLinha(flauta, 8 * 4, [...fraseA, ...fimA2], { vel: 92 });
  tocarLinha(flauta, 24 * 4, [...fraseA, ...fimA], { vel: 92 });
  // no A3 a marimba faz uma segunda voz em terças por baixo da flauta (só nos tempos fortes)
  tocarLinha(marimba, 24 * 4, [[71, 2], [67, 2], [64, 2], [67, 2], [72, 2], [67, 2], [66, 4], [71, 2], [67, 2], [67, 2], [71, 2]], { vel: 70 });
  // B: o koto canta a melodia com deslizes
  tocarLinha(koto, 16 * 4, [
    [76, 2, { d: 2 }], [79, 1], [76, 1],   [74, 2, { d: 2 }], [69, 1], [71, 1],   [74, 1.5], [71, 0.5], [69, 1], [71, 1],   [71, 2], [76, 2, { d: 2 }],
    [81, 1], [79, 1], [76, 1], [74, 1],    [76, 1], [74, 1], [69, 2, { d: 2 }],   [71, 1], [74, 1], [79, 1], [81, 1],     [74, 2, { d: 2 }], [69, 2],
  ], { vel: 96 });
  // flauta responde no B com notas longas e baixinhas
  tocarLinha(flauta, 16 * 4, [[null, 4], [null, 2], [81, 2], [null, 4], [null, 2], [83, 2], [null, 4], [null, 2], [81, 2], [null, 4], [79, 3], [null, 1]], { vel: 62 });
  // harpa liga as partes com um glissando
  const pent = [67, 69, 71, 74, 76, 79, 81, 83, 86];
  pent.forEach((n, k) => harpa.nota(15 * 4 + 2.5 + k * 0.16, n, 1.5, 50 + k * 4));
  pent.forEach((n, k) => harpa.nota(23 * 4 + 2.5 + k * 0.16, n, 1.5, 50 + k * 4));

  const s = F.tocar([flauta, koto, pizz, cordas, harpa, perc, marimba], bpm, fim + 10, { sala: 0.65, nivelReverb: 0.65, largura: 0.9 });
  return F.nivelar(F.fecharLoop(s, fim * 60 / bpm), -19, -1);
}

// ---------- lista ----------
// variacoes: quantas versões gerar (o jogo sorteia); pico em dB (passos mais baixos que ferramentas)
const SONS = [
  ...Object.keys(FERRAMENTAS).map(id => ({ id: 'ferr_' + id, grupo: 'Ferramentas', nome: { machado: 'Machado na árvore', picareta: 'Picareta na pedra', enxada: 'Enxada na terra', regador: 'Regador' }[id], variacoes: 3, pico: -2, gerar: FERRAMENTAS[id] })),
  ...Object.keys(PASSOS).map(id => ({ id: 'passo_' + id, grupo: 'Passos', nome: 'Passo: ' + { pedra: 'pedra (vila, pedreira)', madeira: 'madeira (casas, ponte)', terra: 'terra (fazenda, estradas)', grama: 'grama (floresta, mato)', caverna: 'caverna (masmorra)' }[id], variacoes: 4, pico: -6, gerar: PASSOS[id] })),
  { id: 'arvore_range', grupo: 'Ferramentas', nome: 'Árvore rangendo e caindo', variacoes: 2, pico: -3, gerar: arvoreRange },
  { id: 'arvore_tomba', grupo: 'Ferramentas', nome: 'Árvore batendo no chão', variacoes: 2, pico: -1, gerar: arvoreTomba },
  { id: 'cav_ambiente', grupo: 'Caverna', nome: 'Ambiente da caverna (loop de 40 s)', estereo: true, gerar: ambienteCaverna },
  { id: 'cav_gota', grupo: 'Caverna', nome: 'Gota com eco', variacoes: 3, pico: -6, gerar: gotaCaverna },
  { id: 'cav_pedrinhas', grupo: 'Caverna', nome: 'Pedrinhas caindo', variacoes: 2, pico: -5, gerar: pedrinhasCaverna },
  { id: 'musica_menu', grupo: 'Músicas', nome: 'Menu: Portão das Nuvens (loop)', estereo: true, gerar: musicaMenu },
  { id: 'musica_jogo', grupo: 'Músicas', nome: 'Jogo, fazenda e vila: Dias de Jade (loop)', estereo: true, gerar: musicaJogo },
];

// ---------- gerar ----------
fs.mkdirSync(SAIDA, { recursive: true });
const pedidos = process.argv.slice(2);
const feitos = [];
for (const s of SONS) {
  if (pedidos.length && !pedidos.some(p => s.id.startsWith(p))) continue;
  const t0 = Date.now(), arquivos = [];
  if (s.estereo) {
    const som = s.gerar(); F.gravarWav(path.join(SAIDA, s.id + '.wav'), som); arquivos.push(s.id + '.wav');
    console.log(s.id, F.duracao(som).toFixed(1) + ' s', 'volume', F.rmsDb(som).toFixed(1) + ' dB', ((Date.now() - t0) / 1000).toFixed(1) + ' s');
  } else {
    for (let k = 0; k < (s.variacoes || 1); k++) {
      S.semear(1000 + k * 77 + s.id.length * 13);
      const m = S.bordas(S.normalizar(S.aparar(s.gerar(k)), s.pico ?? -1), 0.001, 0.02);
      const nome = s.variacoes > 1 ? `${s.id}_${k + 1}.wav` : s.id + '.wav';
      F.gravarWav(path.join(SAIDA, nome), F.estereo(m)); arquivos.push(nome);
    }
    console.log(s.id, arquivos.length + ' arquivo(s)', ((Date.now() - t0) / 1000).toFixed(1) + ' s');
  }
  feitos.push({ ...s, arquivos });
}
// página para escutar (lista tudo o que existe na pasta, não só o que foi gerado agora)
const grupos = {};
for (const s of SONS) {
  const arqs = (s.estereo || !(s.variacoes > 1)) ? [s.id + '.wav'] : Array.from({ length: s.variacoes }, (_, k) => `${s.id}_${k + 1}.wav`);
  if (!arqs.every(a => fs.existsSync(path.join(SAIDA, a)))) continue;
  (grupos[s.grupo] = grupos[s.grupo] || []).push({ nome: s.nome, arqs, loop: !!s.estereo });
}
const html = `<!DOCTYPE html><html lang="pt-BR"><meta charset="utf-8"><title>Sons novos - Grandmaster Alchemist</title>
<style>body{font-family:sans-serif;background:#1d1a24;color:#eee;max-width:900px;margin:30px auto}h1{color:#e8c66a}h2{color:#9fd6b0;border-bottom:1px solid #444}
.som{margin:10px 0;padding:8px 12px;background:#2a2633;border-radius:6px}.som b{display:block;margin-bottom:6px}audio{height:32px;margin:2px 6px 2px 0;vertical-align:middle}
.var{display:inline-block;margin-right:10px;font-size:12px;color:#aaa}</style>
<h1>Sons novos (instrumentos gravados + síntese)</h1><p>Variações numeradas: o jogo sorteia uma a cada vez. As músicas e o ambiente voltam ao começo sem emenda.</p>
${Object.entries(grupos).map(([g, l]) => `<h2>${g}</h2>` + l.map(s => `<div class="som"><b>${s.nome}</b>${s.arqs.map((a, k) => `<span class="var">${s.arqs.length > 1 ? k + 1 : ''}<audio controls preload="none" ${s.loop ? 'loop' : ''} src="${a}"></audio></span>`).join('')}</div>`).join('')).join('')}
</html>`;
fs.writeFileSync(path.join(SAIDA, 'ouvir.html'), html);
console.log('ok:', feitos.length, 'sons ->', SAIDA);

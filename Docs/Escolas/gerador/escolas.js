// Prévia das técnicas das 3 escolas (Corpo, Espada, 5 Elementos): cada técnica em 3 quadros
// (começo → golpe → depois), no mesmo formato das prévias do bestiário. As poses da jogadora
// vêm de poses.js; os bichos, de Docs/Bestiario/sprites. Saída em Docs/Escolas/previas/quadros.
// Rodar: node escolas.js   (depois folhas.ps1 monta as folhas)
const fs = require('fs'), path = require('path');
const B = require('./base.js');
const P = require('./poses.js');
const { mix, cena, por, elipse, marca, faixa, anel, brilho, linha, zigue, bola, trajeto, noAr, poca, chamas, velocidade, corte, estrelas, dano, lasca, cone, pedra, bolhas, nuvem } = B;

const SAIDA = path.join(__dirname, '..', 'previas', 'quadros'); fs.mkdirSync(SAIDA, { recursive: true });
const SP = n => B.lerPNG(path.join(__dirname, '..', '..', 'Bestiario', 'sprites', n + '.png'));

// Chão de cada escola.
B.CHAO.patio = [[118, 104, 86], [130, 116, 96], [102, 90, 74]];      // pátio de pedra (Corpo)
B.CHAO.mata = [[62, 92, 56], [74, 106, 64], [52, 78, 46]];           // floresta (Espada)
B.CHAO.templo = [[92, 64, 60], [104, 74, 68], [78, 54, 50]];         // piso do templo (5 Elementos)
B.CHAO.caverna = [[70, 64, 60], [82, 76, 70], [58, 52, 48]];         // masmorra (ultimates)

// Brilho da arma no Houtian (azul; mais forte quanto maior o reino).
const AZ = [110, 185, 255], AZC = [200, 235, 255], BRANCO = [255, 255, 255];
const FOGO = [255, 130, 45], AGUA = [90, 170, 255], MADEIRA = [110, 210, 90], METAL = [225, 230, 240], TERRA = [190, 140, 80];

// Jogadora com os pés em (x, g).
const limpo = new Map();
function J(f, pose, x, g, o = {}) { if (!limpo.has(pose)) { pose.p = pose.p.map(c => c && c[3] > 20 ? c : null); limpo.set(pose, 1); } por(f, pose, x, g + (pose.h - 1 - (pose.pe ?? pose.h - 1)), o); }
// Bicho virado para a esquerda (para a jogadora).
function bicho(f, s, x, g, o = {}) { por(f, s, x, g, { flip: true, ...o }); }
const ferido = { tinta: [255, 255, 255, .55] };

const lista = [];
function tecnica(id, escola, tam, chao, titulo, desc, quadros) {
  const [w, h] = tam === 'g' ? [184, 112] : [116, 74], gy = h - 7;
  const fs_ = quadros.map(q => { const f = cena(w, h, chao); q(f, gy, w); return f; });
  const gap = 4, F = { w: w * 3 + gap * 2, h, p: new Array((w * 3 + gap * 2) * h).fill([20, 17, 16, 255]) };
  fs_.forEach((f, i) => { for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) F.p[y * F.w + i * (w + gap) + x] = f.p[y * w + x]; });
  const arq = path.join(SAIDA, id + '.png'); B.gravar(arq, F); lista.push({ arq, escola, titulo, desc, chao, tam });
}

// ---------- desenhos que só as técnicas usam ----------
function impacto(f, x, y, c = AZ, r = 6) { brilho(f, x, y, r * 1.6, c, .55); anel(f, x, y, r, 1.2, c, .85, .8); for (const [a, b] of [[-1, -1], [1, -1], [1, 1], [-1, 1]]) linha(f, x + a * 2, y + b * 2, x + a * (r + 2), y + b * (r + 2), BRANCO, .8); }
function punhoFantasma(f, x, y, c = AZ, a = .7) { elipse(f, x, y, 3, 2.4, c, a); elipse(f, x - .5, y - .6, 1.6, 1.2, BRANCO, a * .9); }
function espadaVoando(f, x, y, ang, c = AZ) {
  const dx = Math.cos(ang), dy = Math.sin(ang);
  brilho(f, x, y, 9, c, .4);
  linha(f, x - dx * 7, y - dy * 7, x + dx * 6, y + dy * 6, [225, 235, 245], 1, 1);
  linha(f, x - dx * 7 + dy, y - dy * 7 - dx, x + dx * 5 + dy, y + dy * 5 - dx, c, .8, 1);
  linha(f, x - dx * 8 - dy * 2, y - dy * 8 + dx * 2, x - dx * 8 + dy * 2, y - dy * 8 - dx * 2, [226, 151, 29], 1, 1);
  linha(f, x - dx * 11, y - dy * 11, x - dx * 8, y - dy * 8, [120, 70, 30], 1, 1);
}
function espadaCaindo(f, x, ponta, comp = 12, c = AZ, enterrada = false) {
  brilho(f, x, ponta - comp / 2, comp * .7, c, enterrada ? .2 : .4);
  linha(f, x, ponta - comp, x, ponta, [225, 235, 245], 1, 1); linha(f, x + 1, ponta - comp, x + 1, ponta - 2, c, .7, 1);
  linha(f, x - 2, ponta - comp, x + 2, ponta - comp, [226, 151, 29], 1, 1); linha(f, x, ponta - comp - 3, x, ponta - comp - 1, [120, 70, 30], 1, 1);
  if (!enterrada) for (let i = 1; i < 4; i++) mix(f, x, ponta - comp - 3 - i * 3, c, .45);
}
function lamina(f, x, y, ang) { const dx = Math.cos(ang), dy = Math.sin(ang); brilho(f, x, y, 5, METAL, .35); linha(f, x - dx * 4, y - dy * 4, x + dx * 4, y + dy * 4, [150, 160, 175], 1, 2); linha(f, x - dx * 3, y - dy * 3 - 1, x + dx * 4, y + dy * 4 - 1, BRANCO, 1, 1); mix(f, x + dx * 5, y + dy * 5, BRANCO); }
function espinho(f, x, base, alt, c = TERRA) {
  const esc = c.map(v => v * .55);
  for (let k = 0; k < alt; k++) { const lw = Math.max(0, Math.round((alt - k) / alt * 2.5)); for (let a = -lw; a <= lw; a++) mix(f, x + a, base - k, a < 0 ? c : esc); }
  mix(f, x, base - alt, [255, 235, 200]);
}
function raiz(f, x0, y0, x1, y1, alt, c = MADEIRA, sem = 1) {
  const n = 14; let px = x0, py = y0;
  for (let i = 1; i <= n; i++) { const t = i / n, x = x0 + (x1 - x0) * t + Math.sin(t * 9 + sem) * 1.5, y = y0 + (y1 - y0) * t - alt * 4 * t * (1 - t);
    linha(f, px, py, x, y, [70, 46, 24], 1, 2); linha(f, px, py - 1, x, y - 1, [130, 90, 50], 1, 1); px = x; py = y; }
  for (let i = 0; i < 3; i++) { const t = .3 + i * .25; const x = x0 + (x1 - x0) * t, y = y0 + (y1 - y0) * t - alt * 4 * t * (1 - t); elipse(f, x + 2, y - 2, 1.6, 1, c); }
}
function enrolada(f, cx, base, alt) { for (let k = 0; k < 3; k++) { const y = base - 3 - k * alt / 3; linha(f, cx - 9, y + 2, cx + 9, y - 1, [80, 52, 26], 1, 2); linha(f, cx - 9, y + 1, cx + 9, y - 2, [130, 90, 50], .9, 1); } elipse(f, cx - 8, base - alt + 2, 2, 1.2, MADEIRA); elipse(f, cx + 7, base - alt / 2, 2, 1.2, MADEIRA); }
function onda(f, x, base, alt, c = AGUA) {
  for (let k = 0; k < alt; k++) { const lw = 3 + Math.round(Math.sin(k / alt * Math.PI) * 4); for (let a = -lw; a <= 0; a++) mix(f, x + a + k * .3, base - k, c, .55 + .3 * (a === 0)); }
  for (let k = 0; k < 6; k++) mix(f, x + alt * .3 + k * .6, base - alt + Math.abs(k - 3) * .4, BRANCO, .9);
}
function folhaCura(f, x, y) { for (const [dx, dy] of [[-6, -4], [0, -10], [6, -5], [-3, -16], [4, -20]]) { elipse(f, x + dx, y + dy, 1.6, 1, MADEIRA); mix(f, x + dx, y + dy - 2, [200, 255, 190]); } linha(f, x - 2, y - 26, x + 2, y - 26, [140, 255, 140]); linha(f, x, y - 28, x, y - 24, [140, 255, 140]); }
function escurecer(f, k = .45) { for (let i = 0; i < f.p.length; i++) { const c = f.p[i]; f.p[i] = [c[0] * (1 - k) | 0, c[1] * (1 - k) | 0, c[2] * (1 - k * .6) | 0, 255]; } }
function ciclo(f, cx, cy, r, girar = 0) {
  const cores = [MADEIRA, FOGO, TERRA, METAL, AGUA];
  anel(f, cx, cy, r, .6, [255, 255, 255], .3, .5);
  cores.forEach((c, i) => { const a = girar + i * Math.PI * 2 / 5; bola(f, cx + Math.cos(a) * r, cy + Math.sin(a) * r * .5, 2.2, c, BRANCO); });
}
function fenix(f, cx, cy, s = 1) {
  brilho(f, cx, cy, 26 * s, FOGO, .55);
  for (const lado of [-1, 1]) for (let i = 0; i < 6; i++) { const ang = -.4 - i * .2; linha(f, cx, cy, cx + lado * Math.cos(ang) * (10 + i * 3) * s, cy + Math.sin(ang) * (8 + i * 2) * s, i % 2 ? [255, 200, 80] : FOGO, .9, 2); }
  elipse(f, cx, cy, 4 * s, 6 * s, [255, 170, 60]); elipse(f, cx, cy - 7 * s, 2.5 * s, 2.5 * s, [255, 220, 120]);
  for (let i = 0; i < 5; i++) linha(f, cx, cy + 5 * s, cx + (i - 2) * 3 * s, cy + 16 * s, [255, 120, 40], .8, 1);
}

// Bichos usados como alvo.
const louva = SP('31_louva_deus_jade'), rato = SP('42_rato_brasa'), golem = SP('21_golem_jade'), vespa = SP('32_vespa_esmeralda');
const tigre = SP('30_tigre_branco'), lesma = SP('22_lesma_cristal'), sapo = SP('61_sapo_venenoso'), aranha = SP('62_aranha_pantano');
const salam = SP('41_salamandra_lava'), jiang = SP('92_jiangshi'), taotie = SP('50_taotie'), raposa = SP('81_raposa_ilusoria');

// =====================================================================================
// ESCOLA DO CORPO — mãos e pernas, gasta estamina
// =====================================================================================
tecnica('corpo_0', 'Corpo', 'p', 'patio', 'Básico · Soco, soco e chute', 'Clique esquerdo em sequência: 1) soco · 2) segundo soco · 3) chute que empurra o bicho. Não gasta nada.', [
  (f, g) => { J(f, P.SOCO, 40, g); impacto(f, 64, g - 20, AZ, 4); bicho(f, louva, 82, g); },
  (f, g) => { J(f, P.SOCO, 42, g); impacto(f, 66, g - 18, AZ, 5); bicho(f, louva, 82, g, ferido); dano(f, 74, g - 22); },
  (f, g) => { J(f, P.CHUTE, 44, g); impacto(f, 64, g - 6, AZ, 5); bicho(f, louva, 92, g, { ...ferido, inclina: .15 }); velocidade(f, 100, g - 10, 24, 10, 1); },
]);
tecnica('corpo_z', 'Corpo', 'p', 'patio', 'Z · Punho Trovejante', '1) recua o braço e o punho acende · 2) avança 2 células num soco (rastro) · 3) estouro azul no bicho. 180% · 15 estamina · 3 s', [
  (f, g) => { J(f, P.DE_PE, 26, g); brilho(f, 34, g - 18, 7, AZ, .8); bicho(f, louva, 88, g); },
  (f, g) => { for (const [x, a] of [[30, .2], [40, .35]]) J(f, P.SOCO, x, g, { alfa: a, tinta: [110, 185, 255, .6] }); velocidade(f, 40, g - 16, 20, 18); J(f, P.SOCO, 52, g); brilho(f, 76, g - 18, 6, AZ, .8); bicho(f, louva, 88, g); },
  (f, g) => { J(f, P.SOCO, 54, g); impacto(f, 78, g - 18, AZ, 8); zigue(f, 78, g - 18, 96, g - 26, AZC, 2, 4); bicho(f, louva, 92, g, { ...ferido, inclina: .2 }); dano(f, 92, g - 24); },
]);
tecnica('corpo_x', 'Corpo', 'p', 'patio', 'X · Chute Giratório', '1) apoia o pé e gira · 2) a perna esticada faz um círculo e acerta todos em volta · 3) os bichos são empurrados para longe. 150% · 20 estamina · 6 s', [
  (f, g) => { J(f, P.DE_PE, 58, g); bicho(f, rato, 30, g, { flip: false }); bicho(f, rato, 90, g); anel(f, 58, g - 6, 14, .7, AZ, .35); },
  (f, g) => { anel(f, 58, g - 8, 24, 2, AZ, .6); anel(f, 58, g - 8, 20, 1, AZC, .5); J(f, P.CHUTE_ALTO, 58, g); bicho(f, rato, 32, g, { flip: false, ...ferido }); bicho(f, rato, 86, g, ferido); impacto(f, 80, g - 8, AZ, 4); impacto(f, 36, g - 8, AZ, 4); },
  (f, g) => { J(f, P.CHUTE, 58, g, { flip: true }); bicho(f, rato, 14, g, { flip: false, inclina: -.2 }); bicho(f, rato, 104, g, { inclina: .2 }); velocidade(f, 22, g - 8, 10, 10, -1); velocidade(f, 96, g - 8, 10, 10, 1); dano(f, 14, g - 12); dano(f, 104, g - 12); },
]);
tecnica('corpo_c', 'Corpo', 'p', 'patio', 'C · Palma da Montanha', '1) puxa a palma para trás e firma os pés · 2) empurra a palma: uma onda de choque em cone · 3) quem estava no cone fica tonto 1 s. 220% · 25 estamina · 9 s', [
  (f, g) => { J(f, P.BRACO, 30, g); brilho(f, 40, g - 18, 8, [255, 220, 150], .6); bicho(f, vespa, 70, g - 20); bicho(f, louva, 94, g); },
  (f, g) => { cone(f, 52, g - 18, 56, .55, [255, 225, 160], .5); for (const r of [10, 20, 30]) anel(f, 52 + r, g - 18, 5 + r * .25, .8, [255, 240, 200], .6, 2); J(f, P.PALMA, 32, g); bicho(f, vespa, 72, g - 20, ferido); bicho(f, louva, 96, g, ferido); },
  (f, g) => { J(f, P.PALMA, 32, g); bicho(f, vespa, 78, g - 18); bicho(f, louva, 100, g, { inclina: .1 }); estrelas(f, 78, g - 40); estrelas(f, 100, g - 46); },
]);
tecnica('corpo_v', 'Corpo', 'p', 'patio', 'V · Corpo de Ferro', '1) firma a postura e a pele fica de ferro · 2) por 4 s toma metade do dano e não é interrompida · 3) devolve 30% do golpe ao bicho. 30 estamina · 18 s', [
  (f, g) => { brilho(f, 40, g - 16, 18, [255, 210, 120], .45); J(f, P.DE_PE, 40, g); anel(f, 40, g - 2, 10, 1, [255, 210, 120], .7); bicho(f, golem, 86, g); },
  (f, g) => { brilho(f, 40, g - 16, 16, [200, 210, 225], .4); J(f, P.DE_PE, 40, g, { tinta: [190, 200, 220, .5] }); bicho(f, golem, 66, g, { inclina: -.12 }); impacto(f, 48, g - 20, [255, 240, 200], 5); linha(f, 52, g - 32, 60, g - 36, BRANCO); },
  (f, g) => { J(f, P.DE_PE, 40, g, { tinta: [190, 200, 220, .5] }); bicho(f, golem, 74, g, { ...ferido, inclina: .12 }); zigue(f, 46, g - 20, 66, g - 22, [255, 220, 140], 2, 6, 1); dano(f, 70, g - 26); },
]);
tecnica('corpo_b', 'Corpo', 'g', 'caverna', 'B · Cem Punhos do Dragão (ultimate)', '1) aura de dragão azul em volta dela · 2) 2,5 s de socos sem parar (fica parada: risco) · 3) chute final que lança o bicho para cima. ~900% · 60 estamina · 45 s', [
  (f, g) => { brilho(f, 60, g - 20, 34, AZ, .5); for (let i = 0; i < 18; i++) { const a = i / 18 * Math.PI * 2; elipse(f, 60 + Math.cos(a) * 22, g - 22 + Math.sin(a) * 14, 2.4, 1.6, AZC, .7); } elipse(f, 82, g - 34, 4, 3, AZC, .9); mix(f, 84, g - 35, [20, 20, 60]); J(f, P.DE_PE, 60, g); bicho(f, tigre, 140, g); },
  (f, g) => { brilho(f, 100, g - 22, 30, AZ, .35); J(f, P.SOCO, 80, g); for (let i = 0; i < 14; i++) punhoFantasma(f, 106 + (B.hash(i, 3) % 20), g - 12 - (B.hash(i, 7) % 26), i % 2 ? AZ : AZC, .75); bicho(f, tigre, 134, g, { ...ferido }); for (const [x, y] of [[120, g - 30], [128, g - 18], [116, g - 12]]) impacto(f, x, y, AZ, 4); velocidade(f, 74, g - 20, 22, 12); },
  (f, g) => { J(f, P.CHUTE_ALTO, 84, g); impacto(f, 106, g - 22, AZ, 12); anel(f, 106, g - 22, 18, 1.5, AZC, .7, .9); bicho(f, tigre, 140, g, { ...ferido, sobe: 26, inclina: .25 }); velocidade(f, 140, g - 30, 30, 10, 1); dano(f, 136, g - 60); },
]);

// =====================================================================================
// ESCOLA DA ESPADA — canhão de vidro, gasta Qi
// =====================================================================================
const E = P.ESPADA;
tecnica('espada_0', 'Espada', 'p', 'mata', 'Básico · Corte da espada', 'Clique esquerdo: 1) ergue a espada · 2) corte em arco · 3) termina o movimento. A lâmina já brilha azul com o Qi. Não gasta nada.', [
  (f, g) => { J(f, E[1], 44, g); brilho(f, 54, g - 30, 6, AZ, .5); bicho(f, louva, 88, g); },
  (f, g) => { J(f, E[3], 44, g); corte(f, 60, g - 18, 14, -1.2, 1.2, AZC); bicho(f, louva, 86, g, ferido); dano(f, 80, g - 20); },
  (f, g) => { J(f, E[5], 44, g); bicho(f, louva, 90, g, { inclina: .1 }); },
]);
tecnica('espada_z', 'Espada', 'p', 'mata', 'Z · Espada Voadora', '1) a espada sai da mão e flutua · 2) voa seguindo o mouse e corta quem toca · 3) volta para a mão quando o Qi acaba ou ao apertar Z. 80% por acerto · Qi por segundo · 2 s', [
  (f, g) => { J(f, P.DE_PE, 30, g); espadaVoando(f, 34, g - 46, -Math.PI / 2 + .3); bicho(f, vespa, 76, g - 6, { sobe: 14 }); bicho(f, vespa, 96, g - 6, { sobe: 8 }); },
  (f, g) => { J(f, P.LANCAR, 30, g); trajeto(f, 40, g - 40, 80, g - 24, 18, AZC, .7); bicho(f, vespa, 76, g - 6, { sobe: 14, ...ferido }); bicho(f, vespa, 96, g - 6, { sobe: 8 }); espadaVoando(f, 78, g - 26, .3); dano(f, 70, g - 34); },
  (f, g) => { J(f, P.LANCAR, 30, g); trajeto(f, 80, g - 24, 98, g - 30, 6, AZC, .7); bicho(f, vespa, 96, g - 6, { sobe: 8, ...ferido }); espadaVoando(f, 98, g - 20, 2.6); dano(f, 92, g - 30); },
]);
tecnica('espada_x', 'Espada', 'p', 'mata', 'X · Corte Lua Crescente', '1) recua a espada · 2) o corte solta uma meia-lua de Qi que voa 6 células · 3) a meia-lua atravessa e corta todos na linha. 200% · 12 Qi · 4 s', [
  (f, g) => { J(f, E[1], 28, g); brilho(f, 38, g - 30, 8, AZ, .6); bicho(f, louva, 74, g); bicho(f, louva, 100, g); },
  (f, g) => { J(f, E[3], 28, g); corte(f, 46, g - 18, 14, -1.3, 1.3, AZ); corte(f, 50, g - 18, 13, -1.2, 1.2, AZC); bicho(f, louva, 74, g); bicho(f, louva, 100, g); },
  (f, g) => { J(f, E[5], 28, g); corte(f, 88, g - 18, 14, -1.3, 1.3, AZ); corte(f, 92, g - 18, 13, -1.2, 1.2, AZC); trajeto(f, 50, g - 18, 86, g - 18, 0, AZC, .5); bicho(f, louva, 74, g, ferido); bicho(f, louva, 100, g, ferido); dano(f, 72, g - 24); dano(f, 98, g - 24); },
]);
tecnica('espada_c', 'Espada', 'p', 'mata', 'C · Passo Relâmpago', '1) some num risco de luz · 2) reaparece 4 células à frente, cortando quem estava no caminho (invencível no trajeto) · 3) os cortes aparecem depois. 250% · 15 Qi · 7 s', [
  (f, g) => { J(f, E[1], 20, g); zigue(f, 22, g - 40, 26, g - 4, AZC, 2, 5); bicho(f, raposa, 56, g); },
  (f, g) => { bicho(f, raposa, 56, g); for (const [x, a] of [[26, .15], [40, .25], [56, .35], [70, .45]]) J(f, P.DE_PE, x, g, { alfa: a, tinta: [110, 185, 255, .8] }); linha(f, 22, g - 16, 84, g - 16, AZC, .9, 1); linha(f, 22, g - 15, 84, g - 15, AZ, .6, 2); J(f, E[3], 86, g); },
  (f, g) => { J(f, E[5], 88, g); bicho(f, raposa, 56, g, ferido); linha(f, 46, g - 24, 66, g - 4, AZC, 1, 1); linha(f, 66, g - 24, 46, g - 4, AZC, 1, 1); dano(f, 56, g - 30); },
]);
tecnica('espada_v', 'Espada', 'p', 'mata', 'V · Chuva de Espadas', '1) ergue a espada e marca o chão (círculo azul) · 2) 12 espadas de Qi caem do céu na marca · 3) ficam cravadas um instante e somem. 600% no total · 30 Qi · 14 s', [
  (f, g) => { J(f, E[1], 26, g); marca(f, 78, g - 3, 20, 7, AZ); brilho(f, 34, g - 34, 6, AZ, .7); bicho(f, rato, 70, g); bicho(f, rato, 88, g); },
  (f, g) => { J(f, E[1], 26, g); marca(f, 78, g - 3, 20, 7, AZ); for (let i = 0; i < 7; i++) espadaCaindo(f, 62 + i * 5 + (i % 2) * 2, g - 12 - (B.hash(i, 9) % 22), 11); bicho(f, rato, 70, g); bicho(f, rato, 88, g); },
  (f, g) => { J(f, P.DE_PE, 26, g); for (let i = 0; i < 7; i++) espadaCaindo(f, 62 + i * 5 + (i % 2) * 2, g - 1 - (i % 3), 11, AZ, true); bicho(f, rato, 70, g, ferido); bicho(f, rato, 88, g, ferido); dano(f, 70, g - 14); dano(f, 88, g - 14); },
]);
tecnica('espada_b', 'Espada', 'g', 'caverna', 'B · Espada que Corta o Céu (ultimate)', '1) carrega 1,2 s parada e vulnerável (a tela escurece) · 2) uma faixa de luz marca a linha do corte · 3) corte gigante de 10 células que atravessa tudo. 1500% · 50 Qi · 60 s', [
  (f, g) => { escurecer(f, .4); brilho(f, 40, g - 40, 30, AZ, .6); J(f, E[1], 40, g); for (let i = 0; i < 8; i++) { const a = i / 8 * Math.PI * 2; linha(f, 48 + Math.cos(a) * 26, g - 50 + Math.sin(a) * 18, 48 + Math.cos(a) * 12, g - 50 + Math.sin(a) * 8, AZC, .6); } bicho(f, taotie, 140, g); },
  (f, g) => { escurecer(f, .45); J(f, E[2], 40, g); faixa(f, 56, g - 20, 182, g - 20, 14, AZ); brilho(f, 46, g - 26, 14, AZC, .7); bicho(f, taotie, 140, g); },
  (f, g) => { escurecer(f, .3); J(f, E[4], 40, g); linha(f, 54, g - 20, 184, g - 20, AZ, .5, 7); linha(f, 54, g - 20, 184, g - 20, AZC, .9, 3); linha(f, 54, g - 20, 184, g - 20, BRANCO, 1, 1); for (let i = 0; i < 6; i++) zigue(f, 70 + i * 18, g - 20, 74 + i * 18, g - 4, AZC, 2, i); bicho(f, taotie, 140, g, ferido); dano(f, 140, g - 30); },
]);

// =====================================================================================
// ESCOLA DOS 5 ELEMENTOS — cajado, gasta Qi; Z→X→C→V→B segue o ciclo (Terra→Metal→Água→Madeira→Fogo)
// =====================================================================================
tecnica('elem_0', 'Elementos', 'p', 'templo', 'Básico · Tirinho do cajado', 'Clique esquerdo: 1) aponta o cajado · 2) dispara uma bolinha de energia (alcance 7) · 3) a cor muda com o último elemento usado. 60% · sem custo · 0,35 s', [
  (f, g) => { J(f, P.cajadoEmPe(AZ), 28, g); bicho(f, sapo, 92, g); },
  (f, g) => { J(f, P.cajadoApontando(FOGO), 28, g); bola(f, 74, g - 18, 2, FOGO, [255, 230, 160]); linha(f, 60, g - 18, 70, g - 18, FOGO, .5); bicho(f, sapo, 92, g); },
  (f, g) => { J(f, P.cajadoApontando(AGUA), 28, g); bola(f, 64, g - 18, 2, AGUA, [220, 240, 255]); impacto(f, 86, g - 10, FOGO, 5); bicho(f, sapo, 92, g, ferido); },
]);
tecnica('elem_z', 'Elementos', 'p', 'templo', 'Z · Terra: Espinhos da Terra', '1) bate o cajado e a joia fica marrom · 2) uma fila de espinhos brota do chão até o mouse · 3) quem foi atingido fica lento. 160% · 8 Qi · 4 s', [
  (f, g) => { J(f, P.cajadoEmPe(TERRA), 28, g); anel(f, 38, g - 2, 8, 1, TERRA, .7); bicho(f, aranha, 90, g); },
  (f, g) => { J(f, P.cajadoApontando(TERRA), 28, g); bicho(f, aranha, 90, g, ferido); for (let i = 0; i < 6; i++) pedra(f, 52 + i * 8 + 3, g - 2, 1.4, [150, 120, 90]); for (let i = 0; i < 6; i++) espinho(f, 52 + i * 8, g - 1, 7 + i * 2.4); dano(f, 90, g - 26); },
  (f, g) => { J(f, P.cajadoEmPe(TERRA), 28, g); for (let i = 0; i < 6; i++) espinho(f, 52 + i * 8, g - 1, 3); bicho(f, aranha, 90, g, { tinta: [190, 140, 80, .4] }); estrelas(f, 90, g - 26); },
]);
tecnica('elem_x', 'Elementos', 'p', 'templo', 'X · Metal: Lâminas de Metal', '1) 5 lâminas de metal se formam na ponta do cajado · 2) saem em leque · 3) cada lâmina acerta um alvo. 5×60% · 10 Qi · 5 s', [
  (f, g) => { J(f, P.cajadoApontando(METAL), 26, g); for (let i = 0; i < 5; i++) lamina(f, 66 + Math.cos(i * 1.26) * 6, g - 18 + Math.sin(i * 1.26) * 6, i * 1.26); bicho(f, vespa, 84, g - 6, { sobe: 14 }); bicho(f, vespa, 96, g - 6, { sobe: 2 }); },
  (f, g) => { J(f, P.cajadoApontando(METAL), 26, g); for (let i = -2; i <= 2; i++) { lamina(f, 76 - Math.abs(i) * 3, g - 18 + i * 8, i * .35); linha(f, 62, g - 18 + i * 2, 70 - Math.abs(i) * 3, g - 18 + i * 7, METAL, .35); } bicho(f, vespa, 92, g - 6, { sobe: 14 }); bicho(f, vespa, 100, g - 6, { sobe: 2 }); },
  (f, g) => { J(f, P.cajadoEmPe(METAL), 26, g); for (const y of [g - 44, g - 2]) lamina(f, 110, y, 0); bicho(f, vespa, 92, g - 6, { sobe: 14, ...ferido }); bicho(f, vespa, 100, g - 6, { sobe: 2, ...ferido }); dano(f, 92, g - 30); dano(f, 100, g - 16); },
]);
tecnica('elem_c', 'Elementos', 'p', 'templo', 'C · Água: Onda', '1) a água se junta na joia · 2) uma onda em cone empurra os bichos · 3) eles ficam lentos 2 s (e a queimadura dela apaga). 140% · 12 Qi · 7 s', [
  (f, g) => { J(f, P.cajadoApontando(AGUA), 26, g); bolhas(f, 66, g - 16, AGUA); brilho(f, 66, g - 18, 7, AGUA, .6); bicho(f, salam, 96, g - 14); bicho(f, salam, 86, g); },
  (f, g) => { J(f, P.cajadoApontando(AGUA), 26, g); bicho(f, salam, 98, g - 14, ferido); bicho(f, salam, 90, g, ferido); cone(f, 62, g - 14, 46, .45, AGUA, .45); onda(f, 84, g + 1, 24); onda(f, 100, g - 13, 16); },
  (f, g) => { J(f, P.cajadoEmPe(AGUA), 26, g); poca(f, 96, g - 2, 18, 3, AGUA); bicho(f, salam, 104, g - 14, { tinta: [90, 170, 255, .35] }); bicho(f, salam, 98, g, { tinta: [90, 170, 255, .35] }); bolhas(f, 100, g - 12, AGUA); },
]);
tecnica('elem_v', 'Elementos', 'p', 'templo', 'V · Madeira: Raízes', '1) finca o cajado e raízes correm pelo chão · 2) as raízes prendem os bichos 2,5 s (chefes só ficam lentos) · 3) folhas curam um pouco a vida dela. 50%/s · 18 Qi · 12 s', [
  (f, g) => { J(f, P.cajadoEmPe(MADEIRA), 26, g); raiz(f, 32, g - 1, 70, g - 1, 2, MADEIRA, 1); raiz(f, 32, g - 1, 64, g - 3, 1, MADEIRA, 2); bicho(f, jiang, 82, g); bicho(f, jiang, 102, g); },
  (f, g) => { J(f, P.cajadoEmPe(MADEIRA), 26, g); raiz(f, 32, g - 1, 82, g - 2, 3, MADEIRA, 1); raiz(f, 32, g - 1, 102, g - 2, 4, MADEIRA, 3); bicho(f, jiang, 82, g); bicho(f, jiang, 102, g); enrolada(f, 82, g, 24); enrolada(f, 102, g, 24); },
  (f, g) => { J(f, P.cajadoEmPe(MADEIRA), 26, g); folhaCura(f, 26, g - 14); bicho(f, jiang, 82, g, ferido); bicho(f, jiang, 102, g, ferido); enrolada(f, 82, g, 24); enrolada(f, 102, g, 24); },
]);
tecnica('elem_b', 'Elementos', 'g', 'caverna', 'B · Fogo: Fênix do Grande Ciclo (ultimate)', '1) ergue o cajado; se usou Z, X, C e V em ordem, os 5 elementos giram em volta dela · 2) a fênix de fogo desce sobre a marca · 3) explosão de fogo com os 5 elementos. 900% (×1,6 com o ciclo) + queimadura · 40 Qi · 40 s', [
  (f, g) => { J(f, P.cajadoEmPe(FOGO), 40, g); ciclo(f, 40, g - 22, 22, .3); marca(f, 140, g - 3, 26, 9, FOGO); bicho(f, taotie, 140, g); },
  (f, g) => { J(f, P.cajadoApontando(FOGO), 40, g); ciclo(f, 40, g - 22, 22, 1.5); marca(f, 140, g - 3, 26, 9, FOGO); bicho(f, taotie, 140, g); trajeto(f, 60, g - 90, 132, g - 62, 0, [255, 200, 120], .6); fenix(f, 136, g - 62, 1.6); },
  (f, g) => { J(f, P.cajadoEmPe(FOGO), 40, g); bicho(f, taotie, 140, g, ferido); brilho(f, 140, g - 20, 44, FOGO, .5); anel(f, 140, g - 4, 38, 2.5, FOGO, .85); for (const [c, r] of [[MADEIRA, 14], [TERRA, 21], [METAL, 27], [AGUA, 33]]) anel(f, 140, g - 4, r, 1, c, .8); chamas(f, 140, g - 2, 9, 7); dano(f, 140, g - 60); },
]);

fs.writeFileSync(path.join(SAIDA, 'lista.json'), JSON.stringify(lista, null, 1));
console.log(lista.length, 'técnicas');

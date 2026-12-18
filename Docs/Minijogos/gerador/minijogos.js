// Arte dos minijogos (pesca e alquimia) e dos peixes. Rodar na raiz do projeto:
//   node Docs/Minijogos/gerador/minijogos.js            → só as folhas de prévia em Docs/Minijogos/previas
//   node Docs/Minijogos/gerador/minijogos.js --assets   → grava também as peças em Assets/Resources/Minijogos
//                                                         e os ícones dos peixes em Assets/Sprites/Peixes
// Animações saem em tiras horizontais (o ArteMinijogo.Quadros corta no jogo). Importação: Editor/ImportarMenuNovo.cs.
const fs = require('fs'), path = require('path');
const P = require('./pesca.js'), A = require('./alquimia.js'), K = require('./rompimento.js'), X = require('./peixes.js'), M = P.M, { tela } = M, B = X.B, RAIZ = X.RAIZ;
fs.mkdirSync(M.PECAS, { recursive: true });
const ler = n => B.lerPNG(path.join(M.PECAS, path.basename(n.arq)));
const tira = quadros => { const T = tela(quadros[0].w * quadros.length, quadros[0].h); quadros.forEach((q, i) => q.p.forEach((c, k) => { if (c) T.p[Math.floor(k / q.w) * T.w + i * q.w + k % q.w] = c; })); return T; };
const grade = (quadros, col) => { const a = quadros[0], T = tela(a.w * col, a.h * Math.ceil(quadros.length / col)); quadros.forEach((q, i) => q.p.forEach((c, k) => { if (c) T.p[((Math.floor(i / col)) * a.h + Math.floor(k / a.w)) * T.w + (i % col) * a.w + k % a.w] = c; })); return T; };   // linhas e colunas
const N = (n, f) => Array.from({ length: n }, (_, i) => f(i));

const PECAS = {
  // pesca
  Pesca_Painel: () => ler(M.painel(284, 222)), Pesca_Placa: () => ler(M.placaTitulo(124, 24, false)), Pesca_Botao: () => null,
  Pesca_Fundo_Dia: () => P.fundoTanque(P.DIA), Pesca_Fundo_Noite: () => P.fundoTanque(P.NOITE), Pesca_Raios_Dia: () => P.raios(P.DIA), Pesca_Raios_Noite: () => P.raios(P.NOITE),
  Pesca_Superficie_Dia: () => tira(N(4, q => P.superficie(P.DIA, q))), Pesca_Superficie_Noite: () => tira(N(4, q => P.superficie(P.NOITE, q))),
  Pesca_Lotus: P.lotus, Pesca_Alga_A: () => tira(N(4, q => P.alga(q, 0))), Pesca_Alga_B: () => tira(N(4, q => P.alga(q, 1))),
  Pesca_Moldura: () => P.moldura(P.LT, P.AT), Pesca_Rede_Fundo: () => P.rede(false), Pesca_Rede_Frente: () => P.rede(true), Pesca_Rede_Brilho: P.redeBrilho, Pesca_Cabo: P.cabo,
  Pesca_Medidor: () => P.medidor(184), Pesca_Cheio: () => P.medidorCheio(174, false), Pesca_Cheio_Baixo: () => P.medidorCheio(174, true),
  Pesca_Bolha_1: () => P.bolha(1), Pesca_Bolha_2: () => P.bolha(2), Pesca_Bolha_3: () => P.bolha(3), Pesca_Gota: P.gota, Pesca_Silhueta: P.silhueta, Pesca_Mouse: P.mouse,
  Pesca_Retrato: () => { const T = tela(98, 58), F = P.fundoTanque(P.DIA), m = P.moldura(90, 50); for (let y = 0; y < 50; y++) for (let x = 0; x < 90; x++) T.set(4 + x, 4 + y, F.get(x + 16, y + 34)); m.p.forEach((c, k) => { if (c) T.p[k] = c; }); return T; },
  Raios_Ouro: () => tira(N(2, q => P.brilhoRaios(q))), Raios_Jade: () => tira(N(2, q => P.brilhoRaios(q, M.JADE_C, M.JADE))), Tecla_Larga: () => ler(M.tecla(36)),
  // alquimia
  Alq_Painel: () => ler(M.painel(448, 250)), Alq_Placa: () => ler(M.placaTitulo(220, 24, false)), Alq_Sala: A.sala, Alq_Luz: A.luzFogo, Alq_Moldura: () => P.moldura(A.LS, A.AS),
  Alq_Caldeirao: () => A.caldeirao('corpo'), Alq_Borda: () => A.caldeirao('frente'), Alq_Brasa: A.brasaBojo, Alq_Liquido: () => tira(N(4, A.liquido)), Alq_Fornalha: A.fornalha,
  Alq_Fogo_0: () => tira(N(4, q => A.fogo(0, q))), Alq_Fogo_1: () => tira(N(4, q => A.fogo(1, q))), Alq_Fogo_2: () => tira(N(4, q => A.fogo(2, q))),
  Alq_Termometro: A.termometro, Alq_Faixa: () => A.faixaCerta(29), Alq_Marcador: () => A.marcador(false), Alq_Marcador_Quente: () => A.marcador(true),
  Alq_Mesa: A.mesinha, Alq_Incenso: A.portaIncenso, Alq_Vareta: A.vareta, Alq_Brasa_Incenso: A.brasaIncenso,
  Alq_Passo_Espera: () => A.passo('espera'), Alq_Passo_Atual: () => A.passo('atual'), Alq_Passo_Feito: () => A.passo('feito'), Alq_Passo_Erro: () => A.passo('erro'),
  Alq_Bandeja: () => A.bandeja(false), Alq_Bandeja_Foco: () => A.bandeja(true), Alq_Pureza: () => A.barraPureza(212, false), Alq_Pureza_Cheia: () => A.barraPureza(212, true),
  Alq_Vapor_2: () => A.fumaca(2), Alq_Vapor_3: () => A.fumaca(3), Alq_Vapor_5: () => A.fumaca(5), Alq_Fumaca_4: () => A.fumaca(4, 'escura'), Alq_Fumaca_7: () => A.fumaca(7, 'escura'),
  Alq_Explosao: () => tira(N(6, A.explosao)), Faisca: A.faisca, Estrela: A.estrela,
  // rompimento e circulação do Qi
  Romp_Fundo: K.fundo, Romp_Aura: K.aura, Romp_Portao: () => grade(N(48, K.portao), 8), Romp_Rachaduras: () => tira(N(5, i => K.rachadura(i + 1))), Romp_Corpo: K.corpo, Romp_Corpo_Luz: K.corpoLuz,
  Romp_Meridianos: K.meridianos, Romp_Dantian: () => tira(N(3, K.dantian)), Romp_No: K.no, Romp_Lotus_Tras: () => K.lotus(false), Romp_Lotus_Frente: () => K.lotus(true),
  Romp_Petala: () => K.petala(true), Romp_Petala_Caida: () => K.petala(false), Romp_Barra: () => K.barra(200, false), Romp_Barra_Cheia: () => K.barra(200, true), Romp_Coluna: K.coluna,
  Romp_Caco_0: () => K.caco(0), Romp_Caco_1: () => K.caco(1), Romp_Caco_2: () => K.caco(2),
};
delete PECAS.Pesca_Botao;
for (const n of Object.keys(X.ESPECIES)) PECAS['Peixe_' + n] = () => tira(N(4, q => X.peixeGrande(n, q)));

// O .meta vai junto (molde: uma peça do menu novo): em PNG novo o Unity liga sozinho o modo 'Multiple', que recorta a
// margem transparente e tira as peças do lugar. Se já existe, só troca o conteúdo e mantém o código (guid).
function meta(arq) {
  const molde = fs.readFileSync(path.join(RAIZ, 'Assets/Resources/MenuNovo/Seta.png.meta'), 'utf8');
  const antigo = fs.existsSync(arq) ? fs.readFileSync(arq, 'utf8') : '', guid = (antigo.match(/^guid: (\w+)/m) || [])[1] || require('crypto').randomBytes(16).toString('hex');
  if (/spriteMode: 1\b/.test(antigo)) return;
  fs.writeFileSync(arq, molde.replace(/^guid: \w+/m, 'guid: ' + guid));
}
const feitas = {}; for (const [n, f] of Object.entries(PECAS)) feitas[n] = f();
if (process.argv.includes('--assets')) {
  const D = path.join(RAIZ, 'Assets/Resources/Minijogos'); fs.mkdirSync(D, { recursive: true });
  for (const [n, T] of Object.entries(feitas)) { B.gravar(path.join(D, n + '.png'), T); meta(path.join(D, n + '.png.meta')); }
  for (const n of Object.keys(X.ESPECIES)) B.gravar(path.join(RAIZ, 'Assets/Sprites/Peixes', n + '.png'), X.icone(n));
  console.log(Object.keys(feitas).length, 'peças e', Object.keys(X.ESPECIES).length, 'ícones gravados');
}
// ---------- folhas de prévia ----------
const PREV = path.join(RAIZ, 'Docs/Minijogos/previas'); fs.mkdirSync(PREV, { recursive: true });
const por = (F, S, x, y) => S.p.forEach((c, k) => { if (c) F.set(x + k % S.w, y + Math.floor(k / S.w), c, c[3]); });
const ampliar = (F, K) => { const G = tela(F.w * K, F.h * K); for (let y = 0; y < G.h; y++) for (let x = 0; x < G.w; x++) G.p[y * G.w + x] = F.p[Math.floor(y / K) * F.w + Math.floor(x / K)]; return G; };
{ // peixes: ícone da mochila (×2) + os 4 quadros do nado
  const nomes = Object.keys(X.ESPECIES), F = tela(2 * 250 + 4, 4 * 38 + 4); F.ret(0, 0, F.w - 1, F.h - 1, [40, 84, 112]);
  nomes.forEach((n, i) => { const ox = 4 + (i % 2) * 250, oy = 4 + Math.floor(i / 2) * 38, I = X.icone(n); F.ret(ox, oy, ox + 35, oy + 33, [92, 62, 46]); por(F, ampliar(I, 2), ox + 2, oy + 1); por(F, feitas['Peixe_' + n], ox + 46, oy + 1); });
  B.gravar(path.join(PREV, 'peixes.png'), ampliar(F, 4));
}

// Modelo do personagem masculino (só o modelo parado, nas 4 vistas; sem animações).
// Como ele é feito: cada vista é desenhada aqui mesmo, pixel a pixel, nos moldes abaixo
// (uma letra = um pixel, cores na tabela COR). Ele tem o mesmo tamanho e a mesma pose da
// jogadora (16x32 px em célula 20x36, cabeça começando na linha 2, pés na linha 33), para
// as animações dela servirem de guia depois, mas o desenho é outro:
//   - cabelo prateado, franja em pontas, mechas na frente das orelhas e rabo de cavalo
//     alto e comprido, preso com fita vermelha;
//   - olhos verdes;
//   - manto vermelho fechado com gola branca, friso, faixa, punhos e barra dourados;
//   - calça escura e botas marrons.
// Saídas:
//   Docs/Personagem/modelo/MCM Modelo.png      folha 80x36: frente, direita, costas, esquerda
//   Assets/Sprites/MCMasc/MCM Modelo.png       a mesma folha, já recortada para o Unity
//   Prints/previa_personagem_masculino.png     prévia ampliada (a jogadora em cima, ele embaixo)
// Rodar: node Docs/Personagem/gerador/masculino.js
const fs = require('fs'), path = require('path');
const B = require('../../Escolas/gerador/base.js');
const RAIZ = path.join(__dirname, '..', '..', '..');
const FEM = path.join(RAIZ, 'Assets', 'Sprites', 'MCFem');

const COR = {
  'H': [234, 238, 246], 'h': [178, 188, 212], 's': [128, 136, 172], 'o': [62, 66, 102],   // cabelo: luz, meio, sombra, contorno
  'R': [222, 64, 54], 'r': [146, 30, 42],                                                 // fita do rabo de cavalo
  '7': [254, 235, 216], 'g': [239, 199, 174], 'k': [217, 158, 134], 'a': [193, 118, 87], '4': [63, 26, 11],   // pele (a mesma dela)
  'n': [120, 112, 136], 'e': [30, 84, 70], 'E': [70, 170, 120],                           // sobrancelha e olhos verdes
  'W': [216, 74, 62], 'V': [178, 40, 44], 'v': [124, 24, 38], 'u': [70, 14, 30],          // manto: luz, meio, sombra, contorno
  'Y': [242, 198, 82], 'y': [186, 130, 38],                                               // dourado
  'c': [242, 238, 230],                                                                   // gola branca
  'P': [56, 48, 70], '0': [14, 7, 27],                                                    // calça e contorno dela
  'L': [156, 100, 54], 'B': [104, 57, 24], 'b': [63, 26, 11],                             // botas
};

// Uma linha por linha da célula (36), 20 letras cada; '.' = vazio.
const FRENTE = [
  '....................',
  '........oooo........',
  '.......oHHhso.......',
  '.....oooRRrrooo.....',
  '....oHHHHHHhhhso....',
  '...oHHHHHHsHHhhho...',
  '..oHHHHsHHsHHsHhho..',
  '..oHHHsHHHsHHHshho..',
  '..ohHsHHHsHsHHHsho..',
  '..ohHHsHHogoHHshso..',
  '..ohHsHog77goHshso..',
  '..ohHoog7777goohso..',
  '..oHogn7777777noso..',
  '..ohonge7777egnoho..',
  '..ohog7E7gg7E7goho..',
  '..oso.g777777g.oso..',
  '..oho.uVcggcVu.oho..',
  '..osouVVcggcVVuoso..',
  '...o.uVWYccYVVu.o...',
  '.....uVWVYYVVvu.....',
  '....uWVuVYVVuVvu....',
  '....uWVuVYVVuVvu....',
  '...uWVVuVYVVuVVvu...',
  '...uVVVuyYYyuVVvu...',
  '...yYyVuVYVVuVyYy...',
  '...a7guuVYVVuug7a...',
  '...a77vVVYVVVv77a...',
  '...aauvVVYVVVvuaa...',
  '.....uyyyYyyyyu.....',
  '.....0PPP00PPP0.....',
  '.....0PPP00PPP0.....',
  '......bBBbbBBb......',
  '.....bLBBbbBBLb.....',
  '.....bBBBbbBBBb.....',
  '....................',
  '....................'];
const DIREITA = [
  '....................',
  '..ooo...............',
  '.oHHho..............',
  'oHHhsRrooooooo......',
  'oHhsoRrHHHHHHhso....',
  'oHhsoHHHHsHHHHHho...',
  'oHhsoHHHsHHHHsHHHo..',
  'oHhsoHHsHHHHsHHsHo..',
  'oHhsoHsHHHsHHsHhso..',
  'oHhsoHsHHsHHsHsoo...',
  'oHhsoHhHooHhsoo7....',
  'oHhsohookkohog77....',
  'oHhsosokaakhgnn77...',
  'oHhsoookakksn7eg7...',
  'oHhsoooakakh77E77...',
  'oHhso.444kks7777....',
  'oHhso..uuVVcgu......',
  'oHhso...uVVVcYu.....',
  'oHhso...uVvVVYu.....',
  'oHhso...uVWuVYu.....',
  'oHhso...uVWuVYu.....',
  '.oHhso..uVWuVYu.....',
  '.oHhso..uVWuVYu.....',
  '..oHso..uVWuyYu.....',
  '..oHso..yYYyuVu.....',
  '...oso..ua77aVu.....',
  '....o...uaggaVu.....',
  '........uaaaaVu.....',
  '........uyyyyYu.....',
  '........0PPPPP0.....',
  '........0PPPP0......',
  '........bBBbbbb.....',
  '........bBBLBBb.....',
  '........bbbbbbb.....',
  '....................',
  '....................'];
const COSTAS = [
  '....................',
  '........oooo........',
  '........oRRo........',
  '.....oooRrrRooo.....',
  '....oHHoHHhsoHso....',
  '...oHHHoHHhsoHhso...',
  '..oHHHHoHHhsoHHhso..',
  '..oHHsHoHHhsoHshso..',
  '..oHsHHoHHhsoHHhso..',
  '..oHHsHoHHhsosHhso..',
  '..ohHHsoHHhsoHshso..',
  '..oHsHhoHHhsosHhso..',
  '..oohHhoHHhsohhsoo..',
  '...oooooHHhsooooo...',
  '...oaoooHHhsoooao...',
  '....o.ooHHhsoo.o....',
  '......uoHHhsou......',
  '.....uVoHHhsoVu.....',
  '.....uVoHHhsoVu.....',
  '....uVVoHHhsoVVu....',
  '....uWVoHHhsoVvu....',
  '....uWVVoHhsoVvu....',
  '...uWVuVoHhsouVvu...',
  '...uWVuyoHsoyuVvu...',
  '...yYyuVVooVVuyYy...',
  '...agguVVVVVVugga...',
  '...aguvVVVVVVvuga...',
  '...aauvVVVVVVvuaa...',
  '.....uyyyyyyyyu.....',
  '.....0PPP00PPP0.....',
  '.....0PPP00PPP0.....',
  '......bBBbbBBb......',
  '......bBBbbBBb......',
  '......bbbbbbbb......',
  '....................',
  '....................'];

function desenhar(linhas, nome) {
  if (linhas.length !== 36) throw new Error(`${nome}: ${linhas.length} linhas (precisa de 36)`);
  const c = { w: 20, h: 36, p: new Array(720).fill(null) };
  linhas.forEach((s, y) => { if (s.length !== 20) throw new Error(`${nome} linha ${y}: ${s.length} letras (precisa de 20)`);
    [...s].forEach((ch, x) => { if (ch === '.') return; if (!COR[ch]) throw new Error(`${nome} linha ${y}: letra '${ch}' sem cor`); c.p[y * 20 + x] = [...COR[ch], 255]; }); });
  return c;
}
const celula = (arq, i) => { const im = B.lerPNG(path.join(FEM, arq)), c = { w: 20, h: im.h, p: new Array(20 * im.h) }; for (let y = 0; y < im.h; y++) for (let x = 0; x < 20; x++) c.p[y * 20 + x] = im.p[y * im.w + i * 20 + x] || null; return c; };
const espelhar = c => { const r = { w: c.w, h: c.h, p: new Array(c.w * c.h) }; for (let y = 0; y < c.h; y++) for (let x = 0; x < c.w; x++) r.p[y * c.w + x] = c.p[y * c.w + c.w - 1 - x]; return r; };

// Os moldes também servem ao gerador das animações (animacoes.js); o resto só roda direto.
module.exports = { COR, FRENTE, DIREITA, COSTAS, espelhar };
if (require.main !== module) return;

// Ele (frente, direita, costas, esquerda) e os mesmos quadros parados dela, para comparar.
const direita = desenhar(DIREITA, 'DIREITA');
const ele = [desenhar(FRENTE, 'FRENTE'), direita, desenhar(COSTAS, 'COSTAS'), espelhar(direita)];
const elaDireita = celula('Walking/MCF walking Right.png', 2);
const ela = [celula('Idle/Animation MCF Idle.png', 0), elaDireita, celula('Walking/MCF walking Up.png', 2), espelhar(elaDireita)];

// Folha do modelo em tamanho real.
const folha = { w: 80, h: 36, p: new Array(80 * 36).fill(null) };
ele.forEach((c, i) => { for (let y = 0; y < 36; y++) for (let x = 0; x < 20; x++) folha.p[y * 80 + i * 20 + x] = c.p[y * 20 + x]; });
const pastaModelo = path.join(RAIZ, 'Docs', 'Personagem', 'modelo'); fs.mkdirSync(pastaModelo, { recursive: true });
B.gravar(path.join(pastaModelo, 'MCM Modelo.png'), folha);

// Modelo aprovado (12/11): a mesma folha vai para o jogo, recortada em 4 sprites de 20x36
// (MCM Modelo_0..3 = frente, direita, costas, esquerda). O .meta copia o da folha de andar
// dela (PPU 16, Point, sem compressão, pivô no meio) e só é criado na primeira vez.
const pastaJogo = path.join(RAIZ, 'Assets', 'Sprites', 'MCMasc'); fs.mkdirSync(pastaJogo, { recursive: true });
B.gravar(path.join(pastaJogo, 'MCM Modelo.png'), folha);
const metaJogo = path.join(pastaJogo, 'MCM Modelo.png.meta');
if (!fs.existsSync(metaJogo)) {
  const meta = fs.readFileSync(path.join(FEM, 'Walking', 'MCF walking Down.png.meta'), 'utf8');
  fs.writeFileSync(metaJogo, meta.replace(/^guid: .*$/m, 'guid: ' + require('crypto').randomBytes(16).toString('hex')).replace(/MCF walking Down/g, 'MCM Modelo'));
}

// Prévia ampliada: ela na linha de cima, ele na de baixo, sobre grama.
const K = 10, M = 16, W = 4 * 20 * K + 5 * M, H = 2 * 36 * K + 3 * M;
const P = { w: W, h: H, p: new Array(W * H) };
for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) P.p[y * W + x] = [(B.hash(x / K | 0, y / K | 0) % 9 === 0) ? 96 : 88, 118, 84, 255];
[ela, ele].forEach((linha, j) => linha.forEach((c, i) => { const ox = M + i * (20 * K + M), oy = M + j * (36 * K + M);
  for (let y = 0; y < 36; y++) for (let x = 0; x < 20; x++) { const p = c.p[y * 20 + x]; if (!p) continue;
    for (let a = 0; a < K; a++) for (let b = 0; b < K; b++) P.p[(oy + y * K + b) * W + ox + x * K + a] = [p[0], p[1], p[2], 255]; } }));
B.gravar(path.join(RAIZ, 'Prints', 'previa_personagem_masculino.png'), P);
console.log('ok: Docs/Personagem/modelo/MCM Modelo.png e Prints/previa_personagem_masculino.png');

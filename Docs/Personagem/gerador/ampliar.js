// Amplia quadros de uma folha de animação do personagem para conferir pixel a pixel.
// Uso:  node Docs/Personagem/gerador/ampliar.js "<folha.png>" <quadros> [saida.png] [largura da célula]
//   <quadros> = números separados por vírgula, contando do 0 (ex.: 0,1,2,3)
// Exemplos:
//   node Docs/Personagem/gerador/ampliar.js "Docs/Personagem/animacoes/MCM running Right.png" 0,1,2,3
//   node Docs/Personagem/gerador/ampliar.js "Assets/Sprites/MCFem/Walking/MCF walking Right.png" 0,1 Prints/zoom_ela.png 20
// Sem [saida], grava em Prints/zoom_personagem.png. A largura da célula é 32 (as folhas dele); as dela são 20.
// A linha clara desenhada embaixo é o chão (onde a sola fica quando ele está parado).
const path = require('path');
const B = require('../../Escolas/gerador/base.js');
const RAIZ = path.join(__dirname, '..', '..', '..');
const [, , folha, lista = '0', saida = path.join(RAIZ, 'Prints', 'zoom_personagem.png'), celula = '32'] = process.argv;
if (!folha) { console.log('uso: node ampliar.js "<folha.png>" <quadros> [saida.png] [largura da célula]'); process.exit(1); }
const im = B.lerPNG(folha), quadros = lista.split(',').map(Number), C = +celula, K = 12;
const chao = C === 32 ? 36 : 34;   // linha logo abaixo da sola: 33 do modelo (+2 de folga nas células de 32x40)
const o = { w: C * K * quadros.length, h: im.h * K, p: new Array(C * K * quadros.length * im.h * K) };
for (let y = 0; y < o.h; y++) for (let x = 0; x < o.w; x++) {
  const q = quadros[Math.floor(x / K / C)], cx = Math.floor(x / K) % C, cy = Math.floor(y / K);
  const p = im.p[cy * im.w + q * C + cx];
  o.p[y * o.w + x] = p && p[3] ? p : (cy === chao && y % K === 0 ? [150, 180, 140, 255] : [88, 118, 84, 255]);
}
B.gravar(saida, o);
console.log(`ok: ${saida} (${quadros.length} quadro(s), ampliado ${K}x)`);

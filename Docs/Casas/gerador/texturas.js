// Prévia de textura nas construções (casas, loja, escola): lê os PNG de Assets/Tiles/Art/Casas Chinesas,
// aplica textura por material (reconhecido pela cor exata que o ArteCasasChinesas.cs usa) e grava
// Docs/Casas/previas/<nome>.png + Prints/previa_casas_textura*.png (antes em cima, depois embaixo).
// NÃO grava em Assets. Rodar na raiz: node Docs/Casas/gerador/texturas.js
const fs = require('fs'), path = require('path');
const RAIZ = path.join(__dirname, '..', '..', '..'), B = require(path.join(RAIZ, 'Docs/Escolas/gerador/base.js'));
const PASTA = path.join(RAIZ, 'Assets/Tiles/Art/Casas Chinesas');
const k = c => c[0] + ',' + c[1] + ',' + c[2];
const h = (x, y, s = 0) => (B.hash(x * 7 + s * 131, y * 13 + s * 17) % 1000) / 1000;
// ruído suave (manchas grandes): mistura dos 4 cantos de uma grade de n px
function mancha(x, y, n, s) {
  const gx = Math.floor(x / n), gy = Math.floor(y / n), fx = (x % n) / n, fy = (y % n) / n;
  const a = h(gx, gy, s), b = h(gx + 1, gy, s), c = h(gx, gy + 1, s), d = h(gx + 1, gy + 1, s);
  return (a * (1 - fx) + b * fx) * (1 - fy) + (c * (1 - fx) + d * fx) * fy;
}
// materiais do gerador (cores exatas)
const REBOCO = '232,224,204', REBOCO_S = '206,196,174', LATERAL = '178,166,146';
const TELHAS = [[[30, 34, 42], [52, 60, 72], [76, 86, 100], [108, 120, 134], [146, 156, 168]],
  [[20, 48, 42], [34, 82, 68], [52, 116, 92], [84, 154, 122], [136, 196, 160]],
  [[70, 18, 18], [116, 30, 26], [160, 50, 38], [198, 84, 58], [232, 136, 100]],
  [[18, 26, 52], [30, 44, 84], [48, 68, 118], [78, 102, 152], [128, 152, 196]]];
const telha = new Map(); TELHAS.forEach((r, ri) => r.forEach((c, i) => telha.set(k(c), [ri, i])));
const PEDRA = [[92, 90, 88], [124, 120, 116], [154, 150, 144], [186, 182, 174]], pedra = new Map(PEDRA.map((c, i) => [k(c), i]));
const PORTA = '138,32,28', PAPEL = '240,226,188';

function texturizar(im) {
  const w = im.w, H = im.h, at = (x, y) => (x < 0 || y < 0 || x >= w || y >= H) ? null : im.p[y * w + x];
  const cor = (x, y) => { const p = at(x, y); return p && p[3] === 255 ? k(p) : ''; };
  const out = im.p.map(p => p ? p.slice() : null), set = (x, y, c) => { out[y * w + x] = [c[0], c[1], c[2], 255]; };
  let topoTelhado = H, baseTelhado = 0;
  for (let y = 0; y < H; y++) for (let x = 0; x < w; x++) if (telha.has(cor(x, y))) { topoTelhado = Math.min(topoTelhado, y); baseTelhado = Math.max(baseTelhado, y); }
  const altTelhado = Math.max(1, baseTelhado - topoTelhado);
  for (let y = 0; y < H; y++) for (let x = 0; x < w; x++) {
    const c = cor(x, y); if (!c) continue;
    if (c === REBOCO || c === REBOCO_S) {
      // reboco da frente: sombra do beiral, rodapé encardido, manchas de cal nova e de umidade
      let cima = 9, baixo = 9;
      for (let d = 1; d <= 4; d++) { const u = cor(x, y - d); if (u !== REBOCO && u !== REBOCO_S && u !== PAPEL) { cima = d; break; } }
      for (let d = 1; d <= 4; d++) { const u = cor(x, y + d); if (u !== REBOCO && u !== REBOCO_S) { baixo = d; break; } }
      const m = mancha(x, y, 7, 1), g = h(x, y, 2);
      if (c === REBOCO) {
        if (baixo <= 2 && g < 0.75) set(x, y, [214, 203, 180]);
        else if (baixo === 3 && g < 0.35) set(x, y, [222, 212, 190]);
        else if (m > 0.66) set(x, y, g < 0.8 ? [240, 233, 216] : [244, 238, 224]);
        else if (m < 0.3) set(x, y, g < 0.7 ? [222, 213, 192] : [214, 204, 182]);
        else if (g < 0.04) set(x, y, [222, 213, 192]);
        if (cima <= 1) set(x, y, [206, 196, 174]);
      } else if (m < 0.35 && g < 0.5) set(x, y, [196, 185, 162]);
    } else if (c === LATERAL) {
      // parede lateral: as mesmas manchas, mais escuras
      const m = mancha(x, y, 6, 3), g = h(x, y, 4);
      if (m > 0.64) set(x, y, [188, 176, 156]); else if (m < 0.32) set(x, y, g < 0.7 ? [168, 156, 136] : [160, 148, 128]);
    } else if (telha.has(c)) {
      // telhado: fiadas de telha (sombra embaixo de cada uma), telhas mais novas ou mais gastas, musgo perto do beiral
      const ri = telha.get(c)[0], i = telha.get(c)[1], R = TELHAS[ri], ry = y - topoTelhado, fiada = Math.floor(ry / 4), tx = Math.floor((x + (fiada % 2) * 2) / 4);
      let n = i; const t = h(tx, fiada, 5);
      if (i >= 1 && i <= 3) {
        if (ry % 4 === 3) n = i - 1;
        else if (t < 0.07) n = Math.max(1, n - 1); else if (t > 0.94) n = Math.min(3, n + 1);   // poucas telhas mais gastas ou mais novas
      }
      let cf = R[n];
      const perto = (ry - altTelhado * 0.55) / (altTelhado * 0.45);
      if (ri === 0 && perto > 0 && i >= 1 && i <= 3 && ry % 4 !== 3 && h(tx, fiada, 7) < 0.07 * perto) cf = n <= 1 ? [44, 66, 58] : n === 2 ? [66, 92, 78] : [92, 118, 98];
      set(x, y, cf);
    } else if (pedra.has(c)) {
      // pedra da base: blocos de tons diferentes, lascas e musgo
      const i = pedra.get(c), fiada = Math.floor(y / 4), bx = Math.floor((x + (fiada % 2) * 4) / 8), t = h(bx, fiada, 8), g = h(x, y, 9), musgo = h(bx, fiada, 10) < 0.14;
      if (i === 2) {
        if (t < 0.25) set(x, y, [144, 140, 134]); else if (t > 0.75) set(x, y, [164, 160, 152]);
        if (g < 0.05) set(x, y, [136, 132, 126]);
        if (musgo && g < 0.55) set(x, y, [122, 138, 112]);
      } else if (i === 3 && t < 0.3) set(x, y, [176, 172, 164]);
      else if (i === 1 && musgo && g < 0.4) set(x, y, [100, 116, 94]);
    } else if (c === PORTA) {
      // porta: tábuas e desgaste embaixo
      let baixo = 9;
      for (let d = 1; d <= 3; d++) { const u = cor(x, y + d); if (u !== PORTA && u !== '174,52,40' && u !== '226,182,84') { baixo = d; break; } }
      if (baixo <= 2) set(x, y, [112, 26, 24]); else if (h(x, 0, 11) < 0.22) set(x, y, [126, 29, 26]); else if (h(x, y, 12) < 0.05) set(x, y, [150, 38, 32]);
    } else if (c === PAPEL) {
      // papel das janelas: luz de dentro mais quente em manchas
      if (mancha(x, y, 5, 13) > 0.62) set(x, y, [248, 236, 200]); else if (h(x, y, 14) < 0.06) set(x, y, [230, 214, 172]);
    }
  }
  return { w, h: H, p: out };
}

const nomes = fs.readdirSync(PASTA).filter(f => f.endsWith('.png')).sort();
fs.mkdirSync(path.join(RAIZ, 'Docs/Casas/previas'), { recursive: true });
const pares = nomes.map(n => { const a = B.lerPNG(path.join(PASTA, n)), d = texturizar(a); B.gravar(path.join(RAIZ, 'Docs/Casas/previas', n), d); return { n, a, d }; });
// folha antes/depois, 3x, sobre grama (a sombra translúcida do chão é misturada)
const K = 3, M = 8, grama = (x, y) => [(B.hash(x, y) % 9 === 0) ? 104 : 96, 128, 88];
function folha(lista, arq) {
  const alt = Math.max(...lista.map(p => p.a.h));
  const W = lista.reduce((s, p) => s + p.a.w + M, M) * K, Hh = (alt * 2 + M * 3) * K, P = { w: W, h: Hh, p: new Array(W * Hh) };
  for (let y = 0; y < Hh; y++) for (let x = 0; x < W; x++) P.p[y * W + x] = [...grama(x / K | 0, y / K | 0), 255];
  let x0 = M;
  for (const par of lista) {
    [[par.a, M], [par.d, M * 2 + alt]].forEach(([im, y0]) => {
      const dy = alt - im.h;
      for (let y = 0; y < im.h; y++) for (let x = 0; x < im.w; x++) {
        const c = im.p[y * im.w + x]; if (!c) continue; const t = c[3] / 255;
        for (let u = 0; u < K; u++) for (let v = 0; v < K; v++) {
          const i = ((y0 + dy + y) * K + v) * W + (x0 + x) * K + u, f = P.p[i];
          P.p[i] = [Math.round(f[0] * (1 - t) + c[0] * t), Math.round(f[1] * (1 - t) + c[1] * t), Math.round(f[2] * (1 - t) + c[2] * t), 255];
        }
      }
    });
    x0 += par.a.w + M;
  }
  B.gravar(path.join(RAIZ, 'Prints', arq), P);
}
folha(pares.filter(p => /Casa_/.test(p.n)), 'previa_casas_textura.png');
folha(pares.filter(p => !/Casa_/.test(p.n)), 'previa_casas_textura_loja_escola.png');
console.log('ok', nomes.join(', '));

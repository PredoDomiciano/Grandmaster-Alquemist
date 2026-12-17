// Prévia de um desenho NOVO para as casas (fazenda, grande, pequena), em pixel art por código, vista 3/4
// (frente + lateral direita), estilo chinês: telhado de quatro águas com beirais curvos e pontas erguidas,
// cumeeira com ornamentos, telhas em canudo com pingadeiras, faixa pintada sob o beiral, colunas vermelhas
// com base de pedra, janelas de treliça, rodapé de tijolo cinza, plataforma de pedra com degraus e lanternas.
// Saídas: Docs/Casas/previas/Nova_<nome>.png e Prints/previa_casas_novas.png (atuais em cima, novas embaixo).
// Rodar na raiz: node Docs/Casas/gerador/casas_novas.js           (só prévia, não mexe em Assets)
//               node Docs/Casas/gerador/casas_novas.js --assets  (grava também por cima das casas do jogo)
// Com --assets: grava Assets/Tiles/Art/Casas Chinesas/<nome>.png (o .meta fica, então PPU 16, Point e pivô na base
// continuam); na primeira vez guarda a arte antiga em Docs/Casas/antigas/ (a comparação sai dela). Depois, no Unity,
// fora do Play: Ferramentas/Casas Chinesas/Aplicar Casas Novas (refaz o colisor dos 3 prefabs; as cenas atualizam sozinhas).
// As medidas (frente, lado, parede, telhado, porta, duplo) estão repetidas no ArteCasasChinesas.cs (CasasNovas): mudar nos dois.
const fs = require('fs'), path = require('path');
const RAIZ = path.join(__dirname, '..', '..', '..'), B = require(path.join(RAIZ, 'Docs/Escolas/gerador/base.js'));
const h = (x, y, s = 0) => (B.hash(x * 7 + s * 131, y * 13 + s * 17) % 1000) / 1000;
function mancha(x, y, n, s) {
  const gx = Math.floor(x / n), gy = Math.floor(y / n), fx = (((x % n) + n) % n) / n, fy = (((y % n) + n) % n) / n;
  const a = h(gx, gy, s), b = h(gx + 1, gy, s), c = h(gx, gy + 1, s), d = h(gx + 1, gy + 1, s);
  return (a * (1 - fx) + b * fx) * (1 - fy) + (c * (1 - fx) + d * fx) * fy;
}
// ---------- paleta (a mesma família de cores do ArteCasasChinesas.cs) ----------
const TELHA = {
  cinza: [[24, 28, 36], [44, 52, 64], [68, 78, 92], [100, 112, 126], [142, 152, 164]],
  verde: [[16, 42, 38], [30, 74, 62], [48, 108, 86], [80, 146, 116], [132, 190, 156]],
};
const FORRO = [46, 30, 26], CONT = [32, 22, 20], REBOCO = [232, 224, 204], REB_L = [242, 236, 220], REB_S = [208, 198, 176], REB_E = [190, 180, 158];
const LAT = [178, 166, 146], LAT_L = [190, 178, 158], LAT_S = [158, 146, 126];
const MAD = [[58, 34, 22], [92, 56, 34], [126, 80, 48], [160, 110, 68]];
const COL = [[92, 18, 18], [146, 32, 28], [184, 54, 44], [222, 96, 72]];
const VERDE = [40, 100, 92], VERDE_E = [26, 68, 64], AZUL = [48, 78, 132], OURO = [228, 184, 86], OURO_E = [160, 116, 44];
const PED = [[84, 82, 80], [120, 116, 112], [152, 148, 142], [186, 182, 174], [208, 204, 196]];
const TIJ = [[78, 84, 90], [104, 110, 116], [128, 134, 140], [150, 156, 160]];   // tijolo cinza-azulado do rodapé
const PAPEL = [242, 228, 190], PAPEL_L = [250, 240, 206], PAPEL_S = [216, 198, 154], TREL = [84, 48, 28];
const PORTA = [140, 32, 28], PORTA_L = [176, 54, 42], PORTA_E = [106, 24, 22];
const LANT = [210, 46, 36], LANT_L = [250, 122, 76], LANT_E = [150, 28, 26];

function tela(w, hh) { return { w, h: hh, p: new Array(w * hh).fill(null) }; }
function casa(o) {
  const ov = 11, W = o.frente, D = o.lado, WH = o.parede, RH = o.telhado, R = TELHA[o.cor];
  const altTopo = 7 + (o.duplo ? o.duplo.telhado + 9 : 0);
  const L = W + D + ov * 2 + 4, A = altTopo + RH + WH + 6 + 4, T = tela(L, A);
  const set = (x, y, c, a = 255) => { x = Math.round(x); y = Math.round(y); if (c && x >= 0 && y >= 0 && x < L && y < A) T.p[y * L + x] = [c[0], c[1], c[2], a]; };
  const get = (x, y) => (x >= 0 && y >= 0 && x < L && y < A) ? T.p[y * L + x] : null;
  const ret = (xa, ya, xb, yb, c) => { for (let y = ya; y <= yb; y++) for (let x = xa; x <= xb; x++) set(x, y, typeof c === 'function' ? c(x, y) : c); };
  const x0 = ov + 2, x1 = x0 + W - 1, yBase = A - 4, yW1 = yBase - 6, yW0 = yW1 - WH + 1, yE = yW0 + 3;
  const sobe = i => Math.floor(i / 2);   // a lateral sobe 1 px a cada 2 (vista 3/4)
  const lat = (x, y, c) => { if (y >= yE - 2) set(x, y, c); };   // a lateral fica sempre embaixo do beiral

  // ---------- sombra no chão ----------
  for (let i = 0; i < D + 10; i++) for (let j = 0; j < 5; j++) set(x1 + 2 + i, yBase + 2 - sobe(i) + j - 2, [18, 28, 18], Math.max(0, 96 - i * 3 - j * 10));
  for (let x = x0 - 2; x <= x1 + 4; x++) set(x, yBase + 1, [18, 28, 18], 70);

  // ---------- plataforma de pedra ----------
  const pedra = (x, y, topo) => { const f = Math.floor(y / 3), bx = Math.floor((x + (f % 2) * 4) / 8), t = h(bx, f, 8);
    if (topo) return h(x, y, 3) < 0.12 ? PED[3] : PED[4];
    if ((x + (f % 2) * 4) % 8 === 0) return PED[1];
    return t < 0.25 ? [142, 138, 132] : t > 0.78 ? [164, 160, 152] : h(bx, f, 10) < 0.12 && h(x, y, 9) < 0.5 ? [118, 136, 108] : PED[2]; };
  for (let i = D - 1; i >= 0; i--) for (let y = yW1 + 1; y <= yBase; y++) set(x1 + 4 + i, y - sobe(i), y === yW1 + 1 ? PED[3] : y === yBase ? PED[0] : (i % 8 === 0 ? PED[0] : PED[1]));
  ret(x0 - 3, yW1 + 1, x1 + 3, yBase, (x, y) => y === yW1 + 1 ? pedra(x, y, true) : y === yBase ? PED[0] : y === yW1 + 2 ? PED[3] : pedra(x, y, false));
  for (let y = yW1 + 1; y <= yBase; y++) { set(x0 - 4, y, CONT); set(x1 + 4, y, PED[0]); }

  // ---------- parede lateral ----------
  const rodape = 9;
  for (let i = 0; i < D; i++) for (let y = yW0; y <= yW1; y++) {
    const yy = y - sobe(i), x = x1 + 1 + i, m = mancha(x, y, 6, 3);
    let c = m > 0.64 ? LAT_L : m < 0.32 ? LAT_S : LAT;
    if (y > yW1 - rodape) { const f = Math.floor(y / 3); c = (y % 3 === 0 || (i + (f % 2) * 3) % 6 === 0) ? TIJ[0] : h(Math.floor((i + (f % 2) * 3) / 6), f, 5) < 0.3 ? TIJ[0] : TIJ[1]; }
    if (y === yW1 - rodape) c = TIJ[0];
    if (y <= yW0 + 9) c = LAT_S;
    if (y < yW0 + 4) c = FORRO;
    lat(x, yy, c);
  }
  for (let y = yW0; y <= yW1; y++) { lat(x1 + D, y - sobe(D - 1), COL[0]); lat(x1 + D - 1, y - sobe(D - 1), COL[1]); }
  // janela da lateral: redonda (lua) ou de treliça
  { const cx = x1 + Math.floor(D / 2), cy = yW0 + Math.floor((WH - rodape) / 2) + 4 - sobe(Math.floor(D / 2));
    if (o.lua) { for (let dy = -4; dy <= 4; dy++) for (let dx = -3; dx <= 3; dx++) { const r = Math.hypot(dx * 1.25, dy); if (r > 4.6) continue;
      set(cx + dx, cy + dy - Math.round(dx / 2), r > 3.4 ? MAD[0] : (dx === 0 || dy === 0) ? TREL : PAPEL_S); } }
    else for (let dy = -5; dy <= 5; dy++) for (let dx = -3; dx <= 3; dx++) set(cx + dx, cy + dy - Math.round(dx / 2), Math.abs(dx) === 3 || Math.abs(dy) === 5 ? MAD[0] : (dx === 0 || dy % 3 === 0) ? TREL : PAPEL_S); }

  // ---------- parede da frente: reboco com manchas + rodapé de tijolo cinza ----------
  ret(x0, yW0, x1, yW1, (x, y) => {
    if (y > yW1 - rodape) { const f = Math.floor(y / 3), bx = Math.floor((x + (f % 2) * 3) / 6);
      if (y % 3 === 0 || (x + (f % 2) * 3) % 6 === 0) return TIJ[0];
      const t = h(bx, f, 5); return t < 0.2 ? TIJ[1] : t > 0.8 ? TIJ[3] : TIJ[2]; }
    if (y === yW1 - rodape) return TIJ[3];
    const m = mancha(x, y, 7, 1), g = h(x, y, 2);
    if (y < yW0 + 4) return FORRO;                                     // forro do beiral (embaixo do telhado)
    if (y <= yW0 + 13) return REB_S;                                   // sombra do beiral
    if (y >= yW1 - rodape - 2 && g < 0.6) return [214, 203, 180];       // encardido junto ao rodapé
    return m > 0.66 ? REB_L : m < 0.3 ? (g < 0.7 ? [222, 213, 192] : REB_S) : REBOCO;
  });

  // ---------- vãos: porta no meio, janelas dos lados ----------
  const portaL = o.porta, px0 = Math.round((x0 + x1) / 2 - portaL / 2), px1 = px0 + portaL - 1;
  const vigaY = yW0 + 4;                         // faixa pintada (a parte de cima fica sob o beiral)
  const colunas = [x0, x1 - 3, px0 - 5, px1 + 2];
  const vaos = [];                               // [xa, xb] entre colunas, para as janelas
  const nLado = o.janelas, espaco = px0 - 5 - (x0 + 4);
  for (let k = 0; k < nLado; k++) { const a = x0 + 4 + Math.round(espaco * k / nLado), b = x0 + 4 + Math.round(espaco * (k + 1) / nLado) - 1;
    vaos.push([a, b]); vaos.push([x0 + x1 - b, x0 + x1 - a]); if (k > 0) { colunas.push(a - 2); colunas.push(x0 + x1 - a - 1); } }
  // janelas de treliça
  for (const [a, b] of vaos) {
    const ja = a + 3, jb = b - 3, jy0 = vigaY + 9, jy1 = yW1 - rodape - 3;
    ret(ja, jy0, jb, jy1, (x, y) => {
      if (x === ja || x === jb || y === jy0 || y === jy1) return MAD[0];
      if (x === ja + 1 || x === jb - 1 || y === jy0 + 1 || y === jy1 - 1) return MAD[2];
      const rx = x - ja - 2, ry = y - jy0 - 2;
      if (rx % 4 === 3 || ry % 4 === 3) return TREL;
      if (o.meia && (ry === 1 || rx === 1) && h(x, y, 21) < 0) return TREL;
      return mancha(x, y, 5, 13) > 0.6 ? PAPEL_L : y > jy1 - 5 ? PAPEL_S : PAPEL;
    });
    ret(ja - 1, jy1 + 1, jb + 1, jy1 + 1, MAD[3]); ret(ja - 1, jy1 + 2, jb + 1, jy1 + 2, MAD[0]);   // peitoril
  }
  // meia madeira (casa pequena): travessas escuras no reboco
  if (o.meia) for (const [a, b] of vaos) { ret(a, vigaY + 6, b, vigaY + 7, MAD[1]); for (const x of [a + 1, b - 1]) ret(x, vigaY + 6, x, yW1 - rodape - 1, MAD[1]); }
  // porta de duas folhas com tachas douradas
  { const py0 = vigaY + 8, py1 = yW1 + 1, meio = Math.round((px0 + px1) / 2);
    ret(px0 - 1, py0 - 2, px1 + 1, py1, CONT); ret(px0 - 2, py0 - 3, px1 + 2, py0 - 3, COL[2]); ret(px0 - 2, py0 - 2, px1 + 2, py0 - 2, COL[0]);
    ret(px0, py0, px1, py1 - 1, (x, y) => {
      if (x === meio || x === meio - 1) return x === meio ? PORTA_E : CONT;
      const folha = x < meio ? x - px0 : px1 - x;
      if (y >= py1 - 3) return PORTA_E;
      if (folha === 0) return PORTA_L;
      if (folha % 3 === 2 && (y - py0) % 4 === 2) return OURO;
      return h(x, 0, 11) < 0.2 ? [126, 29, 26] : PORTA;
    });
    const ya = Math.round((py0 + py1) / 2) + 1; for (const x of [meio - 3, meio + 2]) { set(x, ya, OURO); set(x, ya + 1, OURO_E); set(x, ya - 1, OURO_E); }
    ret(px0 - 1, py1, px1 + 1, py1, MAD[1]);
    if (o.placa) { ret(px0 + 1, vigaY - 1, px1 - 1, vigaY + 5, OURO_E); ret(px0 + 2, vigaY, px1 - 2, vigaY + 4, [34, 26, 26]);
      for (let x = px0 + 4; x <= px1 - 4; x += 3) { set(x, vigaY + 2, OURO); set(x, vigaY + 1, OURO); set(x, vigaY + 3, OURO); } } }

  // ---------- faixa pintada sob o beiral (verde e azul com dourado) e consolos ----------
  ret(x0, vigaY, x1, vigaY + 5, (x, y) => {
    if (o.placa && x >= px0 + 1 && x <= px1 - 1) return get(x, y) || VERDE;
    if (y === vigaY || y === vigaY + 5) return CONT;
    const k = (x - x0) % 12;
    if (y === vigaY + 1) return VERDE; if (y === vigaY + 4) return VERDE_E;
    if (k === 0 || k === 11) return OURO_E; if (k === 5 || k === 6) return OURO;
    if (k >= 2 && k <= 3) return AZUL; if (k >= 8 && k <= 9) return AZUL;
    return y === vigaY + 2 ? VERDE : VERDE_E;
  });
  ret(x0, vigaY + 6, x1, vigaY + 7, (x, y) => (x - x0) % 5 < 3 ? (y === vigaY + 6 ? MAD[2] : MAD[1]) : REB_E);
  for (let i = 0; i < D; i++) for (let y = vigaY; y <= vigaY + 5; y++) lat(x1 + 1 + i, y - sobe(i), y === vigaY || y === vigaY + 5 ? CONT : (i % 8 < 2 ? OURO_E : VERDE_E));

  // ---------- colunas vermelhas com base de pedra ----------
  for (const cx of colunas) {
    ret(cx, vigaY + 6, cx + 3, yW1, (x, y) => [COL[2], COL[3], COL[1], COL[0]][x - cx]);
    ret(cx - 1, yW1 - 1, cx + 4, yW1, (x, y) => y === yW1 - 1 ? PED[4] : PED[2]); ret(cx - 1, yW1 + 1, cx + 4, yW1 + 1, PED[1]);
    ret(cx, vigaY + 6, cx + 3, vigaY + 6, OURO_E);
  }
  // ---------- lanternas ao lado da porta ----------
  for (const lx of [px0 - 9, px1 + 6]) { const ly = vigaY + 9;
    set(lx + 2, ly - 2, CONT); set(lx + 2, ly - 1, CONT); ret(lx + 1, ly, lx + 3, ly, OURO);
    ret(lx, ly + 1, lx + 4, ly + 5, (x, y) => (x === lx || x === lx + 4) ? ((y === ly + 1 || y === ly + 5) ? null : LANT_E) : x === lx + 2 ? LANT_L : LANT);
    ret(lx + 1, ly + 6, lx + 3, ly + 6, OURO); set(lx + 2, ly + 7, OURO_E); set(lx + 2, ly + 8, LANT);
 }

  // ---------- degraus ----------
  ret(px0 - 6, yBase - 2, px1 + 6, yBase + 2, (x, y) => y === yBase - 2 ? PED[4] : y === yBase ? PED[4] : y === yBase + 2 ? PED[0] : y === yBase + 1 ? PED[2] : PED[3]);
  ret(px0 - 9, yBase + 1, px1 + 9, yBase + 3, (x, y) => (x < px0 - 6 || x > px1 + 6 || y === yBase + 3) ? (y === yBase + 1 ? PED[4] : y === yBase + 3 ? PED[0] : PED[2]) : get(x, y) || PED[2]);

  // ---------- telhado de quatro águas com beiral curvo ----------
  function telhado({ cx, yE, eave, topo, RH, lift, cumeeira, ladoD }) {
    const yR = yE - RH, tt = t => Math.min(1, t / (1 - (lift + 1) / RH)), largura = t => topo + 1 + (eave - topo - 1) * Math.pow(tt(t), 1.3);
    const hipE = t => topo + (eave - 9 - topo) * Math.pow(tt(t), 1.3), hipD = t => topo + (eave - ladoD - topo) * Math.pow(tt(t), 1.3);
    const beiral = x => yE - Math.round(lift * Math.pow(Math.abs(x - cx) / eave, 3));
    for (let y = yR; y <= yE; y++) { const t = (y - yR) / RH, half = largura(t);
      for (let x = Math.ceil(cx - half); x <= cx + half; x++) {
        const by = beiral(x); if (y > by) continue;
        const dx = x - cx; let i;
        if (dx > hipD(t)) i = [0, 1, 2, 1][(((x - y) % 4) + 4) % 4];                 // água da direita (na sombra)
        else if (dx < -hipE(t)) i = [1, 2, 3, 3][(((x + y) % 4) + 4) % 4];           // água da esquerda (na luz)
        else { i = [1, 2, 3, 2][(((x - Math.round(cx)) % 4) + 4) % 4];
          if ((y - yR) % 5 === 4 && i > 1) i--;                                      // fiadas de telha
 }
        if (y === by) i = 0;                                                         // pingadeira
        else if (y === by - 1) i = (((x - Math.round(cx)) % 4) + 4) % 4 === 2 ? 4 : 1;   // boca redonda das telhas
        else if (y === by - 2 && i > 1) i--;
        let c = R[i];
        set(x, y, c);
      }
      // espigões (as quinas do telhado), com luz por cima
      for (const [fx, s] of [[cx - hipE(t), -1], [cx + hipD(t), 1]]) { if (y > beiral(Math.round(fx))) continue; set(fx, y, R[0]); set(fx + s, y, R[0]); set(fx - s, y, R[s < 0 ? 3 : 2]); }
    }
    // pontas erguidas dos beirais
    for (const s of [-1, 1]) { const ex = Math.round(cx + s * eave), ey = beiral(ex);
      for (let i = 0; i < 4; i++) { set(ex + s * i, ey - i, R[0]); set(ex + s * i, ey - i - 1, R[2]); } set(ex + s * 4, ey - 5, OURO); }
    if (!cumeeira) return yR;
    // cumeeira com pontas viradas para cima e remate dourado no meio
    ret(Math.round(cx - topo - 2), yR - 3, Math.round(cx + topo + 2), yR, (x, y) => y === yR - 3 ? R[3] : y === yR - 2 ? R[2] : y === yR - 1 ? R[1] : R[0]);
    for (const s of [-1, 1]) { const ex = Math.round(cx + s * (topo + 2));
      for (let i = 0; i < 4; i++) { set(ex + s * i, yR - 3 - i, R[1]); set(ex + s * i, yR - 2 - i, R[0]); set(ex + s * (i + 1), yR - 2 - i, R[0]); }
      set(ex + s * 3, yR - 7, OURO); set(ex + s * 4, yR - 7, OURO_E); }
    const m = Math.round(cx); ret(m - 1, yR - 5, m + 1, yR - 4, OURO); set(m, yR - 6, OURO); set(m - 2, yR - 4, OURO_E); set(m + 2, yR - 4, OURO_E);
    return yR;
  }
  const cx = (x0 + x1) / 2 + D / 2, eave = W / 2 + ov + D / 2;
  if (!o.duplo) telhado({ cx, yE, eave, topo: W * 0.3, RH, lift: 5, cumeeira: true, ladoD: D + 9 });
  else {
    // dois telhados: a saia de baixo, um andar baixo com treliça e o telhado de cima
    const uw = W * 0.34, yTopo = telhado({ cx, yE, eave, topo: uw + 3, RH, lift: 5, cumeeira: false, ladoD: D + 9 });
    const ya = yTopo - 8;
    ret(Math.round(cx - uw), ya, Math.round(cx + uw), yTopo, (x, y) => {
      const rx = x - Math.round(cx - uw);
      if (y === yTopo) return CONT; if (y <= ya + 1) return REB_S;
      if (rx % 14 < 2 || x >= Math.round(cx + uw) - 1) return rx % 14 === 0 ? COL[2] : COL[1];
      return (rx % 3 === 0 || (y - ya) % 3 === 1) ? TREL : PAPEL;
    });
    telhado({ cx, yE: ya + 2, eave: uw + 11, topo: uw * 0.45, RH: o.duplo.telhado, lift: 4, cumeeira: true, ladoD: 12 });
  }
  return T;
}

const CASAS = [
  { nome: 'Casa_Fazenda', frente: 96, lado: 18, parede: 46, telhado: 40, cor: 'cinza', porta: 18, janelas: 1, placa: false },
  { nome: 'Casa_Grande', frente: 132, lado: 22, parede: 48, telhado: 26, cor: 'cinza', porta: 22, janelas: 2, placa: true, duplo: { telhado: 26 } },
  { nome: 'Casa_Pequena', frente: 66, lado: 16, parede: 40, telhado: 32, cor: 'cinza', porta: 14, janelas: 1, placa: false, meia: true, lua: true },
];
const NO_JOGO = process.argv.includes('--assets');
const pastaJogo = path.join(RAIZ, 'Assets/Tiles/Art/Casas Chinesas'), pastaAntigas = path.join(RAIZ, 'Docs/Casas/antigas');
fs.mkdirSync(path.join(RAIZ, 'Docs/Casas/previas'), { recursive: true });
fs.mkdirSync(pastaAntigas, { recursive: true });
const pares = CASAS.map(o => { const d = casa(o); B.gravar(path.join(RAIZ, 'Docs/Casas/previas', 'Nova_' + o.nome + '.png'), d);
  const antiga = path.join(pastaAntigas, o.nome + '.png'), atual = path.join(pastaJogo, o.nome + '.png');
  if (NO_JOGO && !fs.existsSync(antiga)) fs.copyFileSync(atual, antiga);   // guarda a arte antiga uma vez só
  return { a: B.lerPNG(fs.existsSync(antiga) ? antiga : atual), d, o }; });
// folha: atuais em cima, novas embaixo, 3x, sobre grama
{
  const K = 3, M = 8, grama = (x, y) => [(B.hash(x, y) % 9 === 0) ? 104 : 96, 128, 88];
  const altA = Math.max(...pares.map(p => p.a.h)), altD = Math.max(...pares.map(p => p.d.h));
  const W = pares.reduce((s, p) => s + Math.max(p.a.w, p.d.w) + M, M) * K, H = (altA + altD + M * 3) * K, P = { w: W, h: H, p: new Array(W * H) };
  for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) P.p[y * W + x] = [...grama(x / K | 0, y / K | 0), 255];
  let x0 = M;
  for (const par of pares) {
    const larg = Math.max(par.a.w, par.d.w);
    [[par.a, M + altA - par.a.h], [par.d, M * 2 + altA + altD - par.d.h]].forEach(([im, y0]) => {
      const xa = x0 + Math.floor((larg - im.w) / 2);
      for (let y = 0; y < im.h; y++) for (let x = 0; x < im.w; x++) {
        const c = im.p[y * im.w + x]; if (!c) continue; const t = c[3] / 255;
        for (let u = 0; u < K; u++) for (let v = 0; v < K; v++) { const i = ((y0 + y) * K + v) * W + (xa + x) * K + u, f = P.p[i];
          P.p[i] = [Math.round(f[0] * (1 - t) + c[0] * t), Math.round(f[1] * (1 - t) + c[1] * t), Math.round(f[2] * (1 - t) + c[2] * t), 255]; }
      }
    });
    x0 += larg + M;
  }
  B.gravar(path.join(RAIZ, 'Prints', 'previa_casas_novas.png'), P);
}
if (NO_JOGO) for (const p of pares) B.gravar(path.join(pastaJogo, p.o.nome + '.png'), p.d);
console.log('ok', pares.map(p => p.d.w + 'x' + p.d.h).join(' '), NO_JOGO ? '(gravadas em Assets)' : '(só prévia)');

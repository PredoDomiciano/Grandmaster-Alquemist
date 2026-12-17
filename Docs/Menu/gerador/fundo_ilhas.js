// Fundo do menu (2ª versão, pedido do Pedro em 17/12: "ilhas flutuantes com palácios, dragões em volta da ilha
// fênix, bem mítico"). 480x270 px, pixel art por código:
//  - céu de alvorada com a aura dourada da Ilha Fênix (anéis em degrau + raios);
//  - ilhas distantes (em céu livre), mar de nuvens: bolas achatadas com calombos por cima, luz de cima;
//  - Ilha Fênix: rocha em camadas (luz da esquerda), grama, cascatas, palácio e pagode montados em 3D e
//    projetados em 3/4 (frente, lado direito e telhado de quatro águas com pontas erguidas), bordos vermelhos
//    em tufos e pinheiros de almofadas; cada coisa pintada de trás para a frente (nada enfiado em nada);
//  - ilhas menores com pavilhões de telhado de jade; o dourado sai de trás da da esquerda;
//  - dois dragões chineses (azul e dourado) dando a volta na ilha: passam POR TRÁS do palácio e voltam pela
//    frente (cada pixel sabe se é da parte da frente), com escamas, barriga clara, barbatanas, chifres e bigodes;
//    o azul persegue a pérola flamejante;
//  - grous voando e faíscas de Qi.
// Recusado antes (1ª versão): lago com pilares de pedra e um templo em cima de um pilar fino ("agoniou").
const path = require('path');
const B = require(path.join(__dirname, '..', '..', 'Escolas', 'gerador', 'base.js'));

const h = (x, y, s = 0) => (B.hash(Math.floor(x) * 7 + s * 131, Math.floor(y) * 13 + s * 17) % 1000) / 1000;
const BAYER = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]];
const dither = (x, y, t) => t * 16 > BAYER[((y % 4) + 4) % 4][((x % 4) + 4) % 4] + 0.5;
const clamp = (v, a, b) => Math.max(a, Math.min(b, v));

// Camada: pixels + "f" (1 = parte da frente do dragão, desenhada de novo por cima da ilha).
function camada(w, hh) {
  const L = { w, h: hh, p: new Array(w * hh).fill(null), f: new Uint8Array(w * hh) };
  L.set = (x, y, c, a = 255, fr = 0) => {
    x = Math.round(x); y = Math.round(y); if (!c || x < 0 || y < 0 || x >= w || y >= hh || a <= 0) return;
    const i = y * w + x, o = L.p[i];
    if (a >= 255 || !o) L.p[i] = [c[0], c[1], c[2], Math.min(255, Math.round(a))];
    else { const t = a / 255; L.p[i] = [Math.round(o[0] + (c[0] - o[0]) * t), Math.round(o[1] + (c[1] - o[1]) * t), Math.round(o[2] + (c[2] - o[2]) * t), Math.max(o[3], Math.round(a))]; }
    L.f[i] = fr;
  };
  L.ret = (xa, ya, xb, yb, c, fr = 0) => { for (let y = Math.round(ya); y <= yb; y++) for (let x = Math.round(xa); x <= xb; x++) { const v = typeof c === 'function' ? c(x, y) : c; if (v) L.set(x, y, v, 255, fr); } };
  return L;
}
function contornar(L, cor) {
  const copia = L.p.slice(), fl = L.f.slice();
  for (let y = 0; y < L.h; y++) for (let x = 0; x < L.w; x++) {
    if (copia[y * L.w + x]) continue;
    for (const [a, b] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) {
      const xx = x + a, yy = y + b; if (xx < 0 || yy < 0 || xx >= L.w || yy >= L.h) continue;
      const v = copia[yy * L.w + xx]; if (v && v[3] > 170) { L.set(x, y, cor, 255, fl[yy * L.w + xx]); break; }
    }
  }
}
function compor(T, L, soFrente = false) {
  for (let i = 0; i < L.p.length; i++) { const c = L.p[i]; if (c && (!soFrente || L.f[i])) T.set(i % L.w, Math.floor(i / L.w), c, c[3]); }
}

// ---------- paleta ----------
const ROCHA = [[66, 44, 70], [100, 70, 94], [138, 100, 116], [180, 140, 146], [214, 182, 172]];
const GRAMA = [[46, 88, 62], [72, 128, 74], [110, 170, 90], [156, 204, 112]];
const OUROT = [[104, 56, 18], [176, 108, 32], [226, 162, 56], [255, 210, 104], [255, 240, 176]];   // telha dourada
const JADET = [[22, 66, 62], [38, 106, 90], [62, 146, 116], [108, 194, 148], [170, 232, 190]];   // telha de jade
const VERM = [[90, 18, 22], [146, 32, 30], [196, 56, 44], [232, 98, 72]];
const PEDRA = [[146, 134, 138], [192, 184, 180], [224, 218, 210], [246, 242, 234]];
const PINHO = [[20, 52, 56], [32, 86, 76], [56, 124, 92], [102, 168, 114]];
const PEDRAS = { alto: (x, y) => ((x + 2 * y) % 9 === 0) ? PEDRA[2] : PEDRA[3], frente: x => (x % 6 === 0) ? PEDRA[0] : PEDRA[1], lado: [128, 116, 126] };
const FOLHA = [[120, 24, 30], [184, 48, 38], [232, 98, 48], [255, 170, 80]];   // wutong em brasa

module.exports = function fundoIlhas() {
  const W = 480, H = 270, T = camada(W, H);

  // ---------- céu de alvorada ----------
  const CEU = [[24, 22, 64], [38, 32, 88], [62, 46, 114], [100, 62, 134], [150, 84, 142], [204, 112, 134], [238, 150, 124], [252, 192, 138], [255, 222, 172]];
  for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) {
    const f = clamp(y / 212, 0, 1) * (CEU.length - 1), i = Math.floor(f);
    T.set(x, y, dither(x, y, f - i) ? CEU[Math.min(i + 1, CEU.length - 1)] : CEU[i]);
  }
  for (let i = 0; i < 90; i++) { const x = B.hash(i, 3) % W, y = B.hash(i, 7) % 64; T.set(x, y, [236, 228, 255], 200 * (1 - y / 70)); if (i % 13 === 0) for (const [a, b] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) T.set(x + a, y + b, [210, 200, 250], 90); }

  // ---------- aura da fênix (atrás da ilha): anéis em degrau e raios ----------
  const AX = 356, AY = 92;
  for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) {
    const d = Math.hypot(x - AX, (y - AY) * 1.12), ang = Math.atan2(y - AY, x - AX);
    if (d < 34) T.set(x, y, [255, 240, 196], 150); else if (d < 50) T.set(x, y, [255, 222, 160], 92); else if (d < 70) T.set(x, y, [255, 204, 146], 52); else if (d < 94) T.set(x, y, [255, 190, 140], 24);
    if (Math.floor((ang + Math.PI) / (Math.PI / 15)) % 2 === 0 && d > 30 && d < 240) T.set(x, y, [255, 226, 176], 30 * (1 - d / 240));
  }

  // ---------- ilhas distantes (apagadas pela distância) ----------
  const ilhaLonge = (cx, cy, w) => {
    const rx = w / 2;
    for (let x = Math.round(cx - rx); x <= cx + rx; x++) {
      const nx = (x - cx) / rx, prof = w * 0.65 * Math.pow(Math.max(0, 1 - nx * nx), 0.9) * (0.7 + 0.5 * h(x >> 1, 1, cx));
      T.set(x, cy - 1, [214, 170, 184]); for (let y = cy; y < cy + prof; y++) T.set(x, y, y < cy + 2 ? [182, 136, 166] : [156, 112, 152]);
    }
    for (let k = 0; k < 3; k++) { const yy = cy - 4 - k * 3, rw = 3 - k; T.ret(cx - rw, yy, cx + rw, yy, [126, 90, 136]); T.ret(cx - rw + 1, yy + 1, cx + rw - 1, yy + 2, [140, 102, 148]); }
  };
  ilhaLonge(414, 24, 18); ilhaLonge(312, 20, 14);   // em céu livre, longe das ilhas da frente ilhaLonge(214, 150, 14); ilhaLonge(470, 156, 18); ilhaLonge(36, 150, 22);

  // ---------- mar de nuvens: bolas com volume (luz de cima/esquerda), bolinhas por cima como couve-flor ----------
  // tons: 0 = borda acesa ... 4 = sombra de baixo. As bolas são pintadas de trás (mais alta) para a frente.
  function nuvens(yb, tons, seed, passo) {
    const bolas = [];
    for (let x = -30, i = 0; x < W + 30; i++) {
      const r = passo * (0.42 + h(i, seed, 3) * 0.4), cy = yb + h(i, seed, 5) * 6;
      bolas.push([x, cy, r]);
      const nb = 2 + Math.floor(h(i, seed, 6) * 2.99);
      for (let k = 0; k < nb; k++) {
        const a = -Math.PI * (0.12 + 0.76 * h(i, seed, 7 + k)), rr = r * (0.34 + 0.26 * h(i, seed, 10 + k));
        bolas.push([x + Math.cos(a) * r * 0.95, cy + Math.sin(a) * r * 0.55, rr]);
      }
      x += r * (1.5 + h(i, seed, 4) * 0.7);
    }
    for (let y = Math.round(yb); y < H; y++) for (let x = 0; x < W; x++) T.set(x, y, dither(x, y, clamp((y - yb) / 34, 0, 1)) ? tons[4] : tons[3]);
    bolas.sort((a, b) => (a[1] - a[2] * 0.3) - (b[1] - b[2] * 0.3));
    for (const [cx, cy, r] of bolas) {
      const rx = r * 1.3, ry = r * 0.85;
      for (let y = Math.floor(cy - ry); y <= cy + ry; y++) for (let x = Math.floor(cx - rx); x <= cx + rx; x++) {
        const dx = (x + 0.5 - cx) / rx, dy = (y + 0.5 - cy) / ry, d2 = dx * dx + dy * dy; if (d2 > 1) continue;
        const l = 0.3 * Math.sqrt(1 - d2) - 0.55 * dy - 0.2 * dx;
        const v = clamp((0.62 - l) * 3, 0, 3.99), i0 = Math.floor(v);
        let k = i0 + (dither(x, y, clamp((v - i0 - 0.3) / 0.4, 0, 1)) ? 1 : 0);
        if (d2 > 0.86 && dy < -0.4) k = 0;   // borda acesa pelo sol
        T.set(x, y, tons[clamp(k, 0, 4)]);
      }
    }
  }
  nuvens(200, [[255, 228, 208], [244, 202, 194], [226, 172, 184], [200, 142, 168], [180, 122, 158]], 1, 20);

  // ---------- dragões (desenhados numa camada só; a parte da frente é repintada depois da ilha) ----------
  const dragoes = [];
  const fazerDragao = (o) => {
    const L = camada(W, H), N = 300, pos = th => [o.cx + o.rx * Math.cos(th), o.cy + o.ry * Math.sin(th) + (o.onda || 10) * Math.sin(4 * th + o.fase)];
    const amostras = [];
    for (let i = 0; i < N; i++) {
      const t = i / (N - 1), th = o.th0 + (o.th1 - o.th0) * t, p = pos(th), a = pos(th - 0.01), b = pos(th + 0.01), s = Math.sign(o.th1 - o.th0);
      let dx = (b[0] - a[0]) * s, dy = (b[1] - a[1]) * s; const m = Math.hypot(dx, dy); dx /= m; dy /= m;
      amostras.push({ t, th, p, d: [dx, dy], n: [-dy, dx], frente: Math.sin(th) > 0 ? 1 : 0 });
    }
    // pescoço dobrando: no fim do corpo a direção gira aos poucos até "olharPara" (a cabeça de perfil fica legível)
    if (o.olharPara) {
      const i0 = Math.floor(N * 0.86), alvo = o.olharPara, ma = Math.hypot(alvo[0], alvo[1]);
      const passos = amostras.map((s, i) => i ? Math.hypot(s.p[0] - amostras[i - 1].p[0], s.p[1] - amostras[i - 1].p[1]) : 0);   // medidos antes de mexer
      for (let i = i0 + 1; i < N; i++) {
        const k = (i - i0) / (N - 1 - i0), sk = k * k * (3 - 2 * k), ant = amostras[i - 1], d0 = amostras[i0].d;
        let dx = d0[0] * (1 - sk) + alvo[0] / ma * sk, dy = d0[1] * (1 - sk) + alvo[1] / ma * sk; const m = Math.hypot(dx, dy); dx /= m; dy /= m;
        const passo = passos[i] || 0.6;
        amostras[i].d = [dx, dy]; amostras[i].n = [-dy, dx]; amostras[i].p = [ant.p[0] + dx * passo, ant.p[1] + dy * passo];
      }
    }
    // dorso para fora da volta
    const s0 = amostras[0], fora = (s0.n[0] * (s0.p[0] - o.cx) + s0.n[1] * (s0.p[1] - o.cy)) > 0 ? 1 : -1;
    for (const a of amostras) { a.n = [a.n[0] * fora, a.n[1] * fora]; if (o.cabecaNaFrente && a.t > 0.86) a.frente = 1; if (o.caudaAtras && a.t < o.caudaAtras) a.frente = 0; }   // cabeça saindo por cima do que estiver na frente
    const C = o.cores;
    amostras.forEach((a, i) => {   // corpo: discos da cauda para a cabeça
      let r = 1.4 + 5.2 * Math.pow(a.t, 0.5); if (a.t > 0.95) r *= 0.85;
      const R = Math.ceil(r);
      for (let dy = -R; dy <= R; dy++) for (let dx = -R; dx <= R; dx++) {
        if (dx * dx + dy * dy > r * r) continue;
        const s = (dx * a.n[0] + dy * a.n[1]) / r, luz = -(dx * 0.7 + dy * 0.7) / r;
        let c;
        if (s < -0.42) c = (i % 3 === 0) ? C.barriga[1] : C.barriga[0];                       // barriga em gomos
        else { let k = s > 0.45 ? 2 : 1; if (luz > 0.35) k++; if (luz < -0.45) k--; if ((i + Math.round(s * 3)) % 4 === 0 && s > -0.3) k--; c = C.corpo[clamp(k, 0, 3)]; }   // escamas em fileiras
        L.set(a.p[0] + dx, a.p[1] + dy, c, 255, a.frente);
      }
      if (i % 9 === 0 && a.t > 0.08 && a.t < 0.9) {   // barbatanas do dorso
        const len = 2 + r * 0.45; for (let k = 0; k <= len; k++) { const bx = a.p[0] + a.n[0] * (r + k) - a.d[0] * k * 0.6, by = a.p[1] + a.n[1] * (r + k) - a.d[1] * k * 0.6; L.set(bx, by, k > len - 1.5 ? C.barbatana[1] : C.barbatana[0], 255, a.frente); }
      }
    });
    for (const tp of [0.3, 0.62]) {   // patas com garras
      const a = amostras[Math.round(tp * (N - 1))], r = 1.4 + 5.2 * Math.pow(a.t, 0.5);
      for (let k = 0; k <= 4; k++) L.set(a.p[0] - a.n[0] * (r + k) + a.d[0] * k * 0.6, a.p[1] - a.n[1] * (r + k) + a.d[1] * k * 0.6, C.corpo[1], 255, a.frente);
      const px = a.p[0] - a.n[0] * (r + 5) + a.d[0] * 3, py = a.p[1] - a.n[1] * (r + 5) + a.d[1] * 3;
      for (const g of [-1, 0, 1]) L.set(px + a.d[0] * 1.2 + a.n[0] * g, py + a.d[1] * 1.2 + a.n[1] * g, C.chifre, 255, a.frente);
    }
    { const a = amostras[0];   // tufo de fogo na ponta da cauda
      for (let k = 0; k < 7; k++) for (const g of [-1, 0, 1]) L.set(a.p[0] - a.d[0] * k + a.n[0] * g * (k * 0.45), a.p[1] - a.d[1] * k + a.n[1] * g * (k * 0.45), k > 4 ? C.barbatana[1] : C.barbatana[0], 255, a.frente); }
    // ---------- cabeça de perfil, em coordenadas locais (u = para a frente, v = para o alto da cabeça) ----------
    const a = amostras[N - 1], fr = a.frente, E = o.escalaCabeca || 1.6;
    let nh = [-a.d[1], a.d[0]]; if (nh[1] > 0) nh = [-nh[0], -nh[1]];   // o alto da cabeça aponta para cima na tela
    const hx = a.p[0] + a.d[0] * 5, hy = a.p[1] + a.d[1] * 5;
    const mundo = (u, v) => [hx + (u * a.d[0] + v * nh[0]) * E, hy + (u * a.d[1] + v * nh[1]) * E];
    const local = (x, y) => [((x - hx) * a.d[0] + (y - hy) * a.d[1]) / E, ((x - hx) * nh[0] + (y - hy) * nh[1]) / E];
    const pinta = fn => { for (let y = Math.floor(hy - 30); y <= hy + 30; y++) for (let x = Math.floor(hx - 30); x <= hx + 30; x++) { const [u, v] = local(x, y), c = fn(u, v); if (c) L.set(x, y, c, 255, fr); } };
    const linha = (u0, v0, u1, v1, c, passos = 24) => { for (let k = 0; k <= passos; k++) { const t = k / passos, [x, y] = mundo(u0 + (u1 - u0) * t, v0 + (v1 - v0) * t); L.set(x, y, typeof c === 'function' ? c(t) : c, 255, fr); } };
    const queixo = u => -0.6 - Math.max(0, u - 3.5) * 0.34;   // linha de cima da mandíbula: a boca abre para a frente
    // juba em chamas, voltada para trás
    for (let k = 0; k < 6; k++) { const v0 = 3 - k * 1.3, len = 4 + (k % 2) * 2;
      linha(-3, v0, -3 - len, v0 + 1.2 - k * 0.15, t => t > 0.6 ? C.barbatana[1] : C.barbatana[0], 10); linha(-3, v0 - 0.5, -2.5 - len, v0 + 0.6 - k * 0.15, C.barbatana[0], 10); }
    // chifres galhados (o do outro lado, mais escuro, atrás)
    linha(0.5, 3.2, -5, 8.6, C.corpo[0]); linha(-2.4, 5.6, -1.6, 8.2, C.corpo[0], 8);
    linha(-1, 3.4, -7.5, 7.8, C.chifre); linha(-1.4, 3.6, -7.6, 7.2, C.chifre); linha(-4, 5.3, -3.6, 8.6, C.chifre, 8); linha(-6, 6.8, -7.2, 9.4, C.chifre, 6);
    // barba embaixo da mandíbula
    for (let k = 0; k < 4; k++) linha(1.5 + k * 1.2, -2.6 - k * 0.2, -1 + k * 0.8, -6 - (k % 2), t => t > 0.5 ? C.barbatana[1] : C.barbatana[0], 10);
    pinta((u, v) => {
      const cranio = ((u + 0.5) / 5) ** 2 + ((v - 0.6) / 3.9) ** 2 <= 1;
      const focinho = u >= 2 && u <= 10 && v >= -0.5 && v <= 2.9 - (u - 2) * 0.12;
      const nariz = (u - 9.6) ** 2 + (v - 2.3) ** 2 <= 2.6;
      const q = queixo(u), mand = u >= 0.5 && u <= 9 && v <= q && v >= q - 1.8 - (u < 3 ? (3 - u) * 0.5 : 0);
      const boca = u >= 3.5 && u <= 9.8 && v > q && v < -0.4;
      if (!cranio && !focinho && !nariz && !mand && !boca) return null;
      if (boca) return (Math.abs(u - 5) < 0.5 || Math.abs(u - 7.6) < 0.5) && v > -1.4 ? [255, 255, 240] : [150, 30, 40];   // presas de cima e boca vermelha
      if (mand) return (Math.abs(u - 6.3) < 0.5 && v > q - 0.7) ? [255, 255, 240] : v < q - 1.1 ? C.barriga[1] : C.barriga[0];   // presa de baixo e mandíbula clara
      const de = Math.hypot((u - 2) / 1.25, v - 1.55);   // olho: branco, íris dourada e pupila para a frente
      if (de < 1) return u > 2.35 ? [24, 12, 12] : v > 1.6 ? [255, 255, 236] : [255, 214, 90];
      if (v > 2.2 && v < 3.3 && u > 0.2 && u < 4.2) return C.barbatana[u > 2 ? 1 : 0];   // sobrancelha de fogo
      if (nariz && Math.hypot(u - 10, v - 2.2) < 0.6) return C.contorno;               // narina
      const luz = -((u * a.d[0] + v * nh[0]) + (u * a.d[1] + v * nh[1]));
      let k = v < 0.3 ? 1 : 2; if (luz > 3) k++; if (u > 3 && v > 2) k = 3; if (u < -2 && v < 0) k = 1;
      return C.corpo[clamp(k, 0, 3)];
    });
    for (let k = 0; k < 3; k++) linha(-0.5, -0.5 - k * 0.9, -3.8, -1.2 - k * 1.4, C.barbatana[k % 2], 8);   // babado da bochecha
    contornar(L, C.contorno);
    // bigodes compridos saindo do focinho
    for (const [sv, curva] of [[1.5, 1], [0.4, -1]]) for (let k = 0; k < 26; k++) { const [x, y] = mundo(9.5 - k * 0.9, sv + Math.sin(k * 0.35) * 1.8 * curva - k * 0.12); L.set(x, y, k > 18 ? C.barbatana[1] : C.chifre, k > 18 ? 170 : 255, fr); }
    dragoes.push({ L, cabeca: mundo(15, 1), dir: a.d });
  };
  const AZUL = { corpo: [[22, 54, 104], [44, 104, 168], [84, 160, 210], [160, 218, 240]], barriga: [[244, 228, 176], [204, 176, 120]], barbatana: [[230, 70, 52], [255, 160, 90]], chifre: [[246, 236, 206]][0], contorno: [12, 24, 52] };
  const DOURADO = { corpo: [[136, 72, 22], [206, 134, 40], [244, 190, 70], [255, 236, 150]], barriga: [[255, 244, 210], [230, 200, 150]], barbatana: [[196, 40, 36], [250, 110, 60]], chifre: [[255, 250, 230]][0], contorno: [70, 30, 12] };
  fazerDragao({ cx: 356, cy: 112, rx: 112, ry: 32, fase: 0.6, th0: -0.15 * Math.PI, th1: 0.92 * Math.PI, onda: 9, cores: AZUL });
  fazerDragao({ cx: 352, cy: 104, rx: 100, ry: 44, fase: 2.1, th0: 1.15 * Math.PI, th1: 1.79 * Math.PI, onda: 11, cabecaNaFrente: true, olharPara: [1, 0.75], cores: DOURADO });
  const ordem = [dragoes[1], dragoes[0]];   // o azul por último: a cauda do dourado passa por baixo da cabeça dele
  for (const d of ordem) compor(T, d.L);   // tudo; a frente volta por cima da ilha

  // ---------- ilhas ----------
  function ilha(L, cx, cy, w, o = {}) {
    const rx = w / 2, ry = Math.max(3, Math.round(w * 0.15)), prof = o.prof || w * 0.72, s = o.s || 0;
    const frente = x => cy + ry * Math.sqrt(Math.max(0, 1 - ((x - cx) / rx) ** 2));
    for (let x = Math.round(cx - rx); x <= cx + rx; x++) {   // rocha em camadas, luz da esquerda
      const nx = (x - cx) / rx; if (Math.abs(nx) > 1) continue;
      const yT = frente(x), fundo = cy + prof * Math.pow(1 - nx * nx, 0.85) * (0.78 + 0.38 * h(x / 3, 7, s));
      for (let y = Math.floor(yT) - 1; y <= fundo; y++) {
        const k = (y - yT) / (fundo - yT + 0.01), faixa = Math.floor((y + h(x / 5, y / 4, 3 + s) * 3) / 4) % 2;
        let i = nx < -0.35 ? 3 : nx > 0.45 ? 1 : 2; if (faixa) i--; if (k > 0.7) i--; if (k < 0.14) i--;
        if (h(x / 2, y / 6, 9 + s) < 0.05) i = 0;   // rachaduras
        L.set(x, y, ROCHA[clamp(i, 0, 4)]);
      }
    }
    for (let y = cy - ry; y <= cy + ry; y++) for (let x = Math.round(cx - rx); x <= cx + rx; x++) {   // topo de grama
      const nx = (x - cx) / rx, ny = (y - cy) / ry, d = nx * nx + ny * ny; if (d > 1) continue;
      let c = (nx < -0.15 && ny < 0.2) ? GRAMA[3] : ny < 0.35 ? GRAMA[2] : GRAMA[1];
      if (h(x, y, 11 + s) < 0.12) c = GRAMA[1]; if (d > 0.82 && ny > 0) c = GRAMA[0];
      L.set(x, y, c);
    }
    for (let x = Math.round(cx - rx + 1); x < cx + rx; x++) if (h(x, 2, s) < 0.4) { const n = 1 + Math.floor(h(x, 3, s) * 4); for (let j = 0; j < n; j++) L.set(x, frente(x) + 1 + j, j === n - 1 ? GRAMA[0] : GRAMA[1]); }   // grama caindo pela borda
    for (let i = 0; i < w / 9; i++) {   // raízes penduradas
      const x0 = cx - rx * 0.8 + h(i, 5, s) * rx * 1.6, len = 6 + h(i, 6, s) * 12, y0 = frente(x0) + 4;
      for (let k = 0; k < len; k++) L.set(x0 + Math.round(Math.sin(k * 0.5 + i) * 0.8), y0 + k + prof * 0.15, ROCHA[0], 220 - k * 8);
    }
    for (const cf of (o.cascatas || [])) {   // cascatas caindo nas nuvens
      const x0 = Math.round(cx + cf * rx), yT = Math.round(frente(x0)), ate = 252;   // some dentro das nuvens
      for (let y = yT; y < ate; y++) for (let k = 0; k < 3; k++) {
        const c = ((y + k * 3) % 6 < 2) ? [252, 252, 255] : k === 2 ? [150, 180, 226] : [200, 222, 246];
        L.set(x0 + k + Math.round(Math.sin(y * 0.15) * 0.6), y, c, y > ate - 30 ? 255 * (ate - y) / 30 : 255);
      }
    }
    return frente;
  }
  // ---------- construções em 3/4 ----------
  // Cada prédio é montado em 3D (X para a direita, Z para o fundo, A para cima) e projetado com o fundo subindo
  // para a direita: aparecem a frente, o lado direito e o alto (regra do Pedro). Luz de cima/esquerda: alto
  // claro, frente média, lado escuro. Telhados de quatro águas com o beiral erguido nas pontas.
  function poli(L, pts, cor) {   // preenche um polígono (teste no centro do pixel)
    const xs = pts.map(p => p[0]), ys = pts.map(p => p[1]);
    for (let y = Math.floor(Math.min(...ys)); y <= Math.ceil(Math.max(...ys)); y++) for (let x = Math.floor(Math.min(...xs)); x <= Math.ceil(Math.max(...xs)); x++) {
      const px = x + 0.5, py = y + 0.5; let dentro = false;
      for (let i = 0, j = pts.length - 1; i < pts.length; j = i++) {
        const [xi, yi] = pts[i], [xj, yj] = pts[j];
        if ((yi > py) !== (yj > py) && px < (xj - xi) * (py - yi) / (yj - yi) + xi) dentro = !dentro;
      }
      if (dentro) { const c = typeof cor === 'function' ? cor(x, y) : cor; if (c) L.set(x, y, c); }
    }
  }
  function obra(L, bx, by) {
    const P = (X, Z, A) => [bx + X + Z * 0.5, by - A - Z * 0.5];
    const reta = (a, b, c) => { const n = Math.max(1, Math.ceil(Math.max(Math.abs(b[0] - a[0]), Math.abs(b[1] - a[1])))); for (let k = 0; k <= n; k++) L.set(a[0] + (b[0] - a[0]) * k / n, a[1] + (b[1] - a[1]) * k / n, c); };
    const O = { P, reta };
    O.caixa = (x0, x1, z0, z1, a0, a1, c) => {
      if (c.alto) poli(L, [P(x0, z0, a1), P(x1, z0, a1), P(x1, z1, a1), P(x0, z1, a1)], c.alto);
      poli(L, [P(x1, z0, a0), P(x1, z1, a0), P(x1, z1, a1), P(x1, z0, a1)], c.lado);
      poli(L, [P(x0, z0, a0), P(x1, z0, a0), P(x1, z0, a1), P(x0, z0, a1)], c.frente);
    };
    // paredes de madeira vermelha: colunas, treliça acesa por dentro, faixa pintada sob o beiral, porta
    O.paredes = (x0, x1, z0, z1, a0, a1, porta) => {
      const larg = x1 - x0, alto = a1 - a0, xl = bx + x0 + z0 * 0.5, yb0 = by - a0 - z0 * 0.5;
      return {
        frente: (x, y) => {
          const u = Math.round(x - xl), v = Math.round(yb0 - y);
          if (v >= alto - 1) return (u % 3 === 1) ? [244, 196, 92] : [36, 96, 104];
          if (v <= 0) return [92, 40, 44];
          if (porta && Math.abs(u - larg / 2) <= 2.5 && v < alto - 2) return Math.abs(u - larg / 2) < 0.6 ? [60, 12, 16] : ((u + v) % 3 === 0 ? [240, 190, 90] : [112, 20, 24]);
          const col = ((u % 6) + 6) % 6;
          if (col === 0) return [110, 22, 26];
          if (col === 1) return VERM[3];
          if (v >= Math.max(2, alto * 0.4)) return ((u + v) % 2 === 0) ? [255, 206, 112] : [96, 30, 30];
          return VERM[2];
        },
        lado: (x, y) => {
          const v = Math.round((by - a0 - (x - bx - x1)) - y), zz = 2 * (x + 0.5 - bx - x1) - z0;
          if (v >= alto - 1) return [22, 64, 72];
          if (v <= 0) return [70, 30, 36];
          if (Math.abs(zz - (z1 - z0) / 2) < 1.6 && v >= Math.max(2, alto * 0.4)) return [206, 146, 84];
          return (Math.round(zz) % 6 === 0) ? [80, 16, 20] : VERM[1];
        },
      };
    };
    // telhado: beiral (bx0..bx1, bz0..bz1) na altura a; sobe "alt"; recuo = quanto o topo entra (vazio = quatro águas)
    O.telhado = (x0, x1, z0, z1, a, o) => {
      const b = o.beiral, ex0 = x0 - b, ex1 = x1 + b, ez0 = z0 - b, ez1 = z1 + b, C = o.cores;
      const iz = o.recuo != null ? o.recuo : (ez1 - ez0) / 2;
      let tx0 = ex0 + iz, tx1 = ex1 - iz; if (tx1 < tx0) tx0 = tx1 = (ex0 + ex1) / 2;
      const tz0 = ez0 + iz, tz1 = ez1 - iz, at = a + o.alt;
      const ergue = t => (o.curva ?? 2) * Math.pow(Math.abs(2 * t - 1), 3);
      const bf = [], bl = [];
      for (let k = 0; k <= 20; k++) { const t = k / 20, p = P(ex0 + (ex1 - ex0) * t, ez0, a); bf.push([p[0], p[1] - ergue(t)]); }
      for (let k = 0; k <= 12; k++) { const t = k / 12, p = P(ex1, ez0 + (ez1 - ez0) * t, a); bl.push([p[0], p[1] - ergue(t)]); }
      const T0 = P(tx0, tz0, at), T1 = P(tx1, tz0, at), T2 = P(tx1, tz1, at), T3 = P(tx0, tz1, at);
      poli(L, [P(ex0, ez1, a), P(ex1, ez1, a), T2, T3], C[3]);
      poli(L, [P(ex0, ez0, a), P(ex0, ez1, a), T3, T0], C[3]);
      if (o.recuo != null) poli(L, [T0, T1, T2, T3], C[2]);
      poli(L, [...bl, T2, T1], (x, y) => ((x - y) % 3 === 0) ? C[0] : C[1]);   // água do lado: sombra
      const meio = (T0[0] + T1[0]) / 2 - 2;
      poli(L, [...bf, T1, T0], (x, y) => {   // água da frente: canais de telha, mais clara à esquerda
        if (((y - Math.round(T0[1])) % 3) === 2) return C[2];
        return (x % 2) ? (x < meio ? C[3] : C[2]) : (x < meio ? C[4] : C[3]);
      });
      for (let k = 0; k < bf.length - 1; k++) O.reta(bf[k], bf[k + 1], C[0]);   // pingadeira
      for (let k = 0; k < bl.length - 1; k++) O.reta(bl[k], bl[k + 1], C[0]);
      O.reta(bf[0], T0, C[4]); O.reta(bf[bf.length - 1], T1, C[2]);           // espigões
      O.reta(T0, T1, C[1]);                                                      // cumeeira
      const pf = bf[0], pd = bf[bf.length - 1], pt = bl[bl.length - 1];        // pontas erguidas
      L.set(pf[0] - 1, pf[1] - 1, C[4]); L.set(pf[0] - 2, pf[1] - 2, C[4]);
      L.set(pd[0] + 1, pd[1] - 1, C[3]); L.set(pd[0] + 2, pd[1] - 2, C[3]);
      L.set(pt[0] + 1, pt[1] - 1, C[2]);
      if (o.recuo == null && tx1 > tx0) { L.set(T0[0] - 1, T0[1] - 1, C[4]); L.set(T0[0] - 1, T0[1] - 2, C[4]); L.set(T1[0] + 1, T1[1] - 1, C[3]); L.set(T1[0] + 1, T1[1] - 2, C[3]); }
      return { topo: at, cantos: [pf, pd] };
    };
    O.lanterna = (p) => { const [x, y] = [Math.round(p[0]), Math.round(p[1])];
      for (const [a, c] of [[-1, 60], [1, 60]]) L.set(x + a, y + 2, [255, 190, 90], c);
      L.set(x, y + 1, [250, 200, 90]); L.set(x, y + 2, [226, 54, 42]); L.set(x, y + 3, [190, 36, 34]); L.set(x, y + 4, [250, 200, 90]); };
    return O;
  }
  function palacio(L, bx, by) {   // salão do trono da Ilha Fênix: plataforma, escada, dois telhados dourados
    const O = obra(L, bx, by);
    O.caixa(-28, 28, 0, 20, 0, 4, PEDRAS);
    O.caixa(-7, 7, -2.5, 0, 0, 3, PEDRAS); O.caixa(-7, 7, -5, -2.5, 0, 1.5, PEDRAS);
    O.caixa(-24, 24, 3, 17, 4, 15, O.paredes(-24, 24, 3, 17, 4, 15, true));
    const r1 = O.telhado(-24, 24, 3, 17, 15, { beiral: 5, alt: 4, recuo: 4, cores: OUROT });
    O.caixa(-15, 15, 6, 14, 19, 25, O.paredes(-15, 15, 6, 14, 19, 25, false));
    O.telhado(-15, 15, 6, 14, 25, { beiral: 6, alt: 9, cores: OUROT, curva: 3 });
    for (const p of r1.cantos) O.lanterna(p);
  }
  function pagode(L, bx, by, C) {   // cinco andares, cada um menor, com saia de telhado
    const O = obra(L, bx, by);
    O.caixa(-9, 9, 0, 16, 0, 2, PEDRAS);
    let a = 2;
    for (let k = 0; k < 5; k++) {
      const w = Math.round(7 * Math.pow(0.85, k) * 2) / 2, alto = k === 0 ? 6 : 4;
      O.caixa(-w, w, 8 - w, 8 + w, a, a + alto, O.paredes(-w, w, 8 - w, 8 + w, a, a + alto, k === 0));
      a += alto;
      if (k < 4) { const r = O.telhado(-w, w, 8 - w, 8 + w, a, { beiral: 3, alt: 3, recuo: 3, cores: C }); if (k === 0) for (const p of r.cantos) O.lanterna(p); a += 3; }
      else { O.telhado(-w, w, 8 - w, 8 + w, a, { beiral: 3, alt: 7, cores: C }); a += 7; }
    }
    const [sx, sy] = O.P(0, 8, a);   // agulha dourada com anéis
    for (let k = 0; k < 6; k++) L.set(sx, sy - k, k % 2 ? C[4] : C[2]);
    L.set(sx, sy - 6, [255, 120, 70]);
  }
  function pavilhao(L, bx, by, dois) {   // pavilhão de telhado de jade das ilhas menores
    const O = obra(L, bx, by);
    O.caixa(-11, 11, 0, 9, 0, 2, PEDRAS);
    O.caixa(-8, 8, 2, 7, 2, 8, O.paredes(-8, 8, 2, 7, 2, 8, true));
    if (dois) {
      O.telhado(-8, 8, 2, 7, 8, { beiral: 3, alt: 3, recuo: 3, cores: JADET });
      O.caixa(-5, 5, 3, 6, 11, 16, O.paredes(-5, 5, 3, 6, 11, 16, false));
      O.telhado(-5, 5, 3, 6, 16, { beiral: 3, alt: 5, cores: JADET });
    } else O.telhado(-8, 8, 2, 7, 8, { beiral: 4, alt: 6, cores: JADET, curva: 2.5 });
  }

  // ---------- árvores: bordo vermelho (wutong) em tufos com volume e pinheiro de almofadas ----------
  function sombraChao(L, x, yb, larg) { for (let i = -larg; i <= larg; i++) { L.set(x + i, yb, GRAMA[0], 150); if (Math.abs(i) < larg - 1) L.set(x + i, yb + 1, GRAMA[0], 90); } }
  function arvore(L, x, yb, tam, s) {
    sombraChao(L, x + 1, yb, Math.round(tam * 0.6));
    const tronco = (a, b) => { const n = Math.ceil(Math.hypot(b[0] - a[0], b[1] - a[1])); for (let k = 0; k <= n; k++) { const px = a[0] + (b[0] - a[0]) * k / n, py = a[1] + (b[1] - a[1]) * k / n; L.set(px, py, [100, 56, 44]); L.set(px + 1, py, [60, 30, 32]); } };
    tronco([x, yb], [x, yb - tam * 0.7]); tronco([x, yb - tam * 0.55], [x - tam * 0.4, yb - tam * 0.95]); tronco([x, yb - tam * 0.65], [x + tam * 0.4, yb - tam * 1.0]);
    const cy = yb - tam * 1.15, tufos = [[-0.05, -0.62, 0.33], [-0.18, -0.3, 0.42], [0.26, -0.34, 0.38], [-0.46, 0.1, 0.38], [0.46, 0.08, 0.36], [0.02, 0.06, 0.42]];
    for (const [ox, oy, rr] of tufos) {
      const cx = x + 0.5 + ox * tam, cyy = cy + oy * tam, r = rr * tam * (0.9 + 0.2 * h(ox * 9, oy * 9, s));
      for (let py = Math.floor(cyy - r - 1); py <= cyy + r + 1; py++) for (let px = Math.floor(cx - r - 1); px <= cx + r + 1; px++) {
        const dx = (px + 0.5 - cx) / r, dy = (py + 0.5 - cyy) / r; if (dx * dx + dy * dy > 1 + (h(px, py, s) - 0.5) * 0.45) continue;
        const l = -(dx * 0.6 + dy * 0.8) + (h(px, py, s + 3) - 0.5) * 0.5 - (px - x) / tam * 0.15;
        L.set(px, py, FOLHA[l > 0.5 ? 3 : l > -0.05 ? 2 : l > -0.6 ? 1 : 0]);
      }
    }
  }
  function pinheiro(L, x, yb, tam, s) {
    sombraChao(L, x + 1, yb, Math.round(tam * 0.55));
    const alto = tam * 1.5, tx = t => x + Math.sin(t * 2.6 + s) * tam * 0.16;
    for (let k = 0; k <= alto; k++) { const t = k / alto; L.set(tx(t), yb - k, [108, 72, 62]); L.set(tx(t) + 1, yb - k, [64, 40, 44]); }
    for (let j = 0; j < 4; j++) {
      const t = 0.42 + j * 0.19, py0 = yb - alto * t, lado = j === 3 ? 0 : (j % 2 ? 1 : -1);
      const pcx = tx(t) + lado * tam * 0.3, rx = tam * (0.62 - j * 0.1) + 1, ry = tam * 0.16 + 1;
      for (let k = 0; k <= Math.abs(pcx - tx(t)); k++) L.set(tx(t) + Math.sign(lado) * k, py0 + 1 - k * 0.3, [92, 60, 54]);   // galho
      for (let py = Math.floor(py0 - ry - 1); py <= py0 + ry + 1; py++) for (let px = Math.floor(pcx - rx - 1); px <= pcx + rx + 1; px++) {
        const dx = (px + 0.5 - pcx) / rx, dy = (py + 0.5 - py0) / ry; if (dx * dx + dy * dy > 1 + (h(px, py, s + j) - 0.5) * 0.5) continue;
        let k = dy < -0.35 ? 3 : dy < 0.25 ? 2 : 1; if (dy > 0.65) k = 0; if (dx < -0.3 && dy < 0.2) k = Math.min(3, k + 1);
        if ((px + py * 2) % 4 === 0 && k > 1) k--;   // tufos de agulhas
        L.set(px, py, PINHO[k]);
      }
    }
  }

  // ilhas menores (na frente da parte de trás dos dragões: o dourado passa por trás da ilha da esquerda) e as ilhotas de baixo
  const L1 = camada(W, H);
  ilha(L1, 262, 64, 44, { s: 3, cascatas: [-0.3] });
  pinheiro(L1, 247, 63, 6, 5); pavilhao(L1, 265, 67, false);
  ilha(L1, 452, 74, 40, { s: 4, cascatas: [0.2] });
  pavilhao(L1, 459, 78, true);
  ilha(L1, 226, 186, 26, { s: 5 }); arvore(L1, 226, 185, 8, 8);
  ilha(L1, 30, 214, 34, { s: 6 }); pinheiro(L1, 27, 213, 7, 9);
  contornar(L1, [44, 26, 50]); compor(T, L1);

  // Ilha Fênix (desenhada de trás para a frente, pela base de cada coisa: nada fica enfiado em nada)
  const L2 = camada(W, H), FX = 356, FY = 122;
  ilha(L2, FX, FY, 150, { s: 1, prof: 112, cascatas: [-0.62, 0.55] });
  pinheiro(L2, 293, 114, 8, 2);
  pagode(L2, 404, 117, OUROT);
  palacio(L2, 346, 128);
  arvore(L2, 300, 129, 10, 4);
  arvore(L2, 420, 130, 8, 3);
  arvore(L2, 328, 141, 7, 6);
  contornar(L2, [48, 24, 40]); compor(T, L2);

  // nuvens da frente cobrem o pé das ilhas
  nuvens(222, [[255, 238, 220], [250, 210, 200], [230, 176, 186], [204, 144, 170], [182, 124, 160]], 2, 26);
  nuvens(242, [[255, 246, 232], [252, 218, 210], [232, 180, 192], [204, 146, 176], [176, 116, 156]], 3, 30);
  nuvens(260, [[255, 250, 240], [254, 224, 216], [236, 186, 198], [208, 150, 180], [186, 128, 166]], 4, 36);

  // a parte da frente dos dragões passa por cima da ilha
  for (const d of ordem) compor(T, d.L, true);

  // pérola flamejante na frente do dragão azul
  { const [px, py] = dragoes[0].cabeca;
    for (let k = 0; k < 12; k++) { const a = k / 12 * Math.PI * 2, r = 5 + (k % 2) * 2; T.set(px + Math.cos(a) * r, py + Math.sin(a) * r - 1, k % 2 ? [255, 150, 70] : [255, 90, 50], 230); }
    for (let y = -3; y <= 3; y++) for (let x = -3; x <= 3; x++) { const d = Math.hypot(x, y); if (d > 3.3) continue; T.set(px + x, py + y, d > 2.4 ? [120, 170, 230] : (x + y < -1 ? [255, 255, 255] : [200, 230, 255])); }
  }

  // grous voando
  for (const [gx, gy, s] of [[214, 26, 1], [228, 34, 1], [300, 16, -1], [430, 132, 1], [442, 140, 1]]) {
    for (const [a, b, c] of [[-3, -2, [30, 26, 40]], [-2, -1, [250, 248, 240]], [-1, 0, [250, 248, 240]], [0, 0, [250, 248, 240]], [1, 0, [250, 248, 240]], [2, -1, [250, 248, 240]], [3, -2, [30, 26, 40]]]) T.set(gx + a * s, gy + b, c);
    T.set(gx + 2 * s, gy + 1, [220, 40, 40]);
  }
  // faíscas de Qi e brasas da fênix
  for (let i = 0; i < 54; i++) {
    const x = B.hash(i, 51) % W, y = 40 + B.hash(i, 52) % 190, perto = Math.hypot(x - AX, y - AY) < 110, c = perto ? (i % 2 ? [255, 214, 120] : [255, 140, 80]) : (i % 3 ? [180, 240, 210] : [255, 226, 140]);
    T.set(x, y, c, 230); for (const [a, b] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) T.set(x + a, y + b, c, 70);
  }
  return T;
};

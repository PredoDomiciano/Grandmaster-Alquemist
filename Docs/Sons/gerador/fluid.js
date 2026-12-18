// Ponte entre o gerador (Node) e o FluidSynth: escreve as notas num arquivo MIDI, manda o
// FluidSynth tocar com os instrumentos gravados do SoundFont (GeneralUser GS) e lê o .wav de volta
// para tratar aqui (eco, volume, loop). Instalação (fora do projeto, 18/12):
//   C:\Users\User\Ferramentas\Som\fluidsynth\...\bin\fluidsynth.exe  (FluidSynth 2.6.4, LGPL)
//   C:\Users\User\Ferramentas\Som\soundfonts\GeneralUser-GS.sf2     (GeneralUser GS 2.0.3, uso livre)
// Em outro computador: variáveis de ambiente FLUIDSYNTH e SOUNDFONT com os caminhos.
const fs = require('fs'), path = require('path'), os = require('os');
const { execFileSync } = require('child_process');

const RAIZ = 'C:/Users/User/Ferramentas/Som';
const FLUID = process.env.FLUIDSYNTH || path.join(RAIZ, 'fluidsynth/fluidsynth-v2.6.4-win10-x64-cpp11/bin/fluidsynth.exe');
const SF2 = process.env.SOUNDFONT || path.join(RAIZ, 'soundfonts/GeneralUser-GS.sf2');
const SR = 44100, PPQ = 480;

// ---------- instrumentos (banco, programa) do GeneralUser GS ----------
const INST = {
  piano: [0, 0], celesta: [0, 8], glock: [0, 9], caixinha: [0, 10], vibrafone: [0, 11], marimba: [0, 12],
  sinos: [0, 14], dulcimer: [0, 15], violino: [0, 40], cello: [0, 42], contrabaixo: [0, 43], pizzicato: [0, 45], harpa: [0, 46],
  timpano: [0, 47], cordas: [0, 48], cordasLentas: [0, 49], coro: [0, 52], flauta: [0, 73], flautaPa: [0, 75],
  shakuhachi: [0, 77], ocarina: [0, 79], sitar: [0, 104], shamisen: [0, 106], koto: [0, 107], kalimba: [0, 108],
  agogo: [0, 113], woodblock: [0, 115], taiko: [0, 116], tomMelodico: [0, 117], pratoReverso: [0, 119], sopro: [0, 121],
  pads: [0, 89], padQuente: [0, 89], padHalo: [0, 94], padVarredura: [0, 95], padNovaEra: [0, 88],
  sinosVento: [5, 124], passos: [5, 126], riacho: [4, 122], bolhas: [5, 122], vento: [3, 122], chuva: [1, 122],
  kotoTaisho: [8, 107], sinoTorre: [11, 14], carrilhao: [9, 14],
};
// percussão: canal 10 (índice 9); programa = kit (0 padrão, 48 orquestral, 56 efeitos)
const KIT = { padrao: 0, sala: 8, orquestral: 48, efeitos: 56 };

// ---------- escrita do MIDI ----------
function vlq(n) { const b = [n & 0x7f]; while ((n >>= 7)) b.unshift((n & 0x7f) | 0x80); return b; }
// Uma trilha = lista de eventos { t (em batidas), d: [bytes] }.
class Trilha {
  constructor(canal, inst, opc = {}) {
    this.c = canal; this.ev = [];
    if (canal === 9) this.ctrl(0, 0, 0), this.ev.push({ t: 0, o: 1, d: [0xC9, KIT[inst] ?? inst] });
    else { const [banco, prog] = Array.isArray(inst) ? inst : INST[inst]; this.ctrl(0, 0, banco); this.ctrl(0, 32, 0); this.ev.push({ t: 0, o: 1, d: [0xC0 | canal, prog] }); }
    this.ctrl(0, 7, opc.vol ?? 100); this.ctrl(0, 10, opc.pan ?? 64);
    this.ctrl(0, 91, opc.reverb ?? 40); this.ctrl(0, 93, opc.chorus ?? 0);
  }
  ctrl(t, cc, v) { this.ev.push({ t, o: 1, d: [0xB0 | this.c, cc, Math.max(0, Math.min(127, Math.round(v)))] }); return this; }
  // nota: tempo e duração em batidas; vel 1..127
  nota(t, n, dur, vel = 90) {
    this.ev.push({ t, o: 2, d: [0x90 | this.c, n, Math.max(1, Math.min(127, Math.round(vel)))] });
    this.ev.push({ t: t + dur, o: 0, d: [0x80 | this.c, n, 0] });
    return this;
  }
  // curva de controle (volume 7, expressão 11, ...) de a até b entre t0 e t1
  rampa(cc, t0, t1, a, b, passos = 16) { for (let k = 0; k <= passos; k++) this.ctrl(t0 + (t1 - t0) * k / passos, cc, a + (b - a) * k / passos); return this; }
  // pitch bend em semitons (faixa padrão ±2)
  curva(t, semitons) { const v = Math.max(0, Math.min(16383, Math.round(8192 + semitons / 2 * 8191))); this.ev.push({ t, o: 1, d: [0xE0 | this.c, v & 0x7f, v >> 7] }); return this; }
}
function escreverMidi(arquivo, trilhas, bpm, fimBatidas) {
  const pedacos = [];
  const tempo = Math.round(60000000 / bpm);
  const t0 = [0, 0xFF, 0x51, 0x03, (tempo >> 16) & 255, (tempo >> 8) & 255, tempo & 255];
  // fim: um controle sem efeito (CC 110) segura o arquivo até o fim da cauda
  const fimTick = Math.round(fimBatidas * PPQ);
  t0.push(...vlq(fimTick), 0xB0, 110, 0, 0, 0xFF, 0x2F, 0);
  pedacos.push(trilha(t0));
  for (const tr of trilhas) {
    const ev = tr.ev.map(e => ({ ...e, tick: Math.round(e.t * PPQ) })).sort((a, b) => a.tick - b.tick || a.o - b.o);
    const bytes = []; let ultimo = 0;
    for (const e of ev) { bytes.push(...vlq(e.tick - ultimo), ...e.d); ultimo = e.tick; }
    bytes.push(0, 0xFF, 0x2F, 0);
    pedacos.push(trilha(bytes));
  }
  const cab = Buffer.from([0x4d, 0x54, 0x68, 0x64, 0, 0, 0, 6, 0, 1, (pedacos.length >> 8) & 255, pedacos.length & 255, PPQ >> 8, PPQ & 255]);
  fs.writeFileSync(arquivo, Buffer.concat([cab, ...pedacos]));
}
function trilha(bytes) { const b = Buffer.alloc(8 + bytes.length); b.write('MTrk', 0); b.writeUInt32BE(bytes.length, 4); Buffer.from(bytes).copy(b, 8); return b; }

// ---------- tocar no FluidSynth ----------
// opc.sala 0..1 (tamanho da reverberação do próprio FluidSynth), opc.nivelReverb, opc.ganho
function tocar(trilhas, bpm, fimBatidas, opc = {}) {
  const tmp = fs.mkdtempSync(path.join(os.tmpdir(), 'fluid-'));
  const mid = path.join(tmp, 'x.mid'), wav = path.join(tmp, 'x.wav');
  escreverMidi(mid, trilhas, bpm, fimBatidas);
  execFileSync(FLUID, ['-ni', '-q', '-F', wav, '-r', String(SR), '-g', String(opc.ganho ?? 0.5),
    '-o', 'synth.reverb.room-size=' + (opc.sala ?? 0.6), '-o', 'synth.reverb.level=' + (opc.nivelReverb ?? 0.7),
    '-o', 'synth.reverb.width=' + (opc.largura ?? 0.8), '-o', 'synth.reverb.damp=' + (opc.amortece ?? 0.3),
    '-o', 'synth.chorus.active=' + (opc.chorus ? 1 : 0),
    SF2, mid], { stdio: 'pipe' });
  const som = lerWav(wav);
  fs.rmSync(tmp, { recursive: true, force: true });
  return som;
}

// ---------- .wav estéreo ----------
function lerWav(arquivo) {
  const d = fs.readFileSync(arquivo);
  let p = 12, fmt = null, dados = null;
  while (p < d.length) {
    const id = d.toString('ascii', p, p + 4), n = d.readUInt32LE(p + 4);
    if (id === 'fmt ') fmt = { tipo: d.readUInt16LE(p + 8), canais: d.readUInt16LE(p + 10), bits: d.readUInt16LE(p + 22) };
    if (id === 'data') dados = d.subarray(p + 8, p + 8 + n);
    p += 8 + n + (n & 1);
  }
  const passo = fmt.bits / 8, n = dados.length / passo / fmt.canais;
  const E = new Float32Array(n), D = new Float32Array(n);
  for (let i = 0; i < n; i++) for (let c = 0; c < fmt.canais; c++) {
    const o = (i * fmt.canais + c) * passo;
    const v = fmt.tipo === 3 ? dados.readFloatLE(o) : fmt.bits === 16 ? dados.readInt16LE(o) / 32768 : dados.readInt32LE(o) / 2147483648;
    if (c === 0) E[i] = v; if (c === 1 || fmt.canais === 1) D[i] = v;
  }
  return { E, D };
}
function gravarWav(arquivo, som) {
  const { E, D } = som, n = E.length, dados = Buffer.alloc(44 + n * 4);
  dados.write('RIFF', 0); dados.writeUInt32LE(36 + n * 4, 4); dados.write('WAVE', 8); dados.write('fmt ', 12);
  dados.writeUInt32LE(16, 16); dados.writeUInt16LE(1, 20); dados.writeUInt16LE(2, 22); dados.writeUInt32LE(SR, 24);
  dados.writeUInt32LE(SR * 4, 28); dados.writeUInt16LE(4, 32); dados.writeUInt16LE(16, 34); dados.write('data', 36); dados.writeUInt32LE(n * 4, 40);
  for (let i = 0; i < n; i++) {
    dados.writeInt16LE(Math.round(Math.max(-1, Math.min(1, E[i])) * 32767), 44 + i * 4);
    dados.writeInt16LE(Math.round(Math.max(-1, Math.min(1, D[i])) * 32767), 46 + i * 4);
  }
  fs.writeFileSync(arquivo, dados);
}

// ---------- tratamento ----------
const estereo = mono => ({ E: Float32Array.from(mono), D: Float32Array.from(mono) });
const mono = s => { const m = new Float32Array(s.E.length); for (let i = 0; i < m.length; i++) m[i] = (s.E[i] + s.D[i]) / 2; return m; };
function cortar(s, ini, fim) { const a = Math.round(ini * SR), b = fim == null ? s.E.length : Math.round(fim * SR); return { E: s.E.slice(a, b), D: s.D.slice(a, b) }; }
function pico(s) { let m = 0; for (let i = 0; i < s.E.length; i++) m = Math.max(m, Math.abs(s.E[i]), Math.abs(s.D[i])); return m; }
// volume médio (RMS) em dB
function rmsDb(s) { let q = 0; for (let i = 0; i < s.E.length; i++) q += s.E[i] * s.E[i] + s.D[i] * s.D[i]; return 10 * Math.log10(q / (2 * s.E.length) + 1e-12); }
function normalizar(s, picoDb = -1) { const m = pico(s), g = m > 0 ? Math.pow(10, picoDb / 20) / m : 1; for (let i = 0; i < s.E.length; i++) { s.E[i] *= g; s.D[i] *= g; } return s; }
// deixa no volume médio pedido sem passar do pico (para todas as músicas soarem iguais)
function nivelar(s, alvoRms = -18, picoDb = -1) {
  const g = Math.pow(10, (alvoRms - rmsDb(s)) / 20);
  for (let i = 0; i < s.E.length; i++) { s.E[i] *= g; s.D[i] *= g; }
  if (pico(s) > Math.pow(10, picoDb / 20)) { // limitador suave só nos picos
    const lim = Math.pow(10, picoDb / 20);
    for (let i = 0; i < s.E.length; i++) { s.E[i] = suave(s.E[i], lim); s.D[i] = suave(s.D[i], lim); }
  }
  return s;
}
function suave(v, lim) { const a = Math.abs(v), joelho = lim * 0.8; if (a <= joelho) return v; return Math.sign(v) * (joelho + (lim - joelho) * Math.tanh((a - joelho) / (lim - joelho))); }
// tira o silêncio do começo e do fim
function aparar(s, limiar = 0.001, folgaFim = 0.03) {
  let a = 0, b = s.E.length - 1;
  while (a < b && Math.abs(s.E[a]) < limiar && Math.abs(s.D[a]) < limiar) a++;
  while (b > a && Math.abs(s.E[b]) < limiar && Math.abs(s.D[b]) < limiar) b--;
  return { E: s.E.slice(Math.max(0, a - 20), Math.min(s.E.length, b + Math.round(folgaFim * SR))), D: s.D.slice(Math.max(0, a - 20), Math.min(s.D.length, b + Math.round(folgaFim * SR))) };
}
function bordas(s, ini = 0.002, fim = 0.03) {
  const ni = Math.round(ini * SR), nf = Math.round(fim * SR), n = s.E.length;
  for (let i = 0; i < ni && i < n; i++) { s.E[i] *= i / ni; s.D[i] *= i / ni; }
  for (let i = 0; i < nf && i < n; i++) { s.E[n - 1 - i] *= i / nf; s.D[n - 1 - i] *= i / nf; }
  return s;
}
// loop sem emenda: a cauda depois de 'duracao' volta somada por cima do começo (reverberação continua no loop)
function fecharLoop(s, duracao) {
  const n = Math.round(duracao * SR), E = s.E.slice(0, n), D = s.D.slice(0, n);
  for (let i = n; i < s.E.length; i++) { E[(i - n) % n] += s.E[i]; D[(i - n) % n] += s.D[i]; }
  return { E, D };
}
// mistura: partes = [som, emSeg, ganho]
function mixar(seg, ...partes) {
  const n = Math.round(seg * SR), E = new Float32Array(n), D = new Float32Array(n);
  for (const [s, em = 0, g = 1] of partes) {
    const o = Math.round(em * SR);
    for (let i = 0; i < s.E.length && o + i < n; i++) if (o + i >= 0) { E[o + i] += s.E[i] * g; D[o + i] += s.D[i] * g; }
  }
  return { E, D };
}
// aplica um efeito de mono (do sintese.js) nos dois canais
const cada = (s, f) => ({ E: f(Float32Array.from(s.E)), D: f(Float32Array.from(s.D)) });
// muda a altura (e a duração) reamostrando: semitons > 0 = mais agudo e mais curto
function transpor(s, semitons) {
  const r = Math.pow(2, semitons / 12), n = Math.floor(s.E.length / r), E = new Float32Array(n), D = new Float32Array(n);
  for (let i = 0; i < n; i++) { const p = i * r, k = Math.floor(p), f = p - k; E[i] = s.E[k] * (1 - f) + (s.E[k + 1] || 0) * f; D[i] = s.D[k] * (1 - f) + (s.D[k + 1] || 0) * f; }
  return { E, D };
}
const duracao = s => s.E.length / SR;

module.exports = { SR, INST, KIT, Trilha, tocar, lerWav, gravarWav, escreverMidi, estereo, mono, cortar, pico, rmsDb,
  normalizar, nivelar, aparar, bordas, fecharLoop, mixar, cada, transpor, duracao, FLUID, SF2 };

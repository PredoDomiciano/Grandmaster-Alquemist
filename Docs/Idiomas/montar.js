// Monta o dicionário que o jogo lê (Assets/Resources/Idiomas/en.txt) a partir de:
//   textos_pt.json  (gerado por extrair.js: todos os textos em português)
//   en.tsv          (as traduções: "código|texto em inglês", uma por linha; código = hash do texto em português)
// Rodar na raiz:  node Docs/Idiomas/extrair.js && node Docs/Idiomas/montar.js
// Também grava faltando.txt ("código|texto em português") com o que ainda não tem tradução.
// Na tradução: "\n" = quebra de linha; "=" sozinho = não traduzir (nome de objeto, desenho em letras...).
const fs = require('fs'), path = require('path');
const AQUI = __dirname, RAIZ = path.resolve(AQUI, '..', '..');

// FNV-1a de 32 bits em hexadecimal: o código de cada texto (não muda se a ordem da lista mudar)
function codigo(s) {
  let h = 0x811c9dc5;
  for (const ch of Buffer.from(s, 'utf8')) { h ^= ch; h = Math.imul(h, 0x01000193) >>> 0; }
  return h.toString(16).padStart(8, '0');
}
const esc = s => s.replace(/\\/g, '\\\\').replace(/\n/g, '\\n').replace(/\t/g, '\\t');
const desesc = s => s.replace(/\\(.)/g, (m, c) => c === 'n' ? '\n' : c === 't' ? '\t' : c);

const textos = JSON.parse(fs.readFileSync(path.join(AQUI, 'textos_pt.json'), 'utf8'));
const traducoes = new Map();
// en.tsv, en_2.tsv, en_3.tsv... (um arquivo por bloco traduzido)
for (const arq of fs.readdirSync(AQUI).filter(f => /^en(_\d+)?\.tsv$/.test(f))) {
  for (const linha of fs.readFileSync(path.join(AQUI, arq), 'utf8').split(/\r?\n/)) {
    const m = linha.match(/^([0-9a-f]{8})\|(.*)$/);
    if (m) traducoes.set(m[1], desesc(m[2]));
  }
}

// Combinações que os moldes genéricos do extra.tsv já traduzem (qualidade, mutante, pergaminho)
const COBERTO_POR_MOLDE = /^(Pílula .+ (Inferior|Comum|Superior|Perfeita)|.+ Mutante|Pergaminho: .+)$/;

const saida = [], faltando = [];
for (const t of textos) {
  const c = codigo(t.pt), en = traducoes.get(c);
  if (en === undefined) { if (!COBERTO_POR_MOLDE.test(t.pt)) faltando.push(c + '|' + esc(t.pt)); continue; }
  if (en === '=' || en === t.pt) continue;
  saida.push(esc(t.pt) + '\t' + esc(en));
}
// extra.tsv: traduções à mão ("pt|en"), por último (os moldes genéricos têm a menor prioridade)
const arqExtra = path.join(AQUI, 'extra.tsv');
if (fs.existsSync(arqExtra)) {
  for (const linha of fs.readFileSync(arqExtra, 'utf8').split(/\r?\n/)) {
    if (!linha.trim() || linha.startsWith('//')) continue;
    const i = linha.indexOf('|');
    if (i > 0) saida.push(esc(desesc(linha.slice(0, i))) + '\t' + esc(desesc(linha.slice(i + 1))));
  }
}
// moldes primeiro não importa: o jogo separa os moldes (com {0}) dos textos fixos
const dest = path.join(RAIZ, 'Assets', 'Resources', 'Idiomas');
fs.mkdirSync(dest, { recursive: true });
fs.writeFileSync(path.join(dest, 'en.txt'), '# Gerado por Docs/Idiomas/montar.js: não editar à mão (editar Docs/Idiomas/en.tsv)\n' + saida.join('\n') + '\n');
fs.writeFileSync(path.join(AQUI, 'faltando.txt'), faltando.join('\n') + '\n');
console.log('traduzidos:', saida.length, '| faltando:', faltando.length, '| total:', textos.length);
module.exports = { codigo };

// Extrai todos os textos em português que o jogo mostra, para o dicionário de tradução.
// Rodar na raiz do projeto:  node Docs/Idiomas/extrair.js
// Lê: scripts (menos Editor), assets (itens, plantas, receitas...) e textos dos prefabs/cenas.
// Saída: Docs/Idiomas/textos_pt.json  = [{ pt, origem, tipo }] (tipo: "fixo" ou "molde" para textos com {0}, {1}...)
// Os textos montados no código com $"...{x}..." viram "moldes": "Dia {0}" casa com "Dia 6".
const fs = require('fs'), path = require('path');
const RAIZ = path.resolve(__dirname, '..', '..');
const ASSETS = path.join(RAIZ, 'Assets');

function andar(d, filtro, saida = []) {
  for (const f of fs.readdirSync(d)) {
    const p = path.join(d, f), s = fs.statSync(p);
    if (s.isDirectory()) { if (!/[\\/](Editor|TextMesh Pro|Plugins|_Recovery)$/.test(p)) andar(p, filtro, saida); }
    else if (filtro(p)) saida.push(p);
  }
  return saida;
}

// Parece texto para pessoa ler (e não nome de objeto, caminho, chave de save...)?
function pareceTexto(s) {
  // tag vira espaço: "I<pos=235>Mochila" é "I Mochila", não uma palavra só
  const limpo = s.replace(/<[^>]+>/g, ' ').replace(/\{\d+\}/g, ' ').replace(/\s+/g, ' ').trim();
  if (limpo.length < 2) return false;
  if (/^[A-Za-z_][A-Za-z0-9_]*$/.test(limpo) && !/[áéíóúâêôãõçÁÉÍÓÚÂÊÔÃÕÇ]/.test(limpo)) {
    // uma palavra só: aceita só se for palavra portuguesa em maiúsculas/minúsculas comum (Vender, Comprar...)
    return /^[A-ZÁÉÍÓÚ][a-záéíóúâêôãõç]+$/.test(limpo) && !/^(Player|Enemy|Canvas|Image|Text|Button|Slider|Main|Default|Untagged|Water|Road|Grid|Ground|Resources|Sprites|Items|Mines|Masmorra|MainFarm|MainVillage|MainMenu|Floresta)$/.test(limpo);
  }
  if (/^[\w\/\\.\-]+\.(png|asset|json|txt|prefab|unity|wav|ogg)$/i.test(limpo)) return false;
  if (/^(Assets|Resources|Prints|Temp)\//.test(limpo)) return false;
  if (!/\s/.test(limpo) && /\./.test(limpo) && /^[A-Za-z.]+$/.test(limpo)) return false;   // desenho de pixel art em letras (.OjkjO.)
  if (/^[#0-9.,:;%+\-x×\s()\[\]/|]*$/.test(limpo)) return false;           // só números e símbolos
  if (/^[a-z]+(_[a-z0-9]+)+$/.test(limpo)) return false;                    // chave_de_save
  if (/^[A-Z][a-zA-Z]+[A-Z][a-zA-Z]*$/.test(limpo) && !/\s/.test(limpo)) return false;   // NomeDeObjeto
  return /[A-Za-záéíóúâêôãõç]{2,}/.test(limpo);
}

const textos = new Map();
function guardar(pt, origem, tipo = 'fixo') {
  pt = pt.replace(/\r/g, '');
  if (!pareceTexto(pt)) return;
  if (!textos.has(pt)) textos.set(pt, { pt, origem, tipo });
}

// ---------- scripts ----------
// Lê literais de C#: "normal", @"verbatim", $"interpolado" (vira molde com {0}, {1}...).
function literaisCs(fonte) {
  const res = [];
  let i = 0;
  while (i < fonte.length) {
    const c = fonte[i];
    if (c === '/' && fonte[i + 1] === '/') { while (i < fonte.length && fonte[i] !== '\n') i++; continue; }
    if (c === '/' && fonte[i + 1] === '*') { i = fonte.indexOf('*/', i + 2); if (i < 0) break; i += 2; continue; }
    if (c === '\'') { i += fonte[i + 1] === '\\' ? 4 : 3; continue; }
    let interp = false, verb = false, j = i;
    if (c === '$' || c === '@') {
      if (fonte[j] === '$') { interp = true; j++; }
      if (fonte[j] === '@') { verb = true; j++; }
      if (!interp && fonte[j] === '$') { interp = true; j++; }
      if (fonte[j] !== '"') { i++; continue; }
    } else if (c !== '"') { i++; continue; }
    // começo da linha (para pular Debug.Log e atributos)
    const iniLinha = fonte.lastIndexOf('\n', i) + 1, linha = fonte.slice(iniLinha, fonte.indexOf('\n', i) < 0 ? undefined : fonte.indexOf('\n', i));
    j++;   // depois da aspa
    let txt = '', partes = 0, prof = 0;
    while (j < fonte.length) {
      const d = fonte[j];
      if (verb && d === '"' && fonte[j + 1] === '"') { txt += '"'; j += 2; continue; }
      if (!verb && d === '\\') {
        const e = fonte[j + 1];
        txt += e === 'n' ? '\n' : e === 't' ? '\t' : e === '"' ? '"' : e === '\\' ? '\\' : e === 'u' ? String.fromCharCode(parseInt(fonte.substr(j + 2, 4), 16)) : e;
        j += e === 'u' ? 6 : 2; continue;
      }
      if (interp && d === '{') {
        if (fonte[j + 1] === '{') { txt += '{'; j += 2; continue; }
        // pula a expressão até o } correspondente (pode ter strings e chaves dentro)
        let k = j + 1; prof = 1;
        while (k < fonte.length && prof > 0) {
          if (fonte[k] === '"') { k++; while (k < fonte.length && fonte[k] !== '"') { if (fonte[k] === '\\') k++; k++; } }
          else if (fonte[k] === '{') prof++;
          else if (fonte[k] === '}') prof--;
          k++;
        }
        txt += '{' + (partes++) + '}';
        j = k; continue;
      }
      if (interp && d === '}' && fonte[j + 1] === '}') { txt += '}'; j += 2; continue; }
      if (d === '"') break;
      if (d === '\n' && !verb) break;
      txt += d; j++;
    }
    if (!/Debug\.Log|\[Header|\[Tooltip|\[MenuItem|\[CreateAssetMenu|Resources\.Load|PlayerPrefs\.|GameObject\.Find|\.Find\(|LoadScene|AddComponent|CompareTag|Shader\.Find|nameof/.test(linha))
      res.push({ txt, molde: partes > 0 });
    i = j + 1;
  }
  return res;
}

for (const f of andar(path.join(ASSETS, 'Scripts'), p => p.endsWith('.cs'))) {
  const rel = path.relative(RAIZ, f).replace(/\\/g, '/');
  if (/Player Controls\.cs$/.test(rel)) continue;   // gerado pelo Input System
  for (const { txt, molde } of literaisCs(fs.readFileSync(f, 'utf8'))) guardar(txt, rel, molde ? 'molde' : 'fixo');
}

// ---------- assets (ItemData, CropData, receitas, skins...) ----------
// campos de texto que aparecem na tela
const CAMPOS = /^\s+(itemName|nome|nomeExibido|descricao|description|titulo|dica|texto|nomeVisivel|nomePeixe|nomeReceita):\s*(.*)$/;
function valorYaml(v) {
  v = v.trim();
  if (v.startsWith('"')) {
    try { return JSON.parse(v.replace(/\\x([0-9A-Fa-f]{2})/g, (m, h) => '\\u00' + h).replace(/\\([^"\\\/bfnrtu])/g, '$1')); } catch (e) { return v.slice(1, -1); }
  }
  if (v.startsWith("'")) return v.slice(1, -1).replace(/''/g, "'");
  return v;
}
for (const f of andar(ASSETS, p => p.endsWith('.asset'))) {
  const linhas = fs.readFileSync(f, 'utf8').split('\n'), rel = path.relative(RAIZ, f).replace(/\\/g, '/');
  for (let k = 0; k < linhas.length; k++) {
    const m = linhas[k].match(CAMPOS);
    if (!m) continue;
    let v = m[2];
    // valor que continua na linha de baixo (YAML dobrado)
    while (k + 1 < linhas.length && /^\s{4,}\S/.test(linhas[k + 1]) && !/^\s+\w+:/.test(linhas[k + 1])) v += ' ' + linhas[++k].trim();
    guardar(valorYaml(v), rel);
  }
}

// ---------- prefabs e cenas (m_text dos TextMeshPro) ----------
for (const f of andar(ASSETS, p => /\.(prefab|unity)$/.test(p))) {
  const linhas = fs.readFileSync(f, 'utf8').split('\n'), rel = path.relative(RAIZ, f).replace(/\\/g, '/');
  for (let k = 0; k < linhas.length; k++) {
    const m = linhas[k].match(/^\s+m_text:\s*(.*)$/);
    if (!m) continue;
    let v = m[1];
    while (k + 1 < linhas.length && /^\s{4,}\S/.test(linhas[k + 1]) && !/^\s+m_\w+:/.test(linhas[k + 1])) v += ' ' + linhas[++k].trim();
    guardar(valorYaml(v), rel);
  }
}

const lista = [...textos.values()];
fs.writeFileSync(path.join(__dirname, 'textos_pt.json'), JSON.stringify(lista, null, 1));
const porOrigem = {};
for (const t of lista) { const o = t.origem.split('/').slice(0, 3).join('/'); porOrigem[o] = (porOrigem[o] || 0) + 1; }
console.log('textos:', lista.length, '| moldes:', lista.filter(t => t.tipo === 'molde').length, '| caracteres:', lista.reduce((s, t) => s + t.pt.length, 0));
console.log(Object.entries(porOrigem).sort((a, b) => b[1] - a[1]).slice(0, 30).map(([o, n]) => n + ' ' + o).join('\n'));

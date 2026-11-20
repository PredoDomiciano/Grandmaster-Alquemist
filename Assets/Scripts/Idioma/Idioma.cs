using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

// Idioma do jogo (Português ou English) e a tradução dos textos.
// O jogo é escrito em português; em inglês, o Tradutor troca cada texto da tela usando o dicionário
// Resources/Idiomas/en.txt (gerado por Docs/Idiomas/montar.js; ver Docs/Idiomas/README.md).
// Ordem da tradução de um texto:
//   1. o texto inteiro está no dicionário;
//   2. um "molde" casa com ele ("Dia {0}" casa com "Dia 6"; o que entra no {0} é traduzido também);
//   3. tem várias linhas: traduz linha por linha;
//   4. pedaços de frase montados no código ("Você colheu {0}x " + nome do item) são trocados onde aparecem.
// O que não estiver no dicionário fica como está (nomes próprios, números...).
public static class Idioma
{
    public const string Portugues = "pt", Ingles = "en";
    private const string Chave = "cfg_idioma";

    // Avisa o Tradutor (e quem mais quiser) que o idioma mudou.
    public static event Action Mudou;

    private static string atual;
    public static string Atual
    {
        get { if (atual == null) atual = PlayerPrefs.GetString(Chave, Portugues); return atual; }
        set
        {
            string novo = value == Ingles ? Ingles : Portugues;
            if (novo == Atual) return;
            atual = novo;
            PlayerPrefs.SetString(Chave, novo);
            PlayerPrefs.Save();
            cache.Clear();
            Mudou?.Invoke();
        }
    }
    public static bool EmIngles => Atual == Ingles;

    // ---------- dicionário ----------
    private class Molde { public Regex re; public string en; public bool prefixo, sufixo; public int fixo; }
    private static Dictionary<string, string> fixos;
    private static List<Molde> moldes;
    private static List<KeyValuePair<string, string>> pedacos;
    private static readonly Dictionary<string, string> cache = new Dictionary<string, string>();

    private static void Carregar()
    {
        if (fixos != null) return;
        fixos = new Dictionary<string, string>();
        moldes = new List<Molde>();
        pedacos = new List<KeyValuePair<string, string>>();
        TextAsset arquivo = Resources.Load<TextAsset>("Idiomas/en");
        if (arquivo == null) { Debug.LogWarning("[Idioma] Resources/Idiomas/en.txt não encontrado."); return; }

        foreach (string linha in arquivo.text.Split('\n'))
        {
            if (linha.Length == 0 || linha[0] == '#') continue;
            int tab = linha.IndexOf('\t');
            if (tab <= 0) continue;
            string pt = Desescapar(linha.Substring(0, tab)), en = Desescapar(linha.Substring(tab + 1).TrimEnd('\r'));
            if (pt.Contains("{0}")) { AdicionarMolde(pt, en); continue; }
            if (!fixos.ContainsKey(pt)) fixos[pt] = en;
            // a mesma frase sem as quebras de linha das pontas (os textos juntados no código)
            string ptMiolo = pt.Trim('\n');
            if (ptMiolo != pt && ptMiolo.Length > 0 && !fixos.ContainsKey(ptMiolo)) fixos[ptMiolo] = en.Trim('\n');
            // pedaço de frase (começa ou termina com espaço): troca onde aparecer
            if (pt.Length >= 4 && (char.IsWhiteSpace(pt[0]) || char.IsWhiteSpace(pt[pt.Length - 1])) && pt.Trim().Length >= 3)
                pedacos.Add(new KeyValuePair<string, string>(pt, en));
        }
        pedacos = pedacos.OrderByDescending(p => p.Key.Length).ToList();
        // O molde com mais texto fixo vem primeiro: "Andar {0} da mina? ..." antes de
        // "Andar {0}" (que, sendo o primeiro, pegaria a frase inteira como número).
        moldes = moldes.OrderByDescending(m => m.fixo).ToList();
    }

    private static void AdicionarMolde(string pt, string en)
    {
        // "{0}" vira um grupo que pega qualquer texto; o resto é literal
        string corpo = Regex.Replace(Regex.Escape(pt), @"\\\{(\d+)}", m => "(?<p" + m.Groups[1].Value + ">.*?)");
        var molde = new Molde { en = en, fixo = Regex.Replace(pt, @"\{\d+\}", "").Length };
        // molde que termina (ou começa) com espaço é o começo (ou o fim) de uma frase montada no código
        molde.prefixo = char.IsWhiteSpace(pt[pt.Length - 1]);
        molde.sufixo = !molde.prefixo && char.IsWhiteSpace(pt[0]);
        string padrao = molde.prefixo ? "^" + corpo + "(?<resto>.*)$"
                      : molde.sufixo ? "^(?<antes>.*?)" + corpo + "$"
                      : "^" + corpo + "$";
        molde.re = new Regex(padrao, RegexOptions.Singleline | RegexOptions.CultureInvariant);
        moldes.Add(molde);
    }

    private static string Desescapar(string s)
    {
        if (s.IndexOf('\\') < 0) return s;
        var sb = new StringBuilder(s.Length);
        for (int i = 0; i < s.Length; i++)
        {
            if (s[i] == '\\' && i + 1 < s.Length)
            {
                char c = s[++i];
                sb.Append(c == 'n' ? '\n' : c == 't' ? '\t' : c);
            }
            else sb.Append(s[i]);
        }
        return sb.ToString();
    }

    // ---------- tradução ----------
    // Texto como o jogador deve ver no idioma atual (em português devolve o mesmo texto).
    public static string T(string pt)
    {
        if (!EmIngles || string.IsNullOrEmpty(pt) || !TemLetra(pt)) return pt;
        Carregar();
        if (cache.TryGetValue(pt, out string pronto)) return pronto;
        string en = Traduzir(pt, 0);
        if (cache.Count > 4000) cache.Clear();   // textos com números mudam o tempo todo
        cache[pt] = en;
        return en;
    }

    private static bool TemLetra(string s)
    {
        foreach (char c in s) if (char.IsLetter(c)) return true;
        return false;
    }

    private static string Traduzir(string s, int profundidade)
    {
        if (profundidade > 4 || s.Length == 0 || !TemLetra(s)) return s;
        if (fixos.TryGetValue(s, out string en)) return en;

        // espaços nas pontas não mudam a tradução
        string miolo = s.Trim();
        if (miolo.Length != s.Length && miolo.Length > 0 && fixos.TryGetValue(miolo, out en))
            return s.Substring(0, s.IndexOf(miolo, StringComparison.Ordinal)) + en + s.Substring(s.IndexOf(miolo, StringComparison.Ordinal) + miolo.Length);

        foreach (Molde m in moldes)
        {
            Match r = m.re.Match(s);
            if (!r.Success) continue;
            string saida = Regex.Replace(m.en, @"\{(\d+)\}", g =>
            {
                Group grupo = r.Groups["p" + g.Groups[1].Value];
                return grupo.Success ? Traduzir(grupo.Value, profundidade + 1) : g.Value;
            });
            if (m.prefixo) saida += Traduzir(r.Groups["resto"].Value, profundidade + 1);
            if (m.sufixo) saida = Traduzir(r.Groups["antes"].Value, profundidade + 1) + saida;
            return saida;
        }

        if (s.IndexOf('\n') >= 0)
        {
            string[] linhas = s.Split('\n');
            for (int i = 0; i < linhas.Length; i++) linhas[i] = Traduzir(linhas[i], profundidade + 1);
            return string.Join("\n", linhas);
        }

        string resultado = s;
        foreach (var p in pedacos)
            if (resultado.IndexOf(p.Key, StringComparison.Ordinal) >= 0) resultado = resultado.Replace(p.Key, p.Value);
        return resultado;
    }
}

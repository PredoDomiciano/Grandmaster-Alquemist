#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Monta as aparências da tela de criação (Resources/Skins/masculino e feminina).
// Menu: Ferramentas/Itens/Montar Skins do Personagem. Rodar de novo sempre que as
// folhas do personagem forem regeradas (node Docs/Personagem/gerador/animacoes_acoes.js).
//
//  - Masculino: cada folha da jogadora atual (Sprites/MCFem) ganha o par de mesmo
//    caminho em Sprites/MCMasc (MCF -> MCM), quadro a quadro na ordem da folha; as
//    poses de pesca (Resources/Pesca/Poses) ganham as de Resources/Pesca/PosesMasc.
//    No andar (e no andar segurando item) o passo dele começa um quadro adiante:
//    quadro k dela = quadro (k+1)%4 dele, para o pé de cada quadro bater.
//  - Feminina (cabelo prateado): igual, com as folhas de Sprites/MCFemPrata (MCFP) e as poses
//    de Resources/Pesca/PosesFemPrata, geradas por Docs/Personagem/gerador/feminina_acoes.js.
//  - Clássica: a jogadora de sempre, sem trocas (só a prévia da tela).
public static class ArteSkins
{
    private const string PastaSkins = "Assets/Resources/Skins";
    private const string Fem = "Assets/Sprites/MCFem";
    private const string Masc = "Assets/Sprites/MCMasc";
    private const string Prata = "Assets/Sprites/MCFemPrata";
    private const string PosesDela = "Assets/Resources/Pesca/Poses";
    private const string PosesDele = "Assets/Resources/Pesca/PosesMasc";
    private const string PosesPrata = "Assets/Resources/Pesca/PosesFemPrata";

    [MenuItem("Ferramentas/Itens/Montar Skins do Personagem")]
    public static void Montar()
    {
        Directory.CreateDirectory(PastaSkins);

        // ---------- masculino ----------
        SkinJogador m = Abrir(SkinJogador.Masculino);
        m.nome = "Cultivador";
        m.descricao = "Cabelo prateado preso alto com fita vermelha e manto carmesim bordado a ouro. Olhos verdes de quem ainda vai longe.";
        m.retrato = Quadros($"{Masc}/MCM Modelo.png").FirstOrDefault();
        Previas(m, $"{Masc}/Walking/MCM walking");
        string resumoM = Pares(m, Masc, "MCM", PosesDele);

        // ---------- feminina (cabelo prateado; folhas do Docs/Personagem/gerador/feminina_acoes.js) ----------
        SkinJogador f = Abrir(SkinJogador.Feminina);
        f.nome = "Cultivadora";
        f.descricao = "Cabelo prateado preso alto com fita vermelha e veste carmesim de discípula. Olhos de jade, passos leves.";
        Previas(f, $"{Prata}/Walking/MCFP walking");
        f.retrato = f.previaFrente.FirstOrDefault();
        string resumoF = Pares(f, Prata, "MCFP", PosesPrata);

        // ---------- clássica (a jogadora de sempre, sem trocas) ----------
        SkinJogador c = Abrir(SkinJogador.Classica);
        c.nome = "Andarilha";
        c.descricao = "Cabelo negro com coroa de flores e veste azul. A forasteira que chegou à fazenda primeiro.";
        Previas(c, $"{Fem}/Walking/MCF walking");
        c.retrato = c.previaFrente.FirstOrDefault();
        c.originais = new Sprite[0];
        c.trocas = new Sprite[0];
        EditorUtility.SetDirty(c);

        AssetDatabase.SaveAssets();
        Debug.Log($"[Skins] Masculino: {resumoM}. Feminina: {resumoF}. Clássica: só a prévia.");
    }

    private static void Previas(SkinJogador s, string prefixo)
    {
        s.previaFrente = Quadros(prefixo + " Down.png");
        s.previaDireita = Quadros(prefixo + " Right.png");
        s.previaCostas = Quadros(prefixo + " Up.png");
        s.previaEsquerda = Quadros(prefixo + " Left.png");
    }

    // Cada folha da jogadora (Sprites/MCFem) ganha o par de mesmo caminho na pasta da skin (MCF -> prefixo),
    // quadro a quadro na ordem da folha; as poses de pesca ganham as da pasta de poses da skin. No andar (e no
    // andar segurando item) o passo da skin começa um quadro adiante: quadro k dela = quadro (k+1)%4 da skin.
    private static string Pares(SkinJogador skin, string pastaSkin, string prefixo, string poses)
    {
        var originais = new List<Sprite>();
        var trocas = new List<Sprite>();
        int folhas = 0, semPar = 0;
        foreach (string arq in Directory.GetFiles(Fem, "*.png", SearchOption.AllDirectories))
        {
            string dela = arq.Replace('\\', '/');
            string relativo = dela.Substring(Fem.Length + 1);
            string par = AcharSemCaixa($"{pastaSkin}/{Path.GetDirectoryName(relativo)}".Replace('\\', '/').TrimEnd('/'),
                                       Path.GetFileName(relativo).Replace("MCF", prefixo));
            if (par == null) { semPar++; Debug.LogWarning($"[Skins] Sem folha {prefixo} para " + dela); continue; }

            Sprite[] a = Quadros(dela), b = Quadros(par);
            if (a.Length != b.Length) Debug.LogWarning($"[Skins] {Path.GetFileName(dela)}: {a.Length} quadros dela, {b.Length} da skin.");
            bool andar = Path.GetFileName(dela).Contains("Walking") || Path.GetFileName(dela).Contains("walking");
            for (int k = 0; k < a.Length; k++)
            {
                int j = andar && b.Length == 4 ? (k + 1) % 4 : k;
                if (j >= b.Length) continue;
                originais.Add(a[k]);
                trocas.Add(b[j]);
            }
            folhas++;
        }
        int nPoses = 0;
        foreach (string arq in Directory.GetFiles(PosesDela, "*.png"))
        {
            string nome = Path.GetFileName(arq);
            var a = AssetDatabase.LoadAssetAtPath<Sprite>($"{PosesDela}/{nome}");
            var b = AssetDatabase.LoadAssetAtPath<Sprite>($"{poses}/{nome}");
            if (a == null || b == null) { Debug.LogWarning("[Skins] Pose de pesca sem par: " + nome); continue; }
            originais.Add(a);
            trocas.Add(b);
            nPoses++;
        }
        skin.originais = originais.ToArray();
        skin.trocas = trocas.ToArray();
        EditorUtility.SetDirty(skin);
        return $"{folhas} folhas e {nPoses} poses de pesca, {originais.Count} quadros trocados" + (semPar > 0 ? $", {semPar} folhas sem par" : "");
    }

    private static SkinJogador Abrir(string id)
    {
        string caminho = $"{PastaSkins}/{id}.asset";
        var s = AssetDatabase.LoadAssetAtPath<SkinJogador>(caminho);
        if (s == null)
        {
            s = ScriptableObject.CreateInstance<SkinJogador>();
            AssetDatabase.CreateAsset(s, caminho);
        }
        s.id = id;
        return s;
    }

    // Os quadros de uma folha na ordem em que aparecem (linha de cima primeiro, depois da esquerda para a direita).
    private static Sprite[] Quadros(string caminho)
    {
        return AssetDatabase.LoadAllAssetsAtPath(caminho).OfType<Sprite>()
            .OrderByDescending(s => s.rect.y).ThenBy(s => s.rect.x).ToArray();
    }

    // Algumas folhas dela têm a vista em minúscula ("MCF Pick left"); acha a dele sem ligar para maiúsculas.
    private static string AcharSemCaixa(string pasta, string arquivo)
    {
        if (!Directory.Exists(pasta)) return null;
        foreach (string a in Directory.GetFiles(pasta, "*.png"))
        {
            if (string.Equals(Path.GetFileName(a), arquivo, System.StringComparison.OrdinalIgnoreCase)) return a.Replace('\\', '/');
        }
        return null;
    }
}
#endif

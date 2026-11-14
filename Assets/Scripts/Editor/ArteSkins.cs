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
//  - Feminina: sem pares, o jogo continua com a arte atual dela. A prévia da tela
//    usa a feminina de cabelo prateado (Sprites/MCFemPrata), que por enquanto só anda.
public static class ArteSkins
{
    private const string PastaSkins = "Assets/Resources/Skins";
    private const string Fem = "Assets/Sprites/MCFem";
    private const string Masc = "Assets/Sprites/MCMasc";
    private const string Prata = "Assets/Sprites/MCFemPrata";
    private const string PosesDela = "Assets/Resources/Pesca/Poses";
    private const string PosesDele = "Assets/Resources/Pesca/PosesMasc";

    [MenuItem("Ferramentas/Itens/Montar Skins do Personagem")]
    public static void Montar()
    {
        Directory.CreateDirectory(PastaSkins);

        // ---------- masculino ----------
        SkinJogador m = Abrir(SkinJogador.Masculino);
        m.nome = "Cultivador";
        m.descricao = "Cabelo prateado preso alto com fita vermelha e manto carmesim bordado a ouro. Olhos verdes de quem ainda vai longe.";
        m.retrato = Quadros($"{Masc}/MCM Modelo.png").FirstOrDefault();
        m.previaFrente = Quadros($"{Masc}/Walking/MCM walking Down.png");
        m.previaDireita = Quadros($"{Masc}/Walking/MCM walking Right.png");
        m.previaCostas = Quadros($"{Masc}/Walking/MCM walking Up.png");
        m.previaEsquerda = Quadros($"{Masc}/Walking/MCM walking Left.png");

        var originais = new List<Sprite>();
        var trocas = new List<Sprite>();
        int folhas = 0, semPar = 0;
        foreach (string arq in Directory.GetFiles(Fem, "*.png", SearchOption.AllDirectories))
        {
            string dela = arq.Replace('\\', '/');
            string relativo = dela.Substring(Fem.Length + 1);
            string dele = AcharSemCaixa($"{Masc}/{Path.GetDirectoryName(relativo)}".Replace('\\', '/').TrimEnd('/'),
                                        Path.GetFileName(relativo).Replace("MCF", "MCM"));
            if (dele == null) { semPar++; Debug.LogWarning("[Skins] Sem folha do masculino para " + dela); continue; }

            Sprite[] a = Quadros(dela), b = Quadros(dele);
            if (a.Length != b.Length) Debug.LogWarning($"[Skins] {Path.GetFileName(dela)}: {a.Length} quadros dela, {b.Length} dele.");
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
        int poses = 0;
        foreach (string arq in Directory.GetFiles(PosesDela, "*.png"))
        {
            string nome = Path.GetFileName(arq);
            var a = AssetDatabase.LoadAssetAtPath<Sprite>($"{PosesDela}/{nome}");
            var b = AssetDatabase.LoadAssetAtPath<Sprite>($"{PosesDele}/{nome}");
            if (a == null || b == null) { Debug.LogWarning("[Skins] Pose de pesca sem par: " + nome); continue; }
            originais.Add(a);
            trocas.Add(b);
            poses++;
        }
        m.originais = originais.ToArray();
        m.trocas = trocas.ToArray();
        EditorUtility.SetDirty(m);

        // ---------- feminina ----------
        SkinJogador f = Abrir(SkinJogador.Feminina);
        f.nome = "Cultivadora";
        f.descricao = "Cabelo prateado e veste de discípula. Passos leves, olhar atento ao Qi da terra.";
        f.previaFrente = Quadros($"{Prata}/MCFP walking Down.png");
        f.previaDireita = Quadros($"{Prata}/MCFP walking Right.png");
        f.previaCostas = Quadros($"{Prata}/MCFP walking Up.png");
        f.previaEsquerda = Quadros($"{Prata}/MCFP walking Left.png");
        f.retrato = f.previaFrente.FirstOrDefault();
        f.originais = new Sprite[0];
        f.trocas = new Sprite[0];
        EditorUtility.SetDirty(f);

        AssetDatabase.SaveAssets();
        Debug.Log($"[Skins] Masculino: {folhas} folhas e {poses} poses de pesca, {originais.Count} quadros trocados" +
                  (semPar > 0 ? $", {semPar} folhas sem par" : "") + ". Feminina: só a prévia.");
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

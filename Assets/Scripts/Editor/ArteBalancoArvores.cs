#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static ArteNaturezaChinesa;

// Plantas ao vento. Em vez de só empurrar o desenho para o lado, cada planta é
// redesenhada em 8 quadros com o vento ligado (ArteNaturezaChinesa.Vento): as
// camadas do pinheiro e as bolhas dos arbustos mexem cada uma na sua fase, os
// colmos de bambu envergam no alto e as lâminas de capim ondulam. Quem toca os
// quadros é o BalancoRosa, com a onda de vento passando pelo mapa.
//
// Menu Ferramentas/Vila/Animar Natureza, Agua e Flores: desenha tudo, atualiza
// as cenas da vila e da fazenda e refaz a Floresta.
public static class ArteBalancoArvores
{
    private const int Quadros = 8;
    private const string Pasta = "Balanco";
    private const string CenaVila = "Assets/Scenes/MainVillage.unity";
    private const string CenaFazenda = "Assets/Scenes/MainFarm.unity";

    private class Planta
    {
        public string Nome, Prefab;
        public System.Func<Tela> Desenhar;
        public float Velocidade;
    }

    private static readonly Planta[] Plantas =
    {
        new Planta { Nome = "Pinheiro", Prefab = Pinheiro, Desenhar = () => DesenharPinheiro(64, 88, 4), Velocidade = 0.28f },
        new Planta { Nome = "Pinheiro_Jovem", Prefab = PinheiroJovem, Desenhar = () => DesenharPinheiro(48, 64, 3), Velocidade = 0.32f },
        new Planta { Nome = "Bambuzal", Prefab = Bambuzal, Desenhar = () => DesenharBambu(40, 96, 5), Velocidade = 0.4f },
        new Planta { Nome = "Mato_Alto", Prefab = Mato, Desenhar = () => DesenharMato(false), Velocidade = 0.55f },
        new Planta { Nome = "Mato_Florido", Prefab = MatoFlorido, Desenhar = () => DesenharMato(true), Velocidade = 0.55f },
        // Sem prefab: ficam soltos nas cenas (AnimarObjetosDaCena).
        new Planta { Nome = "Arbusto_Redondo", Desenhar = () => DesenharArbusto(false), Velocidade = 0.38f },
        new Planta { Nome = "Azaleia", Desenhar = () => DesenharArbusto(true), Velocidade = 0.38f },
        new Planta { Nome = "Bambu_Baixo", Desenhar = () => DesenharBambu(24, 36, 3), Velocidade = 0.5f },
        new Planta { Nome = "Capim", Desenhar = DesenharCapim, Velocidade = 0.6f },
    };

    [MenuItem("Ferramentas/Vila/Animar Natureza, Agua e Flores")]
    public static void AnimarTudo()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Vila", "Saia do modo Play antes de animar.", "Ok");
            return;
        }

        Animar();
        ArteFlores.CriarTudo();
        ArteAgua.Desenhar();

        foreach (string cena in new[] { CenaVila, CenaFazenda })
        {
            if (!GeradorInteriores.AbrirCena(cena)) return;
            AnimarObjetosDaCena();
            GeradorInteriores.SalvarCena();
        }

        GeradorEscola.Montar();
        Debug.Log("[Natureza] Plantas, água e flores animadas.");
    }

    [MenuItem("Ferramentas/Casas Chinesas/Animar Árvores")]
    public static void Animar()
    {
        if (!AssetDatabase.IsValidFolder($"{PastaArte}/{Pasta}")) AssetDatabase.CreateFolder(PastaArte, Pasta);

        foreach (Planta planta in Plantas)
        {
            Sprite[] quadros = DesenharQuadros(planta);
            if (planta.Prefab != null) AtualizarPrefab(planta, quadros);
        }
        AssetDatabase.SaveAssets();
    }

    private static Sprite[] DesenharQuadros(Planta planta)
    {
        var quadros = new Sprite[Quadros];
        ComVento = true;
        for (int f = 0; f < Quadros; f++)
        {
            FaseVento = f * Mathf.PI * 2f / Quadros;
            quadros[f] = AssetDatabase.LoadAssetAtPath<Sprite>(Salvar($"{Pasta}/{planta.Nome}_{f}", planta.Desenhar()));
        }
        ComVento = false;
        return quadros;
    }

    private static Sprite[] QuadrosProntos(string nome)
    {
        var quadros = new Sprite[Quadros];
        for (int f = 0; f < Quadros; f++)
        {
            quadros[f] = AssetDatabase.LoadAssetAtPath<Sprite>($"{PastaArte}/{Pasta}/{nome}_{f}.png");
        }
        return quadros;
    }

    private static void AtualizarPrefab(Planta planta, Sprite[] quadros)
    {
        GameObject raiz = PrefabUtility.LoadPrefabContents(planta.Prefab);
        SpriteRenderer sr = raiz.GetComponentInChildren<SpriteRenderer>();
        AnimacaoSprite antiga = sr.GetComponent<AnimacaoSprite>();
        if (antiga != null) Object.DestroyImmediate(antiga);
        Balancar(sr.gameObject, quadros, planta.Velocidade);
        PrefabUtility.SaveAsPrefabAsset(raiz, planta.Prefab);
        PrefabUtility.UnloadPrefabContents(raiz);
    }

    internal static void Balancar(GameObject objeto, Sprite[] quadros, float velocidade)
    {
        BalancoRosa balanco = objeto.GetComponent<BalancoRosa>();
        if (balanco == null) balanco = objeto.AddComponent<BalancoRosa>();
        balanco.quadros = quadros;
        balanco.velocidade = velocidade;
    }

    // Arbustos e capim são sprites soltos na cena, sem prefab: acha cada um
    // pelo desenho. Os geradores chamam isto depois de espalhar a natureza.
    internal static void AnimarObjetosDaCena()
    {
        var soltas = new Dictionary<string, Planta>();
        foreach (Planta planta in Plantas)
        {
            if (planta.Prefab == null) soltas[planta.Nome] = planta;
        }

        var quadros = new Dictionary<string, Sprite[]>();
        foreach (SpriteRenderer sr in Object.FindObjectsByType<SpriteRenderer>())
        {
            if (sr.sprite == null || !soltas.TryGetValue(sr.sprite.name, out Planta planta)) continue;
            if (!quadros.ContainsKey(planta.Nome)) quadros[planta.Nome] = QuadrosProntos(planta.Nome);
            Balancar(sr.gameObject, quadros[planta.Nome], planta.Velocidade);
        }
    }
}
#endif

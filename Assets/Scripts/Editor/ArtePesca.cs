#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

// Vara de pesca e peixes (16x16, 3/4, contorno na cor escura de cada um).
//  - Vara de Pesca: ItemFerramenta (tipo Pesca) em Resources/Ferramentas — o
//    kit de novo jogo já põe na barra; jogos salvos pegam pelo F10.
//  - 8 peixes (ItemPeixe) em Resources/Peixes, com lugar, hora, raridade e
//    dificuldade do minijogo. Preços de venda na LojaUI.
// Os ícones dos peixes (17/12) são desenhados por Docs/Minijogos/gerador/minijogos.js --assets;
// aqui eles só são ligados aos itens.
// Menu: Ferramentas/Itens/Criar Vara e Peixes.
public static partial class ArteInimigos
{
    private const string PastaPeixes = "Assets/Resources/Peixes";
    private const string PastaIconesPeixes = "Assets/Sprites/Peixes";

    [MenuItem("Ferramentas/Itens/Criar Vara e Peixes")]
    public static void CriarVaraEPeixes()
    {
        Pasta("Assets/Resources", "Peixes");
        Pasta("Assets/Sprites", "Peixes");
        Directory.CreateDirectory("Assets/Sprites/Ferramentas");

        // Vara.
        Sprite iconeVara = SalvarEm("Assets/Sprites/Ferramentas", "Icone_VaraPesca", IconeVara(), 0.5f, 0.5f);
        string caminhoVara = "Assets/Resources/Ferramentas/VaraPesca.asset";
        var vara = AssetDatabase.LoadAssetAtPath<ItemFerramenta>(caminhoVara);
        if (vara == null)
        {
            vara = ScriptableObject.CreateInstance<ItemFerramenta>();
            AssetDatabase.CreateAsset(vara, caminhoVara);
        }
        vara.id = "ferramenta_vara_pesca";
        vara.itemName = "Vara de Pesca";
        vara.icon = iconeVara;
        vara.isStackable = false;
        vara.maxStack = 1;
        vara.tipo = TipoFerramenta.Pesca;
        EditorUtility.SetDirty(vara);

        // Pesos (chance relativa por mordida) pensados para o Koi ficar em ~1% e
        // nenhuma água ter um peixe só. Peixes: arquivo, nome, cenas, hora início/fim (iguais = sempre), peso, dificuldade, descrição.
        string[] fazendaVila = { "MainFarm", "MainVillage" };
        string[] vilaFloresta = { "MainVillage", "Floresta" };
        string[] floresta = { "Floresta" };
        string[] fazenda = { "MainFarm" };
        Peixe("Carpa_Prateada", "Carpa Prateada", null, 0, 0, 80, 0.2f, "Comum em qualquer água.");
        Peixe("Bagre_Lodo", "Bagre do Lodo", fazendaVila, 18, 6, 50, 0.3f, "Sai do lodo à noite.");
        Peixe("Carpa_Arrozal", "Carpa do Arrozal", fazenda, 6, 18, 30, 0.35f, "Vive nos canais da fazenda.");
        Peixe("Perca_Jade", "Perca Listrada de Jade", vilaFloresta, 6, 18, 40, 0.4f, "Gosta de água clara durante o dia.");
        Peixe("Enguia_Lago", "Enguia do Lago", floresta, 0, 0, 24, 0.6f, "Escorregadia: foge rápido da rede.");
        Peixe("Carpa_Dourada", "Carpa Dourada", null, 6, 18, 12, 0.65f, "Rara. Dizem que traz boa sorte.");
        Peixe("Peixe_Lua", "Peixe-Lua de Cristal", null, 20, 4, 10, 0.7f, "Só aparece com a lua alta.");
        Peixe("Koi_Espiritual", "Koi Espiritual", floresta, 0, 0, 1, 0.85f, "Lendário do Lago de Carpas. Brilha com Qi.");

        AssetDatabase.SaveAssets();
        ConstruirRegistroItens.Construir();
        Debug.Log("[Pesca] Vara de Pesca e 8 peixes criados.");
    }

    private static void Peixe(string arquivo, string nome, string[] cenas, int inicio, int fim, int peso, float dificuldade,
        string descricao)
    {
        Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>($"{PastaIconesPeixes}/{arquivo}.png");
        if (s == null) Debug.LogWarning($"[Pesca] Falta o ícone {arquivo}.png (rode node Docs/Minijogos/gerador/minijogos.js --assets).");
        string caminho = $"{PastaPeixes}/{arquivo}.asset";
        var item = AssetDatabase.LoadAssetAtPath<ItemPeixe>(caminho);
        if (item == null)
        {
            item = ScriptableObject.CreateInstance<ItemPeixe>();
            AssetDatabase.CreateAsset(item, caminho);
        }
        item.id = "peixe_" + arquivo.ToLower();
        item.itemName = nome;
        item.icon = s;
        item.isStackable = true;
        item.maxStack = 99;
        item.cenas = cenas ?? new string[0];
        item.horaInicio = inicio;
        item.horaFim = fim;
        item.peso = peso;
        item.dificuldade = dificuldade;
        item.descricao = descricao;
        EditorUtility.SetDirty(item);
    }

    // Vara de bambu na diagonal: cabo enrolado em laca, carretel de jade e a
    // linha caindo da ponta com a boia vermelha.
    private static Tela IconeVara()
    {
        var t = new Tela(16, 16);
        Color32 bambuClaro = C(214, 196, 120), bambu = C(176, 152, 84), bambuEscuro = C(120, 100, 52);
        for (int i = 0; i <= 11; i++)
        {
            int x = 2 + i, y = 2 + i;
            t.P(x, y, bambu); t.P(x + 1, y, bambuEscuro); t.P(x, y + 1, bambuClaro);
            if (i % 4 == 3) { t.P(x, y, bambuEscuro); t.P(x, y + 1, bambu); }   // nós do bambu
        }
        // Cabo enrolado em laca vermelha.
        for (int i = 0; i <= 2; i++) { t.P(2 + i, 2 + i, C(196, 46, 38)); t.P(3 + i, 2 + i, C(130, 26, 22)); t.P(2 + i, 3 + i, C(230, 90, 70)); }
        // Carretel de jade.
        t.Volume(6.5f, 4.5f, 1.6f, 1.6f, C(170, 230, 196), C(90, 176, 138), C(40, 110, 84));
        t.Contorno(C(52, 36, 20));
        // Linha caindo da ponta e boia (sem contorno, fininha).
        for (int y = 6; y <= 12; y++) t.P(14, y, C(236, 232, 220, 200));
        t.P(14, 5, C(214, 52, 44)); t.P(14, 4, C(240, 236, 226));
        return t;
    }
}
#endif

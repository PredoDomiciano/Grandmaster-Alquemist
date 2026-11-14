#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

// Vara de pesca e peixes (16x16, 3/4, contorno na cor escura de cada um).
//  - Vara de Pesca: ItemFerramenta (tipo Pesca) em Resources/Ferramentas — o
//    kit de novo jogo já põe na barra; jogos salvos pegam pelo F10.
//  - 8 peixes (ItemPeixe) em Resources/Peixes, com lugar, hora, raridade e
//    dificuldade do minijogo. Preços de venda na LojaUI.
// Menu: Ferramentas/Itens/Criar Vara e Peixes.
public static partial class ArteInimigos
{
    private const string PastaPeixes = "Assets/Resources/Peixes";
    private const string PastaIconesPeixes = "Assets/Sprites/Peixes";

    private enum Padrao { Liso, Listras, Bigodes, Manchas, Manchas2, Brilho }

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
        // nenhuma água ter um peixe só. Peixes: arquivo, nome, cenas, hora início/fim (iguais = sempre), peso, dificuldade, descrição, desenho.
        string[] fazendaVila = { "MainFarm", "MainVillage" };
        string[] vilaFloresta = { "MainVillage", "Floresta" };
        string[] floresta = { "Floresta" };
        string[] fazenda = { "MainFarm" };
        Peixe("Carpa_Prateada", "Carpa Prateada", null, 0, 0, 80, 0.2f, "Comum em qualquer água.",
            IconePeixe(C(226, 230, 238), C(170, 178, 192), C(110, 118, 136), C(246, 246, 250), Padrao.Liso, false));
        Peixe("Bagre_Lodo", "Bagre do Lodo", fazendaVila, 18, 6, 50, 0.3f, "Sai do lodo à noite.",
            IconePeixe(C(150, 126, 92), C(110, 90, 64), C(72, 58, 42), C(200, 184, 150), Padrao.Bigodes, false));
        Peixe("Carpa_Arrozal", "Carpa do Arrozal", fazenda, 6, 18, 30, 0.35f, "Vive nos canais da fazenda.",
            IconePeixe(C(222, 206, 150), C(186, 160, 96), C(126, 104, 58), C(240, 232, 200), Padrao.Manchas2, false));
        Peixe("Perca_Jade", "Perca Listrada de Jade", vilaFloresta, 6, 18, 40, 0.4f, "Gosta de água clara durante o dia.",
            IconePeixe(C(150, 214, 170), C(90, 168, 122), C(44, 108, 78), C(222, 240, 200), Padrao.Listras, false));
        Peixe("Enguia_Lago", "Enguia do Lago", floresta, 0, 0, 24, 0.6f, "Escorregadia: foge rápido da rede.",
            IconePeixe(C(120, 132, 110), C(82, 94, 76), C(50, 58, 46), C(170, 176, 140), Padrao.Liso, true));
        Peixe("Carpa_Dourada", "Carpa Dourada", null, 6, 18, 12, 0.65f, "Rara. Dizem que traz boa sorte.",
            IconePeixe(C(255, 226, 120), C(236, 176, 58), C(168, 108, 30), C(255, 244, 196), Padrao.Brilho, false));
        Peixe("Peixe_Lua", "Peixe-Lua de Cristal", null, 20, 4, 10, 0.7f, "Só aparece com a lua alta.",
            IconePeixe(C(214, 236, 255), C(150, 196, 240), C(86, 128, 186), C(240, 250, 255), Padrao.Brilho, false));
        Peixe("Koi_Espiritual", "Koi Espiritual", floresta, 0, 0, 1, 0.85f, "Lendário do Lago de Carpas. Brilha com Qi.",
            IconePeixe(C(250, 248, 240), C(220, 214, 204), C(150, 140, 130), C(255, 255, 255), Padrao.Manchas, false));

        AssetDatabase.SaveAssets();
        ConstruirRegistroItens.Construir();
        Debug.Log("[Pesca] Vara de Pesca e 8 peixes criados.");
    }

    private static void Peixe(string arquivo, string nome, string[] cenas, int inicio, int fim, int peso, float dificuldade,
        string descricao, Tela icone)
    {
        Sprite s = SalvarEm(PastaIconesPeixes, arquivo, icone, 0.5f, 0.5f);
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

    // Peixe de lado (cabeça à direita), com volume, barbatanas, cauda e olho.
    private static Tela IconePeixe(Color32 claro, Color32 medio, Color32 escuro, Color32 ventre, Padrao padrao, bool enguia)
    {
        var t = new Tela(16, 16);
        if (enguia)
        {
            // Corpo longo, ondulado de leve, afinando na cauda; cabeça mais grossa.
            for (float x = 1.5f; x <= 12.5f; x += 0.5f)
            {
                float y = 8f + Mathf.Sin(x * 0.6f) * 1.3f;
                float r = Mathf.Lerp(0.8f, 1.9f, (x - 1.5f) / 11f);
                t.Volume(x, y, r, r, claro, medio, escuro);
            }
            float yCabeca = 8f + Mathf.Sin(12.5f * 0.6f) * 1.3f;
            t.Volume(13f, yCabeca, 2.2f, 1.9f, claro, medio, escuro);
            for (int x = 3; x <= 11; x += 2) t.P(x, Mathf.RoundToInt(8f + Mathf.Sin(x * 0.6f) * 1.3f) + 1, escuro);   // barbatana nas costas
            t.P(14, Mathf.RoundToInt(yCabeca) + 1, C(20, 16, 14));
            t.P(15, Mathf.RoundToInt(yCabeca) - 1, escuro);
            t.Contorno(Escurecer(escuro, 0.5f));
            return t;
        }

        // Cauda (atrás, à esquerda) e barbatanas.
        t.Triangulo(V(4.5f, 8f), V(0.5f, 12.5f), V(0.5f, 3.5f), medio);
        t.Triangulo(V(4.5f, 8f), V(1.5f, 11f), V(1.5f, 8f), claro);
        t.Triangulo(V(6f, 10.5f), V(9f, 13.5f), V(10f, 10.5f), escuro);    // dorsal
        t.Triangulo(V(7f, 5.5f), V(8.5f, 3f), V(9.5f, 5.5f), escuro);      // ventral

        // Corpo e ventre claro.
        t.Volume(9f, 8f, 5.6f, 3.4f, claro, medio, escuro);
        for (int x = 6; x <= 12; x++) t.P(x, 5, ventre);

        switch (padrao)
        {
            case Padrao.Listras:
                foreach (int x in new[] { 7, 9, 11 }) for (int y = 6; y <= 10; y++) if (t.Opaco(x, y)) t.P(x, y, escuro);
                break;
            case Padrao.Manchas:
                t.Volume(8f, 9f, 1.6f, 1.2f, C(230, 70, 50), C(200, 50, 36), C(150, 34, 26));
                t.Volume(11.5f, 7.5f, 1.2f, 1f, C(230, 70, 50), C(200, 50, 36), C(150, 34, 26));
                t.P(5, 9, C(200, 50, 36));
                break;
            case Padrao.Manchas2:   // pintinhas escuras (carpa do arrozal)
                foreach (var (x, y) in new[] { (7, 9), (9, 10), (10, 8), (12, 7), (8, 7) }) t.P(x, y, escuro);
                break;
            case Padrao.Brilho:
                t.P(8, 10, C(255, 255, 255)); t.P(9, 10, C(255, 255, 255)); t.P(10, 9, ventre);
                break;
        }

        // Olho, boca e (bagre) bigodes.
        t.P(12, 9, C(20, 16, 14)); t.P(12, 10, C(255, 255, 255));
        t.P(14, 7, escuro);
        t.Contorno(Escurecer(escuro, 0.5f));
        if (padrao == Padrao.Bigodes)
        {
            t.P(15, 6, escuro); t.P(15, 5, escuro); t.P(14, 4, escuro);
        }
        return t;
    }
}
#endif

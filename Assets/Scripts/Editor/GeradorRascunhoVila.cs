#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Gera um RASCUNHO de layout pra vila principal: posiciona as casas, uma
// pracinha central com decoração e espalha árvores/rochas nas bordas.
// Não pinta caminho de terra (isso fica melhor pintado à mão na Tile Palette,
// olhando o resultado) — mas deixa marcadores mostrando onde o caminho
// deveria ligar cada casa até a praça central.
//
// Como usar:
// 1. Abra a cena MainVillage.
// 2. Ajuste as constantes abaixo se quiser (centro da praça, espaçamento etc).
// 3. Menu "Ferramentas/Vila/Gerar Rascunho da Vila".
// 4. Não gostou? "Ferramentas/Vila/Limpar Rascunho da Vila" e rode de novo
//    (ou Ctrl+Z, cada objeto criado entra no Undo).
public static class GeradorRascunhoVila
{
    // --- Ajustes rápidos ---
    private static readonly Vector3 centroPraca = new Vector3(0f, 0f, 0f);
    private const float espacoEntreCasas = 3f; // respiro entre a borda de uma casa e a próxima
    private const float distanciaCasasAtePraca = 7f;
    private const float raioProps = 16f;
    private const float raioExclusaoProps = 9f;
    private const int quantidadeProps = 14;
    private const int semente = 12345; // mesma semente = mesmo resultado de árvores/rochas

    private const string nomeGrupoGerado = "VilaGerada_Rascunho";

    private const string caminhoHouse1 = "Assets/Prefab/Houses/House_Hay_1_0.prefab";
    private const string caminhoHouse2 = "Assets/Prefab/Houses/House_Hay_2_0.prefab";
    private const string caminhoHouse3 = "Assets/Prefab/Houses/House_Hay_3_0.prefab";
    private const string caminhoHouse4 = "Assets/Prefab/Houses/House_Hay_4_Purple_0.prefab";

    private const string caminhoPoco = "Assets/Prefab/Decorations/Well_Hay_1_0.prefab";
    private const string caminhoQuadroAvisos = "Assets/Prefab/Decorations/BulletinBoard_1_0.prefab";
    private const string caminhoPlaca = "Assets/Prefab/Decorations/Sign_2_0.prefab";
    private const string caminhoPosteLuz = "Assets/Prefab/Decorations/LampPost_3_0 1.prefab";
    private const string caminhoCaixote = "Assets/Prefab/Decorations/Crate_Medium_Closed_0.prefab";
    private const string caminhoFeno = "Assets/Prefab/Decorations/HayStack_2_0.prefab";

    private static readonly string[] caminhosProps =
    {
        "Assets/Prefab/Props/Tree_Emerald_1_0 (3).prefab",
        "Assets/Prefab/Props/Tree_Emerald_2_0 (13).prefab",
        "Assets/Prefab/Props/Tree_Emerald_3_0 (3).prefab",
        "Assets/Prefab/Props/Tree_Emerald_4_0 (8).prefab",
        "Assets/Prefab/Props/Rock_Brown_6_0 (120).prefab",
    };

    [MenuItem("Ferramentas/Vila/Gerar Rascunho da Vila")]
    public static void GerarRascunho()
    {
        if (GameObject.Find(nomeGrupoGerado) != null)
        {
            bool substituir = EditorUtility.DisplayDialog(
                "Rascunho já existe",
                $"Já existe um '{nomeGrupoGerado}' nesta cena. Apagar e gerar de novo?",
                "Apagar e gerar de novo",
                "Cancelar"
            );

            if (!substituir)
            {
                return;
            }

            LimparRascunho();
        }

        GameObject grupo = new GameObject(nomeGrupoGerado);
        Undo.RegisterCreatedObjectUndo(grupo, "Gerar Rascunho da Vila");

        GameObject grupoCasas = CriarSubgrupo(grupo, "Casas");
        GameObject grupoDecoracao = CriarSubgrupo(grupo, "Decoracao");
        GameObject grupoProps = CriarSubgrupo(grupo, "Props");
        GameObject grupoMarcadores = CriarSubgrupo(grupo, "MarcadoresDeCaminho");

        Vector3[] posicoesCasas = PosicionarCasas(grupoCasas);
        PosicionarPraca(grupoDecoracao);
        PosicionarProps(grupoProps);
        CriarMarcadoresDeCaminho(grupoMarcadores, posicoesCasas);

        Selection.activeGameObject = grupo;
        if (SceneView.lastActiveSceneView != null)
        {
            SceneView.lastActiveSceneView.FrameSelected();
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log($"Rascunho da vila gerado em '{nomeGrupoGerado}', praça em {centroPraca}.");
    }

    [MenuItem("Ferramentas/Vila/Limpar Rascunho da Vila")]
    public static void LimparRascunhoComConfirmacao()
    {
        GameObject grupo = GameObject.Find(nomeGrupoGerado);

        if (grupo == null)
        {
            Debug.Log("Nenhum rascunho da vila encontrado nesta cena.");
            return;
        }

        bool apagar = EditorUtility.DisplayDialog(
            "Limpar rascunho da vila",
            $"Apagar '{nomeGrupoGerado}' e tudo dentro dele?",
            "Apagar",
            "Cancelar"
        );

        if (apagar)
        {
            LimparRascunho();
        }
    }

    private static void LimparRascunho()
    {
        GameObject grupo = GameObject.Find(nomeGrupoGerado);

        if (grupo != null)
        {
            Undo.DestroyObjectImmediate(grupo);
        }
    }

    private static GameObject CriarSubgrupo(GameObject pai, string nome)
    {
        GameObject subgrupo = new GameObject(nome);
        subgrupo.transform.SetParent(pai.transform);
        Undo.RegisterCreatedObjectUndo(subgrupo, "Gerar Rascunho da Vila");
        return subgrupo;
    }

    private static Vector3[] PosicionarCasas(GameObject grupoCasas)
    {
        string[] caminhosCasas = { caminhoHouse1, caminhoHouse2, caminhoHouse3, caminhoHouse4 };
        GameObject[] instancias = new GameObject[caminhosCasas.Length];
        float[] larguras = new float[caminhosCasas.Length];

        // Instancia primeiro na origem só pra medir a largura real de cada casa
        // (elas não têm todas o mesmo tamanho).
        for (int i = 0; i < caminhosCasas.Length; i++)
        {
            instancias[i] = InstanciarPrefab(caminhosCasas[i], Vector3.zero, grupoCasas.transform);
            larguras[i] = ObterLargura(instancias[i]);
        }

        float larguraTotal = espacoEntreCasas * (caminhosCasas.Length - 1);
        foreach (float largura in larguras)
        {
            larguraTotal += largura;
        }

        float xAtual = centroPraca.x - larguraTotal / 2f;
        Vector3[] posicoes = new Vector3[caminhosCasas.Length];

        for (int i = 0; i < instancias.Length; i++)
        {
            float centroX = xAtual + larguras[i] / 2f;
            Vector3 posicao = new Vector3(centroX, centroPraca.y + distanciaCasasAtePraca, centroPraca.z);
            posicoes[i] = posicao;

            if (instancias[i] != null)
            {
                instancias[i].transform.position = posicao;
            }

            xAtual += larguras[i] + espacoEntreCasas;
        }

        return posicoes;
    }

    private static float ObterLargura(GameObject instancia)
    {
        if (instancia == null)
        {
            return 0f;
        }

        Renderer rendererDaCasa = instancia.GetComponentInChildren<Renderer>();
        return rendererDaCasa != null ? rendererDaCasa.bounds.size.x : 0f;
    }

    private static void PosicionarPraca(GameObject grupoDecoracao)
    {
        InstanciarPrefab(caminhoPoco, centroPraca, grupoDecoracao.transform);

        InstanciarPrefab(caminhoQuadroAvisos, centroPraca + new Vector3(-3f, -2.5f, 0f), grupoDecoracao.transform);
        InstanciarPrefab(caminhoPlaca, centroPraca + new Vector3(0f, -4f, 0f), grupoDecoracao.transform);

        InstanciarPrefab(caminhoPosteLuz, centroPraca + new Vector3(-3.5f, 1.5f, 0f), grupoDecoracao.transform);
        InstanciarPrefab(caminhoPosteLuz, centroPraca + new Vector3(3.5f, 1.5f, 0f), grupoDecoracao.transform);

        InstanciarPrefab(caminhoCaixote, centroPraca + new Vector3(3f, -1.5f, 0f), grupoDecoracao.transform);
        InstanciarPrefab(caminhoFeno, centroPraca + new Vector3(-3f, -1f, 0f), grupoDecoracao.transform);
    }

    private static void PosicionarProps(GameObject grupoProps)
    {
        Random.InitState(semente);

        int tentativas = 0;
        int colocados = 0;

        while (colocados < quantidadeProps && tentativas < quantidadeProps * 10)
        {
            tentativas++;

            Vector2 deslocamento = Random.insideUnitCircle * raioProps;
            Vector3 posicao = centroPraca + new Vector3(deslocamento.x, deslocamento.y, 0f);

            if (Vector3.Distance(posicao, centroPraca) < raioExclusaoProps)
            {
                continue;
            }

            string caminhoEscolhido = caminhosProps[Random.Range(0, caminhosProps.Length)];
            InstanciarPrefab(caminhoEscolhido, posicao, grupoProps.transform);
            colocados++;
        }
    }

    private static void CriarMarcadoresDeCaminho(GameObject grupoMarcadores, Vector3[] posicoesCasas)
    {
        CriarMarcador(grupoMarcadores, "Marcador_Praca", centroPraca);

        for (int i = 0; i < posicoesCasas.Length; i++)
        {
            Vector3 frenteDaCasa = posicoesCasas[i] + new Vector3(0f, -2.5f, 0f);
            CriarMarcador(grupoMarcadores, $"Marcador_FrenteCasa_{i + 1}", frenteDaCasa);
        }
    }

    private static void CriarMarcador(GameObject grupo, string nome, Vector3 posicao)
    {
        GameObject marcador = new GameObject(nome);
        marcador.transform.SetParent(grupo.transform);
        marcador.transform.position = posicao;
        Undo.RegisterCreatedObjectUndo(marcador, "Gerar Rascunho da Vila");
    }

    private static GameObject InstanciarPrefab(string caminhoAsset, Vector3 posicao, Transform pai)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(caminhoAsset);

        if (prefab == null)
        {
            Debug.LogWarning($"GeradorRascunhoVila: prefab não encontrado em '{caminhoAsset}'.");
            return null;
        }

        GameObject instancia = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        instancia.transform.SetParent(pai);
        instancia.transform.position = posicao;

        Undo.RegisterCreatedObjectUndo(instancia, "Gerar Rascunho da Vila");
        return instancia;
    }
}
#endif

#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Acerta a personagem sem redesenhar a arte: hitbox nos pés, ritmo da caminhada,
// respiração parada e os quadros trocados do dano e da morte. Pode rodar de novo.
// Menu: Ferramentas/Itens/Ajustar Personagem.
public static class ArtePersonagem
{
    private const string Prefab = "Assets/Prefab/MCFem.prefab";
    private const string Controlador = "Assets/Animations/Player/Player.controller";
    private const string Animacoes = "Assets/Animations/Player/";
    private const string Folhas = "Assets/Sprites/MCFem/";

    private const float TempoPasso = 0.125f;      // 4 quadros em meio segundo
    private const float TempoRespiracao = 0.7f;
    private const float TempoDano = 0.085f;
    private const float TempoQueda = 0.1f;
    private const float UmQuadroDoClipe = 1f / 60f;

    private const int Cintura = 16;   // da cintura para cima o corpo desce 1 pixel ao respirar

    [MenuItem("Ferramentas/Itens/Ajustar Personagem")]
    public static void Ajustar()
    {
        AjustarHitbox();
        AjustarCaminhada();
        AjustarParada();
        AjustarDanoEQueda();
        LigarRitmoDaCaminhada();
        AssetDatabase.SaveAssets();
        Debug.Log("[Personagem] Hitbox e animações ajustadas.");
    }

    // A hitbox antiga era um círculo de 1x1, da largura do corpo inteiro e passando
    // dos pés: agarrava em tudo e não cabia em vão de um bloco. Agora é só a base.
    private static void AjustarHitbox()
    {
        GameObject jogadora = PrefabUtility.LoadPrefabContents(Prefab);
        var colisor = jogadora.GetComponent<CapsuleCollider2D>();
        colisor.direction = CapsuleDirection2D.Horizontal;
        colisor.size = new Vector2(0.7f, 0.4f);
        colisor.offset = new Vector2(0f, -0.82f);
        PrefabUtility.SaveAsPrefabAsset(jogadora, Prefab);
        PrefabUtility.UnloadPrefabContents(jogadora);
    }

    private static void AjustarCaminhada()
    {
        Definir("Walking Down", Quadros("Walking/MCF walking Down.png"), TempoPasso, true);
        Definir("Walking Up", Quadros("Walking/MCF walking Up.png"), TempoPasso, true);
        Definir("Walking", Quadros("Walking/MCF walking Right.png"), TempoPasso, true);
    }

    // De frente já existe o segundo quadro. De lado e de costas ele é feito a
    // partir da pose parada, descendo o tronco 1 pixel.
    private static void AjustarParada()
    {
        Definir("Idle Down", Quadros("Idle/Animation MCF Idle.png"), TempoRespiracao, true);

        Sprite costas = Quadros("Walking/MCF walking Up.png")[2];
        Sprite lado = Quadros("Walking/MCF walking Right.png")[2];
        Definir("Idle Up", new[] { costas, Respirando(costas, "MCF Respira Up") }, TempoRespiracao, true);
        Definir("Idle", new[] { lado, Respirando(lado, "MCF Respira Right") }, TempoRespiracao, true);
    }

    // O dano de lado terminava num quadro de frente, e a queda de costas usava
    // os quadros da queda de frente.
    private static void AjustarDanoEQueda()
    {
        Sprite[] dano = Quadros("Damage/MCF Damage right.png");
        Definir("Hurt", new[] { dano[0], dano[2], dano[1], dano[0] }, TempoDano, false);
        Definir("Dead Up", Quadros("Dead/MCF Die Up.png").Skip(4).ToArray(), TempoQueda, false);
    }

    // Correndo, os passos aceleram junto (Player.cs manda o valor de "Ritmo").
    private static void LigarRitmoDaCaminhada()
    {
        var controlador = AssetDatabase.LoadAssetAtPath<AnimatorController>(Controlador);
        if (controlador.parameters.All(p => p.name != "Ritmo"))
        {
            controlador.AddParameter(new AnimatorControllerParameter { name = "Ritmo", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
        }

        foreach (ChildAnimatorState filho in controlador.layers[0].stateMachine.states)
        {
            if (filho.state.name == "Walk")
            {
                filho.state.speedParameter = "Ritmo";
                filho.state.speedParameterActive = true;
                EditorUtility.SetDirty(filho.state);
            }
            else if (filho.state.name == "Idle Down")
            {
                SairNaHora(filho.state);
            }
        }
        EditorUtility.SetDirty(controlador);
    }

    // "Idle Down" é só o estado de entrada de cada cena. A saída em 0 de um clipe
    // que repete espera uma volta inteira, e isso travava a jogadora ao trocar de cena.
    private static void SairNaHora(AnimatorState estado)
    {
        foreach (AnimatorStateTransition transicao in estado.transitions)
        {
            transicao.hasExitTime = true;
            transicao.exitTime = 0.01f;
            transicao.hasFixedDuration = true;
            transicao.duration = 0f;
            EditorUtility.SetDirty(transicao);
        }
    }

    private static Sprite[] Quadros(string folha)
    {
        return AssetDatabase.LoadAllAssetsAtPath(Folhas + folha).OfType<Sprite>()
            .OrderBy(s => int.Parse(s.name.Substring(s.name.LastIndexOf('_') + 1))).ToArray();
    }

    // O último quadro se repete no fim do clipe para durar o mesmo que os outros.
    private static void Definir(string nome, Sprite[] sprites, float tempo, bool repetir)
    {
        var clipe = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{Animacoes}{nome}.anim");
        EditorCurveBinding ligacao = AnimationUtility.GetObjectReferenceCurveBindings(clipe)[0];

        float duracao = sprites.Length * tempo;
        var chaves = new ObjectReferenceKeyframe[sprites.Length + 1];
        for (int i = 0; i < sprites.Length; i++)
        {
            chaves[i] = new ObjectReferenceKeyframe { time = i * tempo, value = sprites[i] };
        }
        chaves[sprites.Length] = new ObjectReferenceKeyframe { time = duracao - UmQuadroDoClipe, value = sprites[sprites.Length - 1] };
        AnimationUtility.SetObjectReferenceCurve(clipe, ligacao, chaves);

        AnimationClipSettings ajustes = AnimationUtility.GetAnimationClipSettings(clipe);
        ajustes.stopTime = duracao;
        ajustes.loopTime = repetir;
        AnimationUtility.SetAnimationClipSettings(clipe, ajustes);
        EditorUtility.SetDirty(clipe);
    }

    private static Sprite Respirando(Sprite base_, string arquivo)
    {
        string origem = AssetDatabase.GetAssetPath(base_);
        var folha = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        folha.LoadImage(File.ReadAllBytes(origem));

        Rect r = base_.rect;
        int l = (int)r.width, a = (int)r.height;
        Color[] px = folha.GetPixels((int)r.x, (int)r.y, l, a);
        Object.DestroyImmediate(folha);

        var novo = new Color[px.Length];
        for (int y = 0; y < a; y++)
        {
            int linha = y >= Cintura ? Mathf.Min(y + 1, a - 1) : y;
            for (int x = 0; x < l; x++) novo[y * l + x] = px[linha * l + x];
        }

        var textura = new Texture2D(l, a, TextureFormat.RGBA32, false);
        textura.SetPixels(novo);
        textura.Apply();
        string caminho = $"{Folhas}Idle/{arquivo}.png";
        File.WriteAllBytes(caminho, textura.EncodeToPNG());
        Object.DestroyImmediate(textura);

        AssetDatabase.ImportAsset(caminho);
        var importador = (TextureImporter)AssetImporter.GetAtPath(caminho);
        importador.textureType = TextureImporterType.Sprite;
        importador.spriteImportMode = SpriteImportMode.Single;
        importador.spritePixelsPerUnit = 16;
        importador.filterMode = FilterMode.Point;
        importador.textureCompression = TextureImporterCompression.Uncompressed;
        importador.mipmapEnabled = false;
        importador.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(caminho);
    }
}
#endif

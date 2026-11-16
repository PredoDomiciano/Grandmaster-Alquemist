using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Teste das skins do personagem (Player/AparenciaJogador + Resources/Skins).
// Para disparar de fora do Unity (o Claude usa pelo PowerShell), criar o arquivo
// Temp/teste_skins.txt com o comando dentro:
//   montar  = roda Ferramentas/Itens/Montar Skins do Personagem e confere se TODO quadro
//             que o Animator da jogadora (e a pesca) usa tem par na skin masculina;
//   folhas  = (no Play) desenha cada animação dela e a dele lado a lado, com a câmera do
//             jogo, em Prints/teste_skin_<pasta>.png (linha de cima ela, de baixo ele);
//   vigiar  = (no Play) por 40 s confere, no fim de cada quadro, se o corpo da jogadora
//             mostra algum quadro dela com a skin masculina escolhida.
// Resultado em Prints/teste_skins.txt.
[InitializeOnLoad]
public static class TesteSkinsAoVivo
{
    private static readonly string Gatilho = Path.Combine(Directory.GetCurrentDirectory(), "Temp", "teste_skins.txt");
    private static readonly string Saida = Path.Combine(Directory.GetCurrentDirectory(), "Prints", "teste_skins.txt");
    private const string Controlador = "Assets/Animations/Player/Player.controller";
    private static bool rodando;

    static TesteSkinsAoVivo()
    {
        EditorApplication.update += Vigiar;
    }

    private static void Vigiar()
    {
        if (rodando || !File.Exists(Gatilho)) return;
        string teste = File.ReadAllText(Gatilho).Trim().ToLowerInvariant();
        File.Delete(Gatilho);
        Rodar(teste);
    }

    [MenuItem("Ferramentas/Testes/Skins - Conferir Pares")] private static void MMontar() => Rodar("montar");
    [MenuItem("Ferramentas/Testes/Skins - Folhas (Play)")] private static void MFolhas() => Rodar("folhas");

    private static async void Rodar(string teste)
    {
        rodando = true;
        Log($"== {teste} ({DateTime.Now:HH:mm:ss}) ==");
        try
        {
            switch (teste)
            {
                case "montar": ArteSkins.Montar(); Cobertura(); break;
                case "folhas": Folhas(SkinJogador.Masculino); break;
                case "folhas fem": Folhas(SkinJogador.Feminina); break;
                case "vigiar": await VigiarJogo(40f); break;
                case "vestir fem": Vestir(SkinJogador.Feminina); break;
                case "vestir masc": Vestir(SkinJogador.Masculino); break;
                case "vestir classica": Vestir(SkinJogador.Classica); break;
                default: Log("teste desconhecido: " + teste); break;
            }
        }
        catch (Exception e) { Log("FALHA exceção: " + e); }
        Log($"== fim de {teste} ==");
        rodando = false;
    }

    // Todos os quadros que a jogadora pode mostrar, agrupados pela pasta da folha (Walking, Axe…).
    private static SortedDictionary<string, List<List<Sprite>>> QuadrosDela()
    {
        var grupos = new SortedDictionary<string, List<List<Sprite>>>();
        var controlador = AssetDatabase.LoadAssetAtPath<AnimatorController>(Controlador);
        var vistos = new HashSet<string>();
        foreach (AnimationClip clipe in controlador.animationClips.OrderBy(c => c.name))
        {
            if (!vistos.Add(clipe.name)) continue;
            var lista = new List<Sprite>();
            foreach (EditorCurveBinding b in AnimationUtility.GetObjectReferenceCurveBindings(clipe))
            {
                if (b.type != typeof(SpriteRenderer)) continue;
                foreach (ObjectReferenceKeyframe k in AnimationUtility.GetObjectReferenceCurve(clipe, b))
                    if (k.value is Sprite s && !lista.Contains(s)) lista.Add(s);
            }
            if (lista.Count == 0) continue;
            string pasta = Path.GetFileName(Path.GetDirectoryName(AssetDatabase.GetAssetPath(lista[0])));
            if (!grupos.TryGetValue(pasta, out var g)) grupos[pasta] = g = new List<List<Sprite>>();
            g.Add(lista);
        }
        PosesPesca poses = PosesPesca.Carregar();
        if (poses != null) grupos["Pesca"] = new List<List<Sprite>> { poses.lado.ToList(), poses.baixo.ToList(), poses.cima.ToList() };
        return grupos;
    }

    private static void Cobertura()
    {
        CoberturaDe(SkinJogador.Masculino, "MCMasc", "PosesMasc");
        CoberturaDe(SkinJogador.Feminina, "MCFemPrata", "PosesFemPrata");
        SkinJogador cl = SkinJogador.Carregar(SkinJogador.Classica);
        Log(cl != null && cl.previaFrente != null && cl.previaFrente.Length == 4 ? "OK    skin clássica com prévia de 4 quadros" : "FALHA skin clássica sem prévia");
    }

    // Todo quadro que o Animator da jogadora (e a pesca) usa precisa de par na skin, vindo da pasta dela e com o pivô no mesmo lugar do corpo.
    private static void CoberturaDe(string id, string pastaSprites, string pastaPoses)
    {
        SkinJogador m = SkinJogador.Carregar(id);
        if (m == null) { Log($"FALHA Resources/Skins/{id} não existe"); return; }
        var mapa = m.Mapa;
        int total = 0, faltam = 0, tamanho = 0;
        foreach (var par in QuadrosDela())
            foreach (List<Sprite> clipe in par.Value)
                foreach (Sprite s in clipe)
                {
                    total++;
                    if (!mapa.TryGetValue(s, out Sprite dele)) { faltam++; Log($"FALHA sem par: {s.name} ({par.Key})"); continue; }
                    if (!AssetDatabase.GetAssetPath(dele).Contains(pastaSprites + "/") && !AssetDatabase.GetAssetPath(dele).Contains(pastaPoses + "/"))
                    { faltam++; Log($"FALHA par de {s.name} não é dele: {AssetDatabase.GetAssetPath(dele)}"); }
                    // O pivô em unidades a partir do canto não pode mudar de lugar no corpo:
                    // confere que o pivô fica no mesmo ponto relativo ao centro do recorte.
                    Vector2 a = (s.pivot - s.rect.size / 2f) / s.pixelsPerUnit, b = (dele.pivot - dele.rect.size / 2f) / dele.pixelsPerUnit;
                    if (dele.pixelsPerUnit != 16 || (a - b).magnitude > 0.07f)
                    { tamanho++; Log($"AVISO {s.name} -> {dele.name}: pivô ({a.x:0.00},{a.y:0.00}) x ({b.x:0.00},{b.y:0.00}), PPU {dele.pixelsPerUnit}"); }
                }
        Log($"{(faltam == 0 ? "OK   " : "FALHA")} {id}: {total} quadros da jogadora, {total - faltam} com par; {tamanho} avisos de pivô");
        Log(m.retrato != null && m.previaDireita != null && m.previaDireita.Length == 4 ? $"OK    skin {id} com retrato e prévia" : $"FALHA skin {id} sem retrato/prévia");
    }

    // Folhas de conferência: cada animação dela (em cima) e a dele (embaixo), desenhadas pela câmera do jogo
    // na posição da jogadora, 96x96 px de mundo por quadro (1 px de tela = 1 px da arte).
    // (no Play) troca a skin da jogadora na hora, como se tivesse sido escolhida na tela de criação.
    private static void Vestir(string id)
    {
        if (!Application.isPlaying || EstadoMundo.Atual == null) { Log("vestir: precisa estar no Play"); return; }
        EstadoMundo.Atual.skin = id;
        AparenciaJogador.Vestir();
        Log("OK    jogadora vestida com a skin " + id);
    }

    private static void Folhas(string id)
    {
        if (!Application.isPlaying) { Log("folhas: precisa estar no Play"); return; }
        Player jogadora = UnityEngine.Object.FindAnyObjectByType<Player>();
        SkinJogador m = SkinJogador.Carregar(id);
        if (jogadora == null || m == null) { Log("FALHA sem jogadora ou sem skin"); return; }
        SpriteRenderer corpo = jogadora.Corpo;
        Animator anim = jogadora.GetComponentInChildren<Animator>();
        var aparencia = jogadora.GetComponent<AparenciaJogador>();
        Camera cam = Camera.main;
        Sprite antes = corpo.sprite;
        bool animLigado = anim != null && anim.enabled, flip = corpo.flipX;
        if (anim != null) anim.enabled = false;
        if (aparencia != null) aparencia.enabled = false;
        corpo.flipX = false;

        const int C = 96;
        var rt = new RenderTexture(C, C, 24) { filterMode = FilterMode.Point };
        var ler = new Texture2D(C, C, TextureFormat.RGBA32, false);
        RenderTexture alvoAntes = cam.targetTexture;
        Vector3 camPos = cam.transform.position;
        float tam = cam.orthographicSize;
        cam.targetTexture = rt;
        cam.orthographicSize = C / 16f / 2f;
        cam.transform.position = new Vector3(corpo.transform.position.x, corpo.transform.position.y, camPos.z);

        SpriteRenderer visivel = Visivel(jogadora);
        bool flipVisivel = visivel.flipX;
        visivel.flipX = false;
        Color32[] Foto(Sprite s)
        {
            corpo.sprite = s;
            visivel.sprite = s;
            cam.Render();
            RenderTexture.active = rt;
            ler.ReadPixels(new Rect(0, 0, C, C), 0, 0);
            ler.Apply();
            RenderTexture.active = null;
            return ler.GetPixels32();
        }

        try
        {
            foreach (var par in QuadrosDela())
            {
                List<List<Sprite>> clipes = par.Value;
                int colunas = clipes.Max(c => c.Count), linhas = clipes.Count * 2;
                var folha = new Texture2D(colunas * C, linhas * C, TextureFormat.RGBA32, false);
                var fundo = new Color32[folha.width * folha.height];
                for (int i = 0; i < fundo.Length; i++) fundo[i] = new Color32(30, 30, 36, 255);
                folha.SetPixels32(fundo);
                for (int c = 0; c < clipes.Count; c++)
                    for (int q = 0; q < clipes[c].Count; q++)
                    {
                        Sprite dela = clipes[c][q];
                        Sprite dele = m.Mapa.TryGetValue(dela, out Sprite t) ? t : null;
                        // Texture2D conta y de baixo para cima: a 1ª linha da folha fica no alto.
                        folha.SetPixels32(q * C, (linhas - 1 - c * 2) * C, C, C, Foto(dela));
                        if (dele != null) folha.SetPixels32(q * C, (linhas - 2 - c * 2) * C, C, C, Foto(dele));
                    }
                folha.Apply();
                // ampliada 2x para ver os pixels
                var grande = new Texture2D(folha.width * 2, folha.height * 2, TextureFormat.RGBA32, false);
                for (int y = 0; y < grande.height; y++)
                    for (int x = 0; x < grande.width; x++) grande.SetPixel(x, y, folha.GetPixel(x / 2, y / 2));
                grande.Apply();
                string arq = Path.Combine("Prints", $"teste_skin_{(id == SkinJogador.Masculino ? "" : id + "_")}{par.Key.Replace(' ', '_')}.png");
                File.WriteAllBytes(arq, grande.EncodeToPNG());
                UnityEngine.Object.Destroy(folha);
                UnityEngine.Object.Destroy(grande);
                Log($"OK    {arq}: {clipes.Count} animações");
            }
        }
        finally
        {
            cam.targetTexture = alvoAntes;
            cam.orthographicSize = tam;
            cam.transform.position = camPos;
            rt.Release();
            corpo.sprite = antes;
            corpo.flipX = flip;
            visivel.flipX = flipVisivel;
            if (anim != null) anim.enabled = animLigado;
            if (aparencia != null) aparencia.enabled = true;
        }
    }

    // Enquanto o Claude joga (andar, ferramentas, pesca…), anota se aparece algum quadro dela.
    private static async Awaitable VigiarJogo(float segundos)
    {
        if (!Application.isPlaying) { Log("vigiar: precisa estar no Play"); return; }
        Player jogadora = UnityEngine.Object.FindAnyObjectByType<Player>();
        if (jogadora == null) { Log("FALHA sem jogadora"); return; }
        Log($"skin no save: '{EstadoMundo.Atual?.skin}', AparenciaJogador: {(jogadora.GetComponent<AparenciaJogador>() != null ? "sim" : "não")}");
        var vistos = new HashSet<string>();
        int quadros = 0, dela = 0;
        float fim = Time.realtimeSinceStartup + segundos;
        while (Time.realtimeSinceStartup < fim && Application.isPlaying)
        {
            await Awaitable.EndOfFrameAsync();
            if (jogadora == null) jogadora = UnityEngine.Object.FindAnyObjectByType<Player>();
            if (jogadora == null) continue;
            Sprite s = Visivel(jogadora).sprite;
            if (s == null) continue;
            quadros++;
            string caminho = AssetDatabase.GetAssetPath(s);
            bool ehDela = caminho.Contains("/MCFem/") || caminho.Contains("Pesca/Poses/");
            if (ehDela) { dela++; if (vistos.Add("ELA " + s.name)) Log("FALHA quadro dela na tela: " + s.name); }
            else vistos.Add(s.name);
        }
        Log($"{(dela == 0 ? "OK   " : "FALHA")} {quadros} quadros vigiados, {dela} dela; quadros dele vistos: {vistos.Count(v => !v.StartsWith("ELA"))}");
        Log("vistos: " + string.Join(", ", vistos.Where(v => !v.StartsWith("ELA")).OrderBy(v => v)));
    }

    // O que aparece na tela: a OrdemPelosPes esconde o corpo e desenha uma cópia ("Visual").
    private static SpriteRenderer Visivel(Player jogadora)
    {
        foreach (SpriteRenderer r in jogadora.GetComponentsInChildren<SpriteRenderer>())
            if (r.gameObject.name == "Visual") return r;
        return jogadora.Corpo;
    }

    private static void Log(string texto)
    {
        Debug.Log("[TesteSkins] " + texto);
        File.AppendAllText(Saida, texto + Environment.NewLine, Encoding.UTF8);
    }
}

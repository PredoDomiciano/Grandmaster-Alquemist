#if UNITY_EDITOR
using System;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Roda comandos do Editor escritos em Temp/comando_editor.txt (um por linha, fora do Play),
// para conferir cenas sem clicar em nada. Resultado em Prints/comando_editor.txt.
//   menu <caminho do menu>                           roda um item do menu
//   salvar                                           salva a cena aberta (se tiver mudanças)
//   foto <nome> <cena> <x> <y> <altura>              foto da cena → Prints/<nome>.png
//   colisao <cena> <x0> <x1> <y0> <y1>               mapa do que bloqueia os pés (# = bloqueado)
// Não troca de cena se a cena aberta tiver mudanças não salvas.
[InitializeOnLoad]
public static class ComandosPorArquivo
{
    private const string Arquivo = "Temp/comando_editor.txt";
    private const string Saida = "Prints/comando_editor.txt";

    static ComandosPorArquivo()
    {
        EditorApplication.update += Vigiar;
    }

    private static void Vigiar()
    {
        if (!File.Exists(Arquivo) || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        string[] linhas = File.ReadAllLines(Arquivo);
        File.Delete(Arquivo);
        var log = new StringBuilder($"== {DateTime.Now:dd/MM HH:mm:ss} ==\n");
        void Anotar(string texto, string pilha, LogType tipo)
        {
            if (tipo != LogType.Warning) log.AppendLine($"[{tipo}] {texto}" + (tipo == LogType.Exception ? "\n" + pilha : ""));
        }
        Application.logMessageReceived += Anotar;
        foreach (string linha in linhas)
        {
            if (string.IsNullOrWhiteSpace(linha)) continue;
            log.AppendLine("> " + linha);
            try { Rodar(linha.Trim(), log); }
            catch (Exception e) { log.AppendLine("erro: " + e); break; }
        }
        Application.logMessageReceived -= Anotar;
        log.AppendLine("fim");
        File.WriteAllText(Saida, log.ToString());
    }

    private static float N(string s) => float.Parse(s, CultureInfo.InvariantCulture);

    private static void Rodar(string linha, StringBuilder log)
    {
        string[] p = linha.Split(' ');
        if (p[0] == "menu")
        {
            if (SceneManager.GetActiveScene().isDirty) throw new Exception("cena aberta tem mudanças não salvas: " + SceneManager.GetActiveScene().path);
            log.AppendLine(EditorApplication.ExecuteMenuItem(linha.Substring(5)) ? "ok" : "menu não encontrado");
        }
        else if (p[0] == "foto")
        {
            Abrir(p[2]);
            Foto(p[1], N(p[3]), N(p[4]), N(p[5]));
        }
        else if (p[0] == "colisao")
        {
            Abrir(p[1]);
            Colisao(N(p[2]), N(p[3]), N(p[4]), N(p[5]), log);
        }
        else if (p[0] == "salvar")
        {
            Scene aberta = SceneManager.GetActiveScene();
            log.AppendLine($"{aberta.path}: {(aberta.isDirty ? "tinha mudanças, " + (EditorSceneManager.SaveScene(aberta) ? "salva" : "NÃO salvou") : "sem mudanças")}");
        }
        else log.AppendLine("comando desconhecido");
    }

    private static void Abrir(string cena)
    {
        Scene atual = SceneManager.GetActiveScene();
        if (atual.name == cena) return;
        if (atual.isDirty) throw new Exception("cena aberta tem mudanças não salvas: " + atual.path);
        EditorSceneManager.OpenScene($"Assets/Scenes/{cena}.unity");
    }

    private static void Foto(string nome, float x, float y, float altura)
    {
        const int L = 1280, A = 800;
        var go = new GameObject("Camera da foto") { hideFlags = HideFlags.HideAndDontSave };
        var cam = go.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = altura / 2f;
        cam.transform.position = new Vector3(x, y, -10f);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.magenta;   // vazio do mapa aparece rosa
        var rt = new RenderTexture(L, A, 24);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture antes = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(L, A, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, L, A), 0, 0);
        tex.Apply();
        RenderTexture.active = antes;
        File.WriteAllBytes($"Prints/{nome}.png", tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        cam.targetTexture = null;
        rt.Release();
        UnityEngine.Object.DestroyImmediate(go);
    }

    // Uma letra a cada 0,5 unidade, de cima para baixo: os pés da jogadora (0,6 × 0,3) cabem ali?
    private static void Colisao(float x0, float x1, float y0, float y1, StringBuilder log)
    {
        Physics2D.SyncTransforms();
        for (float y = y1; y >= y0; y -= 0.5f)
        {
            log.Append(y.ToString("0.0", CultureInfo.InvariantCulture).PadLeft(6) + " ");
            for (float x = x0; x <= x1; x += 0.5f)
            {
                bool solido = false, gatilho = false;
                foreach (Collider2D c in Physics2D.OverlapBoxAll(new Vector2(x, y), new Vector2(0.6f, 0.3f), 0f))
                {
                    if (c.GetComponentInParent<Player>() != null) continue;
                    if (c.isTrigger) gatilho |= c.GetComponent<SceneTransition>() != null; else solido = true;
                }
                log.Append(solido ? '#' : gatilho ? 'S' : '.');
            }
            log.AppendLine();
        }
    }
}
#endif

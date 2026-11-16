using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Configurações do jogador (tela de Opções): volumes, tela cheia, resolução e qualidade.
// Ficam no PlayerPrefs (separadas do save do jogo, valem para qualquer jogo salvo) e são
// aplicadas sozinhas quando o jogo abre.
// Os volumes de música e ambiente ficam guardados para os sons usarem quando entrarem no jogo:
// cada som multiplica o próprio volume por VolumeMusica ou VolumeAmbiente; o Som Geral já vale
// para tudo pelo AudioListener.
public static class ConfiguracoesJogo
{
    private const string KGeral = "cfg_volGeral", KMusica = "cfg_volMusica", KAmbiente = "cfg_volAmbiente";
    private const string KQualidade = "cfg_qualidade", KTelaCheia = "cfg_telaCheia", KLargura = "cfg_resLargura", KAltura = "cfg_resAltura";

    // Avisa quem toca som (ou mostra os valores) que alguma configuração mudou.
    public static event Action Mudou;

    // ---------- áudio (0 a 1) ----------
    public static float VolumeGeral
    {
        get => PlayerPrefs.GetFloat(KGeral, 0.8f);
        set { PlayerPrefs.SetFloat(KGeral, Mathf.Clamp01(value)); AudioListener.volume = Mathf.Clamp01(value); Gravar(); }
    }
    public static float VolumeMusica
    {
        get => PlayerPrefs.GetFloat(KMusica, 0.7f);
        set { PlayerPrefs.SetFloat(KMusica, Mathf.Clamp01(value)); Gravar(); }
    }
    public static float VolumeAmbiente
    {
        get => PlayerPrefs.GetFloat(KAmbiente, 0.7f);
        set { PlayerPrefs.SetFloat(KAmbiente, Mathf.Clamp01(value)); Gravar(); }
    }

    // ---------- vídeo ----------
    public static bool TelaCheia
    {
        get => Screen.fullScreenMode != FullScreenMode.Windowed;
        set
        {
            PlayerPrefs.SetInt(KTelaCheia, value ? 1 : 0);
            Screen.fullScreenMode = value ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
            Gravar();
        }
    }

    public static int Qualidade
    {
        get => QualitySettings.GetQualityLevel();
        set
        {
            int nivel = Mathf.Clamp(value, 0, QualitySettings.names.Length - 1);
            PlayerPrefs.SetInt(KQualidade, nivel);
            QualitySettings.SetQualityLevel(nivel, true);
            Gravar();
        }
    }

    // Resoluções do monitor, sem repetir (a mesma resolução aparece uma vez por taxa de atualização),
    // da maior para a menor. Só 16:9, 16:10 e 4:3 a partir de 1024 de largura, para a lista não ficar enorme.
    public static List<Vector2Int> Resolucoes()
    {
        var lista = Screen.resolutions
            .Select(r => new Vector2Int(r.width, r.height))
            .Where(r => r.x >= 1024)
            .Distinct()
            .OrderByDescending(r => r.x).ThenByDescending(r => r.y)
            .ToList();
        var atual = ResolucaoAtual();
        if (!lista.Contains(atual)) lista.Insert(0, atual);
        return lista;
    }

    public static Vector2Int ResolucaoAtual()
    {
        // em tela cheia, Screen.width/height é o tamanho da janela; Screen.currentResolution é o do monitor
        return new Vector2Int(Screen.width, Screen.height);
    }

    public static void DefinirResolucao(Vector2Int r)
    {
        PlayerPrefs.SetInt(KLargura, r.x);
        PlayerPrefs.SetInt(KAltura, r.y);
        Screen.SetResolution(r.x, r.y, Screen.fullScreenMode);
        Gravar();
    }

    // Nomes das qualidades em português (os níveis vêm do Project Settings > Quality).
    public static string NomeQualidade(string nome)
    {
        switch (nome)
        {
            case "Very Low": return "Muito baixa";
            case "Low": return "Baixa";
            case "Medium": return "Média";
            case "High": return "Alta";
            case "Very High": return "Muito alta";
            case "Ultra": return "Ultra";
            case "Mobile": return "Leve";
            case "PC": return "Padrão";
            default: return nome;
        }
    }

    private static void Gravar()
    {
        PlayerPrefs.Save();
        Mudou?.Invoke();
    }

    // Aplica o que estava guardado assim que o jogo abre (antes da primeira cena).
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void AplicarAoAbrir()
    {
        AudioListener.volume = VolumeGeral;
#if !UNITY_EDITOR
        // Só no jogo compilado: no Editor a janela do Game não muda de tamanho e a qualidade
        // escolhida ao abrir mudaria a configuração do projeto (ProjectSettings).
        if (PlayerPrefs.HasKey(KQualidade)) QualitySettings.SetQualityLevel(Mathf.Clamp(PlayerPrefs.GetInt(KQualidade), 0, QualitySettings.names.Length - 1), true);
        if (PlayerPrefs.HasKey(KLargura))
        {
            bool cheia = PlayerPrefs.GetInt(KTelaCheia, 1) == 1;
            Screen.SetResolution(PlayerPrefs.GetInt(KLargura), PlayerPrefs.GetInt(KAltura), cheia ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
        }
#endif
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Configurações do jogador (tela de Opções): volumes, sem som minimizado, tela cheia, resolução, qualidade e VSync.
// Ficam no PlayerPrefs (separadas do save do jogo, valem para qualquer jogo salvo) e são
// aplicadas sozinhas quando o jogo abre.
// Os volumes de música e ambiente ficam guardados para os sons usarem quando entrarem no jogo:
// cada som multiplica o próprio volume por VolumeMusica ou VolumeAmbiente; o Som Geral já vale
// para tudo pelo AudioListener.
public static class ConfiguracoesJogo
{
    private const string KGeral = "cfg_volGeral", KMusica = "cfg_volMusica", KAmbiente = "cfg_volAmbiente";
    private const string KQualidade = "cfg_qualidade", KTelaCheia = "cfg_telaCheia", KLargura = "cfg_resLargura", KAltura = "cfg_resAltura";
    private const string KMudo = "cfg_mudoMinimizado", KVSync = "cfg_vsync";
    public const float PadraoGeral = 0.8f, PadraoMusica = 0.7f, PadraoAmbiente = 0.7f;

    // Avisa quem toca som (ou mostra os valores) que alguma configuração mudou.
    public static event Action Mudou;

    // ---------- áudio (0 a 1) ----------
    public static float VolumeGeral
    {
        get => PlayerPrefs.GetFloat(KGeral, PadraoGeral);
        set { PlayerPrefs.SetFloat(KGeral, Mathf.Clamp01(value)); AudioListener.volume = Mathf.Clamp01(value); Gravar(); }
    }
    public static float VolumeMusica
    {
        get => PlayerPrefs.GetFloat(KMusica, PadraoMusica);
        set { PlayerPrefs.SetFloat(KMusica, Mathf.Clamp01(value)); Gravar(); }
    }
    public static float VolumeAmbiente
    {
        get => PlayerPrefs.GetFloat(KAmbiente, PadraoAmbiente);
        set { PlayerPrefs.SetFloat(KAmbiente, Mathf.Clamp01(value)); Gravar(); }
    }

    // Sem som quando a janela do jogo perde o foco (minimizada ou atrás de outra janela).
    public static bool MudoMinimizado
    {
        get => PlayerPrefs.GetInt(KMudo, 1) == 1;
        set { PlayerPrefs.SetInt(KMudo, value ? 1 : 0); if (!value) AudioListener.pause = false; Gravar(); }
    }

    // ---------- vídeo ----------
    // Sincronia vertical: sem ela a placa de vídeo desenha quadros à toa (e pode rasgar a imagem).
    public static bool VSync
    {
        get => PlayerPrefs.GetInt(KVSync, 1) == 1;
        set { PlayerPrefs.SetInt(KVSync, value ? 1 : 0); AplicarVSync(); Gravar(); }
    }

    // Só no jogo compilado: no Editor mudaria a configuração do projeto (ProjectSettings).
    private static void AplicarVSync()
    {
#if !UNITY_EDITOR
        QualitySettings.vSyncCount = VSync ? 1 : 0;
#endif
    }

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
            AplicarVSync();   // cada nível de qualidade traz o próprio VSync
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
        Application.focusChanged -= AoMudarFoco;
        Application.focusChanged += AoMudarFoco;
#if !UNITY_EDITOR
        // Só no jogo compilado: no Editor a janela do Game não muda de tamanho e a qualidade
        // escolhida ao abrir mudaria a configuração do projeto (ProjectSettings).
        if (PlayerPrefs.HasKey(KQualidade)) QualitySettings.SetQualityLevel(Mathf.Clamp(PlayerPrefs.GetInt(KQualidade), 0, QualitySettings.names.Length - 1), true);
        if (PlayerPrefs.HasKey(KLargura))
        {
            bool cheia = PlayerPrefs.GetInt(KTelaCheia, 1) == 1;
            Screen.SetResolution(PlayerPrefs.GetInt(KLargura), PlayerPrefs.GetInt(KAltura), cheia ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
        }
        AplicarVSync();
#endif
    }

    private static void AoMudarFoco(bool foco) => AudioListener.pause = !foco && MudoMinimizado;
}

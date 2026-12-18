using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

// Sons do jogo (18/12, primeira versão para o Diogo e o Pedro terem noção):
// música de cada cena, ambiente da caverna e efeitos (ferramentas e passos).
// Criado sozinho ao abrir o jogo e fica entre as cenas. Os arquivos ficam em
// Resources/Sons/Musica e Resources/Sons/Efeitos, gerados por Docs/Sons/gerador/sons_novos.js.
// Efeito com variações (<id>_1, <id>_2...) sorteia uma a cada vez.
// Volumes: música × Opções/Música, ambiente e efeitos × Opções/Ambiente, tudo × Som Geral (AudioListener).
public class Sons : MonoBehaviour
{
    // Efeitos (ferramentas, passos, árvore) também seguem a barra Ambiente das Opções e ficam bem abaixo
    // da música: na 1ª versão o Diogo achou tudo alto demais (18/12).
    private const float VolMusica = 0.55f, VolAmbiente = 0.9f, VolEfeitos = 0.4f, TempoTroca = 1.5f;

    private static Sons inst;
    private AudioSource musica, musicaSaindo, ambiente;
    private readonly List<AudioSource> efeitos = new List<AudioSource>();
    private readonly Dictionary<string, AudioClip[]> guardados = new Dictionary<string, AudioClip[]>();
    private AudioListener ouvido;
    private float fadeMusica = 1f;
    private Coroutine troca;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Criar()
    {
        if (inst != null) return;
        GameObject go = new GameObject("Sons");
        DontDestroyOnLoad(go);
        inst = go.AddComponent<Sons>();
    }

    private void Awake()
    {
        musica = Fonte(true);
        musicaSaindo = Fonte(true);
        ambiente = Fonte(true);
        for (int i = 0; i < 12; i++) efeitos.Add(Fonte(false));
        ouvido = gameObject.AddComponent<AudioListener>();
        SceneManager.sceneLoaded += AoCarregar;
        ConfiguracoesJogo.Mudou += AplicarVolumes;
        AoCarregar(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= AoCarregar;
        ConfiguracoesJogo.Mudou -= AplicarVolumes;
    }

    private AudioSource Fonte(bool loop)
    {
        AudioSource a = gameObject.AddComponent<AudioSource>();
        a.playOnAwake = false;
        a.loop = loop;
        a.spatialBlend = 0f; // som "na tela", sem posição (jogo visto de cima)
        return a;
    }

    // ---------- cenas ----------
    private void AoCarregar(Scene cena, LoadSceneMode modo)
    {
        // Só um ouvido por vez: a câmera da cena tem o dela; se não tiver, usa o deste objeto.
        bool outro = false;
        foreach (AudioListener l in FindObjectsByType<AudioListener>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            if (l != ouvido && l.enabled) outro = true;
        ouvido.enabled = !outro;

        string nome = cena.name;
        string m = nome == "MainMenu" ? "musica_menu" : nome == "Masmorra" ? null : "musica_jogo";
        string amb = nome == "Masmorra" ? "cav_ambiente" : null;
        TrocarMusica(m);
        TrocarAmbiente(amb);

        // passos da jogadora
        Player p = FindAnyObjectByType<Player>();
        if (p != null && p.GetComponent<PassosJogador>() == null) p.gameObject.AddComponent<PassosJogador>();
    }

    private void TrocarMusica(string id)
    {
        AudioClip clip = id != null ? Musica(id) : null;
        if (clip != null && musica.clip == clip && musica.isPlaying) return; // mesma música: continua de onde estava
        if (clip == null && !musica.isPlaying) return;
        if (troca != null) StopCoroutine(troca);
        troca = StartCoroutine(Trocar(clip));
    }

    private IEnumerator Trocar(AudioClip novo)
    {
        // a que tocava vai sumindo enquanto a nova cresce (tempo sem pausa: vale no menu e na pausa)
        AudioSource velha = musica;
        musica = musicaSaindo;
        musicaSaindo = velha;
        float volVelha = velha.volume;
        if (novo != null) { musica.clip = novo; musica.Play(); }
        for (float t = 0f; t < TempoTroca; t += Time.unscaledDeltaTime)
        {
            float k = t / TempoTroca;
            velha.volume = volVelha * (1f - k);
            fadeMusica = k;
            AplicarVolumes();
            yield return null;
        }
        velha.Stop();
        velha.clip = null;
        fadeMusica = 1f;
        AplicarVolumes();
        troca = null;
    }

    private void TrocarAmbiente(string id)
    {
        AudioClip clip = id != null ? Musica(id) : null;
        if (ambiente.clip == clip && (clip == null || ambiente.isPlaying)) return;
        ambiente.Stop();
        ambiente.clip = clip;
        if (clip != null) ambiente.Play();
        AplicarVolumes();
    }

    private void AplicarVolumes()
    {
        if (musica == null) return;
        musica.volume = VolMusica * ConfiguracoesJogo.VolumeMusica * fadeMusica;
        ambiente.volume = VolAmbiente * ConfiguracoesJogo.VolumeAmbiente;
    }

    private AudioClip Musica(string id)
    {
        if (!guardados.TryGetValue("m:" + id, out AudioClip[] c))
        {
            AudioClip a = Resources.Load<AudioClip>("Sons/Musica/" + id);
            c = a != null ? new[] { a } : new AudioClip[0];
            guardados["m:" + id] = c;
            if (a == null) Debug.LogWarning("Sons: música não encontrada: " + id);
        }
        return c.Length > 0 ? c[0] : null;
    }

    // ---------- efeitos ----------
    // Toca um efeito (sorteia a variação e varia um pouco a altura para não soar repetido).
    public static void Tocar(string id, float volume = 1f, float variacaoTom = 0.05f)
    {
        if (inst == null) Criar();
        inst.TocarEfeito(id, volume, variacaoTom);
    }

    private void TocarEfeito(string id, float volume, float variacaoTom)
    {
        AudioClip[] clips = Efeito(id);
        if (clips.Length == 0) return;
        Tocados++;
        UltimoTocado = id;

        AudioSource livre = null;
        foreach (AudioSource a in efeitos) if (!a.isPlaying) { livre = a; break; }
        if (livre == null) livre = efeitos[0]; // tudo ocupado: corta o mais antigo da lista
        livre.clip = clips[Random.Range(0, clips.Length)];
        livre.pitch = 1f + Random.Range(-variacaoTom, variacaoTom);
        livre.volume = Mathf.Clamp01(volume * VolEfeitos * ConfiguracoesJogo.VolumeAmbiente);
        livre.Play();
    }

    private AudioClip[] Efeito(string id)
    {
        if (!guardados.TryGetValue(id, out AudioClip[] clips))
        {
            List<AudioClip> lista = new List<AudioClip>();
            AudioClip unico = Resources.Load<AudioClip>("Sons/Efeitos/" + id);
            if (unico != null) lista.Add(unico);
            for (int i = 1; i <= 9; i++)
            {
                AudioClip v = Resources.Load<AudioClip>("Sons/Efeitos/" + id + "_" + i);
                if (v == null) break;
                lista.Add(v);
            }
            clips = lista.ToArray();
            guardados[id] = clips;
            if (clips.Length == 0) Debug.LogWarning("Sons: efeito não encontrado: " + id);
        }
        return clips;
    }

    // Para os testes: quantas variações o efeito tem, quantos efeitos já tocaram e o último,
    // qual música e qual ambiente estão tocando agora.
    public static int Variacoes(string id) { if (inst == null) Criar(); return inst.Efeito(id).Length; }
    public static int Tocados;
    public static string UltimoTocado = "";
    public static string MusicaAtual => inst != null && inst.musica.clip != null && inst.musica.isPlaying ? inst.musica.clip.name : "";
    public static string AmbienteAtual => inst != null && inst.ambiente.clip != null && inst.ambiente.isPlaying ? inst.ambiente.clip.name : "";
}

// Passos da jogadora: um passo a cada 1,25 unidade andada (a animação de andar dá 2 passos a cada
// 0,5 s; no prefab ela anda a 5 u/s e a animação acelera junto com a corrida, então a distância por passo é sempre a mesma).
// O som depende do chão debaixo dos pés.
public class PassosJogador : MonoBehaviour
{
    private const float Passo = 1.25f;
    private Player player;
    private Vector3 ultima;
    private float andado;
    private Tilemap estrada;
    private Bounds ponte;
    private bool temPonte;
    private string cena;

    private void Awake()
    {
        player = GetComponent<Player>();
        ultima = transform.position;
        andado = Passo * 0.7f;
    }

    private void Update()
    {
        if (cena != SceneManager.GetActiveScene().name) AcharChao();
        Vector3 agora = transform.position;
        float d = Vector2.Distance(agora, ultima);
        ultima = agora;
        bool andando = player != null && !player.IsDead && Time.timeScale > 0f && player.MovimentoPedido.sqrMagnitude > 0.01f;
        if (!andando || d > 1.5f) // parada ou teleporte: o próximo passo sai logo que voltar a andar
        {
            andado = Passo * 0.7f;
            return;
        }
        andado += d;
        if (andado < Passo) return;
        andado -= Passo;
        string chao = Chao();
        Sons.Tocar("passo_" + chao, chao == "caverna" ? 0.3f : 0.22f, 0.06f);
    }

    private void AcharChao()
    {
        cena = SceneManager.GetActiveScene().name;
        estrada = null;
        temPonte = false;
        foreach (Tilemap t in FindObjectsByType<Tilemap>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            if (t.name == "Road" && t.gameObject.scene == SceneManager.GetActiveScene()) estrada = t;
        GameObject p = GameObject.Find("Ponte");
        if (p != null)
            foreach (Renderer r in p.GetComponentsInChildren<Renderer>())
            {
                if (!temPonte) { ponte = r.bounds; temPonte = true; }
                else ponte.Encapsulate(r.bounds);
            }
    }

    public string Chao()
    {
        Vector3 pes = transform.position + Vector3.down; // pivô no meio do corpo, pés 1 unidade abaixo
        if (pes.x > 200f && pes.y > 200f) return "madeira"; // interiores (casas, loja, dojos)
        if (cena == "Masmorra") return "caverna";
        if (cena == "Mines" || cena == "MontanhaFerro") return "pedra";
        if (temPonte && ponte.Contains(new Vector3(pes.x, pes.y, ponte.center.z))) return "madeira";
        if (estrada != null && estrada.HasTile(PlayerActionArea.CelulaDesenhadaEm(estrada, pes)))
            return cena == "MainFarm" ? "terra" : "pedra";
        return "grama";
    }
}

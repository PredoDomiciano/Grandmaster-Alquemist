using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// Troca os textos da tela para o idioma escolhido (ver Idioma), sem mexer nos scripts que os escrevem:
// a cada quadro, depois de todos os outros scripts, confere os textos (TextMeshPro) que mudaram e
// escreve a tradução. Guarda o original de cada um para voltar ao português quando o jogador trocar.
// Em português não faz nada. O texto que o jogador digita (nome, fazenda...) nunca é traduzido.
[DefaultExecutionOrder(10000)]
public class Tradutor : MonoBehaviour
{
    private class Estado { public string original, escrito; public bool ignorar; }

    private readonly Dictionary<TMP_Text, Estado> estados = new Dictionary<TMP_Text, Estado>();
    private readonly List<TMP_Text> visiveis = new List<TMP_Text>();
    private readonly List<TMP_Text> novos = new List<TMP_Text>();
    private float proximaBusca;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Criar()
    {
        var go = new GameObject("~Tradutor");
        DontDestroyOnLoad(go);
        go.AddComponent<Tradutor>();
    }

    private void OnEnable()
    {
        TMPro_EventManager.TEXT_CHANGED_EVENT.Add(AoMudarTexto);
        Idioma.Mudou += AoMudarIdioma;
        SceneManager.sceneLoaded += AoCarregarCena;
    }

    private void OnDisable()
    {
        TMPro_EventManager.TEXT_CHANGED_EVENT.Remove(AoMudarTexto);
        Idioma.Mudou -= AoMudarIdioma;
        SceneManager.sceneLoaded -= AoCarregarCena;
    }

    // Texto que acabou de mudar (janela nova, aviso...): confere já no próximo LateUpdate.
    private void AoMudarTexto(Object obj)
    {
        if (Idioma.EmIngles && obj is TMP_Text t) novos.Add(t);
    }

    private void AoCarregarCena(Scene cena, LoadSceneMode modo)
    {
        proximaBusca = 0f;
        // tira da lista os textos da cena que saiu
        var mortos = new List<TMP_Text>();
        foreach (var par in estados) if (par.Key == null) mortos.Add(par.Key);
        foreach (var t in mortos) estados.Remove(t);
    }

    private void LateUpdate()
    {
        if (!Idioma.EmIngles) return;
        if (Time.unscaledTime >= proximaBusca)
        {
            visiveis.Clear();
            visiveis.AddRange(FindObjectsByType<TMP_Text>(FindObjectsInactive.Exclude, FindObjectsSortMode.None));
            proximaBusca = Time.unscaledTime + 0.4f;
        }
        for (int i = 0; i < visiveis.Count; i++) Conferir(visiveis[i]);
        if (novos.Count > 0)
        {
            var lote = novos.ToArray();
            novos.Clear();
            foreach (var t in lote) Conferir(t);
        }
    }

    private void Conferir(TMP_Text t)
    {
        if (t == null) return;
        string agora = t.text;
        if (!estados.TryGetValue(t, out Estado e))
        {
            e = new Estado { ignorar = DigitadoPeloJogador(t) };
            estados[t] = e;
        }
        if (e.ignorar || agora == e.escrito) return;   // é o que nós escrevemos: nada mudou
        // texto novo vindo do jogo, em português
        e.original = agora;
        e.escrito = Idioma.T(agora);
        if (!ReferenceEquals(e.escrito, agora) && e.escrito != agora) t.text = e.escrito;
    }

    // O texto de dentro de um campo de digitação é o que o jogador escreveu (o "Escreva aqui" pode traduzir).
    private static bool DigitadoPeloJogador(TMP_Text t)
    {
        TMP_InputField campo = t.GetComponentInParent<TMP_InputField>(true);
        return campo != null && campo.textComponent == t;
    }

    private void AoMudarIdioma()
    {
        proximaBusca = 0f;
        if (Idioma.EmIngles) return;   // o LateUpdate traduz tudo no próximo quadro
        // de volta ao português: devolve o original de cada texto que ainda mostra a nossa tradução
        foreach (var par in estados)
        {
            if (par.Key == null || par.Value.ignorar) continue;
            if (par.Key.text == par.Value.escrito && par.Value.original != null) par.Key.text = par.Value.original;
        }
        estados.Clear();
    }
}

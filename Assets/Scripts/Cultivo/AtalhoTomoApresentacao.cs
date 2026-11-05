using UnityEngine;
using UnityEngine.InputSystem;

// Atalho de apresentação: F5 derruba o Tomo de Cultivo Simples ao lado da
// jogadora, em qualquer cena e também no jogo compilado. Serve para mostrar
// o sistema de cultivo sem precisar descer até o andar 5 da masmorra.
//
// O F6 do GerenciadorMasmorra faz algo parecido, mas só existe dentro da
// masmorra e só no Editor. Este aqui se cria sozinho, sem precisar de setup
// em cena nenhuma.
public class AtalhoTomoApresentacao : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Iniciar()
    {
        var go = new GameObject("~AtalhoTomoApresentacao");
        go.AddComponent<AtalhoTomoApresentacao>();
        DontDestroyOnLoad(go);
    }

    private void Update()
    {
        if (Keyboard.current == null || !Keyboard.current.f5Key.wasPressedThisFrame)
        {
            return;
        }

        Derrubar();
    }

    private void Derrubar()
    {
        ItemTomo tomo = ItemTomo.Simples;
        if (tomo == null)
        {
            Debug.LogWarning("[AtalhoTomo] Não achei '" + ItemTomo.CaminhoResources + "' em Resources.");
            return;
        }

        GameObject jogadora = GameObject.FindGameObjectWithTag("Player");
        if (jogadora == null)
        {
            return;
        }

        // Mesmo deslocamento que a masmorra usa no F6: ao lado dos pés.
        Vector3 posicao = jogadora.transform.position + new Vector3(1.2f, -0.6f, 0f);

        var go = new GameObject(tomo.itemName + " no Chao");
        go.transform.position = posicao;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = tomo.icon;
        sr.sortingOrder = 6;

        // Copia o material da jogadora para o tomo receber a mesma luz da cena.
        SpriteRenderer dela = jogadora.GetComponentInChildren<SpriteRenderer>();
        if (dela != null && dela.sharedMaterial != null)
        {
            sr.sharedMaterial = dela.sharedMaterial;
        }

        var colisor = go.AddComponent<CircleCollider2D>();
        colisor.isTrigger = true;
        colisor.radius = 0.45f;

        go.AddComponent<CollectibleItem>().Configurar(tomo, 1);
        go.AddComponent<FlutuarItem>();

        AvisoTela.Mostrar("Tomo de Cultivo", "Um tomo antigo brilha no chão.", TemaUI.Ouro, 2.4f);
    }
}

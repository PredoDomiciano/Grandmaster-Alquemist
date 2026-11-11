using UnityEngine;
using UnityEngine.Rendering;

// Teia (Aranha do Pântano, andares 61+): a jogadora fica presa no lugar por
// um instante. Ainda golpeia e usa itens, só não anda. Debater-se (apertar
// uma direção nova) solta mais rápido. A teia aparece nos pés e treme a
// cada puxão; quando solta, se desfaz num anel branco.
//   TeiaMasmorra.Prender(1.2f);                      // prende na hora
//   ProjetilMasmorra.Reto(..., ArteEfeitos.BolaTeia, ..., dano, 0.4f,
//       () => TeiaMasmorra.Prender(1.2f));           // bola de teia que prende ao acertar
public class TeiaMasmorra : MonoBehaviour
{
    private const float SoltaPorPuxao = 0.15f;
    private static readonly Color CorTeia = new Color(0.92f, 0.92f, 1f, 0.9f);

    private Player player;
    private SpriteRenderer desenho;
    private Vector2 ultimoPedido;
    private float tremor;

    public static void Prender(float segundos)
    {
        Transform j = ProjetilMasmorra.Jogadora;
        if (j == null || segundos <= 0f) return;
        Player p = j.GetComponent<Player>();
        if (p == null || p.IsDead) return;

        p.Prender(segundos);
        TeiaMasmorra t = j.GetComponent<TeiaMasmorra>();
        if (t == null) t = j.gameObject.AddComponent<TeiaMasmorra>();
        t.player = p;
        t.Mostrar();
        EfeitoMasmorra.Anel((Vector2)j.position + new Vector2(0f, -0.95f), CorTeia, 0.7f, 0.25f);
    }

    public static bool Presa
    {
        get
        {
            Transform j = ProjetilMasmorra.Jogadora;
            Player p = j != null ? j.GetComponent<Player>() : null;
            return p != null && p.Presa;
        }
    }

    private void Mostrar()
    {
        if (desenho == null)
        {
            // Dentro do grupo de ordem da jogadora (OrdemPelosPes), por cima
            // dela: assim a teia some atrás das mesmas coisas que ela.
            SortingGroup grupo = GetComponentInChildren<SortingGroup>();
            Transform pai = grupo != null ? grupo.transform : transform;
            desenho = new GameObject("Teia").AddComponent<SpriteRenderer>();
            desenho.transform.SetParent(pai, false);
            desenho.sprite = ArteEfeitos.Teia;
            desenho.sortingOrder = grupo != null ? 100 : 6;
        }
        desenho.transform.position = transform.position + new Vector3(0f, -0.95f, 0f);
        desenho.enabled = true;
        ultimoPedido = Vector2.zero;
    }

    private void Update()
    {
        if (desenho == null || !desenho.enabled) return;
        if (player == null || player.IsDead || !player.Presa)
        {
            desenho.enabled = false;
            EfeitoMasmorra.Anel(desenho.transform.position, CorTeia, 0.9f, 0.3f);
            return;
        }

        // Cada direção nova (ou apertar de novo depois de soltar) é um puxão.
        Vector2 pedido = player.MovimentoPedido;
        bool puxou = pedido.sqrMagnitude > 0.25f &&
                     (ultimoPedido.sqrMagnitude < 0.25f || Vector2.Angle(pedido, ultimoPedido) > 60f);
        ultimoPedido = pedido;
        if (puxou)
        {
            player.Soltar(SoltaPorPuxao);
            tremor = 0.15f;
        }

        // Treme 1 pixel para os lados enquanto ela puxa.
        tremor -= Time.deltaTime;
        float dx = tremor > 0f ? (Mathf.Repeat(Time.time * 30f, 2f) < 1f ? 1f : -1f) / 16f : 0f;
        desenho.transform.position = transform.position + new Vector3(dx, -0.95f, 0f);
    }
}

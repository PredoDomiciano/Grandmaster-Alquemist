using UnityEngine;

// Mancha de névoa que soma toxina enquanto os pés da jogadora estão dentro
// dela (ToxinaMasmorra). Vai nas névoas do bioma Pântano Tóxico (andares
// 61–80, postas pelo GerenciadorMasmorra) e acompanha o desenho, que passeia
// devagar (EnfeiteBioma).
public class NevoaToxica : MonoBehaviour
{
    public float raio = 1.3f;
    public float toxinaPorSegundo = 1.5f;

    private Transform centro;

    private void Start()
    {
        SpriteRenderer sr = GetComponentInChildren<SpriteRenderer>();
        centro = sr != null ? sr.transform : transform;
    }

    private void Update()
    {
        Transform j = ProjetilMasmorra.Jogadora;
        if (j == null) return;
        Vector2 pes = (Vector2)j.position + new Vector2(0f, -0.9f);
        if (Vector2.Distance(pes, centro.position) <= raio) ToxinaMasmorra.Somar(toxinaPorSegundo * Time.deltaTime);
    }
}

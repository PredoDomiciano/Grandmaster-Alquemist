using UnityEngine;

// Perigos do chão dos biomas (o enfeite deixa de ser só enfeite):
//  - Lava (poças e fendas da Obsidiana, andares 41-60): queima quem pisa
//    (QueimaduraMasmorra);
//  - Poça tóxica (Pântano, andares 61-80): envenena e soma toxina.
// Posto pelo GerenciadorMasmorra.ColocarEnfeite. A área é uma elipse do
// tamanho do desenho, medida pelos pés da jogadora.
// O Céu Estrelado (81-100) tem os raios, no próprio GerenciadorMasmorra.
public class PerigoBioma : MonoBehaviour
{
    public enum Tipo { Lava, PocaToxica }

    public Tipo tipo;
    public int dano = 6;            // por tique (a cada 0,5 s, dentro do efeito)
    public float raioX = 0.6f, raioY = 0.3f;

    private SpriteRenderer desenho;

    private void Start()
    {
        desenho = GetComponentInChildren<SpriteRenderer>();
        if (desenho != null && desenho.sprite != null)
        {
            raioX = Mathf.Max(0.3f, desenho.bounds.extents.x * 0.8f);
            raioY = Mathf.Max(0.2f, desenho.bounds.extents.y * 0.6f);
        }
    }

    private void Update()
    {
        Transform j = ProjetilMasmorra.Jogadora;
        if (j == null || Time.timeScale == 0f) return;
        Vector2 centro = desenho != null ? (Vector2)desenho.bounds.center : (Vector2)transform.position;
        Vector2 pes = (Vector2)j.position + new Vector2(0f, -0.9f);
        float dx = (pes.x - centro.x) / raioX, dy = (pes.y - centro.y) / raioY;
        if (dx * dx + dy * dy > 1f) return;

        if (tipo == Tipo.Lava)
        {
            QueimaduraMasmorra.Aplicar(dano, 1.5f);
        }
        else
        {
            VenenoMasmorra.Aplicar(dano, 2f);
            ToxinaMasmorra.Somar(1f * Time.deltaTime);
        }
    }
}

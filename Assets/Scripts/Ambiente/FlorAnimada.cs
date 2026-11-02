using System.Collections.Generic;
using UnityEngine;

// Moita de flores balançando. A folha (Flowers_Red / Flowers_White) é uma tira
// de 8 quadros com 96 px de largura; cada quadro tem 3 moitas lado a lado em
// células de 32x32. Os recortes automáticos da folha não seguem essa grade,
// então os quadros são montados aqui direto da textura.
[ExecuteAlways]
[RequireComponent(typeof(SpriteRenderer))]
public class FlorAnimada : MonoBehaviour
{
    private const int tamanhoCelula = 32;
    private const int moitasPorQuadro = 3;
    private const float pixelsPorUnidade = 16f;

    [SerializeField] private Texture2D folha;
    [Range(0, moitasPorQuadro - 1)]
    [SerializeField] private int tipo;
    [Min(0.1f)]
    [SerializeField] private float quadrosPorSegundo = 4f;

    // Quadros compartilhados entre todas as moitas iguais.
    private static readonly Dictionary<(Texture2D, int), Sprite[]> cache = new Dictionary<(Texture2D, int), Sprite[]>();

    private SpriteRenderer spriteRenderer;
    private Sprite[] quadros;
    private float tempo;

    public void Configurar(Texture2D novaFolha, int novoTipo, float fps)
    {
        folha = novaFolha;
        tipo = novoTipo;
        quadrosPorSegundo = fps;
        Preparar();
    }

    private void OnEnable()
    {
        Preparar();
        tempo = Random.Range(0f, 2f); // moitas vizinhas não balançam sincronizadas
    }

    private void Preparar()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        quadros = ObterQuadros(folha, tipo);

        if (quadros.Length > 0)
        {
            spriteRenderer.sprite = quadros[0];
        }
    }

    private void Update()
    {
        if (!Application.isPlaying || quadros == null || quadros.Length == 0)
        {
            return;
        }

        tempo += Time.deltaTime;
        spriteRenderer.sprite = quadros[(int)(tempo * quadrosPorSegundo) % quadros.Length];
    }

    private static Sprite[] ObterQuadros(Texture2D textura, int tipo)
    {
        if (textura == null)
        {
            return new Sprite[0];
        }

        if (cache.TryGetValue((textura, tipo), out Sprite[] prontos) && prontos.Length > 0 && prontos[0] != null)
        {
            return prontos;
        }

        int larguraQuadro = tamanhoCelula * moitasPorQuadro;
        int total = textura.width / larguraQuadro;
        var lista = new Sprite[total];

        for (int k = 0; k < total; k++)
        {
            var area = new Rect(k * larguraQuadro + tipo * tamanhoCelula, 0, tamanhoCelula, tamanhoCelula);
            // As moitas ocupam a parte de cima da célula (a partir de ~12 px);
            // o pivô fica ali para a flor encostar no chão onde o objeto está.
            Sprite s = Sprite.Create(textura, area, new Vector2(0.5f, 0.375f), pixelsPorUnidade, 0, SpriteMeshType.FullRect);
            s.hideFlags = HideFlags.DontSave;
            s.name = $"{textura.name}_moita{tipo}_{k}";
            lista[k] = s;
        }

        cache[(textura, tipo)] = lista;
        return lista;
    }
}

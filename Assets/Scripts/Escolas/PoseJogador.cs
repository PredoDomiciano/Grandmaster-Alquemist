using System.Collections.Generic;
using UnityEngine;

// Poses das escolas (soco, palma, chute, cajado) feitas pelo gerador
// Docs/Escolas/gerador/poses_jogo.js em Resources/Escolas/Poses (dela) e
// PosesMasc (dele). Igual à pesca: enquanto a pose dura, o Animator fica
// desligado e o quadro é posto à mão; ao acabar, o Animator volta.
// Cada skin usa a sua pasta (SkinJogador.PastaPoses: PosesMasc, PosesFemPrata ou Poses; a AparenciaJogador não
// mexe nesses quadros porque eles não estão no mapa da skin).
// Nomes: <Vista>_<Pose>, vista = Baixo, Cima ou Lado (esquerda = lado espelhado).
[RequireComponent(typeof(Player))]
public class PoseJogador : MonoBehaviour
{
    public const string Soco1 = "Soco1", Soco2 = "Soco2", Palma = "Palma", Chute = "Chute", Cajado = "Cajado";

    private static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    private Animator animador;
    private Player jogadora;
    private Sprite atual;
    private bool espelhar;
    private float ate;

    public bool Ativa => atual != null;

    private void Awake()
    {
        animador = GetComponent<Animator>();
        jogadora = GetComponent<Player>();
    }

    private static string Pasta =>
        "Escolas/" + SkinJogador.PastaPoses(EstadoMundo.Atual != null ? EstadoMundo.Atual.skin : null) + "/";

    public static Sprite Quadro(string vista, string pose)
    {
        string caminho = Pasta + vista + "_" + pose;
        if (!cache.TryGetValue(caminho, out Sprite s))
        {
            s = Resources.Load<Sprite>(caminho);
            cache[caminho] = s;
        }
        return s;
    }

    // Mostra a pose virada para "direcao" por alguns segundos.
    public void Mostrar(string pose, Vector2 direcao, float segundos)
    {
        string vista;
        if (Mathf.Abs(direcao.x) > Mathf.Abs(direcao.y)) { vista = "Lado"; espelhar = direcao.x < 0f; }
        else { vista = direcao.y < 0f ? "Baixo" : "Cima"; espelhar = false; }

        Sprite s = Quadro(vista, pose);
        if (s == null) return;   // sem as poses (gerador não rodou): fica a animação de sempre
        atual = s;
        ate = Time.time + segundos;
        if (animador != null) animador.enabled = false;
        Aplicar();
    }

    public void Parar()
    {
        if (atual == null) return;
        atual = null;
        if (animador != null && !jogadora.IsDead) animador.enabled = true;
    }

    private void Update()
    {
        if (atual == null) return;
        if (Time.time >= ate || jogadora.IsDead) { Parar(); return; }
        Aplicar();
    }

    private void Aplicar()
    {
        SpriteRenderer corpo = jogadora.Corpo;
        if (corpo == null) return;
        corpo.sprite = atual;
        corpo.flipX = espelhar;
    }

    private void OnDisable() => Parar();
}

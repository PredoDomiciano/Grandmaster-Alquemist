using System;
using UnityEngine;

// Pedras Espirituais: o dinheiro do jogo (moeda dos cultivadores). Ganha-se
// vendendo na loja do Wang Fu; o valor vai para o jogo.json pelo EstadoMundo.
public static class Dinheiro
{
    public static int Pedras { get; private set; }

    public static event Action OnMudou;

    public static void Adicionar(int quanto)
    {
        if (quanto <= 0) return;
        Pedras += quanto;
        OnMudou?.Invoke();
    }

    public static bool Gastar(int quanto)
    {
        if (quanto <= 0 || Pedras < quanto) return false;
        Pedras -= quanto;
        OnMudou?.Invoke();
        return true;
    }

    public static void Carregar(int pedras)
    {
        Pedras = Mathf.Max(0, pedras);
        OnMudou?.Invoke();
    }
}

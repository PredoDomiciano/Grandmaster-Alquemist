#if UNITY_EDITOR
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

// Atalho só do Editor: F12 salva a tela do jogo em PNG, na resolução da janela Game
// (Full HD), na pasta Prints da raiz do projeto. Usado nas figuras do artigo do TG.
public class CapturaTela : MonoBehaviour
{
    private const string Pasta = "Prints";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Criar()
    {
        var go = new GameObject("Captura de Tela");
        DontDestroyOnLoad(go);
        go.AddComponent<CapturaTela>();
    }

    private void Update()
    {
        if (Keyboard.current == null || !Keyboard.current.f12Key.wasPressedThisFrame) return;

        Directory.CreateDirectory(Pasta);
        string arquivo = Path.Combine(Pasta, $"print_{System.DateTime.Now:HHmmss_fff}.png");
        ScreenCapture.CaptureScreenshot(arquivo);
        Debug.Log("[Print] " + Path.GetFullPath(arquivo));
    }
}
#endif

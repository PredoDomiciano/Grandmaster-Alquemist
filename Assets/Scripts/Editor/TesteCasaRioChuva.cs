#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// Teste ao vivo (no Play) de: acordar em casa, colisão do rio e chuva presa ao chão.
// Disparo: Temp/teste_casa.txt com um comando por linha:
//   continuar = o mesmo que o "Continuar" do menu (sem ler o save do disco): acorda ao lado da cama
//   desmaiar  = zera a vida da jogadora (deve acordar em casa no dia seguinte)
//   ponte     = põe a jogadora no meio da ponte da fazenda (para andar para o rio e ver se bloqueia)
//   chuva     = força chuva hoje (F10 → Clima faz o mesmo)
// Não grava nada no disco. Resultado em Prints/teste_casa.txt.
[InitializeOnLoad]
public static class TesteCasaRioChuva
{
    private static readonly string Gatilho = Path.Combine(Directory.GetCurrentDirectory(), "Temp", "teste_casa.txt");

    static TesteCasaRioChuva() { EditorApplication.update += Vigiar; }

    private static void Vigiar()
    {
        if (!Application.isPlaying || !File.Exists(Gatilho)) return;
        string[] comandos = File.ReadAllLines(Gatilho).Select(l => l.Trim().ToLowerInvariant()).Where(l => l.Length > 0).ToArray();
        File.Delete(Gatilho);
        foreach (string c in comandos)
        {
            try { Rodar(c); } catch (Exception e) { Log("FALHA " + c + ": " + e.Message); }
        }
    }

    private static void Rodar(string c)
    {
        Player p = UnityEngine.Object.FindAnyObjectByType<Player>();
        switch (c)
        {
            case "continuar":
                AcordarEmCasa.Pedir();
                SceneManager.LoadScene("MainFarm");
                Log("continuar: carregando MainFarm");
                break;
            case "desmaiar":
                var vida = UnityEngine.Object.FindAnyObjectByType<PlayerHealth>();
                vida.TakeDamage(vida.MaxHealth * 10);
                Log("desmaiar: dano dado");
                break;
            case "ponte":
                // meio da ponte (GeradorFazendaPrincipal.Ponte = RectInt(15, 11, 12, 4)), pés na estrada
                // pela porta de saída da casa (a câmera passa para o limite de fora)
                PortaInterior saida = UnityEngine.Object.FindObjectsByType<PortaInterior>(FindObjectsSortMode.None)
                    .FirstOrDefault(x => x.Destino != null && x.Destino.position.x < 200f);
                PortaInterior.LevarPara(p, new Vector3(21f, 14f, 0f), saida != null ? saida.LimiteCameraDestino : null);
                Log("ponte: jogadora em " + p.transform.position);
                break;
            case "chuva":
                Clima.Forcar(true);
                Log("chuva: forçada");
                break;
            case "onde":
                Log("jogadora em " + p.transform.position + " · câmera em " + Camera.main.transform.position);
                break;
            default:
                Log("comando desconhecido: " + c);
                break;
        }
    }

    private static void Log(string texto)
    {
        Debug.Log("[TesteCasa] " + texto);
        Directory.CreateDirectory("Prints");
        File.AppendAllText(Path.Combine("Prints", "teste_casa.txt"), texto + Environment.NewLine);
    }
}
#endif

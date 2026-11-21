using Unity.Cinemachine;
using UnityEngine;

// Porta entre o exterior e um interior que fica na mesma cena, numa área
// afastada do mapa. Ficar na mesma cena mantém o relógio e as plantações
// funcionando enquanto a jogadora está dentro de casa.
// Ao pisar: escurece a tela, leva a jogadora até o Destino e troca o limite
// da câmera (Cinemachine Confiner) para a área do outro lado.
[RequireComponent(typeof(Collider2D))]
public class PortaInterior : MonoBehaviour
{
    public Transform Destino;
    public Collider2D LimiteCameraDestino;

    // Evita que a porta de chegada dispare logo em seguida.
    private static float bloqueadoAte;

    // Também dispara enquanto a jogadora continua em cima: se ela pisou na
    // porta durante o bloqueio (logo depois de chegar), sai quando ele acabar.
    private void OnTriggerStay2D(Collider2D outro) => OnTriggerEnter2D(outro);

    private void OnTriggerEnter2D(Collider2D outro)
    {
        if (Time.time < bloqueadoAte || TransicaoTela.EmAndamento || Destino == null)
        {
            return;
        }

        Player jogadora = outro.GetComponentInParent<Player>();
        if (jogadora == null)
        {
            return;
        }

        bloqueadoAte = Time.time + 1.2f;
        TransicaoTela.Fazer(() => Teleportar(jogadora));
    }

    private void Teleportar(Player jogadora) => LevarPara(jogadora, Destino.position, LimiteCameraDestino);

    // Leva a jogadora até o ponto (pivô dela) e passa a câmera para a área desse lado.
    // Também usado para acordar dentro de casa (AcordarEmCasa).
    public static void LevarPara(Player jogadora, Vector3 destino, Collider2D LimiteCameraDestino)
    {
        Transform raiz = jogadora.transform.root;
        Vector3 antes = jogadora.transform.position;
        Vector3 deslocamentoRaiz = raiz.position - antes;
        Vector3 alvo = new Vector3(destino.x, destino.y, antes.z);

        raiz.position = alvo + deslocamentoRaiz;
        Rigidbody2D corpo = jogadora.GetComponentInParent<Rigidbody2D>();
        if (corpo != null)
        {
            corpo.position = jogadora.transform.position;
            corpo.linearVelocity = Vector2.zero;
        }

        Vector3 delta = jogadora.transform.position - antes;

        foreach (CinemachineConfiner2D limite in FindObjectsByType<CinemachineConfiner2D>())
        {
            if (LimiteCameraDestino != null)
            {
                limite.BoundingShape2D = LimiteCameraDestino;
            }
            limite.InvalidateBoundingShapeCache();
        }

        bool temCameraVirtual = false;
        foreach (CinemachineCamera camera in FindObjectsByType<CinemachineCamera>())
        {
            camera.OnTargetObjectWarped(jogadora.transform, delta);
            camera.PreviousStateIsValid = false; // a câmera vai direto, sem deslizar pelo mapa
            temCameraVirtual |= camera.isActiveAndEnabled;
        }

        // Cena sem câmera virtual ativa (ex.: Floresta, que tem o "cérebro" do
        // Cinemachine na câmera mas nenhuma câmera virtual): quem segue a
        // jogadora é o CameraFollow. Antes só se movia a câmera quando não
        // havia cérebro, então na escola da Floresta a câmera atravessava o
        // mapa deslizando depois que a tela clareava.
        if (!temCameraVirtual && Camera.main != null)
        {
            Camera.main.transform.position += new Vector3(delta.x, delta.y, 0f);
        }
        CameraFollow.EncaixarTodas();
    }
}

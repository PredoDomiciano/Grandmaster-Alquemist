using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target; // Arraste a sua Player para cá no Inspector
    public float smoothSpeed = 0.125f; // Velocidade da suavização
    public Vector3 offset = new Vector3(0, 0, -10); // Distância da câmera

    // Usamos LateUpdate para a câmera se mover apenas DEPOIS que a física do Player terminou
    private void LateUpdate()
    {
        if (target == null) return;

        Vector3 desiredPosition = target.position + offset;
        transform.position = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed);
    }

    // Pula direto para o alvo, sem suavizar. Usado depois de um teleporte
    // (porta de interior): sem isso a câmera atravessava o mapa deslizando
    // depois que a tela clareava.
    public void Encaixar()
    {
        if (target != null)
        {
            transform.position = target.position + offset;
        }
    }

    public static void EncaixarTodas()
    {
        foreach (CameraFollow seguidor in FindObjectsByType<CameraFollow>())
        {
            if (seguidor.isActiveAndEnabled)
            {
                seguidor.Encaixar();
            }
        }
    }
}
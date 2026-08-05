using UnityEngine;
using Unity.Cinemachine;

// O CinemachineConfiner2D guarda em cache a área confinada calculada a partir
// do tamanho da câmera. Se a proporção de tela for diferente da que existia
// quando esse cache foi gerado, a câmera pode mostrar um pouco além do limite
// do mapa. Forçar a invalidação ao iniciar garante que o cálculo seja sempre
// feito com o tamanho de tela atual.
[RequireComponent(typeof(CinemachineConfiner2D))]
public class ConfinerCacheFix : MonoBehaviour
{
    private void Start()
    {
        GetComponent<CinemachineConfiner2D>().InvalidateBoundingShapeCache();
    }
}

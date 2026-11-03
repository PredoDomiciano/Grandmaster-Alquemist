using UnityEngine;

// Item caído no chão sobe e desce devagar, para chamar atenção.
// O deslocamento anda de pixel em pixel (16 por unidade).
public class FlutuarItem : MonoBehaviour
{
    [SerializeField] private float altura = 0.12f;
    [SerializeField] private float velocidade = 2.5f;

    private Vector3 origem;

    private void Start()
    {
        origem = transform.localPosition;
    }

    private void Update()
    {
        float y = Mathf.Sin(Time.time * velocidade) * altura;
        y = Mathf.Round(y * 16f) / 16f;
        transform.localPosition = origem + new Vector3(0f, y, 0f);
    }
}

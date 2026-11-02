using UnityEngine;

// Animação simples de sprite por quadros, sem precisar de Animator.
// Usada em flores balançando, fogueira etc. da ambientação da vila.
[RequireComponent(typeof(SpriteRenderer))]
public class AnimacaoSprite : MonoBehaviour
{
    [SerializeField] private Sprite[] quadros;
    [Min(0.1f)]
    [SerializeField] private float quadrosPorSegundo = 6f;

    [Tooltip("Começa num quadro aleatório para várias cópias não balançarem iguais.")]
    [SerializeField] private bool comecarAleatorio = true;

    private SpriteRenderer spriteRenderer;
    private float tempo;

    public void Configurar(Sprite[] novosQuadros, float fps)
    {
        quadros = novosQuadros;
        quadrosPorSegundo = fps;
    }

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();

        if (comecarAleatorio && quadros != null && quadros.Length > 0)
        {
            tempo = Random.Range(0f, quadros.Length / quadrosPorSegundo);
        }
    }

    private void Update()
    {
        if (quadros == null || quadros.Length == 0)
        {
            return;
        }

        tempo += Time.deltaTime;
        int indice = (int)(tempo * quadrosPorSegundo) % quadros.Length;
        spriteRenderer.sprite = quadros[indice];
    }
}

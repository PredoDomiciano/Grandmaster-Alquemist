using UnityEngine;

// Móvel que a jogadora usa com E (baú, caldeirão). A DecoracaoCasa acha o mais
// perto, acende a tecla em cima dele e chama Usar.
public abstract class MovelUsavel : MonoBehaviour
{
    public AvisoTecla Aviso { get; private set; }

    protected virtual void Awake()
    {
        float topo = GetComponent<SpriteRenderer>().bounds.max.y - transform.position.y;
        Aviso = AvisoTecla.Criar(transform, topo + 0.15f);
    }

    public abstract void Usar();
}

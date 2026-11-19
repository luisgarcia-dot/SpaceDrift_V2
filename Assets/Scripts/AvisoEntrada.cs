using UnityEngine;

// Marca que parpadea en el borde de la pantalla justo antes de que entre un asteroide.
public class AvisoEntrada : MonoBehaviour
{
    [SerializeField] private float intervaloParpadeo = 0.08f;
    [SerializeField] private float escalaPulso = 1.3f;

    private Renderer[] renderers;
    private Vector3 escalaOriginal;
    private float duracion = 0.5f;
    private float inicio;

    public void Configurar(float segundos)
    {
        duracion = segundos;
    }

    private void Awake()
    {
        renderers = GetComponentsInChildren<Renderer>();
        escalaOriginal = transform.localScale;
    }

    private void Start()
    {
        inicio = Time.time;
    }

    private void Update()
    {
        float t = Time.time - inicio;

        bool visible = Mathf.FloorToInt(t / intervaloParpadeo) % 2 == 0;
        foreach (Renderer r in renderers) if (r != null) r.enabled = visible;

        float pulso = 1f + (escalaPulso - 1f) * Mathf.PingPong(t * 6f, 1f);
        transform.localScale = escalaOriginal * pulso;

        if (t >= duracion) Destroy(gameObject);
    }
}

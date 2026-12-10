using UnityEngine;

// Efecto provisional de explosión: una esfera que crece rápido y se encoge.
public class OndaExplosion : MonoBehaviour
{
    [SerializeField] private float tiempoCrecer = 0.18f;
    [SerializeField] private float tiempoEncoger = 0.12f;

    private float diametro = 5f;
    private float inicio;

    public void Configurar(float radio)
    {
        diametro = radio * 2f;
    }

    private void Start()
    {
        // Explosión "de dibujo animado": destello, anillo y chispas (ver Estallido). La esfera antigua ya no se usa.
        Estallido.Explosion(transform.position, diametro, new Color(1f, 0.72f, 0.28f, 1f));
        Destroy(gameObject);
    }

    private void Update()
    {
        float t = Time.time - inicio;

        if (t < tiempoCrecer)
        {
            float p = 1f - Mathf.Pow(1f - t / tiempoCrecer, 3f); // empieza rápido y frena
            transform.localScale = Vector3.one * Mathf.Lerp(0.2f, diametro, p);
        }
        else if (t < tiempoCrecer + tiempoEncoger)
        {
            float p = (t - tiempoCrecer) / tiempoEncoger;
            transform.localScale = Vector3.one * Mathf.Lerp(diametro, 0f, p);
        }
        else
        {
            Destroy(gameObject);
        }
    }
}

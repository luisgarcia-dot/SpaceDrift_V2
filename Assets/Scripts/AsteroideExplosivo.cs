using UnityEngine;

// Al romperse, explota y desintegra todo lo que tenga cerca (otros asteroides).
// No daña a la nave: es una recompensa por apuntar bien.
[RequireComponent(typeof(Asteroide))]
public class AsteroideExplosivo : MonoBehaviour
{
    [SerializeField] private float radio = 2.6f;
    [SerializeField] private int danyoOtros = 99;
    [SerializeField] private GameObject prefabOnda;

    private Asteroide asteroide;

    private void Awake()
    {
        asteroide = GetComponent<Asteroide>();
        asteroide.AlRomperse += Explotar;
    }

    private void OnDestroy()
    {
        if (asteroide != null) asteroide.AlRomperse -= Explotar;
    }

    private void Explotar(Asteroide _)
    {
        Vector3 centro = transform.position;

        if (prefabOnda != null)
        {
            GameObject onda = Instantiate(prefabOnda, centro, Quaternion.identity);
            OndaExplosion efecto = onda.GetComponent<OndaExplosion>();
            if (efecto != null) efecto.Configurar(radio);
        }

        Collider[] cercanos = Physics.OverlapSphere(centro, radio, ~0, QueryTriggerInteraction.Collide);
        foreach (Collider col in cercanos)
        {
            Asteroide otro = col.GetComponentInParent<Asteroide>();
            if (otro != null)
            {
                if (otro != asteroide) otro.Desintegrar(); // si es otro explosivo, encadena la explosión
                continue;
            }

            IDanyable danyable = col.GetComponentInParent<IDanyable>();
            if (danyable != null && !(danyable is VidaNave))
            {
                danyable.RecibirDanyo(danyoOtros);
            }
        }
    }
}

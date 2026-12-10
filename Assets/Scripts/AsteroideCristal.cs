using UnityEngine;

// Asteroide resistente que al romperse suelta un premio.
[RequireComponent(typeof(Asteroide))]
public class AsteroideCristal : MonoBehaviour
{
    [SerializeField] private PremioVida prefabPremio;

    private Asteroide asteroide;

    private void Awake()
    {
        asteroide = GetComponent<Asteroide>();
        asteroide.AlRomperse += SoltarPremio;
    }

    private void OnDestroy()
    {
        if (asteroide != null) asteroide.AlRomperse -= SoltarPremio;
    }

    private void SoltarPremio(Asteroide _)
    {
        if (prefabPremio != null)
        {
            Instantiate(prefabPremio, transform.position, Quaternion.identity);
        }
    }
}

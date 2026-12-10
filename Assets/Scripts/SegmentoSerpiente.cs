using UnityEngine;

// Segmento del cuerpo de la serpiente: hace daño al tocarlo y BLOQUEA las balas (no se le puede dañar).
// Solo la cabeza es vulnerable.
[RequireComponent(typeof(Rigidbody))]
public class SegmentoSerpiente : MonoBehaviour, IDanyable
{
    [SerializeField] private Transform visual;
    private Vector3 escala = Vector3.one;

    private void Awake()
    {
        Rigidbody rb = GetComponent<Rigidbody>();
        rb.isKinematic = true; rb.useGravity = false;
        if (visual != null) escala = visual.localScale;
    }

    public void RecibirDanyo(int cantidad)
    {
        // Blindado: la bala se destruye, pero el segmento solo "rebota" un poco
        if (visual != null && isActiveAndEnabled) StartCoroutine(EfectosVisuales.Golpe(visual, escala, 1.08f, 0.08f));
    }
}

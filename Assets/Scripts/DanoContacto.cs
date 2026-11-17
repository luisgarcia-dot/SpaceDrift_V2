using UnityEngine;

// Hace daño a la nave mientras esté tocando este collider (que debe ser trigger).
// La invulnerabilidad de VidaNave evita que quite varias vidas seguidas.
public class DanoContacto : MonoBehaviour
{
    [SerializeField] private int danyo = 1;

    private void OnTriggerEnter(Collider other) { Danar(other); }
    private void OnTriggerStay(Collider other) { Danar(other); }

    private void Danar(Collider other)
    {
        VidaNave nave = other.GetComponentInParent<VidaNave>();
        if (nave != null) nave.RecibirDanyo(danyo);
    }
}

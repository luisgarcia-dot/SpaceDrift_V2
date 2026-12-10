using UnityEngine;

// Punto débil del Recolector (el ojo o el núcleo): pasa el daño al jefe.
public class ParteJefe : MonoBehaviour, IDanyable
{
    public enum Tipo { Ojo, Nucleo }

    [SerializeField] private Tipo tipo;

    public JefeRecolector Jefe { get; private set; }
    public bool EsNucleo => tipo == Tipo.Nucleo;

    private void Awake()
    {
        Jefe = GetComponentInParent<JefeRecolector>();
    }

    public void RecibirDanyo(int cantidad)
    {
        if (Jefe != null) Jefe.DanyoParte(tipo, cantidad);
    }
}

using UnityEngine;

// Referencias a modelos que necesitan las escenas que se montan por código (menú de inicio y lore).
// Está en Assets/Resources para poder cargarlo con Resources.Load desde cualquier escena.
[CreateAssetMenu(fileName = "RecursosSpaceDrift", menuName = "SpaceDrift/Recursos")]
public class RecursosSpaceDrift : ScriptableObject
{
    [Tooltip("La nave Centella de Luis (con su fuego), para el menú y la intro.")]
    public GameObject naveCentella;

    private static RecursosSpaceDrift cache;
    public static RecursosSpaceDrift Cargar()
    {
        if (cache == null) cache = Resources.Load<RecursosSpaceDrift>("RecursosSpaceDrift");
        return cache;
    }
}

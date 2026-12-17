using UnityEditor;
using UnityEngine;

// Mantiene enlazado el archivo Assets/Resources/RecursosSpaceDrift (lo usan la intro y el menú de inicio)
// con la nave Centella de Luis. Se ejecuta solo cada vez que Unity recompila.
[InitializeOnLoad]
public static class EnlazarRecursos
{
    private const string Recursos = "Assets/Resources/RecursosSpaceDrift.asset";
    private const string NaveLuis = "Assets/Prefab/Nave_Juego+particulas.prefab";

    static EnlazarRecursos()
    {
        EditorApplication.delayCall += () => Enlazar(false);
    }

    public static void Enlazar(bool avisar)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        GameObject nave = AssetDatabase.LoadAssetAtPath<GameObject>(NaveLuis);
        if (nave == null) { if (avisar) Debug.LogWarning("SpaceDrift: no se encuentra " + NaveLuis); return; }

        RecursosSpaceDrift rec = AssetDatabase.LoadAssetAtPath<RecursosSpaceDrift>(Recursos);
        if (rec == null)
        {
            // Si el archivo no se puede leer (p. ej. se importó antes que su script), se vuelve a crear
            AssetDatabase.DeleteAsset(Recursos);
            rec = ScriptableObject.CreateInstance<RecursosSpaceDrift>();
            rec.naveCentella = nave;
            AssetDatabase.CreateAsset(rec, Recursos);
            AssetDatabase.SaveAssets();
            Debug.Log("SpaceDrift: RecursosSpaceDrift creado con la nave de Luis.");
            return;
        }
        if (rec.naveCentella != nave)
        {
            rec.naveCentella = nave;
            EditorUtility.SetDirty(rec);
            AssetDatabase.SaveAssets();
            Debug.Log("SpaceDrift: la intro y el menú usan ahora la nave de Luis.");
        }
        else if (avisar) Debug.Log("SpaceDrift: la intro y el menú ya usan la nave de Luis ✔");
    }
}

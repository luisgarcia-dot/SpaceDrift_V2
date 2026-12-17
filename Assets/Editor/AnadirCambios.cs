using UnityEditor;
using UnityEngine;

// SpaceDrift → Añadir cambios
// Un solo botón para meter en Unity lo último que se ha hecho (scripts, imágenes, montajes).
// Cada vez que se termina una tarea nueva, se actualiza la lista "Ultimos" y lo que hace Aplicar().
public static class AnadirCambios
{
    // Lo que se ha hecho en la última tanda (se enseña al terminar)
    private static readonly string[] Ultimos =
    {
        "Radón: aspecto de gusano gigante y ataque Devorador (sale del suelo y muerde)",
        "Hermanos Trasto: bocadillos pequeños que no se salen de la pantalla",
        "Tío Trapo (mercader): nuevo hechicero encapuchado, con aura verde, llama en la mano y farol",
    };

    [MenuItem("SpaceDrift/Añadir cambios", false, -100)]
    public static void Aplicar()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("SpaceDrift", "Para de jugar antes de añadir los cambios.", "Vale");
            return;
        }

        // 1. Unity lee los archivos nuevos o cambiados (scripts e imágenes)
        AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
        AssetDatabase.ImportAsset("Assets/Imagenes/UI/Tienda", ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);

        // 2. Montajes que necesitan los cambios de esta tanda
        MontarDisenosLuis.Montar();   // vuelve a montar Radón (gusano + devorador) con los diseños de Luis
        EnlazarRecursos.Enlazar(false);

        // 3. Guardar
        AssetDatabase.SaveAssets();

        EditorUtility.DisplayDialog("SpaceDrift · Cambios añadidos",
            "· " + string.Join("\n· ", Ultimos) +
            "\n\nGuarda con Cmd+S y pruébalo con SpaceDrift → Jugar desde.", "Vale");
    }
}

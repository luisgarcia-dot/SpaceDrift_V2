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
        "Jefe final: las 4 torretas son ahora el cañón de Luis (apuntan y disparan desde su boca)",
        "Reparado: alien, meteorito y Radón vuelven a encontrar los modelos de Luis",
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
        MontarDisenosLuis.Montar();       // vuelve a montar los diseños de Luis (asteroides, pilotos, Radón...)
        string canones = MontarCanonesLuis.Aplicar();   // cañones de Luis en el jefe final
        Debug.Log("SpaceDrift: " + canones);
        EnlazarRecursos.Enlazar(false);

        // 3. Guardar
        AssetDatabase.SaveAssets();

        EditorUtility.DisplayDialog("SpaceDrift · Cambios añadidos",
            "· " + string.Join("\n· ", Ultimos) + "\n\n" + canones +
            "\n\nGuarda con Cmd+S y pruébalo con SpaceDrift → Jugar desde.", "Vale");
    }
}

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Menú SpaceDrift → Añadir generador de prueba (laterales)
public static class CreadorGeneradorPrueba
{
    private const string RutaPequeno = "Assets/Prefab/Asteroides/Asteroide_Pequeno.prefab";

    // Menú retirado (oleada 1 ya montada). Se puede seguir llamando desde código.

    // [MenuItem("SpaceDrift/Añadir generador de prueba (laterales)")]
    public static void Crear()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RutaPequeno);
        if (prefab == null)
        {
            EditorUtility.DisplayDialog("Generador de prueba",
                "No encuentro " + RutaPequeno + ". Usa primero SpaceDrift → Crear prefabs de asteroides.", "Vale");
            return;
        }

        GameObject go = GameObject.Find("GeneradorAsteroidesPrueba");
        if (go == null)
        {
            go = new GameObject("GeneradorAsteroidesPrueba");
            Undo.RegisterCreatedObjectUndo(go, "Crear generador de prueba");
        }

        GeneradorAsteroidesPrueba gen = go.GetComponent<GeneradorAsteroidesPrueba>();
        if (gen == null) gen = Undo.AddComponent<GeneradorAsteroidesPrueba>(go);

        SerializedObject so = new SerializedObject(gen);
        so.FindProperty("prefabAsteroide").objectReferenceValue = prefab.GetComponent<Asteroide>();
        so.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(go.scene);
        Selection.activeGameObject = go;
        Debug.Log("SpaceDrift: generador de prueba añadido. Guarda la escena y dale a Play.");
    }
}

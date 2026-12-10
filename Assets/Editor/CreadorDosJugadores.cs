using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Menú SpaceDrift → Montar modo 2 jugadores
// Crea el GestorDosJugadores (elegir 1/2 jugadores, nave 2, rayo de unión, corazas, escudos y compuertas)
// y lo conecta al GestorPartida.
public static class CreadorDosJugadores
{
    [MenuItem("SpaceDrift/Montar modo 2 jugadores")]
    public static void Montar()
    {
        GestorPartida partida = Object.FindFirstObjectByType<GestorPartida>();
        if (partida == null) { EditorUtility.DisplayDialog("2 jugadores", "Falta el GestorPartida en la escena.", "Vale"); return; }

        GameObject viejo = GameObject.Find("GestorDosJugadores");
        if (viejo != null) Undo.DestroyObjectImmediate(viejo);
        GameObject go = new GameObject("GestorDosJugadores");
        Undo.RegisterCreatedObjectUndo(go, "Crear GestorDosJugadores");
        GestorDosJugadores g = go.AddComponent<GestorDosJugadores>();

        SerializedObject so = new SerializedObject(partida);
        SerializedProperty p = so.FindProperty("dosJugadores");
        if (p != null) { p.objectReferenceValue = g; so.ApplyModifiedPropertiesWithoutUndo(); }
        else Debug.LogError("SpaceDrift: el GestorPartida no tiene el campo 'dosJugadores'.");

        GameObject ui = GameObject.Find("TransicionUI");
        Transform ayuda = ui != null ? ui.transform.Find("AyudaDesarrollo") : null;
        if (ayuda != null)
        {
            TextMeshProUGUI t = ayuda.GetComponent<TextMeshProUGUI>();
            Undo.RecordObject(t, "Actualizar ayuda");
            t.text = "F1 oleada 1 · F8 jefe 1 · F2 transición · F3 oleada 2 · F4 transición 2 · F5 oleada 3\nF6 +100 chatarra · F7 tienda · F9 cambiar 1/2 jugadores";
        }

        EditorSceneManager.MarkSceneDirty(go.scene);
        Selection.activeGameObject = go;
        Debug.Log("SpaceDrift: modo 2 jugadores montado. Al empezar la partida (F1) sale la pantalla para elegir 1 o 2 jugadores; F9 cambia de modo en cualquier momento.");
    }
}

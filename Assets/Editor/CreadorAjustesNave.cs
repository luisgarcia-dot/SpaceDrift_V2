using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Menú SpaceDrift → Mostrar/ocultar aro de la nave
// Activa o desactiva el aro cian que hay detrás de la nave (no lo borra).
public static class CreadorAjustesNave
{
    [MenuItem("SpaceDrift/Mostrar u ocultar aro de la nave")]
    public static void AlternarAro()
    {
        VidaNave vida = Object.FindFirstObjectByType<VidaNave>();
        GameObject nave = vida != null ? vida.gameObject : GameObject.Find("Nave");
        Transform aro = nave != null ? nave.transform.Find("AroPrueba") : null;
        if (aro == null)
        {
            EditorUtility.DisplayDialog("Aro de la nave", "No encuentro 'AroPrueba' dentro de la nave.", "Vale");
            return;
        }

        Undo.RecordObject(aro.gameObject, "Mostrar/ocultar aro");
        aro.gameObject.SetActive(!aro.gameObject.activeSelf);
        EditorSceneManager.MarkSceneDirty(aro.gameObject.scene);
        Debug.Log("SpaceDrift: aro de la nave " + (aro.gameObject.activeSelf ? "visible" : "oculto") + ". Guarda la escena.");
    }
}

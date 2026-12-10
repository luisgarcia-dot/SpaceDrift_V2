using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Crea el fondo del planeta tóxico (oleada 2): solo cielo y planeta (sin objetos ni criaturas, para no confundir con enemigos). Queda DESACTIVADO:
// lo activa la transición tras el destello. Lo llama "Montar transición".
public static class CreadorFondoToxico
{
    private const string Carpeta = "Assets/Imagenes/Fondo/Nivel2";
    private const float AnchoImagen = 2880f, AnchoVisible = 2560f;

    private struct Capa { public string archivo; public float z, intensidad, respirar; public Vector2 balanceo; }

    private static readonly Capa[] Capas =
    {
        new Capa { archivo = "1_CieloToxico.png",   z = 40f, intensidad = 0.01f,  balanceo = new Vector2(0.05f, 0.03f) },
        new Capa { archivo = "2_PlanetaToxico.png", z = 30f, intensidad = 0.025f, balanceo = new Vector2(0.08f, 0.04f), respirar = 0.004f },
    };

    public static GameObject Crear()
    {
        Camera cam = Camera.main;
        if (cam == null) return null;

        GameObject viejo = BuscarIncluyendoInactivos("FondoToxico");
        if (viejo != null) Undo.DestroyObjectImmediate(viejo);

        GameObject raiz = new GameObject("FondoToxico");
        Undo.RegisterCreatedObjectUndo(raiz, "Crear fondo tóxico");
        float aspecto = Mathf.Max(cam.aspect, 16f / 9f);

        for (int i = 0; i < Capas.Length; i++)
        {
            Capa capa = Capas[i];
            Sprite sprite = CreadorFondoCielo.PrepararSprite(Carpeta + "/" + capa.archivo);
            if (sprite == null) { Debug.LogWarning("SpaceDrift: falta " + capa.archivo); continue; }

            GameObject go = new GameObject(System.IO.Path.GetFileNameWithoutExtension(capa.archivo));
            go.transform.SetParent(raiz.transform, false);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = -90 + i;

            float distancia = capa.z - cam.transform.position.z;
            float alto = cam.orthographic ? cam.orthographicSize * 2f : 2f * distancia * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float escala = alto * aspecto * (AnchoImagen / AnchoVisible) / (AnchoImagen / 100f);
            go.transform.position = new Vector3(cam.transform.position.x, cam.transform.position.y, capa.z);
            go.transform.localScale = Vector3.one * escala;

            ParallaxCapa p = go.AddComponent<ParallaxCapa>();
            SerializedObject so = new SerializedObject(p);
            so.FindProperty("intensidad").floatValue = capa.intensidad;
            so.FindProperty("amplitudBalanceo").vector2Value = capa.balanceo;
            so.FindProperty("amplitudRespirar").floatValue = capa.respirar;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        raiz.SetActive(false);
        EditorSceneManager.MarkSceneDirty(raiz.scene);
        return raiz;
    }

    public static GameObject BuscarIncluyendoInactivos(string nombre)
    {
        foreach (GameObject go in EditorSceneManager.GetActiveScene().GetRootGameObjects())
            if (go.name == nombre) return go;
        return null;
    }
}

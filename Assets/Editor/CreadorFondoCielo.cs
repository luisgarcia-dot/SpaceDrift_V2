using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Menú SpaceDrift → Poner fondo de cielo
// Cielo cuadrado (4096x4096) con el remolino en el centro de la imagen.
// Se coloca grande y con el remolino arriba a la derecha de la pantalla, de forma que puede GIRAR
// alrededor del remolino sin que se vean nunca los bordes.
public static class CreadorFondoCielo
{
    private const string RutaCielo = "Assets/Imagenes/Fondo/Nivel1/1_Cielo_Giro.png";
    private const float Profundidad = 40f;
    private const float LadoEnAltosDePantalla = 2.9f;          // el lado de la imagen mide 2,9 veces el alto de la vista
    private static readonly Vector2 PosicionRemolino = new Vector2(0.121f, 0.3125f); // en fracción de la vista, desde el centro

    [MenuItem("SpaceDrift/Poner fondo de cielo")]
    public static void Crear()
    {
        Camera cam = Camera.main;
        if (cam == null) { EditorUtility.DisplayDialog("Fondo de cielo", "No hay Main Camera en la escena.", "Vale"); return; }

        Sprite sprite = PrepararSprite(RutaCielo);
        if (sprite == null) { EditorUtility.DisplayDialog("Fondo de cielo", "No encuentro " + RutaCielo, "Vale"); return; }

        GameObject viejo = GameObject.Find("FondoCielo");
        if (viejo != null) Undo.DestroyObjectImmediate(viejo);

        GameObject cielo = new GameObject("FondoCielo");
        Undo.RegisterCreatedObjectUndo(cielo, "Poner fondo de cielo");
        SpriteRenderer sr = cielo.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = -100;

        float distancia = Profundidad - cam.transform.position.z;
        float alto = cam.orthographic ? cam.orthographicSize * 2f : 2f * distancia * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float ancho = alto * Mathf.Max(cam.aspect, 16f / 9f);
        float ladoSprite = sprite.rect.width / sprite.pixelsPerUnit;
        float escala = alto * LadoEnAltosDePantalla / ladoSprite;

        Vector3 centro = cam.transform.position;
        cielo.transform.position = new Vector3(centro.x + PosicionRemolino.x * ancho, centro.y + PosicionRemolino.y * alto, Profundidad);
        cielo.transform.localScale = Vector3.one * escala;

        ParallaxCapa p = cielo.AddComponent<ParallaxCapa>();
        SerializedObject so = new SerializedObject(p);
        so.FindProperty("intensidad").floatValue = 0.02f;
        so.FindProperty("amplitudBalanceo").vector2Value = new Vector2(0.15f, 0.1f);
        so.FindProperty("pivoteLocal").vector2Value = Vector2.zero; // el remolino es el centro de la imagen
        so.ApplyModifiedPropertiesWithoutUndo();

        GameObject provisional = GameObject.Find("FondoEspacio");
        if (provisional != null) { Undo.RecordObject(provisional, "Desactivar fondo provisional"); provisional.SetActive(false); }

        EditorSceneManager.MarkSceneDirty(cielo.scene);
        Selection.activeGameObject = cielo;
        Debug.Log("SpaceDrift: fondo de cielo colocado. Guarda la escena.");
    }

    public static Sprite PrepararSprite(string ruta)
    {
        TextureImporter imp = AssetImporter.GetAtPath(ruta) as TextureImporter;
        if (imp == null) return null;
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.spritePixelsPerUnit = 100f;
        imp.alphaIsTransparency = true;
        imp.mipmapEnabled = false;
        imp.maxTextureSize = 4096;
        imp.textureCompression = TextureImporterCompression.CompressedHQ;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(ruta);
    }
}

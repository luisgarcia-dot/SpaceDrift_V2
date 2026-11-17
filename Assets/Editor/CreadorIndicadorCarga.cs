using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Menú SpaceDrift → Crear indicador de carga
// Añade al HUD un anillo que rodea la nave y se llena al cargar el disparo potente.
public static class CreadorIndicadorCarga
{
    private const string RutaAnillo = "Assets/Imagenes/UI/Anillo.png";
    private const string RutaFuente = "Assets/Fonts/LilitaOne-Regular SDF.asset";
    private const float Tamanyo = 190f; // px a 1920x1080: un poco más grande que el aro de la nave

    // Menú retirado (oleada 1 ya montada). Se puede seguir llamando desde código.

    // [MenuItem("SpaceDrift/Crear indicador de carga")]
    public static void Crear()
    {
        DisparoNave disparo = Object.FindFirstObjectByType<DisparoNave>();
        if (disparo == null)
        {
            EditorUtility.DisplayDialog("Indicador de carga", "No encuentro DisparoNave en la escena.", "Vale");
            return;
        }

        GameObject hud = GameObject.Find("HUD");
        if (hud == null)
        {
            hud = new GameObject("HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Undo.RegisterCreatedObjectUndo(hud, "Crear HUD");
            hud.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler s = hud.GetComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.referenceResolution = new Vector2(1920, 1080);
            s.matchWidthOrHeight = 0.5f;
        }

        Transform viejo = hud.transform.Find("IndicadorCarga");
        if (viejo != null) Undo.DestroyObjectImmediate(viejo.gameObject);

        Sprite anillo = ObtenerAnillo();

        GameObject raiz = new GameObject("IndicadorCarga", typeof(RectTransform), typeof(CanvasGroup));
        Undo.RegisterCreatedObjectUndo(raiz, "Crear indicador de carga");
        raiz.transform.SetParent(hud.transform, false);
        raiz.transform.SetAsFirstSibling(); // por debajo de los corazones
        RectTransform rt = raiz.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(Tamanyo, Tamanyo);
        CanvasGroup grupo = raiz.GetComponent<CanvasGroup>();
        grupo.alpha = 0f;
        grupo.blocksRaycasts = false;
        grupo.interactable = false;

        Image fondo = Imagen("Fondo", raiz.transform, anillo);
        Image relleno = Imagen("Relleno", raiz.transform, anillo);
        relleno.type = Image.Type.Filled;
        relleno.fillMethod = Image.FillMethod.Radial360;
        relleno.fillOrigin = (int)Image.Origin360.Top;
        relleno.fillClockwise = true;
        relleno.fillAmount = 0f;

        GameObject textoGO = new GameObject("Listo", typeof(RectTransform), typeof(TextMeshProUGUI));
        textoGO.transform.SetParent(raiz.transform, false);
        RectTransform rtTexto = textoGO.GetComponent<RectTransform>();
        rtTexto.anchorMin = rtTexto.anchorMax = new Vector2(0.5f, 1f);
        rtTexto.anchoredPosition = new Vector2(0f, 22f);
        rtTexto.sizeDelta = new Vector2(200f, 40f);
        TextMeshProUGUI texto = textoGO.GetComponent<TextMeshProUGUI>();
        TMP_FontAsset fuente = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(RutaFuente);
        if (fuente != null) texto.font = fuente;
        texto.text = "¡LISTO!";
        texto.fontSize = 28f;
        texto.color = new Color(0.95f, 0.76f, 0.19f, 1f);
        texto.alignment = TextAlignmentOptions.Center;
        texto.outlineWidth = 0.25f;
        texto.outlineColor = new Color32(20, 10, 31, 255);
        texto.raycastTarget = false;
        texto.alpha = 0f;

        IndicadorCarga indicador = raiz.AddComponent<IndicadorCarga>();
        SerializedObject so = new SerializedObject(indicador);
        so.FindProperty("disparo").objectReferenceValue = disparo;
        so.FindProperty("grupo").objectReferenceValue = grupo;
        so.FindProperty("fondo").objectReferenceValue = fondo;
        so.FindProperty("relleno").objectReferenceValue = relleno;
        so.FindProperty("textoListo").objectReferenceValue = texto;
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(hud.scene);
        Selection.activeGameObject = raiz;
        Debug.Log("SpaceDrift: indicador de carga creado. Guarda la escena.");
    }

    private static Image Imagen(string nombre, Transform padre, Sprite sprite)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(padre, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        Image img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.raycastTarget = false;
        return img;
    }

    // Anillo blanco con borde suave (se tiñe desde el script)
    private static Sprite ObtenerAnillo()
    {
        Sprite existente = AssetDatabase.LoadAssetAtPath<Sprite>(RutaAnillo);
        if (existente != null) return existente;

        if (!AssetDatabase.IsValidFolder("Assets/Imagenes/UI")) AssetDatabase.CreateFolder("Assets/Imagenes", "UI");

        const int n = 256;
        const float exterior = 126f, interior = 108f, suave = 1.5f;
        Color[] px = new Color[n * n];
        Vector2 centro = new Vector2(n * 0.5f, n * 0.5f);
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), centro);
                float a = Mathf.Clamp01((exterior - d) / suave) * Mathf.Clamp01((d - interior) / suave);
                px[y * n + x] = new Color(1f, 1f, 1f, a);
            }
        }

        Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        tex.SetPixels(px);
        tex.Apply();
        File.WriteAllBytes(RutaAnillo, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(RutaAnillo);
        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(RutaAnillo);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.SaveAndReimport();

        return AssetDatabase.LoadAssetAtPath<Sprite>(RutaAnillo);
    }
}

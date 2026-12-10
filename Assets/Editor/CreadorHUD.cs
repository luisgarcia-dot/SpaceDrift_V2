using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Menú SpaceDrift → Crear HUD de vidas
// Crea (o rehace) en la escena abierta un Canvas con 3 corazones arriba a la izquierda.
public static class CreadorHUD
{
    private const string CarpetaUI = "Assets/Imagenes/UI";
    private const string RutaCorazon = CarpetaUI + "/IconoVida.png";
    private const int NumeroVidas = 3;

    // Menú retirado (oleada 1 ya montada). Se puede seguir llamando desde código.

    // [MenuItem("SpaceDrift/Crear HUD de vidas")]
    public static void CrearHUD()
    {
        Sprite corazon = ObtenerSpriteCorazon();

        // Canvas "HUD" (lo reutiliza si ya existe)
        GameObject hud = GameObject.Find("HUD");
        if (hud == null)
        {
            hud = new GameObject("HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Undo.RegisterCreatedObjectUndo(hud, "Crear HUD");

            Canvas canvas = hud.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            CanvasScaler scaler = hud.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
        }

        // Si ya había un contador, se borra y se rehace
        Transform viejo = hud.transform.Find("Vidas");
        if (viejo != null) Undo.DestroyObjectImmediate(viejo.gameObject);

        GameObject vidas = new GameObject("Vidas", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        Undo.RegisterCreatedObjectUndo(vidas, "Crear contador de vidas");
        vidas.transform.SetParent(hud.transform, false);

        RectTransform rt = vidas.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);  // esquina superior izquierda
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(40f, -36f);
        rt.sizeDelta = new Vector2(NumeroVidas * 72f + (NumeroVidas - 1) * 14f, 72f);

        HorizontalLayoutGroup layout = vidas.GetComponent<HorizontalLayoutGroup>();
        layout.spacing = 14f;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        Image[] iconos = new Image[NumeroVidas];
        for (int i = 0; i < NumeroVidas; i++)
        {
            GameObject icono = new GameObject("Vida" + (i + 1), typeof(RectTransform), typeof(Image));
            icono.transform.SetParent(vidas.transform, false);
            icono.GetComponent<RectTransform>().sizeDelta = new Vector2(72f, 72f);

            Image img = icono.GetComponent<Image>();
            img.sprite = corazon;
            img.preserveAspect = true;
            img.raycastTarget = false;
            iconos[i] = img;
        }

        HUDVidas contador = vidas.AddComponent<HUDVidas>();
        SerializedObject so = new SerializedObject(contador);
        SerializedProperty propIconos = so.FindProperty("iconos");
        propIconos.arraySize = NumeroVidas;
        for (int i = 0; i < NumeroVidas; i++)
        {
            propIconos.GetArrayElementAtIndex(i).objectReferenceValue = iconos[i];
        }
        VidaNave nave = Object.FindFirstObjectByType<VidaNave>();
        so.FindProperty("nave").objectReferenceValue = nave;
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(hud.scene);
        Selection.activeGameObject = vidas;

        if (nave == null)
        {
            Debug.LogWarning("SpaceDrift: HUD creado, pero la nave no tiene VidaNave. Usa SpaceDrift → Preparar nave de la escena.");
        }
        else
        {
            Debug.Log("SpaceDrift: HUD de vidas creado. Guarda la escena.");
        }
    }

    // Genera un corazón dibujado con contorno (blanco por dentro para poder teñirlo desde Unity)
    private static Sprite ObtenerSpriteCorazon()
    {
        Sprite existente = AssetDatabase.LoadAssetAtPath<Sprite>(RutaCorazon);
        if (existente != null) return existente;

        if (!AssetDatabase.IsValidFolder(CarpetaUI)) AssetDatabase.CreateFolder("Assets/Imagenes", "UI");

        const int tam = 128;
        const int sub = 4; // antialiasing por supermuestreo
        Color tinta = new Color(0.08f, 0.04f, 0.12f, 1f);
        Color brillo = new Color(1f, 1f, 1f, 1f);
        Texture2D tex = new Texture2D(tam, tam, TextureFormat.RGBA32, false);

        for (int py = 0; py < tam; py++)
        {
            for (int px = 0; px < tam; px++)
            {
                Color acumulado = Color.clear;
                for (int sy = 0; sy < sub; sy++)
                {
                    for (int sx = 0; sx < sub; sx++)
                    {
                        float x = ((px + (sx + 0.5f) / sub) / tam - 0.5f) * 2.7f;
                        float y = ((py + (sy + 0.5f) / sub) / tam - 0.47f) * 2.7f;

                        Color c = Color.clear;
                        if (DentroCorazon(x, y, 1.0f))
                        {
                            c = Color.white;
                            // reflejo arriba a la izquierda (un poco más claro tras el tinte)
                            float dx = x + 0.45f, dy = y - 0.45f;
                            if (dx * dx * 1.6f + dy * dy < 0.035f) c = brillo;
                            // sombra abajo a la derecha
                            else if (!DentroCorazon(x + 0.12f, y + 0.12f, 1.0f)) c = new Color(0.7f, 0.7f, 0.7f, 1f);
                        }
                        else if (DentroCorazon(x, y, 1.18f))
                        {
                            c = tinta;
                        }
                        acumulado += c;
                    }
                }
                tex.SetPixel(px, py, acumulado / (sub * sub));
            }
        }
        tex.Apply();

        File.WriteAllBytes(RutaCorazon, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(RutaCorazon);

        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(RutaCorazon);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.SaveAndReimport();

        return AssetDatabase.LoadAssetAtPath<Sprite>(RutaCorazon);
    }

    // Curva del corazón: (x² + y² − 1)³ − x²·y³ ≤ 0, escalada
    private static bool DentroCorazon(float x, float y, float escala)
    {
        x /= escala;
        y /= escala;
        float a = x * x + y * y - 1f;
        return a * a * a - x * x * y * y * y <= 0f;
    }
}

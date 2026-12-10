using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Menú SpaceDrift → Montar presentaciones y disparo cargado
//  - Añade "Presentable" (nombre + consejo) a cada enemigo/obstáculo.
//  - Crea el prefab del disparo cargado y lo conecta a la nave.
//  - Crea en la escena el Canvas de presentaciones (oscuridad con foco + tarjeta).
public static class CreadorPresentaciones
{
    private const string RutaFoco = "Assets/Imagenes/UI/FocoOscuro.png";
    private const string RutaFuente = "Assets/Fonts/LilitaOne-Regular SDF.asset";
    private const string RutaProyectil = "Assets/Prefab/Proyectil.prefab";
    private const string RutaProyectilCargado = "Assets/Prefab/Proyectil_Cargado.prefab";
    private const string CarpetaMateriales = "Assets/Materiales";
    private const float FraccionAgujero = 0.035f;

    private struct Info
    {
        public string ruta, id, titulo, texto, objetivo;
        public float retraso, radio;
    }

    private static readonly Info[] Presentables =
    {
        new Info { ruta = "Assets/Prefab/Asteroides/Asteroide_Grande.prefab", id = "asteroide", titulo = "ASTEROIDE GRITÓN",
                   texto = "Dispárale o esquívalo.\nLos grandes se parten en trozos.", retraso = 0.8f, radio = 150f },
        new Info { ruta = "Assets/Prefab/Asteroides/Asteroide_Mediano.prefab", id = "asteroide", titulo = "ASTEROIDE GRITÓN",
                   texto = "Dispárale o esquívalo.\nLos grandes se parten en trozos.", retraso = 0.6f, radio = 120f },
        new Info { ruta = "Assets/Prefab/Asteroides/Asteroide_Pequeno.prefab", id = "asteroide", titulo = "ASTEROIDE GRITÓN",
                   texto = "Dispárale o esquívalo.\nLos grandes se parten en trozos.", retraso = 0.4f, radio = 110f },
        new Info { ruta = "Assets/Prefab/Asteroides/Asteroide_Explosivo.prefab", id = "explosivo", titulo = "ASTEROIDE EXPLOSIVO",
                   texto = "¡Revientalo! Destruye todo lo que tenga cerca.", retraso = 0.7f, radio = 140f },
        new Info { ruta = "Assets/Prefab/Asteroides/Asteroide_Cristal.prefab", id = "cristal", titulo = "ASTEROIDE DE CRISTAL",
                   texto = "Aguanta mucho, pero al romperse suelta una vida.\nPrueba con un disparo cargado.", retraso = 1.2f, radio = 160f },
        new Info { ruta = "Assets/Prefab/Enemigos/Obstaculo_Cometa.prefab", id = "cometa", titulo = "COMETA",
                   texto = "Indestructible.\nApártate de la línea antes de que pase.", retraso = 0.05f, radio = 220f, objetivo = "LineaAviso" },
        new Info { ruta = "Assets/Prefab/Enemigos/Enemigo_Vigia.prefab", id = "vigia", titulo = "VIGÍA LÁSER",
                   texto = "Cuando veas la línea roja, apártate.\nSi lo matas mientras carga, cancela el láser.", retraso = 1.3f, radio = 150f },
        new Info { ruta = "Assets/Prefab/Enemigos/Enemigo_Escupidor.prefab", id = "escupidor", titulo = "ESCUPIDOR",
                   texto = "Se hincha antes de escupir.\nMuévete de lado para esquivar la ráfaga.", retraso = 1.3f, radio = 150f },
        new Info { ruta = "Assets/Prefab/Enemigos/Enemigo_Mina.prefab", id = "mina", titulo = "MINA RISUEÑA",
                   texto = "No te acerques: revienta en un anillo de balas.\nDispárala desde lejos.", retraso = 1.8f, radio = 120f },
    };

    // Menú retirado (oleada 1 ya montada). Se puede seguir llamando desde código.

    // [MenuItem("SpaceDrift/Montar presentaciones y disparo cargado")]
    public static void Montar()
    {
        AnyadirPresentables();
        CrearDisparoCargado();
        CrearCanvasPresentaciones();
        AssetDatabase.SaveAssets();
        Debug.Log("SpaceDrift: presentaciones y disparo cargado montados. Guarda la escena.");
    }

    // ===================== PRESENTABLES =====================

    public static void AnyadirPresentables()
    {
        foreach (Info info in Presentables)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(info.ruta) == null) continue;

            GameObject raiz = PrefabUtility.LoadPrefabContents(info.ruta);
            Presentable p = raiz.GetComponent<Presentable>();
            if (p == null) p = raiz.AddComponent<Presentable>();

            SerializedObject so = new SerializedObject(p);
            so.FindProperty("id").stringValue = info.id;
            so.FindProperty("titulo").stringValue = info.titulo;
            so.FindProperty("texto").stringValue = info.texto;
            so.FindProperty("retraso").floatValue = info.retraso;
            so.FindProperty("radioFoco").floatValue = info.radio;
            so.FindProperty("objetivo").objectReferenceValue =
                string.IsNullOrEmpty(info.objetivo) ? null : raiz.transform.Find(info.objetivo);
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(raiz, info.ruta);
            PrefabUtility.UnloadPrefabContents(raiz);
        }
    }

    // ===================== DISPARO CARGADO =====================

    private static void CrearDisparoCargado()
    {
        GameObject original = AssetDatabase.LoadAssetAtPath<GameObject>(RutaProyectil);
        if (original == null)
        {
            Debug.LogWarning("SpaceDrift: no encuentro " + RutaProyectil + "; no se puede crear el disparo cargado.");
            return;
        }

        GameObject copia = Object.Instantiate(original);
        copia.name = "Proyectil_Cargado";
        copia.transform.localScale = original.transform.localScale * 2.5f;

        Material mat = MaterialUnlit("Proyectil_Cargado", Hex("#7ff8ff"));
        foreach (Renderer r in copia.GetComponentsInChildren<Renderer>()) r.sharedMaterial = mat;

        Proyectil pr = copia.GetComponent<Proyectil>();
        if (pr != null)
        {
            SerializedObject so = new SerializedObject(pr);
            so.FindProperty("danyo").intValue = 5;
            so.FindProperty("perforaciones").intValue = 3;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(copia, RutaProyectilCargado);
        Object.DestroyImmediate(copia);

        DisparoNave disparo = Object.FindFirstObjectByType<DisparoNave>();
        if (disparo == null) return;

        SerializedObject sd = new SerializedObject(disparo);
        sd.FindProperty("prefabProyectilCargado").objectReferenceValue = prefab.GetComponent<Proyectil>();
        if (sd.FindProperty("prefabProyectil").objectReferenceValue == null)
        {
            sd.FindProperty("prefabProyectil").objectReferenceValue = original.GetComponent<Proyectil>();
        }
        Transform punta = disparo.transform.Find("CanonPrueba/Punta");
        if (punta != null) sd.FindProperty("indicadorCarga").objectReferenceValue = punta;
        sd.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(disparo.gameObject.scene);
    }

    // ===================== CANVAS DE PRESENTACIONES =====================

    private static void CrearCanvasPresentaciones()
    {
        GameObject viejo = GameObject.Find("Presentaciones");
        if (viejo != null) Undo.DestroyObjectImmediate(viejo);

        Sprite foco = ObtenerFoco();
        TMP_FontAsset fuente = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(RutaFuente);

        GameObject canvasGO = new GameObject("Presentaciones", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
        Undo.RegisterCreatedObjectUndo(canvasGO, "Crear presentaciones");

        Canvas canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20; // por encima del HUD

        CanvasScaler scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        CanvasGroup grupo = canvasGO.GetComponent<CanvasGroup>();
        grupo.alpha = 0f;
        grupo.blocksRaycasts = false;
        grupo.interactable = false;

        // Oscuridad con agujero
        GameObject osc = new GameObject("Oscuridad", typeof(RectTransform), typeof(Image));
        osc.transform.SetParent(canvasGO.transform, false);
        Image imgOsc = osc.GetComponent<Image>();
        imgOsc.sprite = foco;
        imgOsc.color = new Color(1f, 1f, 1f, 0.82f);
        imgOsc.raycastTarget = false;
        RectTransform rtOsc = osc.GetComponent<RectTransform>();
        rtOsc.anchorMin = rtOsc.anchorMax = new Vector2(0.5f, 0.5f);
        rtOsc.sizeDelta = new Vector2(4000f, 4000f);

        // Tarjeta
        GameObject tarjeta = new GameObject("Tarjeta", typeof(RectTransform), typeof(Image), typeof(Outline),
            typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        tarjeta.transform.SetParent(canvasGO.transform, false);
        Image fondo = tarjeta.GetComponent<Image>();
        Color colorFondo = Hex("#140a1f");
        colorFondo.a = 0.94f;
        fondo.color = colorFondo;
        fondo.raycastTarget = false;
        Outline borde = tarjeta.GetComponent<Outline>();
        borde.effectColor = Hex("#f2c230");
        borde.effectDistance = new Vector2(4f, -4f);

        VerticalLayoutGroup layout = tarjeta.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(24, 24, 16, 16);
        layout.spacing = 6f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        ContentSizeFitter fitter = tarjeta.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        RectTransform rtTarjeta = tarjeta.GetComponent<RectTransform>();
        rtTarjeta.anchorMin = rtTarjeta.anchorMax = new Vector2(0.5f, 0.5f);
        rtTarjeta.sizeDelta = new Vector2(500f, 170f);

        TextMeshProUGUI titulo = Texto("Titulo", tarjeta.transform, fuente, 38f, Hex("#f2c230"), "ENEMIGO");
        TextMeshProUGUI cuerpo = Texto("Cuerpo", tarjeta.transform, fuente, 25f, Hex("#fffaf0"), "Descripción");
        Texto("Pie", tarjeta.transform, fuente, 16f, Hex("#8a8fb8"), "Clic o espacio para continuar");

        PresentadorEnemigos presentador = canvasGO.AddComponent<PresentadorEnemigos>();
        SerializedObject so = new SerializedObject(presentador);
        so.FindProperty("grupo").objectReferenceValue = grupo;
        so.FindProperty("oscuridad").objectReferenceValue = rtOsc;
        so.FindProperty("tarjeta").objectReferenceValue = rtTarjeta;
        so.FindProperty("textoTitulo").objectReferenceValue = titulo;
        so.FindProperty("textoCuerpo").objectReferenceValue = cuerpo;
        so.FindProperty("fraccionAgujero").floatValue = FraccionAgujero;
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(canvasGO.scene);
    }

    private static TextMeshProUGUI Texto(string nombre, Transform padre, TMP_FontAsset fuente, float tamanyo, Color color, string contenido)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(padre, false);
        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        if (fuente != null) tmp.font = fuente;
        tmp.fontSize = tamanyo;
        tmp.color = color;
        tmp.text = contenido;
        tmp.alignment = TextAlignmentOptions.Left;
        tmp.raycastTarget = false;
        return tmp;
    }

    // Imagen oscura con un agujero suave en el centro
    private static Sprite ObtenerFoco()
    {
        Sprite existente = AssetDatabase.LoadAssetAtPath<Sprite>(RutaFoco);
        if (existente != null) return existente;

        if (!AssetDatabase.IsValidFolder("Assets/Imagenes/UI")) AssetDatabase.CreateFolder("Assets/Imagenes", "UI");

        const int n = 1024;
        float radio = n * FraccionAgujero;
        const float borde = 10f;
        Color oscuro = Hex("#0b0820");
        Color[] px = new Color[n * n];
        Vector2 centro = new Vector2(n * 0.5f, n * 0.5f);

        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), centro);
                float a = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((d - radio) / borde));
                px[y * n + x] = new Color(oscuro.r, oscuro.g, oscuro.b, a);
            }
        }

        Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        tex.SetPixels(px);
        tex.Apply();
        File.WriteAllBytes(RutaFoco, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(RutaFoco);
        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(RutaFoco);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.SaveAndReimport();

        return AssetDatabase.LoadAssetAtPath<Sprite>(RutaFoco);
    }

    // ===================== UTILIDADES =====================

    private static Material MaterialUnlit(string nombre, Color color)
    {
        if (!AssetDatabase.IsValidFolder(CarpetaMateriales)) AssetDatabase.CreateFolder("Assets", "Materiales");
        string ruta = CarpetaMateriales + "/" + nombre + ".mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (mat != null) return mat;

        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null) shader = Shader.Find("Unlit/Color");
        mat = new Material(shader);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        AssetDatabase.CreateAsset(mat, ruta);
        return mat;
    }

    private static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString(hex, out Color c);
        return c;
    }
}

using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Menú SpaceDrift → Montar transición (oleada 1 → 2)
// Crea el GestorPartida (orden de la partida + atajos F1/F2/F3), la transición "La anomalía despierta"
// y su interfaz (radio de la Centella y destello).
public static class CreadorTransicion
{
    private const string RutaFuente = "Assets/Fonts/LilitaOne-Regular SDF.asset";
    private const string RutaBotiquin = "Assets/Prefab/Efectos/Premio_Vida.prefab";
    private const string RutaAnillo = "Assets/Imagenes/UI/Anillo.png";
    // Posición del remolino dentro de la imagen del cielo (px 1750,360 en 2880x1620), en unidades del sprite
    private static readonly Vector2 PivoteRemolino = new Vector2((1750f - 1440f) / 100f, (810f - 360f) / 100f);

    [MenuItem("SpaceDrift/Montar transición (oleada 1 → 2)")]
    public static void Montar()
    {
        Camera cam = Camera.main;
        GestorOleada oleada1 = Object.FindFirstObjectByType<GestorOleada>();
        AvisoFase aviso = Object.FindFirstObjectByType<AvisoFase>();
        if (cam == null || oleada1 == null)
        {
            EditorUtility.DisplayDialog("Transición", "Falta la Main Camera o el GestorOleada en la escena.", "Vale");
            return;
        }

        // Cielo (si no está, se pone)
        GameObject cieloGO = GameObject.Find("FondoCielo");
        if (cieloGO == null)
        {
            CreadorFondoCielo.Crear();
            cieloGO = GameObject.Find("FondoCielo");
        }
        ParallaxCapa cielo = cieloGO != null ? cieloGO.GetComponent<ParallaxCapa>() : null;
        if (cielo != null)
        {
            SerializedObject sc = new SerializedObject(cielo);
            sc.FindProperty("pivoteLocal").vector2Value = Vector2.zero; // el remolino es el centro de la imagen
            sc.ApplyModifiedProperties();
        }

        // Temblor en la cámara
        TemblorCamara temblor = cam.GetComponent<TemblorCamara>();
        if (temblor == null) temblor = Undo.AddComponent<TemblorCamara>(cam.gameObject);

        // La oleada 1 ya no arranca sola: la arranca el GestorPartida
        SerializedObject so1 = new SerializedObject(oleada1);
        so1.FindProperty("empezarAlArrancar").boolValue = false;
        so1.ApplyModifiedProperties();

        // El aviso de fin pasa a decir "oleada"
        if (aviso != null)
        {
            SerializedObject sa = new SerializedObject(aviso);
            sa.FindProperty("tituloMinuto1").stringValue = "¡OLEADA 1 SUPERADA!";
            sa.ApplyModifiedProperties();
        }

        // Interfaz de la transición
        GameObject viejoUI = GameObject.Find("TransicionUI");
        if (viejoUI != null) Undo.DestroyObjectImmediate(viejoUI);
        TMP_FontAsset fuente = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(RutaFuente);

        GameObject canvasGO = new GameObject("TransicionUI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        Undo.RegisterCreatedObjectUndo(canvasGO, "Crear interfaz de transición");
        Canvas canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 25;
        CanvasScaler scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        // Radio
        GameObject radio = new GameObject("Radio", typeof(RectTransform), typeof(CanvasGroup), typeof(Image), typeof(Outline));
        radio.transform.SetParent(canvasGO.transform, false);
        RectTransform rtRadio = radio.GetComponent<RectTransform>();
        rtRadio.anchorMin = rtRadio.anchorMax = new Vector2(0.5f, 0f);
        rtRadio.pivot = new Vector2(0.5f, 0f);
        rtRadio.anchoredPosition = new Vector2(0f, 50f);
        rtRadio.sizeDelta = new Vector2(1000f, 150f);
        Image fondoRadio = radio.GetComponent<Image>();
        fondoRadio.color = new Color(0.08f, 0.04f, 0.12f, 0.92f);
        fondoRadio.raycastTarget = false;
        Outline borde = radio.GetComponent<Outline>();
        borde.effectColor = new Color(0.16f, 0.94f, 1f, 1f);
        borde.effectDistance = new Vector2(3f, -3f);
        CanvasGroup grupoRadio = radio.GetComponent<CanvasGroup>();
        grupoRadio.alpha = 0f;
        grupoRadio.blocksRaycasts = false;

        GameObject retrato = new GameObject("Retrato", typeof(RectTransform), typeof(Image));
        retrato.transform.SetParent(radio.transform, false);
        RectTransform rtRet = retrato.GetComponent<RectTransform>();
        rtRet.anchorMin = rtRet.anchorMax = new Vector2(0f, 0.5f);
        rtRet.anchoredPosition = new Vector2(85f, 0f);
        rtRet.sizeDelta = new Vector2(110f, 110f);
        Image imgRet = retrato.GetComponent<Image>();
        imgRet.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(RutaAnillo);
        imgRet.color = new Color(0.16f, 0.94f, 1f, 1f);
        imgRet.raycastTarget = false;
        Texto("Inicial", retrato.transform, fuente, 56f, new Color(1f, 0.98f, 0.94f), "C", Vector2.zero, new Vector2(110f, 110f), TextAlignmentOptions.Center);

        Texto("Nombre", radio.transform, fuente, 26f, new Color(0.95f, 0.76f, 0.19f), "CENTELLA · RADIO",
            new Vector2(130f, 45f), new Vector2(800f, 36f), TextAlignmentOptions.Left);
        TextMeshProUGUI textoRadio = Texto("Texto", radio.transform, fuente, 32f, new Color(1f, 0.98f, 0.94f), "...",
            new Vector2(130f, -12f), new Vector2(830f, 80f), TextAlignmentOptions.TopLeft);

        // Destello a pantalla completa
        GameObject destelloGO = new GameObject("Destello", typeof(RectTransform), typeof(Image));
        destelloGO.transform.SetParent(canvasGO.transform, false);
        RectTransform rtD = destelloGO.GetComponent<RectTransform>();
        rtD.anchorMin = Vector2.zero; rtD.anchorMax = Vector2.one;
        rtD.offsetMin = rtD.offsetMax = Vector2.zero;
        Image destello = destelloGO.GetComponent<Image>();
        destello.color = new Color(1f, 1f, 1f, 0f);
        destello.raycastTarget = false;

        // Ayuda de desarrollo (solo se ve en el editor)
        GameObject ayuda = new GameObject("AyudaDesarrollo", typeof(RectTransform), typeof(TextMeshProUGUI));
        ayuda.transform.SetParent(canvasGO.transform, false);
        RectTransform rtA = ayuda.GetComponent<RectTransform>();
        rtA.anchorMin = rtA.anchorMax = new Vector2(1f, 1f);
        rtA.pivot = new Vector2(1f, 1f);
        rtA.anchoredPosition = new Vector2(-24f, -20f);
        rtA.sizeDelta = new Vector2(520f, 40f);
        TextMeshProUGUI tAyuda = ayuda.GetComponent<TextMeshProUGUI>();
        if (fuente != null) tAyuda.font = fuente;
        tAyuda.text = "F1 oleada 1 · F2 transición · F3 oleada 2";
        tAyuda.fontSize = 20f;
        tAyuda.color = new Color(1f, 1f, 1f, 0.45f);
        tAyuda.alignment = TextAlignmentOptions.TopRight;
        tAyuda.raycastTarget = false;

        // Transición
        GameObject viejoT = GameObject.Find("TransicionAnomalia");
        if (viejoT != null) Undo.DestroyObjectImmediate(viejoT);
        GameObject tGO = new GameObject("TransicionAnomalia");
        Undo.RegisterCreatedObjectUndo(tGO, "Crear transición");
        TransicionAnomalia transicion = tGO.AddComponent<TransicionAnomalia>();
        SerializedObject st = new SerializedObject(transicion);
        st.FindProperty("aviso").objectReferenceValue = aviso;
        st.FindProperty("cielo").objectReferenceValue = cielo;
        st.FindProperty("spriteCielo").objectReferenceValue = cieloGO != null ? cieloGO.GetComponent<SpriteRenderer>() : null;
        st.FindProperty("temblor").objectReferenceValue = temblor;
        GameObject botiquin = AssetDatabase.LoadAssetAtPath<GameObject>(RutaBotiquin);
        st.FindProperty("prefabBotiquin").objectReferenceValue = botiquin != null ? botiquin.GetComponent<PremioVida>() : null;
        st.FindProperty("grupoRadio").objectReferenceValue = grupoRadio;
        st.FindProperty("textoRadio").objectReferenceValue = textoRadio;
        st.FindProperty("destello").objectReferenceValue = destello;
        st.FindProperty("fondoInicial").objectReferenceValue = cieloGO;
        st.FindProperty("fondoFinal").objectReferenceValue = CreadorFondoToxico.Crear();
        st.ApplyModifiedPropertiesWithoutUndo();

        // Gestor de partida
        GameObject viejoG = GameObject.Find("GestorPartida");
        if (viejoG != null) Undo.DestroyObjectImmediate(viejoG);
        GameObject gGO = new GameObject("GestorPartida");
        Undo.RegisterCreatedObjectUndo(gGO, "Crear GestorPartida");
        GestorPartida gestor = gGO.AddComponent<GestorPartida>();
        SerializedObject sg = new SerializedObject(gestor);
        sg.FindProperty("oleada1").objectReferenceValue = oleada1;
        sg.FindProperty("transicion").objectReferenceValue = transicion;
        sg.FindProperty("aviso").objectReferenceValue = aviso;
        sg.FindProperty("ayudaDesarrollo").objectReferenceValue = ayuda;
        sg.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(gGO.scene);
        Selection.activeGameObject = gGO;
        Debug.Log("SpaceDrift: transición montada. En GestorPartida → 'Empezar En' puedes elegir Transición para probarla directamente.");
    }

    private static TextMeshProUGUI Texto(string nombre, Transform padre, TMP_FontAsset fuente, float tamanyo, Color color,
        string contenido, Vector2 posicion, Vector2 tam, TextAlignmentOptions alineacion)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(padre, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        bool izquierda = alineacion != TextAlignmentOptions.Center;
        rt.anchorMin = rt.anchorMax = izquierda ? new Vector2(0f, 0.5f) : new Vector2(0.5f, 0.5f);
        rt.pivot = izquierda ? new Vector2(0f, 0.5f) : new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = posicion;
        rt.sizeDelta = tam;
        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        if (fuente != null) tmp.font = fuente;
        tmp.fontSize = tamanyo;
        tmp.color = color;
        tmp.text = contenido;
        tmp.alignment = alineacion;
        tmp.raycastTarget = false;
        return tmp;
    }
}

using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Menú SpaceDrift → Crear aviso de fin de fase
public static class CreadorAvisoFase
{
    private const string RutaFuente = "Assets/Fonts/LilitaOne-Regular SDF.asset";

    // Menú retirado (oleada 1 ya montada). Se puede seguir llamando desde código.

    // [MenuItem("SpaceDrift/Crear aviso de fin de fase")]
    public static void Crear()
    {
        GameObject hud = GameObject.Find("HUD");
        if (hud == null)
        {
            EditorUtility.DisplayDialog("Aviso de fase", "No encuentro el Canvas 'HUD'. Usa primero SpaceDrift → Crear HUD de vidas.", "Vale");
            return;
        }

        Transform viejo = hud.transform.Find("AvisoFase");
        if (viejo != null) Undo.DestroyObjectImmediate(viejo.gameObject);

        TMP_FontAsset fuente = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(RutaFuente);

        // Contenedor a pantalla completa
        GameObject raiz = new GameObject("AvisoFase", typeof(RectTransform), typeof(CanvasGroup));
        Undo.RegisterCreatedObjectUndo(raiz, "Crear aviso de fase");
        raiz.transform.SetParent(hud.transform, false);
        RectTransform rtRaiz = raiz.GetComponent<RectTransform>();
        rtRaiz.anchorMin = Vector2.zero;
        rtRaiz.anchorMax = Vector2.one;
        rtRaiz.offsetMin = rtRaiz.offsetMax = Vector2.zero;
        CanvasGroup grupo = raiz.GetComponent<CanvasGroup>();
        grupo.alpha = 0f;
        grupo.blocksRaycasts = false;
        grupo.interactable = false;

        // Banda oscura horizontal con el texto
        GameObject bloque = new GameObject("Bloque", typeof(RectTransform), typeof(Image), typeof(Outline));
        bloque.transform.SetParent(raiz.transform, false);
        RectTransform rtBloque = bloque.GetComponent<RectTransform>();
        rtBloque.anchorMin = new Vector2(0f, 0.5f);
        rtBloque.anchorMax = new Vector2(1f, 0.5f);
        rtBloque.sizeDelta = new Vector2(0f, 220f);
        rtBloque.anchoredPosition = new Vector2(0f, 60f);
        Image banda = bloque.GetComponent<Image>();
        banda.color = new Color(0.08f, 0.04f, 0.12f, 0.82f);
        banda.raycastTarget = false;
        Outline borde = bloque.GetComponent<Outline>();
        borde.effectColor = new Color(0.95f, 0.76f, 0.19f, 1f);
        borde.effectDistance = new Vector2(0f, -5f);

        TextMeshProUGUI titulo = Texto("Titulo", bloque.transform, fuente, 96f, new Color(0.95f, 0.76f, 0.19f, 1f),
            "¡MINUTO 1 SUPERADO!", new Vector2(0f, 28f), 120f);
        titulo.outlineWidth = 0.22f;
        titulo.outlineColor = new Color32(20, 10, 31, 255);

        TextMeshProUGUI subtitulo = Texto("Subtitulo", bloque.transform, fuente, 34f, new Color(1f, 0.98f, 0.94f, 1f),
            "Respira... la Centella aún necesita tiempo", new Vector2(0f, -62f), 50f);

        AvisoFase aviso = raiz.AddComponent<AvisoFase>();
        SerializedObject so = new SerializedObject(aviso);
        so.FindProperty("gestor").objectReferenceValue = Object.FindFirstObjectByType<GestorOleada>();
        so.FindProperty("grupo").objectReferenceValue = grupo;
        so.FindProperty("bloque").objectReferenceValue = rtBloque;
        so.FindProperty("titulo").objectReferenceValue = titulo;
        so.FindProperty("subtitulo").objectReferenceValue = subtitulo;
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(hud.scene);
        Selection.activeGameObject = raiz;
        Debug.Log("SpaceDrift: aviso de fin de fase creado. Guarda la escena.");
    }

    private static TextMeshProUGUI Texto(string nombre, Transform padre, TMP_FontAsset fuente, float tamanyo, Color color,
        string contenido, Vector2 posicion, float alto)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(padre, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 0.5f);
        rt.anchorMax = new Vector2(1f, 0.5f);
        rt.sizeDelta = new Vector2(0f, alto);
        rt.anchoredPosition = posicion;

        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        if (fuente != null) tmp.font = fuente;
        tmp.fontSize = tamanyo;
        tmp.color = color;
        tmp.text = contenido;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
        return tmp;
    }
}

using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Menú SpaceDrift → Montar transición (oleada 2 → 3)
// Crea el fondo de la oleada 3 (espacio profundo, Tierra y nave nodriza) y la transición "Rumbo a casa",
// y la conecta al GestorPartida (atajos F4 = transición 2→3, F5 = oleada 3).
// Necesita haber montado antes la transición 1 → 2 (usa su radio y su destello).
public static class CreadorTransicion2
{
    private const string Carpeta = "Assets/Imagenes/Fondo/Nivel3";
    private const float AnchoImagen = 2880f, AnchoVisible = 2560f;
    // Centro de la Tierra dentro de su imagen (px 1900,560 en 2880x1620), en unidades del sprite
    private static readonly Vector2 PivoteTierra = new Vector2((1900f - 1440f) / 100f, (810f - 560f) / 100f);

    private struct Capa { public string archivo; public float z, intensidad; public Vector2 balanceo; public int orden; }

    // Órdenes por DEBAJO del fondo tóxico (-90/-89): al desvanecerse el tóxico, el espacio aparece detrás
    private static readonly Capa[] Capas =
    {
        new Capa { archivo = "1_EspacioProfundo.png", z = 40f, intensidad = 0.01f,  balanceo = new Vector2(0.05f, 0.03f), orden = -96 },
        new Capa { archivo = "2_Tierra.png",          z = 36f, intensidad = 0.018f, balanceo = new Vector2(0.06f, 0.04f), orden = -95 },
        new Capa { archivo = "3_Nodriza.png",         z = 32f, intensidad = 0.03f,  balanceo = new Vector2(0.10f, 0.06f), orden = -94 },
    };

    [MenuItem("SpaceDrift/Montar transición (oleada 2 → 3)")]
    public static void Montar()
    {
        Camera cam = Camera.main;
        GestorPartida gestor = Object.FindFirstObjectByType<GestorPartida>();
        TransicionAnomalia transicion1 = Object.FindFirstObjectByType<TransicionAnomalia>();
        GameObject fondoToxico = CreadorFondoToxico.BuscarIncluyendoInactivos("FondoToxico");
        GameObject ui = GameObject.Find("TransicionUI");
        if (cam == null || gestor == null || transicion1 == null || fondoToxico == null || ui == null)
        {
            EditorUtility.DisplayDialog("Transición 2 → 3",
                "Antes hay que montar la transición de la oleada 1 → 2 (falta GestorPartida, TransicionUI o FondoToxico).", "Vale");
            return;
        }

        // --- Fondo de la oleada 3 ---
        GameObject viejo = CreadorFondoToxico.BuscarIncluyendoInactivos("FondoTierra");
        if (viejo != null) Undo.DestroyObjectImmediate(viejo);
        GameObject raiz = new GameObject("FondoTierra");
        Undo.RegisterCreatedObjectUndo(raiz, "Crear fondo de la Tierra");
        float aspecto = Mathf.Max(cam.aspect, 16f / 9f);
        ParallaxCapa capaTierra = null, capaNodriza = null;

        foreach (Capa capa in Capas)
        {
            Sprite sprite = CreadorFondoCielo.PrepararSprite(Carpeta + "/" + capa.archivo);
            if (sprite == null) { Debug.LogWarning("SpaceDrift: falta " + capa.archivo); continue; }

            GameObject go = new GameObject(System.IO.Path.GetFileNameWithoutExtension(capa.archivo));
            go.transform.SetParent(raiz.transform, false);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = capa.orden;

            float distancia = capa.z - cam.transform.position.z;
            float alto = cam.orthographic ? cam.orthographicSize * 2f : 2f * distancia * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float escala = alto * aspecto * (AnchoImagen / AnchoVisible) / (AnchoImagen / 100f);
            go.transform.position = new Vector3(cam.transform.position.x, cam.transform.position.y, capa.z);
            go.transform.localScale = Vector3.one * escala;

            ParallaxCapa p = go.AddComponent<ParallaxCapa>();
            SerializedObject so = new SerializedObject(p);
            so.FindProperty("intensidad").floatValue = capa.intensidad;
            so.FindProperty("amplitudBalanceo").vector2Value = capa.balanceo;
            if (capa.archivo.StartsWith("2_")) { so.FindProperty("pivoteLocal").vector2Value = PivoteTierra; capaTierra = p; }
            if (capa.archivo.StartsWith("3_")) capaNodriza = p;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        raiz.SetActive(false);

        // --- Transición ---
        SerializedObject s1 = new SerializedObject(transicion1);
        GameObject viejoT = GameObject.Find("TransicionTierra");
        if (viejoT != null) Undo.DestroyObjectImmediate(viejoT);
        GameObject tGO = new GameObject("TransicionTierra");
        Undo.RegisterCreatedObjectUndo(tGO, "Crear transición 2 → 3");
        TransicionTierra transicion2 = tGO.AddComponent<TransicionTierra>();
        SerializedObject st = new SerializedObject(transicion2);
        st.FindProperty("aviso").objectReferenceValue = s1.FindProperty("aviso").objectReferenceValue;
        st.FindProperty("temblor").objectReferenceValue = s1.FindProperty("temblor").objectReferenceValue;
        st.FindProperty("grupoRadio").objectReferenceValue = s1.FindProperty("grupoRadio").objectReferenceValue;
        st.FindProperty("textoRadio").objectReferenceValue = s1.FindProperty("textoRadio").objectReferenceValue;
        st.FindProperty("destello").objectReferenceValue = s1.FindProperty("destello").objectReferenceValue;
        st.FindProperty("fondoToxico").objectReferenceValue = fondoToxico;
        st.FindProperty("fondoTierra").objectReferenceValue = raiz;
        st.FindProperty("capaTierra").objectReferenceValue = capaTierra;
        st.FindProperty("capaNodriza").objectReferenceValue = capaNodriza;
        st.ApplyModifiedPropertiesWithoutUndo();

        // --- Gestor de partida ---
        SerializedObject sg = new SerializedObject(gestor);
        sg.FindProperty("transicion2").objectReferenceValue = transicion2;
        sg.ApplyModifiedProperties();

        // --- Texto de ayuda con los atajos nuevos ---
        Transform ayuda = ui.transform.Find("AyudaDesarrollo");
        if (ayuda != null)
        {
            TextMeshProUGUI t = ayuda.GetComponent<TextMeshProUGUI>();
            Undo.RecordObject(t, "Actualizar ayuda");
            t.text = "F1 oleada 1 · F2 transición · F3 oleada 2 · F4 transición 2 · F5 oleada 3";
            RectTransform rt = ayuda.GetComponent<RectTransform>();
            Undo.RecordObject(rt, "Actualizar ayuda");
            rt.sizeDelta = new Vector2(900f, 40f);
        }

        EditorSceneManager.MarkSceneDirty(tGO.scene);
        Selection.activeGameObject = tGO;
        Debug.Log("SpaceDrift: transición 2 → 3 montada. Pulsa F4 en Play (o 'Empezar En' = Transicion2) para verla.");
    }
}

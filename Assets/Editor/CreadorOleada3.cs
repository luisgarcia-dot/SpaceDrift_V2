using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// Menú SpaceDrift → Montar oleada 3 (asedio + El Recolector)
// Crea los cazas, las jaulas y el JEFE FINAL (formas provisionales con primitivas, como en la oleada 2),
// la pantalla de resultados y el GestorOleada3 conectado al GestorPartida.
// Necesita haber montado antes la transición 2 → 3 (usa su fondo y su radio).
public static class CreadorOleada3
{
    private const string Carpeta = "Assets/Prefab/Oleada3";
    private const string CarpetaMateriales = "Assets/Materiales";
    private const string RutaFuente = "Assets/Fonts/LilitaOne-Regular SDF.asset";
    private const string RutaOnda = "Assets/Prefab/Efectos/Onda_Explosion.prefab";
    private const string RutaPremio = "Assets/Prefab/Efectos/Premio_Vida.prefab";
    private const string RutaBala = "Assets/Prefab/Enemigos/Bala_Enemiga.prefab";
    private const string RutaEscupidor = "Assets/Prefab/Enemigos/Enemigo_Escupidor.prefab";
    private const string RutaVigia = "Assets/Prefab/Enemigos/Enemigo_Vigia.prefab";
    private const string RutaMina = "Assets/Prefab/Enemigos/Enemigo_Mina.prefab";

    [MenuItem("SpaceDrift/Montar oleada 3 (asedio + El Recolector)")]
    public static void Montar()
    {
        GestorPartida partida = Object.FindFirstObjectByType<GestorPartida>();
        TransicionTierra transicion2 = Object.FindFirstObjectByType<TransicionTierra>();
        if (partida == null || transicion2 == null)
        {
            EditorUtility.DisplayDialog("Oleada 3", "Antes hay que usar 'Montar transición (oleada 2 → 3)'.", "Vale");
            return;
        }
        if (!AssetDatabase.IsValidFolder(Carpeta)) AssetDatabase.CreateFolder("Assets/Prefab", "Oleada3");
        if (!AssetDatabase.IsValidFolder(CarpetaMateriales)) AssetDatabase.CreateFolder("Assets", "Materiales");

        // Paleta: metal oscuro con luces rojas y naranjas (destaca sobre el azul del espacio)
        Material metal = Lit("O3_Metal", Hex("#4a4560"), 0.6f);
        Material metalOscuro = Lit("O3_MetalOscuro", Hex("#1f1b2c"), 0.5f);
        Material metalMedio = Lit("O3_MetalMedio", Hex("#2e2a3d"), 0.5f);
        Material metalClaro = Lit("O3_MetalClaro", Hex("#6a6484"), 0.6f);
        Material borde = Lit("O3_Borde", Hex("#3b3352"), 0.4f);
        Material rojo = Unlit("O3_Rojo", Hex("#ff3a45"));
        Material naranja = Unlit("O3_Naranja", Hex("#ff8a3a"));
        Material ambar = Unlit("O3_Ambar", Hex("#ffd08a"));
        Material blanco = Unlit("O3_Blanco", Hex("#ffffff"));
        Material ojoOscuro = Unlit("O3_OjoOscuro", Hex("#2a0e16"));
        Material pupila = Unlit("Pupila", Hex("#140a1f"));
        Material nucleoMat = Unlit("O3_Nucleo", Hex("#ffd27a"));

        GameObject onda = AssetDatabase.LoadAssetAtPath<GameObject>(RutaOnda);
        BalaEnemiga bala = Cargar<BalaEnemiga>(RutaBala);
        PremioVida premio = Cargar<PremioVida>(RutaPremio);

        CazaDron caza = CrearCaza(metal, metalOscuro, rojo, naranja, bala, onda);
        JaulaEspecimen jaula = CrearJaula(borde, metalClaro, blanco, onda);
        JefeRecolector jefe = CrearJefe(metal, metalOscuro, metalMedio, metalClaro, borde, rojo, naranja, ambar, blanco, ojoOscuro, pupila, nucleoMat, bala, onda, premio);
        AssetDatabase.SaveAssets();

        // Referencias que ya tiene la transición 2 → 3
        SerializedObject st = new SerializedObject(transicion2);
        PantallaFinal pantalla = CrearPantallaFinal(partida);

        GameObject viejo = GameObject.Find("GestorOleada3");
        if (viejo != null) Undo.DestroyObjectImmediate(viejo);
        GameObject g = new GameObject("GestorOleada3");
        Undo.RegisterCreatedObjectUndo(g, "Crear GestorOleada3");
        GestorOleada3 gestor = g.AddComponent<GestorOleada3>();
        Asignar(gestor, "prefabCaza", caza);
        Asignar(gestor, "prefabJaula", jaula);
        Asignar(gestor, "prefabJefe", jefe);
        Asignar(gestor, "prefabEscupidor", Cargar<Escupidor>(RutaEscupidor));
        Asignar(gestor, "prefabVigia", Cargar<VigiaLaser>(RutaVigia));
        Asignar(gestor, "prefabMina", Cargar<MinaRisuena>(RutaMina));
        Asignar(gestor, "prefabPremio", premio);
        Asignar(gestor, "prefabOnda", onda);
        foreach (string campo in new[] { "aviso", "grupoRadio", "textoRadio", "destello", "fondoTierra", "capaTierra", "capaNodriza" })
            Asignar(gestor, campo, st.FindProperty(campo).objectReferenceValue);
        Asignar(gestor, "pantallaFinal", pantalla);

        Asignar(partida, "oleada3", gestor);

        EditorSceneManager.MarkSceneDirty(g.scene);
        Selection.activeGameObject = g;
        Debug.Log("SpaceDrift: oleada 3 montada. Guarda la escena; pulsa F5 en Play (o 'Empezar En' = Oleada3).");
    }

    // ===================== CAZA =====================

    private static CazaDron CrearCaza(Material cuerpo, Material alas, Material cabina, Material motor, BalaEnemiga bala, GameObject onda)
    {
        GameObject raiz = Raiz("Enemigo_Caza", 0.6f);
        GameObject v = Hijo(raiz, "Visual");
        Primitiva(PrimitiveType.Sphere, "Cuerpo", v.transform, Vector3.zero, new Vector3(0.7f, 1.1f, 0.5f), cuerpo);
        GameObject ai = Primitiva(PrimitiveType.Cube, "AlaIzq", v.transform, new Vector3(-0.55f, 0.2f, 0.05f), new Vector3(0.9f, 0.22f, 0.15f), alas);
        ai.transform.localRotation = Quaternion.Euler(0f, 0f, -20f);
        GameObject ad = Primitiva(PrimitiveType.Cube, "AlaDer", v.transform, new Vector3(0.55f, 0.2f, 0.05f), new Vector3(0.9f, 0.22f, 0.15f), alas);
        ad.transform.localRotation = Quaternion.Euler(0f, 0f, 20f);
        Primitiva(PrimitiveType.Sphere, "Cabina", v.transform, new Vector3(0f, -0.22f, -0.25f), new Vector3(0.32f, 0.4f, 0.15f), cabina);
        Primitiva(PrimitiveType.Sphere, "MotorIzq", v.transform, new Vector3(-0.28f, 0.5f, 0f), Vector3.one * 0.22f, motor);
        Primitiva(PrimitiveType.Sphere, "MotorDer", v.transform, new Vector3(0.28f, 0.5f, 0f), Vector3.one * 0.22f, motor);
        raiz.AddComponent<DanoContacto>();
        CazaDron c = raiz.AddComponent<CazaDron>();
        Asignar(c, "prefabBala", bala);
        Asignar(c, "prefabOnda", onda);
        Asignar(c, "visual", v.transform);
        Presentar(raiz, "caza", "CAZA DE LA NODRIZA",
            "Llegan en formación. La cabina brilla antes de disparar.\nSi tumbas la formación entera, cae un premio.", 1.3f, 200f);
        return Guardar<CazaDron>(raiz, "Enemigo_Caza");
    }

    // ===================== JAULA =====================

    private static JaulaEspecimen CrearJaula(Material tapa, Material barra, Material interior, GameObject onda)
    {
        GameObject raiz = Raiz("Jaula_Especimen", 0.8f);
        GameObject v = Hijo(raiz, "Visual");
        Primitiva(PrimitiveType.Cylinder, "TapaArriba", v.transform, new Vector3(0f, 0.8f, 0f), new Vector3(1.2f, 0.1f, 1.2f), tapa);
        Primitiva(PrimitiveType.Cylinder, "TapaAbajo", v.transform, new Vector3(0f, -0.8f, 0f), new Vector3(1.2f, 0.1f, 1.2f), tapa);
        for (int i = 0; i < 6; i++)
        {
            float a = i / 6f * Mathf.PI * 2f;
            Primitiva(PrimitiveType.Cylinder, "Barra" + (i + 1), v.transform, new Vector3(Mathf.Cos(a) * 0.55f, 0f, Mathf.Sin(a) * 0.55f), new Vector3(0.07f, 0.75f, 0.07f), barra);
        }
        GameObject dentro = Primitiva(PrimitiveType.Sphere, "Interior", v.transform, Vector3.zero, Vector3.one * 0.85f, interior);
        raiz.AddComponent<DanoContacto>();
        JaulaEspecimen j = raiz.AddComponent<JaulaEspecimen>();
        Asignar(j, "visual", v.transform);
        Asignar(j, "interior", dentro.GetComponent<Renderer>());
        Asignar(j, "prefabOnda", onda);
        Presentar(raiz, "jaula", "JAULA DEL RECOLECTOR",
            "Rómpela antes de que acabe la cuenta atrás:\nsi se abre, suelta al bicho que lleva dentro.", 1.2f, 160f);
        return Guardar<JaulaEspecimen>(raiz, "Jaula_Especimen");
    }

    // ===================== JEFE =====================

    private static JefeRecolector CrearJefe(Material metal, Material metalOscuro, Material metalMedio, Material metalClaro, Material borde,
        Material rojo, Material naranja, Material ambar, Material blanco, Material ojoOscuro, Material pupila, Material nucleoMat,
        BalaEnemiga bala, GameObject onda, PremioVida premio)
    {
        GameObject raiz = new GameObject("Jefe_Recolector");
        Rigidbody rb = raiz.AddComponent<Rigidbody>();
        rb.isKinematic = true; rb.useGravity = false;

        // --- Casco (para las balas: no le hace daño; tocarlo sí te lo hace a ti) ---
        GameObject casco = Hijo(raiz, "Casco");
        BoxCollider colCasco = casco.AddComponent<BoxCollider>();
        colCasco.isTrigger = true; colCasco.center = new Vector3(0f, 1.6f, 0f); colCasco.size = new Vector3(17f, 2.2f, 3f);
        casco.AddComponent<DanoContacto>();
        Primitiva(PrimitiveType.Sphere, "Platillo", casco.transform, new Vector3(0f, 1.6f, 0.5f), new Vector3(17f, 3.2f, 4f), metalOscuro);
        Primitiva(PrimitiveType.Sphere, "Panza", casco.transform, new Vector3(0f, 0.4f, 0.6f), new Vector3(7f, 2.2f, 3f), metalMedio);
        Primitiva(PrimitiveType.Cube, "Franja", casco.transform, new Vector3(0f, 0.55f, -1.8f), new Vector3(15f, 0.16f, 0.2f), borde);
        for (int i = 0; i < 12; i++)
        {
            float x = Mathf.Lerp(-6.6f, 6.6f, i / 11f);
            Primitiva(PrimitiveType.Sphere, "Luz" + (i + 1), casco.transform, new Vector3(x, 0.62f, -1.95f), Vector3.one * 0.22f, i % 3 == 1 ? rojo : ambar);
        }

        // --- Torretas ---
        float[] xs = { -6.4f, -2.6f, 2.6f, 6.4f };
        TorretaRecolector.Tipo[] tipos = { TorretaRecolector.Tipo.Rafaga, TorretaRecolector.Tipo.Misil, TorretaRecolector.Tipo.Laser, TorretaRecolector.Tipo.Abanico };
        TorretaRecolector[] torretas = new TorretaRecolector[4];
        for (int i = 0; i < 4; i++)
        {
            GameObject t = Hijo(raiz, "Torreta_" + tipos[i]);
            t.transform.localPosition = new Vector3(xs[i], -0.1f, -1f);
            SphereCollider c = t.AddComponent<SphereCollider>();
            c.isTrigger = true; c.radius = 0.8f;
            t.AddComponent<DanoContacto>();
            GameObject v = Hijo(t, "Visual");
            Primitiva(PrimitiveType.Sphere, "Base", v.transform, Vector3.zero, new Vector3(1.5f, 1.1f, 1.2f), metal);
            Primitiva(PrimitiveType.Cylinder, "Anillo", v.transform, new Vector3(0f, 0.45f, 0f), new Vector3(1.1f, 0.08f, 1.1f), naranja);
            GameObject canon = Hijo(v, "Canon");
            canon.transform.localPosition = new Vector3(0f, -0.2f, -0.2f);
            Primitiva(PrimitiveType.Cylinder, "Tubo", canon.transform, new Vector3(0f, -0.6f, 0f), new Vector3(0.32f, 0.5f, 0.32f), metalClaro);
            GameObject punta = Hijo(canon, "Punta");
            punta.transform.localPosition = new Vector3(0f, -1.15f, 0f);
            Primitiva(PrimitiveType.Sphere, "Luz", punta.transform, Vector3.zero, Vector3.one * 0.32f, naranja);

            TorretaRecolector tr = t.AddComponent<TorretaRecolector>();
            SerializedObject so = new SerializedObject(tr);
            so.FindProperty("tipo").enumValueIndex = (int)tipos[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            Asignar(tr, "visual", v.transform);
            Asignar(tr, "canon", canon.transform);
            Asignar(tr, "punta", punta.transform);
            torretas[i] = tr;
        }

        // --- Ojo ---
        GameObject ojo = Hijo(raiz, "Ojo");
        ojo.transform.localPosition = new Vector3(0f, -0.6f, -1.4f);
        SphereCollider colOjo = ojo.AddComponent<SphereCollider>();
        colOjo.isTrigger = true; colOjo.radius = 1f;
        ParteJefe parteOjo = ojo.AddComponent<ParteJefe>();
        PonerEnum(parteOjo, "tipo", (int)ParteJefe.Tipo.Ojo);
        Primitiva(PrimitiveType.Sphere, "Cuenca", ojo.transform, new Vector3(0f, 0f, 0.3f), Vector3.one * 2.4f, metalMedio);
        Primitiva(PrimitiveType.Sphere, "Globo", ojo.transform, Vector3.zero, Vector3.one * 1.9f, ojoOscuro);
        Primitiva(PrimitiveType.Sphere, "Iris", ojo.transform, new Vector3(0f, 0f, -0.55f), Vector3.one * 1f, rojo);
        Primitiva(PrimitiveType.Sphere, "Pupila", ojo.transform, new Vector3(0f, 0f, -0.95f), new Vector3(0.3f, 0.6f, 0.2f), pupila);
        GameObject compuerta = Primitiva(PrimitiveType.Sphere, "Compuerta", ojo.transform, new Vector3(0f, 0f, -0.4f), Vector3.one * 2.05f, metal);

        // --- Núcleo (fase 3) ---
        GameObject nucleo = Hijo(raiz, "Nucleo");
        nucleo.transform.localPosition = new Vector3(0f, -0.6f, -1.6f);
        SphereCollider colNucleo = nucleo.AddComponent<SphereCollider>();
        colNucleo.isTrigger = true; colNucleo.radius = 0.8f;
        ParteJefe parteNucleo = nucleo.AddComponent<ParteJefe>();
        PonerEnum(parteNucleo, "tipo", (int)ParteJefe.Tipo.Nucleo);
        nucleo.AddComponent<DanoContacto>();
        Primitiva(PrimitiveType.Sphere, "Esfera", nucleo.transform, Vector3.zero, Vector3.one * 1.5f, nucleoMat);
        Primitiva(PrimitiveType.Sphere, "Corazon", nucleo.transform, new Vector3(0f, 0f, -0.35f), Vector3.one * 0.9f, blanco);

        JefeRecolector j = raiz.AddComponent<JefeRecolector>();
        Asignar(j, "casco", casco.transform);
        SerializedObject sj = new SerializedObject(j);
        SerializedProperty lista = sj.FindProperty("torretas");
        lista.arraySize = 4;
        for (int i = 0; i < 4; i++) lista.GetArrayElementAtIndex(i).objectReferenceValue = torretas[i];
        sj.ApplyModifiedPropertiesWithoutUndo();
        Asignar(j, "ojo", ojo.transform);
        Asignar(j, "compuerta", compuerta.transform);
        Asignar(j, "nucleo", nucleo.transform);
        Asignar(j, "colOjo", colOjo);
        Asignar(j, "colNucleo", colNucleo);
        Asignar(j, "prefabBala", bala);
        Asignar(j, "prefabOnda", onda);
        Asignar(j, "prefabPremio", premio);
        return Guardar<JefeRecolector>(raiz, "Jefe_Recolector");
    }

    // ===================== PANTALLA FINAL =====================

    private static PantallaFinal CrearPantallaFinal(GestorPartida partida)
    {
        GameObject viejo = GameObject.Find("FinalUI");
        if (viejo != null) Undo.DestroyObjectImmediate(viejo);
        TMP_FontAsset fuente = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(RutaFuente);
        Color ambar = new Color(0.95f, 0.76f, 0.19f, 1f);
        Color oscuro = new Color(0.08f, 0.04f, 0.12f, 1f);

        GameObject canvasGO = new GameObject("FinalUI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(canvasGO, "Crear pantalla final");
        Canvas canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 40;
        CanvasScaler scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject pantalla = new GameObject("Pantalla", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
        pantalla.transform.SetParent(canvasGO.transform, false);
        Estirar(pantalla.GetComponent<RectTransform>());
        pantalla.GetComponent<Image>().color = new Color(0.03f, 0.02f, 0.06f, 0.82f);
        CanvasGroup grupo = pantalla.GetComponent<CanvasGroup>();
        grupo.alpha = 0f; grupo.interactable = false; grupo.blocksRaycasts = false;

        GameObject panel = new GameObject("Panel", typeof(RectTransform), typeof(Image), typeof(Outline));
        panel.transform.SetParent(pantalla.transform, false);
        RectTransform rtP = panel.GetComponent<RectTransform>();
        rtP.sizeDelta = new Vector2(980f, 640f);
        panel.GetComponent<Image>().color = new Color(0.08f, 0.04f, 0.12f, 0.96f);
        Outline o = panel.GetComponent<Outline>();
        o.effectColor = ambar; o.effectDistance = new Vector2(4f, -4f);

        TextMeshProUGUI titulo = Texto("Titulo", panel.transform, fuente, 58f, ambar, "¡LA CENTELLA ESTÁ EN CASA!", new Vector2(0f, 240f), new Vector2(920f, 80f), TextAlignmentOptions.Center);
        TextMeshProUGUI datos = Texto("Datos", panel.transform, fuente, 40f, new Color(1f, 0.98f, 0.94f), "...", new Vector2(-150f, 20f), new Vector2(560f, 300f), TextAlignmentOptions.Left);
        Texto("EtiquetaRango", panel.transform, fuente, 30f, ambar, "RANGO", new Vector2(290f, 120f), new Vector2(240f, 40f), TextAlignmentOptions.Center);
        TextMeshProUGUI rango = Texto("Rango", panel.transform, fuente, 190f, ambar, "S", new Vector2(290f, 0f), new Vector2(240f, 220f), TextAlignmentOptions.Center);

        GameObject boton = new GameObject("BotonRepetir", typeof(RectTransform), typeof(Image), typeof(Button));
        boton.transform.SetParent(panel.transform, false);
        RectTransform rtB = boton.GetComponent<RectTransform>();
        rtB.anchoredPosition = new Vector2(0f, -230f);
        rtB.sizeDelta = new Vector2(460f, 96f);
        boton.GetComponent<Image>().color = ambar;
        Texto("Texto", boton.transform, fuente, 40f, oscuro, "VOLVER A JUGAR", Vector2.zero, new Vector2(460f, 96f), TextAlignmentOptions.Center);

        PantallaFinal pf = canvasGO.AddComponent<PantallaFinal>();
        Asignar(pf, "grupo", grupo);
        Asignar(pf, "panel", rtP);
        Asignar(pf, "titulo", titulo);
        Asignar(pf, "datos", datos);
        Asignar(pf, "rango", rango);
        Asignar(pf, "botonRepetir", boton.GetComponent<Button>());
        Asignar(pf, "partida", partida);

        // Para poder pulsar el botón hace falta un EventSystem
        if (Object.FindFirstObjectByType<EventSystem>() == null)
        {
            GameObject es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            Undo.RegisterCreatedObjectUndo(es, "Crear EventSystem");
        }
        return pf;
    }

    private static void Estirar(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    private static TextMeshProUGUI Texto(string nombre, Transform padre, TMP_FontAsset fuente, float tamanyo, Color color,
        string contenido, Vector2 posicion, Vector2 tam, TextAlignmentOptions alineacion)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(padre, false);
        RectTransform rt = go.GetComponent<RectTransform>();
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

    // ===================== UTILIDADES =====================

    private static T Cargar<T>(string ruta) where T : Component
    {
        GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
        if (go == null) { Debug.LogWarning("SpaceDrift: no encuentro " + ruta); return null; }
        return go.GetComponent<T>();
    }

    private static void Presentar(GameObject raiz, string id, string titulo, string texto, float retraso, float radio)
    {
        Presentable p = raiz.AddComponent<Presentable>();
        SerializedObject so = new SerializedObject(p);
        so.FindProperty("id").stringValue = id;
        so.FindProperty("titulo").stringValue = titulo;
        so.FindProperty("texto").stringValue = texto;
        so.FindProperty("retraso").floatValue = retraso;
        so.FindProperty("radioFoco").floatValue = radio;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static GameObject Raiz(string nombre, float radio)
    {
        GameObject r = new GameObject(nombre);
        Rigidbody rb = r.AddComponent<Rigidbody>();
        rb.isKinematic = true; rb.useGravity = false;
        SphereCollider c = r.AddComponent<SphereCollider>();
        c.isTrigger = true; c.radius = radio;
        return r;
    }

    private static GameObject Hijo(GameObject padre, string nombre)
    {
        GameObject h = new GameObject(nombre);
        h.transform.SetParent(padre.transform, false);
        return h;
    }

    private static GameObject Primitiva(PrimitiveType tipo, string nombre, Transform padre, Vector3 pos, Vector3 escala, Material mat)
    {
        GameObject g = GameObject.CreatePrimitive(tipo);
        g.name = nombre;
        Object.DestroyImmediate(g.GetComponent<Collider>());
        g.GetComponent<MeshRenderer>().sharedMaterial = mat;
        g.transform.SetParent(padre, false);
        g.transform.localPosition = pos;
        g.transform.localScale = escala;
        return g;
    }

    private static T Guardar<T>(GameObject raiz, string nombre) where T : Component
    {
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(raiz, Carpeta + "/" + nombre + ".prefab");
        Object.DestroyImmediate(raiz);
        return prefab.GetComponent<T>();
    }

    private static void Asignar(Object obj, string campo, Object valor)
    {
        SerializedObject so = new SerializedObject(obj);
        SerializedProperty p = so.FindProperty(campo);
        if (p == null) { Debug.LogError("SpaceDrift: no existe '" + campo + "' en " + obj.GetType().Name); return; }
        p.objectReferenceValue = valor;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void PonerEnum(Object obj, string campo, int valor)
    {
        SerializedObject so = new SerializedObject(obj);
        so.FindProperty(campo).enumValueIndex = valor;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static Color Hex(string hex) { ColorUtility.TryParseHtmlString(hex, out Color c); return c; }

    private static Material Lit(string nombre, Color color, float suavidad)
    {
        string ruta = CarpetaMateriales + "/" + nombre + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m != null) return m;
        Shader s = Shader.Find("Universal Render Pipeline/Lit");
        if (s == null) s = Shader.Find("Standard");
        m = new Material(s);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
        if (m.HasProperty("_Color")) m.SetColor("_Color", color);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", suavidad);
        AssetDatabase.CreateAsset(m, ruta);
        return m;
    }

    private static Material Unlit(string nombre, Color color)
    {
        string ruta = CarpetaMateriales + "/" + nombre + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m != null) return m;
        Shader s = Shader.Find("Universal Render Pipeline/Unlit");
        if (s == null) s = Shader.Find("Unlit/Color");
        m = new Material(s);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
        if (m.HasProperty("_Color")) m.SetColor("_Color", color);
        AssetDatabase.CreateAsset(m, ruta);
        return m;
    }
}

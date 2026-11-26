using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Menú SpaceDrift → Montar oleada 2 (planeta tóxico)
// Crea los enemigos y el JEFE de la oleada 2 (formas provisionales: luego se sustituyen por los modelos de Blender),
// la barra de radiación y la del jefe en el HUD, la radiación en la nave y el GestorOleada2 conectado al GestorPartida.
public static class CreadorOleada2
{
    private const string Carpeta = "Assets/Prefab/Oleada2";
    private const string CarpetaMateriales = "Assets/Materiales";
    private const string RutaOnda = "Assets/Prefab/Efectos/Onda_Explosion.prefab";
    private const string RutaFuente = "Assets/Fonts/LilitaOne-Regular SDF.asset";

    [MenuItem("SpaceDrift/Montar oleada 2 (planeta tóxico + jefe)")]
    public static void Montar()
    {
        GestorPartida partida = Object.FindFirstObjectByType<GestorPartida>();
        VidaNave nave = Object.FindFirstObjectByType<VidaNave>();
        if (partida == null || nave == null)
        {
            EditorUtility.DisplayDialog("Oleada 2", "Falta el GestorPartida o la nave. Usa antes 'Montar transición'.", "Vale");
            return;
        }
        if (!AssetDatabase.IsValidFolder(Carpeta)) AssetDatabase.CreateFolder("Assets/Prefab", "Oleada2");
        if (!AssetDatabase.IsValidFolder(CarpetaMateriales)) AssetDatabase.CreateFolder("Assets", "Materiales");

        // Colores que destacan sobre el fondo verde: morado, rosa y gris-lila (jefe)
        Material morado = Lit("O2_Burbuja", Hex("#9b4fd1"), 0.7f);
        Material brilloMorado = Unlit("O2_BrilloBurbuja", Hex("#e6c8ff"));
        Material rosa = Lit("O2_Medusa", Hex("#ff6fae"), 0.6f);
        Material rosaOscuro = Lit("O2_MedusaTentaculos", Hex("#c9447f"), 0.4f);
        Material ojo = Unlit("Ojo", Hex("#fffaf0"));
        Material pupila = Unlit("Pupila", Hex("#140a1f"));
        Material amarillo = Unlit("O2_OjoAmarillo", Hex("#f2c230"));
        GameObject onda = AssetDatabase.LoadAssetAtPath<GameObject>(RutaOnda);

        Material huesoJefe = Lit("O2_JefeCraneo", Hex("#b3a9c4"), 0.3f);
        Material mandibula = Lit("O2_JefeMandibula", Hex("#9a90ad"), 0.3f);
        Material cuerpoJefe = Lit("O2_JefeCuerpo", Hex("#5e4f78"), 0.4f);
        Material brazoJefe = Lit("O2_JefeBrazos", Hex("#6e5a8a"), 0.4f);
        Material cuernos = Lit("O2_JefeCuernos", Hex("#e0d6b0"), 0.5f);
        Material bocaOscura = Unlit("O2_JefeBoca", Hex("#2a1020"));
        Material nucleoMat = Unlit("O2_JefeNucleo", Hex("#f2e04a"));

        BurbujaMutante burbuja = CrearBurbuja(morado, brilloMorado, pupila);
        MedusaRadiactiva medusa = CrearMedusa(rosa, rosaOscuro, ojo, pupila);
        JefeRadon jefe = CrearJefe(huesoJefe, mandibula, cuerpoJefe, brazoJefe, cuernos, pupila, amarillo, bocaOscura, nucleoMat, ojo, onda);
        AssetDatabase.SaveAssets();

        // Radiación en la nave
        if (nave.GetComponent<RadiacionNave>() == null) Undo.AddComponent<RadiacionNave>(nave.gameObject);

        // Barra de radiación en el HUD
        CrearBarra(nave.GetComponent<RadiacionNave>());

        // Gestor de la oleada 2
        AvisoFase aviso = Object.FindFirstObjectByType<AvisoFase>();
        GameObject viejo = GameObject.Find("GestorOleada2");
        if (viejo != null) Undo.DestroyObjectImmediate(viejo);
        GameObject g = new GameObject("GestorOleada2");
        Undo.RegisterCreatedObjectUndo(g, "Crear GestorOleada2");
        GestorOleada2 gestor = g.AddComponent<GestorOleada2>();
        Asignar(gestor, "prefabBurbuja", burbuja);
        Asignar(gestor, "prefabMedusa", medusa);
        Asignar(gestor, "prefabJefe", jefe);
        Asignar(gestor, "aviso", aviso);

        CrearBarraJefe();

        Asignar(partida, "oleada2", gestor);

        EditorSceneManager.MarkSceneDirty(g.scene);
        Selection.activeGameObject = g;
        Debug.Log("SpaceDrift: oleada 2 montada. Guarda la escena; en GestorPartida pon 'Empezar En' = Oleada2 (o pulsa F3 en Play).");
    }

    // ===================== ENEMIGOS =====================

    private static BurbujaMutante CrearBurbuja(Material cuerpo, Material brillo, Material pupila)
    {
        GameObject raiz = Raiz("Enemigo_Burbuja", 0.5f);
        GameObject v = Hijo(raiz, "Visual");
        Primitiva(PrimitiveType.Sphere, "Cuerpo", v.transform, Vector3.zero, Vector3.one, cuerpo);
        Primitiva(PrimitiveType.Sphere, "Brillo", v.transform, new Vector3(-0.2f, 0.25f, -0.38f), new Vector3(0.22f, 0.16f, 0.1f), brillo);
        foreach (Vector3 p in new[] { new Vector3(-0.18f, 0.02f, -0.45f), new Vector3(0.05f, 0.12f, -0.47f), new Vector3(0.22f, -0.05f, -0.44f) })
            Primitiva(PrimitiveType.Sphere, "Ojo", v.transform, p, new Vector3(0.09f, 0.12f, 0.05f), pupila);
        raiz.AddComponent<DanoContacto>();
        BurbujaMutante b = raiz.AddComponent<BurbujaMutante>();
        Asignar(b, "visual", v.transform);
        Presentar(raiz, "burbuja", "BURBUJA MUTANTE", "Se parte en dos al reventar.\nLas pequeñas dejan baba tóxica: ¡no las revientes encima!", 1.0f, 150f);
        return Guardar<BurbujaMutante>(raiz, "Enemigo_Burbuja");
    }

    private static MedusaRadiactiva CrearMedusa(Material cuerpo, Material tentaculos, Material ojo, Material pupila)
    {
        GameObject raiz = Raiz("Enemigo_Medusa", 0.6f);
        GameObject v = Hijo(raiz, "Visual");
        Primitiva(PrimitiveType.Sphere, "Campana", v.transform, new Vector3(0f, 0.15f, 0f), new Vector3(1.3f, 0.9f, 1f), cuerpo);
        Primitiva(PrimitiveType.Sphere, "Ojo", v.transform, new Vector3(0f, 0.15f, -0.42f), Vector3.one * 0.55f, ojo);
        Primitiva(PrimitiveType.Sphere, "Pupila", v.transform, new Vector3(0f, 0.15f, -0.68f), new Vector3(0.14f, 0.32f, 0.06f), pupila);
        for (int i = 0; i < 4; i++)
        {
            float x = -0.42f + i * 0.28f;
            GameObject t = Primitiva(PrimitiveType.Capsule, "Tentaculo" + (i + 1), v.transform, new Vector3(x, -0.55f, 0f), new Vector3(0.12f, 0.4f, 0.12f), tentaculos);
            t.transform.localRotation = Quaternion.Euler(0f, 0f, (i - 1.5f) * 8f);
        }
        raiz.AddComponent<DanoContacto>();
        RastroCorrosivo rastro = raiz.AddComponent<RastroCorrosivo>();
        Valor(rastro, "activo", false);
        Valor(rastro, "distanciaEntreManchas", 0.7f);
        Valor(rastro, "radio", 0.5f);
        MedusaRadiactiva m = raiz.AddComponent<MedusaRadiactiva>();
        Asignar(m, "visual", v.transform);
        Asignar(m, "rastro", rastro);
        Presentar(raiz, "medusa", "MEDUSA RADIACTIVA", "Cuando brille, se lanzará hacia ti\ny dejará un rastro de baba tóxica.", 1.4f, 150f);
        return Guardar<MedusaRadiactiva>(raiz, "Enemigo_Medusa");
    }

    private static JefeRadon CrearJefe(Material craneo, Material mandibula, Material cuerpo, Material brazos, Material cuernos,
        Material pupila, Material iris, Material bocaMat, Material nucleoMat, Material dientes, GameObject onda)
    {
        GameObject raiz = new GameObject("Jefe_Radon");
        Rigidbody rb = raiz.AddComponent<Rigidbody>();
        rb.isKinematic = true; rb.useGravity = false;
        SphereCollider colCabeza = raiz.AddComponent<SphereCollider>();
        colCabeza.isTrigger = true; colCabeza.center = new Vector3(0f, 0.6f, 0f); colCabeza.radius = 1.8f;
        SphereCollider colCuerpo = raiz.AddComponent<SphereCollider>();
        colCuerpo.isTrigger = true; colCuerpo.center = new Vector3(0f, -2.4f, 0f); colCuerpo.radius = 2.6f;
        raiz.AddComponent<DanoContacto>();

        GameObject v = Hijo(raiz, "Visual");
        Primitiva(PrimitiveType.Sphere, "Cuerpo", v.transform, new Vector3(0f, -2.4f, 0.6f), new Vector3(7f, 4.2f, 3f), cuerpo);
        GameObject bi = Primitiva(PrimitiveType.Capsule, "BrazoIzq", v.transform, new Vector3(-3.4f, -1f, 0.2f), new Vector3(0.9f, 2.2f, 0.9f), brazos);
        bi.transform.localRotation = Quaternion.Euler(0f, 0f, 30f);
        GameObject bd = Primitiva(PrimitiveType.Capsule, "BrazoDer", v.transform, new Vector3(3.4f, -1f, 0.2f), new Vector3(0.9f, 2.2f, 0.9f), brazos);
        bd.transform.localRotation = Quaternion.Euler(0f, 0f, -30f);

        GameObject cab = Hijo(v, "Cabeza");
        cab.transform.localPosition = new Vector3(0f, 0.6f, 0f);
        Primitiva(PrimitiveType.Sphere, "Craneo", cab.transform, Vector3.zero, new Vector3(3.6f, 3.3f, 3f), craneo);
        Primitiva(PrimitiveType.Sphere, "Mandibula", cab.transform, new Vector3(0f, -1.3f, -0.2f), new Vector3(2.6f, 1.4f, 2.4f), mandibula);
        GameObject ci = Primitiva(PrimitiveType.Capsule, "CuernoIzq", cab.transform, new Vector3(-1.5f, 1.7f, 0f), new Vector3(0.5f, 0.75f, 0.5f), cuernos);
        ci.transform.localRotation = Quaternion.Euler(0f, 0f, 35f);
        GameObject cd = Primitiva(PrimitiveType.Capsule, "CuernoDer", cab.transform, new Vector3(1.5f, 1.7f, 0f), new Vector3(0.5f, 0.75f, 0.5f), cuernos);
        cd.transform.localRotation = Quaternion.Euler(0f, 0f, -35f);

        GameObject oi = Primitiva(PrimitiveType.Sphere, "OjoIzq", cab.transform, new Vector3(-0.75f, 0.35f, -1.3f), Vector3.one * 0.8f, pupila);
        Primitiva(PrimitiveType.Sphere, "Iris", oi.transform, new Vector3(0f, 0f, -0.35f), Vector3.one * 0.5f, iris);
        GameObject od = Primitiva(PrimitiveType.Sphere, "OjoDer", cab.transform, new Vector3(0.75f, 0.35f, -1.3f), Vector3.one * 0.8f, pupila);
        Primitiva(PrimitiveType.Sphere, "Iris", od.transform, new Vector3(0f, 0f, -0.35f), Vector3.one * 0.5f, iris);

        GameObject boca = Primitiva(PrimitiveType.Sphere, "Boca", cab.transform, new Vector3(0f, -0.8f, -1.35f), new Vector3(1.5f, 0.35f, 0.4f), bocaMat);
        for (int i = 0; i < 5; i++)
            Primitiva(PrimitiveType.Cube, "Diente" + (i + 1), cab.transform, new Vector3(-0.56f + i * 0.28f, -0.68f, -1.5f), new Vector3(0.14f, 0.16f, 0.08f), dientes);
        GameObject nucleo = Primitiva(PrimitiveType.Sphere, "Nucleo", cab.transform, new Vector3(0f, -0.8f, -1.45f), Vector3.one * 0.7f, nucleoMat);

        GameObject mano = Hijo(raiz, "Mano");
        BoxCollider colMano = mano.AddComponent<BoxCollider>();
        colMano.isTrigger = true; colMano.size = new Vector3(1f, 1f, 1f);
        mano.AddComponent<DanoContacto>();
        mano.AddComponent<IgnorarBalas>();
        Primitiva(PrimitiveType.Sphere, "Palma", mano.transform, Vector3.zero, Vector3.one, brazos);
        for (int i = 0; i < 4; i++)
            Primitiva(PrimitiveType.Capsule, "Dedo" + (i + 1), mano.transform, new Vector3(-0.36f + i * 0.24f, -0.55f, 0f), new Vector3(0.18f, 0.25f, 0.18f), brazos);

        JefeRadon j = raiz.AddComponent<JefeRadon>();
        Asignar(j, "visual", v.transform);
        Asignar(j, "cabeza", cab.transform);
        Asignar(j, "ojoIzq", oi.transform);
        Asignar(j, "ojoDer", od.transform);
        Asignar(j, "boca", boca.transform);
        Asignar(j, "nucleo", nucleo);
        Asignar(j, "mano", mano.transform);
        Asignar(j, "prefabOnda", onda);
        return Guardar<JefeRadon>(raiz, "Jefe_Radon");
    }

    // ===================== BARRA DEL JEFE =====================

    private static void CrearBarraJefe()
    {
        GameObject hud = GameObject.Find("HUD");
        if (hud == null) return;
        Transform vieja = hud.transform.Find("BarraJefe");
        if (vieja != null) Undo.DestroyObjectImmediate(vieja.gameObject);
        TMP_FontAsset fuente = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(RutaFuente);
        Color amarillo = new Color(0.95f, 0.76f, 0.19f, 1f);

        GameObject raiz = new GameObject("BarraJefe", typeof(RectTransform), typeof(CanvasGroup));
        Undo.RegisterCreatedObjectUndo(raiz, "Crear barra del jefe");
        raiz.transform.SetParent(hud.transform, false);
        RectTransform rt = raiz.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -24f);
        rt.sizeDelta = new Vector2(900f, 80f);
        CanvasGroup grupo = raiz.GetComponent<CanvasGroup>();
        grupo.alpha = 0f; grupo.blocksRaycasts = false;

        GameObject etq = new GameObject("Nombre", typeof(RectTransform), typeof(TextMeshProUGUI));
        etq.transform.SetParent(raiz.transform, false);
        RectTransform rtE = etq.GetComponent<RectTransform>();
        rtE.anchorMin = rtE.anchorMax = rtE.pivot = new Vector2(0.5f, 1f);
        rtE.sizeDelta = new Vector2(900f, 40f);
        TextMeshProUGUI nombre = etq.GetComponent<TextMeshProUGUI>();
        if (fuente != null) nombre.font = fuente;
        nombre.text = "RADÓN, EL MUTANTE";
        nombre.fontSize = 34f;
        nombre.color = amarillo;
        nombre.alignment = TextAlignmentOptions.Center;
        nombre.outlineWidth = 0.22f;
        nombre.outlineColor = new Color32(20, 10, 31, 255);
        nombre.raycastTarget = false;

        GameObject caja = new GameObject("Caja", typeof(RectTransform), typeof(Image), typeof(Outline));
        caja.transform.SetParent(raiz.transform, false);
        RectTransform rtC = caja.GetComponent<RectTransform>();
        rtC.anchorMin = rtC.anchorMax = rtC.pivot = new Vector2(0.5f, 1f);
        rtC.anchoredPosition = new Vector2(0f, -44f);
        rtC.sizeDelta = new Vector2(900f, 30f);
        Image fondo = caja.GetComponent<Image>();
        fondo.color = new Color(0.08f, 0.04f, 0.12f, 0.88f);
        fondo.raycastTarget = false;
        Outline borde = caja.GetComponent<Outline>();
        borde.effectColor = new Color(0.08f, 0.04f, 0.12f, 1f);
        borde.effectDistance = new Vector2(3f, -3f);

        GameObject rel = new GameObject("Relleno", typeof(RectTransform), typeof(Image));
        rel.transform.SetParent(caja.transform, false);
        RectTransform rtR = rel.GetComponent<RectTransform>();
        rtR.anchorMin = Vector2.zero; rtR.anchorMax = Vector2.one;
        rtR.pivot = new Vector2(0f, 0.5f);
        rtR.offsetMin = new Vector2(4f, 4f); rtR.offsetMax = new Vector2(-4f, -4f);
        Image imgR = rel.GetComponent<Image>();
        imgR.color = amarillo;
        imgR.raycastTarget = false;

        // Marcas de cambio de fase (66 % y 33 %)
        foreach (float f in new[] { 1f / 3f, 2f / 3f })
        {
            GameObject marca = new GameObject("MarcaFase", typeof(RectTransform), typeof(Image));
            marca.transform.SetParent(caja.transform, false);
            RectTransform rtM = marca.GetComponent<RectTransform>();
            rtM.anchorMin = new Vector2(f, 0f); rtM.anchorMax = new Vector2(f, 1f);
            rtM.sizeDelta = new Vector2(4f, 0f);
            Image im = marca.GetComponent<Image>();
            im.color = new Color(0.08f, 0.04f, 0.12f, 1f);
            im.raycastTarget = false;
        }

        BarraJefe barra = raiz.AddComponent<BarraJefe>();
        Asignar(barra, "grupo", grupo);
        Asignar(barra, "relleno", rtR);
        Asignar(barra, "imagenRelleno", imgR);
        Asignar(barra, "caja", rtC);
        Asignar(barra, "nombre", nombre);
        EditorSceneManager.MarkSceneDirty(hud.scene);
    }

    // ===================== BARRA DE RADIACIÓN =====================

    private static void CrearBarra(RadiacionNave radiacion)
    {
        GameObject hud = GameObject.Find("HUD");
        if (hud == null) { Debug.LogWarning("SpaceDrift: no hay Canvas 'HUD' para la barra de radiación."); return; }
        Transform vieja = hud.transform.Find("BarraRadiacion");
        if (vieja != null) Undo.DestroyObjectImmediate(vieja.gameObject);
        TMP_FontAsset fuente = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(RutaFuente);
        Color amarillo = new Color(0.93f, 0.88f, 0.18f, 1f);

        GameObject raiz = new GameObject("BarraRadiacion", typeof(RectTransform), typeof(CanvasGroup));
        Undo.RegisterCreatedObjectUndo(raiz, "Crear barra de radiación");
        raiz.transform.SetParent(hud.transform, false);
        RectTransform rt = raiz.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(40f, -122f);
        rt.sizeDelta = new Vector2(340f, 56f);
        CanvasGroup grupo = raiz.GetComponent<CanvasGroup>();
        grupo.alpha = 0f; grupo.blocksRaycasts = false;

        GameObject etq = new GameObject("Etiqueta", typeof(RectTransform), typeof(TextMeshProUGUI));
        etq.transform.SetParent(raiz.transform, false);
        RectTransform rtE = etq.GetComponent<RectTransform>();
        rtE.anchorMin = rtE.anchorMax = rtE.pivot = new Vector2(0f, 1f);
        rtE.sizeDelta = new Vector2(340f, 26f);
        TextMeshProUGUI texto = etq.GetComponent<TextMeshProUGUI>();
        if (fuente != null) texto.font = fuente;
        texto.text = "RADIACIÓN";
        texto.fontSize = 22f;
        texto.color = amarillo;
        texto.outlineWidth = 0.2f;
        texto.outlineColor = new Color32(20, 10, 31, 255);
        texto.raycastTarget = false;

        GameObject caja = new GameObject("Caja", typeof(RectTransform), typeof(Image), typeof(Outline));
        caja.transform.SetParent(raiz.transform, false);
        RectTransform rtC = caja.GetComponent<RectTransform>();
        rtC.anchorMin = rtC.anchorMax = rtC.pivot = new Vector2(0f, 1f);
        rtC.anchoredPosition = new Vector2(0f, -28f);
        rtC.sizeDelta = new Vector2(340f, 24f);
        Image fondo = caja.GetComponent<Image>();
        fondo.color = new Color(0.08f, 0.04f, 0.12f, 0.85f);
        fondo.raycastTarget = false;
        Outline borde = caja.GetComponent<Outline>();
        borde.effectColor = amarillo;
        borde.effectDistance = new Vector2(2f, -2f);

        GameObject rel = new GameObject("Relleno", typeof(RectTransform), typeof(Image));
        rel.transform.SetParent(caja.transform, false);
        RectTransform rtR = rel.GetComponent<RectTransform>();
        rtR.anchorMin = Vector2.zero; rtR.anchorMax = Vector2.one;
        rtR.pivot = new Vector2(0f, 0.5f);
        rtR.offsetMin = new Vector2(3f, 3f); rtR.offsetMax = new Vector2(-3f, -3f);
        rtR.localScale = new Vector3(0f, 1f, 1f);
        Image imgR = rel.GetComponent<Image>();
        imgR.color = amarillo;
        imgR.raycastTarget = false;

        BarraRadiacion barra = raiz.AddComponent<BarraRadiacion>();
        Asignar(barra, "radiacion", radiacion);
        Asignar(barra, "grupo", grupo);
        Asignar(barra, "relleno", rtR);
        Asignar(barra, "imagenRelleno", imgR);
        Asignar(barra, "caja", rtC);
        Asignar(barra, "etiqueta", texto);
        EditorSceneManager.MarkSceneDirty(hud.scene);
    }

    // ===================== UTILIDADES =====================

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

    private static void Valor(Object obj, string campo, object valor)
    {
        SerializedObject so = new SerializedObject(obj);
        SerializedProperty p = so.FindProperty(campo);
        if (p == null) { Debug.LogError("SpaceDrift: no existe '" + campo + "' en " + obj.GetType().Name); return; }
        if (valor is bool b) p.boolValue = b;
        else if (valor is float f) p.floatValue = f;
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

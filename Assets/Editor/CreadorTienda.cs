using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// Menú SpaceDrift → Montar tienda, chatarra y habilidades
// Crea: la habilidad en la nave (tecla E), el soltador de chatarra, el HUD de habilidad y chatarra,
// y la tienda de Trapo, el chatarrero (entre oleadas), conectada al GestorPartida.
public static class CreadorTienda
{
    private const string Carpeta = "Assets/Imagenes/UI/Tienda";
    private const string RutaFuente = "Assets/Fonts/LilitaOne-Regular SDF.asset";
    private const string RutaCorazon = "Assets/Imagenes/UI/IconoVida.png";

    private static readonly Color Ambar = new Color(0.95f, 0.76f, 0.19f, 1f);
    private static readonly Color Oscuro = new Color(0.08f, 0.04f, 0.12f, 1f);
    private static readonly Color Crema = new Color(1f, 0.98f, 0.94f, 1f);

    [MenuItem("SpaceDrift/Montar tienda, chatarra y habilidades")]
    public static void Montar()
    {
        GestorPartida partida = Object.FindFirstObjectByType<GestorPartida>();
        VidaNave nave = Object.FindFirstObjectByType<VidaNave>();
        if (partida == null || nave == null)
        {
            EditorUtility.DisplayDialog("Tienda", "Falta el GestorPartida o la nave en la escena.", "Vale");
            return;
        }
        TMP_FontAsset fuente = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(RutaFuente);

        Sprite mercader = CargarSprite("Mercader.png");
        Sprite inmunidad = CargarSprite("Icono_Inmunidad.png");
        Sprite furia = CargarSprite("Icono_Furia.png");
        Sprite lenta = CargarSprite("Icono_CamaraLenta.png");
        Sprite mejora = CargarSprite("Icono_Mejora.png");
        Sprite chatarra = CargarSprite("Icono_Chatarra.png");
        Sprite corazon = AssetDatabase.LoadAssetAtPath<Sprite>(RutaCorazon);

        // 1. Habilidad en la nave
        if (nave.GetComponent<HabilidadNave>() == null) Undo.AddComponent<HabilidadNave>(nave.gameObject);

        // 2. Soltador de chatarra
        GameObject viejoB = GameObject.Find("GestorBotin");
        if (viejoB != null) Undo.DestroyObjectImmediate(viejoB);
        GameObject botin = new GameObject("GestorBotin");
        Undo.RegisterCreatedObjectUndo(botin, "Crear GestorBotin");
        Asignar(botin.AddComponent<GestorBotin>(), "spriteChatarra", chatarra);

        // 3. HUD
        CrearHUD(fuente, chatarra, new[] { inmunidad, furia, lenta });

        // 4. Tienda
        TiendaMercader tienda = CrearTienda(fuente, mercader, chatarra, new[] { inmunidad, furia, lenta, corazon, mejora });
        Asignar(partida, "tienda", tienda);

        // 5. Texto de ayuda con los atajos nuevos
        GameObject ui = GameObject.Find("TransicionUI");
        Transform ayuda = ui != null ? ui.transform.Find("AyudaDesarrollo") : null;
        if (ayuda != null)
        {
            TextMeshProUGUI t = ayuda.GetComponent<TextMeshProUGUI>();
            Undo.RecordObject(t, "Actualizar ayuda");
            t.text = "F1 oleada 1 · F2 transición · F3 oleada 2 · F4 transición 2 · F5 oleada 3\nF6 +100 chatarra · F7 tienda";
            RectTransform rt = ayuda.GetComponent<RectTransform>();
            Undo.RecordObject(rt, "Actualizar ayuda");
            rt.sizeDelta = new Vector2(900f, 70f);
        }

        if (Object.FindFirstObjectByType<EventSystem>() == null)
        {
            GameObject es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            Undo.RegisterCreatedObjectUndo(es, "Crear EventSystem");
        }

        EditorSceneManager.MarkSceneDirty(partida.gameObject.scene);
        Selection.activeGameObject = tienda.gameObject;
        Debug.Log("SpaceDrift: tienda montada. Guarda la escena. En Play: F6 da chatarra y F7 abre la tienda.");
    }

    // ===================== HUD =====================

    private static void CrearHUD(TMP_FontAsset fuente, Sprite chatarra, Sprite[] iconos)
    {
        GameObject viejo = GameObject.Find("HabilidadUI");
        if (viejo != null) Undo.DestroyObjectImmediate(viejo);
        GameObject canvasGO = CrearCanvas("HabilidadUI", 20);

        // Tinte de pantalla (detrás de todo lo demás)
        GameObject tinte = Ui("Tinte", canvasGO.transform, typeof(Image));
        Estirar(tinte.GetComponent<RectTransform>());
        Image imgTinte = tinte.GetComponent<Image>();
        imgTinte.color = new Color(0f, 0f, 0f, 0f);
        imgTinte.raycastTarget = false;

        // Chatarra (arriba a la izquierda, bajo las vidas y la radiación)
        GameObject ch = Ui("Chatarra", canvasGO.transform);
        RectTransform rtCh = Colocar(ch, new Vector2(0f, 1f), new Vector2(40f, -196f), new Vector2(260f, 56f));
        GameObject iconoCh = Imagen("Icono", ch.transform, chatarra, Color.white, new Vector2(28f, -28f), new Vector2(52f, 52f), new Vector2(0f, 1f));
        TextMeshProUGUI txtCh = Texto("Cantidad", ch.transform, fuente, 40f, Ambar, "0", new Vector2(68f, -28f), new Vector2(190f, 56f), TextAlignmentOptions.Left, new Vector2(0f, 1f));

        // Habilidad (abajo a la izquierda)
        GameObject hab = Ui("Habilidad", canvasGO.transform, typeof(CanvasGroup));
        Colocar(hab, new Vector2(0f, 0f), new Vector2(40f, 40f), new Vector2(460f, 120f));
        CanvasGroup grupo = hab.GetComponent<CanvasGroup>();
        grupo.alpha = 0f; grupo.blocksRaycasts = false;
        GameObject fondo = Imagen("Fondo", hab.transform, null, new Color(0.08f, 0.04f, 0.12f, 0.8f), new Vector2(230f, 60f), new Vector2(460f, 120f), Vector2.zero);
        fondo.AddComponent<Outline>().effectColor = Oscuro;
        GameObject icono = Imagen("Icono", hab.transform, iconos[0], Color.white, new Vector2(60f, 60f), new Vector2(96f, 96f), Vector2.zero);
        TextMeshProUGUI nombre = Texto("Nombre", hab.transform, fuente, 28f, Crema, "HABILIDAD", new Vector2(124f, 92f), new Vector2(320f, 36f), TextAlignmentOptions.Left, Vector2.zero);
        GameObject caja = Imagen("Barra", hab.transform, null, Oscuro, new Vector2(124f + 150f, 58f), new Vector2(300f, 24f), Vector2.zero);
        GameObject rel = Ui("Relleno", caja.transform, typeof(Image));
        RectTransform rtR = rel.GetComponent<RectTransform>();
        rtR.anchorMin = Vector2.zero; rtR.anchorMax = Vector2.one; rtR.pivot = new Vector2(0f, 0.5f);
        rtR.offsetMin = new Vector2(3f, 3f); rtR.offsetMax = new Vector2(-3f, -3f);
        Image imgR = rel.GetComponent<Image>();
        imgR.color = Ambar; imgR.raycastTarget = false;
        TextMeshProUGUI estado = Texto("Estado", hab.transform, fuente, 22f, Ambar, "Cargando...", new Vector2(124f, 26f), new Vector2(320f, 30f), TextAlignmentOptions.Left, Vector2.zero);
        GameObject tecla = Imagen("Tecla", hab.transform, null, Ambar, new Vector2(98f, 22f), new Vector2(44f, 44f), Vector2.zero);
        tecla.AddComponent<Outline>().effectColor = Oscuro;
        Texto("E", tecla.transform, fuente, 30f, Oscuro, "E", new Vector2(22f, 22f), new Vector2(44f, 44f), TextAlignmentOptions.Center, Vector2.zero);

        HUDHabilidad hud = canvasGO.AddComponent<HUDHabilidad>();
        Asignar(hud, "grupoHabilidad", grupo);
        Asignar(hud, "icono", icono.GetComponent<Image>());
        Asignar(hud, "nombre", nombre);
        Asignar(hud, "relleno", rtR);
        Asignar(hud, "imagenRelleno", imgR);
        Asignar(hud, "estado", estado);
        Asignar(hud, "tecla", tecla.GetComponent<RectTransform>());
        Asignar(hud, "textoChatarra", txtCh);
        Asignar(hud, "iconoChatarra", iconoCh.GetComponent<RectTransform>());
        Asignar(hud, "tinte", imgTinte);
        SerializedObject so = new SerializedObject(hud);
        SerializedProperty lista = so.FindProperty("iconos");
        lista.arraySize = iconos.Length;
        for (int i = 0; i < iconos.Length; i++) lista.GetArrayElementAtIndex(i).objectReferenceValue = iconos[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ===================== TIENDA =====================

    private static TiendaMercader CrearTienda(TMP_FontAsset fuente, Sprite mercader, Sprite chatarra, Sprite[] iconos)
    {
        GameObject viejo = GameObject.Find("TiendaUI");
        if (viejo != null) Undo.DestroyObjectImmediate(viejo);
        GameObject canvasGO = CrearCanvas("TiendaUI", 35);

        GameObject pantalla = Ui("Pantalla", canvasGO.transform, typeof(CanvasGroup), typeof(Image));
        Estirar(pantalla.GetComponent<RectTransform>());
        pantalla.GetComponent<Image>().color = new Color(0.04f, 0.02f, 0.07f, 0.9f);
        CanvasGroup grupo = pantalla.GetComponent<CanvasGroup>();
        grupo.alpha = 0f; grupo.interactable = false; grupo.blocksRaycasts = false;

        // Mercader (izquierda) con su bocadillo
        MercaderAnimado animado = CrearMercader(pantalla.transform, mercader);
        GameObject retrato = animado.gameObject;
        Texto("Nombre", pantalla.transform, fuente, 34f, Ambar, "TRAPO, EL CHATARRERO", new Vector2(-560f, -410f), new Vector2(600f, 50f), TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f));
        GameObject bocadillo = Imagen("Bocadillo", pantalla.transform, null, Crema, new Vector2(-560f, 340f), new Vector2(640f, 170f), new Vector2(0.5f, 0.5f));
        bocadillo.AddComponent<Outline>().effectColor = Oscuro;
        TextMeshProUGUI textoBocadillo = Texto("Texto", bocadillo.transform, fuente, 28f, Oscuro, "...", new Vector2(320f, 85f), new Vector2(590f, 140f), TextAlignmentOptions.Center, Vector2.zero);

        // Título y chatarra
        Texto("Titulo", pantalla.transform, fuente, 64f, Ambar, "TIENDA", new Vector2(330f, 440f), new Vector2(600f, 80f), TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f));
        GameObject iconoCh = Imagen("IconoChatarra", pantalla.transform, chatarra, Color.white, new Vector2(700f, 440f), new Vector2(56f, 56f), new Vector2(0.5f, 0.5f));
        TextMeshProUGUI txtCh = Texto("Chatarra", pantalla.transform, fuente, 44f, Ambar, "0", new Vector2(810f, 440f), new Vector2(160f, 60f), TextAlignmentOptions.Left, new Vector2(0.5f, 0.5f));
        iconoCh.transform.SetAsLastSibling();

        // Tarjetas: 3 habilidades arriba, corazón y mejora abajo
        TarjetaTienda.Producto[] productos =
        {
            TarjetaTienda.Producto.Inmunidad, TarjetaTienda.Producto.Furia, TarjetaTienda.Producto.CamaraLenta,
            TarjetaTienda.Producto.Vida, TarjetaTienda.Producto.Mejora
        };
        Vector2[] posiciones = { new Vector2(10f, 150f), new Vector2(330f, 150f), new Vector2(650f, 150f), new Vector2(170f, -230f), new Vector2(490f, -230f) };
        TarjetaTienda[] tarjetas = new TarjetaTienda[productos.Length];
        for (int i = 0; i < productos.Length; i++)
            tarjetas[i] = Tarjeta(pantalla.transform, fuente, productos[i], iconos[i], chatarra, posiciones[i]);

        // Continuar
        GameObject cont = Ui("BotonContinuar", pantalla.transform, typeof(Image), typeof(Button), typeof(Outline));
        Colocar(cont, new Vector2(0.5f, 0.5f), new Vector2(330f, -460f), new Vector2(420f, 90f));
        cont.GetComponent<Image>().color = new Color(0.3f, 0.75f, 0.45f, 1f);
        cont.GetComponent<Outline>().effectColor = Oscuro;
        Texto("Texto", cont.transform, fuente, 40f, Oscuro, "CONTINUAR", new Vector2(210f, 45f), new Vector2(420f, 90f), TextAlignmentOptions.Center, Vector2.zero);

        TiendaMercader tienda = canvasGO.AddComponent<TiendaMercader>();
        Asignar(tienda, "grupo", grupo);
        Asignar(tienda, "retrato", retrato.GetComponent<RectTransform>());
        Asignar(tienda, "animado", animado);
        Asignar(tienda, "bocadillo", textoBocadillo);
        Asignar(tienda, "textoChatarra", txtCh);
        Asignar(tienda, "botonContinuar", cont.GetComponent<Button>());
        SerializedObject so = new SerializedObject(tienda);
        SerializedProperty lista = so.FindProperty("tarjetas");
        lista.arraySize = tarjetas.Length;
        for (int i = 0; i < tarjetas.Length; i++) lista.GetArrayElementAtIndex(i).objectReferenceValue = tarjetas[i];
        so.ApplyModifiedPropertiesWithoutUndo();
        return tienda;
    }

    // Trapo por piezas (cuerpo, cabeza, antenas, párpados, bocas). Todas las imágenes son del mismo tamaño
    // (768 px) y se superponen; cada pieza gira alrededor de su articulación (el cuello, la base de la antena...).
    private const float LadoMercader = 600f;

    private static MercaderAnimado CrearMercader(Transform padre, Sprite retratoEntero)
    {
        GameObject raiz = Ui("Mercader", padre);
        RectTransform rr = raiz.GetComponent<RectTransform>();
        rr.anchorMin = rr.anchorMax = rr.pivot = new Vector2(0.5f, 0.5f);
        rr.anchoredPosition = new Vector2(-560f, -80f);
        rr.sizeDelta = new Vector2(LadoMercader, LadoMercader);

        Sprite sCuerpo = CargarSprite("M_Cuerpo.png");
        if (sCuerpo == null) // sin las piezas: el retrato entero de antes
        {
            Imagen("Retrato", raiz.transform, retratoEntero, Color.white, Vector2.zero, rr.sizeDelta, new Vector2(0.5f, 0.5f));
            return raiz.AddComponent<MercaderAnimado>();
        }

        RectTransform cuerpo = Pieza("Cuerpo", raiz.transform, sCuerpo, new Vector2(384f, 768f));
        RectTransform cabeza = Pieza("Cabeza", raiz.transform, null, new Vector2(384f, 445f));
        RectTransform antI = Pieza("AntenaIzq", cabeza, CargarSprite("M_AntenaIzq.png"), new Vector2(274f, 185f));
        RectTransform antD = Pieza("AntenaDer", cabeza, CargarSprite("M_AntenaDer.png"), new Vector2(494f, 185f));
        Pieza("CabezaDibujo", cabeza, CargarSprite("M_Cabeza.png"), new Vector2(384f, 384f));
        RectTransform cerrada = Pieza("BocaCerrada", cabeza, CargarSprite("M_BocaCerrada.png"), new Vector2(384f, 384f));
        RectTransform abierta = Pieza("BocaAbierta", cabeza, CargarSprite("M_BocaAbierta.png"), new Vector2(384f, 384f));
        RectTransform parp = Pieza("Parpados", cabeza, CargarSprite("M_Parpados.png"), new Vector2(384f, 384f));
        abierta.gameObject.SetActive(false);
        parp.gameObject.SetActive(false);

        MercaderAnimado m = raiz.AddComponent<MercaderAnimado>();
        Asignar(m, "raiz", rr);
        Asignar(m, "cuerpo", cuerpo);
        Asignar(m, "cabeza", cabeza);
        Asignar(m, "antenaIzq", antI);
        Asignar(m, "antenaDer", antD);
        Asignar(m, "parpados", parp.gameObject);
        Asignar(m, "bocaAbierta", abierta.gameObject);
        Asignar(m, "bocaCerrada", cerrada.gameObject);
        return m;
    }

    // Pieza del tamaño completo con el pivote en 'articulacion' (en píxeles de la imagen de 768)
    private static RectTransform Pieza(string nombre, Transform padre, Sprite sprite, Vector2 articulacion)
    {
        GameObject go = sprite != null ? Ui(nombre, padre, typeof(Image)) : Ui(nombre, padre);
        RectTransform rt = go.GetComponent<RectTransform>();
        Vector2 pivote = new Vector2(articulacion.x / 768f, 1f - articulacion.y / 768f);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = pivote;
        rt.sizeDelta = new Vector2(LadoMercader, LadoMercader);
        rt.anchoredPosition = (pivote - new Vector2(0.5f, 0.5f)) * LadoMercader;
        if (sprite != null)
        {
            Image img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.raycastTarget = false;
        }
        return rt;
    }

    private static TarjetaTienda Tarjeta(Transform padre, TMP_FontAsset fuente, TarjetaTienda.Producto producto, Sprite icono, Sprite chatarra, Vector2 pos)
    {
        GameObject go = Ui("Tarjeta_" + producto, padre, typeof(Image), typeof(Outline));
        Colocar(go, new Vector2(0.5f, 0.5f), pos, new Vector2(300f, 360f));
        Image fondo = go.GetComponent<Image>();
        fondo.color = new Color(0.13f, 0.08f, 0.2f, 0.98f);
        Outline o = go.GetComponent<Outline>();
        o.effectColor = Ambar; o.effectDistance = new Vector2(3f, -3f);

        TarjetaTienda t = go.AddComponent<TarjetaTienda>();
        t.producto = producto;
        t.fondo = fondo;
        t.icono = Imagen("Icono", go.transform, icono, Color.white, new Vector2(150f, 290f), new Vector2(104f, 104f), Vector2.zero).GetComponent<Image>();
        t.titulo = Texto("Titulo", go.transform, fuente, 30f, Crema, "PRODUCTO", new Vector2(150f, 218f), new Vector2(280f, 40f), TextAlignmentOptions.Center, Vector2.zero);
        t.descripcion = Texto("Descripcion", go.transform, fuente, 21f, new Color(0.85f, 0.82f, 0.92f), "...", new Vector2(150f, 150f), new Vector2(270f, 90f), TextAlignmentOptions.Center, Vector2.zero);
        Imagen("IconoPrecio", go.transform, chatarra, Color.white, new Vector2(112f, 88f), new Vector2(34f, 34f), Vector2.zero);
        t.precio = Texto("Precio", go.transform, fuente, 32f, Ambar, "0", new Vector2(175f, 88f), new Vector2(110f, 40f), TextAlignmentOptions.Center, Vector2.zero);

        GameObject b = Ui("Boton", go.transform, typeof(Image), typeof(Button));
        Colocar(b, Vector2.zero, new Vector2(150f, 36f), new Vector2(240f, 52f));
        b.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0.5f);
        b.GetComponent<Image>().color = Ambar;
        t.boton = b.GetComponent<Button>();
        t.textoBoton = Texto("Texto", b.transform, fuente, 28f, Oscuro, "COMPRAR", new Vector2(120f, 26f), new Vector2(240f, 52f), TextAlignmentOptions.Center, Vector2.zero);
        EditorUtility.SetDirty(t);
        return t;
    }

    // ===================== UTILIDADES =====================

    private static Sprite CargarSprite(string archivo)
    {
        string ruta = Carpeta + "/" + archivo;
        TextureImporter imp = AssetImporter.GetAtPath(ruta) as TextureImporter;
        if (imp == null) { Debug.LogWarning("SpaceDrift: falta " + ruta); return null; }
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.alphaIsTransparency = true;
        imp.mipmapEnabled = false;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(ruta);
    }

    private static GameObject CrearCanvas(string nombre, int orden)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(go, "Crear " + nombre);
        Canvas c = go.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = orden;
        CanvasScaler s = go.GetComponent<CanvasScaler>();
        s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        s.referenceResolution = new Vector2(1920, 1080);
        s.matchWidthOrHeight = 0.5f;
        return go;
    }

    private static GameObject Ui(string nombre, Transform padre, params System.Type[] tipos)
    {
        System.Type[] todos = new System.Type[tipos.Length + 1];
        todos[0] = typeof(RectTransform);
        tipos.CopyTo(todos, 1);
        GameObject go = new GameObject(nombre, todos);
        go.transform.SetParent(padre, false);
        return go;
    }

    // Coloca con ancla y pivote en el mismo punto
    private static RectTransform Colocar(GameObject go, Vector2 ancla, Vector2 pos, Vector2 tam)
    {
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = ancla;
        if (ancla == new Vector2(0.5f, 0.5f)) rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = tam;
        return rt;
    }

    private static void Estirar(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    // Imagen centrada en 'pos' (medido desde el ancla)
    private static GameObject Imagen(string nombre, Transform padre, Sprite sprite, Color color, Vector2 pos, Vector2 tam, Vector2 ancla)
    {
        GameObject go = Ui(nombre, padre, typeof(Image));
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = ancla;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = tam;
        Image img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.preserveAspect = sprite != null;
        img.raycastTarget = false;
        return go;
    }

    // Texto centrado en 'pos' (medido desde el ancla)
    private static TextMeshProUGUI Texto(string nombre, Transform padre, TMP_FontAsset fuente, float tamanyo, Color color,
        string contenido, Vector2 pos, Vector2 tam, TextAlignmentOptions alineacion, Vector2 ancla)
    {
        GameObject go = Ui(nombre, padre, typeof(TextMeshProUGUI));
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = ancla;
        bool izquierda = alineacion == TextAlignmentOptions.Left;
        rt.pivot = izquierda ? new Vector2(0f, 0.5f) : new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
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

    private static void Asignar(Object obj, string campo, Object valor)
    {
        SerializedObject so = new SerializedObject(obj);
        SerializedProperty p = so.FindProperty(campo);
        if (p == null) { Debug.LogError("SpaceDrift: no existe '" + campo + "' en " + obj.GetType().Name); return; }
        p.objectReferenceValue = valor;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}

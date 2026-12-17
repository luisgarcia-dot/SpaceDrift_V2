using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Modo 2 jugadores (dos naves en el mismo ordenador):
//  - Pantalla para elegir 1 o 2 jugadores al empezar la partida, y la de controles del modo 2.
//  - Crea la NAVE 2 (copia de la nave, en naranja) y aleja la cámara para que quepan las dos.
//  - RAYO DE UNIÓN entre las naves (daña lo que lo cruza y es lo único que rompe las CORAZAS).
//  - CORAZAS en parte de los enemigos y en piezas de los jefes; ESCUDO CRUZADO en los jefes
//    (solo cae con fuego cruzado de las dos naves).
//  - COMPUERTAS DOBLES de vez en cuando: hay que pisar los dos interruptores a la vez.
//  - Aviso grande cuando una nave cae y la otra tiene que ir a rescatarla.
public class GestorDosJugadores : MonoBehaviour
{
    [Tooltip("Probabilidad de que un enemigo normal salga con coraza en modo 2 jugadores.")]
    [SerializeField] private float probabilidadCoraza = 0.35f;
    [Tooltip("Cuánto se aleja la cámara en modo 2 jugadores (1 = nada).")]
    [SerializeField] private float alejarCamara = 1.25f;
    [Tooltip("Segundos de combate hasta la primera compuerta doble, y entre una y otra.")]
    [SerializeField] private float primeraCompuerta = 25f;
    [SerializeField] private float cadaCompuerta = 45f;
    [Tooltip("Diseño de la nave 2 (el Dron Interceptor de Biel). Si está vacío, la nave 2 es igual que la 1.")]
    [SerializeField] private GameObject prefabNave2;

    public static readonly Color Azul = new Color(0.35f, 0.75f, 1f);
    public static readonly Color Naranja = new Color(1f, 0.6f, 0.2f);
    private static readonly Color Ambar = new Color(0.95f, 0.76f, 0.19f);

    private Canvas canvas;
    private TMP_FontAsset fuente;
    private GameObject avisoRescate, avisoCompuerta;
    private TextMeshProUGUI textoRescate, textoCompuerta;
    private VidaNave nave2;
    private RayoUnion rayo;
    private readonly HashSet<GameObject> revisados = new HashSet<GameObject>();
    private float siguienteRevision, tiempoCombate, siguienteCompuerta;
    private bool presentadoRayo, presentadaCoraza, presentadoEscudo, presentadaCompuerta;
    private float fovBase = -1f, tamOrtoBase = -1f;

    private void Awake()
    {
        // La cámara se aleja ya al cargar si el último modo fue el de 2 jugadores
        // (las oleadas miden la pantalla al empezar)
        AjustarCamara();
    }

    // ======================= ELEGIR MODO =======================

    public IEnumerator ElegirModo()
    {
        // Ya elegido en el menú de inicio (con su pantalla de controles)
        if (ModoJuego.ElegidoEnMenu)
        {
            ModoJuego.ElegidoEnMenu = false;
            AplicarModo();
            yield break;
        }
        PrepararCanvas();
        float escalaAntes = Time.timeScale;
        Time.timeScale = 0f;

        GameObject panel = Panel("ElegirModo");
        Texto(panel.transform, "¿CUÁNTOS JUGADORES?", 72f, Ambar, new Vector2(0f, 300f), new Vector2(1400f, 100f));
        Boton b1 = CrearBoton(panel.transform, "1 JUGADOR", "Ratón para apuntar\nWASD para moverte", new Vector2(-330f, 0f), Azul);
        Boton b2 = CrearBoton(panel.transform, "2 JUGADORES", "Dos naves\nen el mismo teclado", new Vector2(330f, 0f), Naranja);
        Texto(panel.transform, "Pulsa 1 o 2 (o haz clic)", 30f, new Color(1f, 1f, 1f, 0.6f), new Vector2(0f, -300f), new Vector2(1000f, 50f));

        int elegido = 0;
        b1.boton.onClick.AddListener(() => elegido = 1);
        b2.boton.onClick.AddListener(() => elegido = 2);
        while (elegido == 0)
        {
            Keyboard k = Keyboard.current;
            if (k != null && (k.digit1Key.wasPressedThisFrame || k.numpad1Key.wasPressedThisFrame)) elegido = 1;
            if (k != null && (k.digit2Key.wasPressedThisFrame || k.numpad2Key.wasPressedThisFrame)) elegido = 2;
            float s = 1f + 0.03f * Mathf.Sin(Time.unscaledTime * 4f);
            b1.rt.localScale = b2.rt.localScale = Vector3.one * s;
            yield return null;
        }
        Destroy(panel);
        ModoJuego.DosJugadores = elegido == 2;

        if (elegido == 2) yield return Controles();
        yield return null; // que el clic o la tecla no cuenten como disparo
        Time.timeScale = escalaAntes > 0f ? escalaAntes : 1f;
        AplicarModo();
    }

    private IEnumerator Controles()
    {
        GameObject panel = Panel("Controles");
        Texto(panel.transform, "MODO 2 JUGADORES", 64f, Ambar, new Vector2(0f, 390f), new Vector2(1400f, 90f));
        Texto(panel.transform, "Las vidas son compartidas: si una nave cae, la otra tiene 6 segundos para tocarla y salvarla.", 28f, Color.white, new Vector2(0f, 320f), new Vector2(1600f, 50f));

        Texto(panel.transform, "<color=#59BFFF>NAVE 1 · TECLADO</color>\n" +
            "WASD · mover\nESPACIO · disparar hacia donde miras\nMantener ESPACIO · disparo potente\nE · habilidad",
            30f, Color.white, new Vector2(-430f, 140f), new Vector2(780f, 260f));
        Texto(panel.transform, "<color=#FF9E40>NAVE 2 · FLECHAS + RATÓN</color>\n" +
            "Flechas · mover\nRatón · apuntar   Clic izquierdo · disparar\nMantener clic · disparo potente\nClic derecho · habilidad",
            30f, Color.white, new Vector2(430f, 140f), new Vector2(780f, 260f));

        Texto(panel.transform, "<color=#F2C230>JUGAD COMO EQUIPO</color>\n" +
            "<color=#9FC9FF>RAYO DE UNIÓN</color> · entre las naves hay un rayo que daña lo que lo cruza. Es lo único que rompe las <b>corazas</b>.\n" +
            "<color=#CC73FF>FUEGO CRUZADO</color> · los jefes tienen un escudo que solo cae si los dos disparáis a la vez desde lados opuestos.\n" +
            "<color=#73FF8C>COMPUERTAS</color> · cuando baje un muro, poneos cada uno en un interruptor a la vez para romperlo.",
            27f, Color.white, new Vector2(0f, -170f), new Vector2(1650f, 260f));
        TextMeshProUGUI seguir = Texto(panel.transform, "Pulsa ESPACIO para empezar", 40f, Ambar, new Vector2(0f, -390f), new Vector2(1200f, 60f));

        while (Keyboard.current == null || !Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            seguir.alpha = 0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 5f);
            yield return null;
        }
        Destroy(panel);
    }

    // Pone o quita la nave 2 según el modo (se llama al empezar cada parte de la partida)
    public void AplicarModo()
    {
        PrepararCanvas();
        AjustarCamara();
        bool dos = ModoJuego.DosJugadores;
        VidaNave principal = VidaNave.Buscar();

        if (dos && principal != null && principal.gameObject.activeSelf)
        {
            Vector3 sitio = principal.transform.position + Vector3.right * 2.5f;
            if (nave2 == null) nave2 = CrearNave2(principal, sitio);
            else nave2.Revivir(0, sitio);
            Marca(principal.transform, Azul);
            Marca(nave2.transform, Naranja);
            if (rayo == null) rayo = new GameObject("RayoUnion").AddComponent<RayoUnion>();
            rayo.NaveA = principal;
            rayo.NaveB = nave2;
        }
        else if (!dos)
        {
            if (nave2 != null) Destroy(nave2.gameObject);
            nave2 = null;
            if (principal != null) QuitarMarca(principal.transform);
            if (rayo != null) Destroy(rayo.gameObject);
            rayo = null;
            CompuertaDoble.Quitar();
        }

        revisados.Clear();
        tiempoCombate = 0f;
        siguienteCompuerta = primeraCompuerta;
    }

    // La nave 2 es una copia de la nave (sin la habilidad ni la radiación, que son de la principal)
    private VidaNave CrearNave2(VidaNave principal, Vector3 sitio)
    {
        QuitarMarca(principal.transform);
        GameObject cuna = new GameObject("CunaNave2");
        cuna.SetActive(false); // así la copia no se "despierta" hasta que esté preparada
        GameObject go = Instantiate(principal.gameObject, cuna.transform, true);
        go.name = "Nave2";
        foreach (HabilidadNave h in go.GetComponentsInChildren<HabilidadNave>(true)) DestroyImmediate(h);
        foreach (RadiacionNave r in go.GetComponentsInChildren<RadiacionNave>(true)) DestroyImmediate(r);

        VidaNave.CreandoSecundaria = true;
        go.transform.SetParent(null, true);
        go.transform.position = sitio;
        VidaNave.CreandoSecundaria = false;
        Destroy(cuna);

        Rigidbody rb = go.GetComponent<Rigidbody>();
        if (rb != null) { rb.position = sitio; rb.linearVelocity = Vector3.zero; }
        if (prefabNave2 != null) PonerDisenoNave2(go);

        // Color naranja para distinguir la nave 2
        MaterialPropertyBlock mpb = new MaterialPropertyBlock();
        foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
        {
            // Las piezas de color: el acento de la nave provisional o las alas de la nave de Luis
            if (r is SpriteRenderer || r is ParticleSystemRenderer || r.sharedMaterial == null) continue;
            string mat = r.sharedMaterial.name.ToLowerInvariant();
            if (!mat.Contains("acento") && !mat.Contains("ala")) continue;
            r.GetPropertyBlock(mpb);
            mpb.SetColor("_BaseColor", Naranja);
            mpb.SetColor("_Color", Naranja);
            r.SetPropertyBlock(mpb);
        }
        return go.GetComponent<VidaNave>();
    }

    // La nave 2 con el diseño de Biel: se cambia el modelo de la copia (las colisiones y el fuego se quedan)
    private void PonerDisenoNave2(GameObject nave)
    {
        ShipMovement mov = nave.GetComponent<ShipMovement>();
        Transform cont = nave.transform.Find("DisenoLuis");
        if (cont == null) return;

        // Tamaño de la nave 1 (sin contar el fuego)
        List<Renderer> viejos = new List<Renderer>();
        foreach (Renderer r in cont.GetComponentsInChildren<Renderer>(true))
            if (!(r is ParticleSystemRenderer)) viejos.Add(r);
        Bounds objetivo = BoundsEn(cont, viejos);

        // El fuego se queda: se saca del modelo antes de quitarlo
        foreach (ParticleSystem ps in cont.GetComponentsInChildren<ParticleSystem>(true))
            if (ps.transform.parent == null || ps.transform.parent.GetComponentInParent<ParticleSystem>() == null) ps.transform.SetParent(cont, true);
        List<GameObject> modelos = new List<GameObject>();
        foreach (Transform hijo in cont) if (hijo.GetComponent<ParticleSystem>() == null) modelos.Add(hijo.gameObject);
        foreach (GameObject m in modelos) { m.SetActive(false); Destroy(m); }

        GameObject dron = Instantiate(prefabNave2, cont);
        dron.name = "Modelo_Nave2_Biel";
        dron.transform.localPosition = Vector3.zero;
        dron.transform.localRotation = Quaternion.identity;
        dron.transform.localScale = Vector3.one;
        foreach (Collider c in dron.GetComponentsInChildren<Collider>(true)) Destroy(c);

        List<Renderer> nuevos = new List<Renderer>(dron.GetComponentsInChildren<Renderer>(true));
        Bounds b = BoundsEn(cont, nuevos);
        float tamObj = Mathf.Max(objetivo.size.x, objetivo.size.y), tamDron = Mathf.Max(b.size.x, b.size.y);
        if (tamDron > 0.0001f) dron.transform.localScale = Vector3.one * (tamObj / tamDron * 1.05f);
        b = BoundsEn(cont, nuevos);
        Vector3 desfase = objetivo.center - b.center; desfase.z = 0f;
        dron.transform.localPosition += desfase;

        // Que parpadee al recibir un golpe
        VidaNave vida = nave.GetComponent<VidaNave>();
        if (vida != null) vida.RecogerRenderers();
    }

    private static Bounds BoundsEn(Transform espacio, List<Renderer> renderers)
    {
        bool hay = false;
        Bounds total = new Bounds();
        foreach (Renderer r in renderers)
        {
            if (r == null) continue;
            Bounds w = r.bounds;
            Vector3 c = w.center, e = w.extents;
            for (int i = 0; i < 8; i++)
            {
                Vector3 p = espacio.InverseTransformPoint(c + new Vector3((i & 1) == 0 ? -e.x : e.x, (i & 2) == 0 ? -e.y : e.y, (i & 4) == 0 ? -e.z : e.z));
                if (!hay) { total = new Bounds(p, Vector3.zero); hay = true; } else total.Encapsulate(p);
            }
        }
        return hay ? total : new Bounds(Vector3.zero, Vector3.one);
    }

    // Brillo de color debajo de cada nave para saber cuál es cuál
    private static void Marca(Transform nave, Color color)
    {
        if (nave.Find("MarcaJugador") != null) return;
        SpriteRenderer sr = SpritesRuntime.Hijo(nave, "MarcaJugador", SpritesRuntime.CirculoSuave(), new Color(color.r, color.g, color.b, 0.45f), 1.8f, 5, 0.4f);
        sr.transform.localRotation = Quaternion.identity;
    }

    private static void QuitarMarca(Transform nave)
    {
        Transform m = nave.Find("MarcaJugador");
        if (m != null) { m.SetParent(null); Destroy(m.gameObject); } // se suelta ya, para que no se copie en la nave 2
    }

    private void AjustarCamara()
    {
        Camera cam = Camera.main;
        if (cam == null) return;
        if (fovBase < 0f) { fovBase = cam.fieldOfView; tamOrtoBase = cam.orthographicSize; }
        float factor = ModoJuego.DosJugadores ? alejarCamara : 1f;
        if (cam.orthographic) cam.orthographicSize = tamOrtoBase * factor;
        else cam.fieldOfView = 2f * Mathf.Atan(Mathf.Tan(fovBase * 0.5f * Mathf.Deg2Rad) * factor) * Mathf.Rad2Deg;
    }

    // ======================= CADA FOTOGRAMA =======================

    private void Update()
    {
        bool dos = ModoJuego.DosJugadores && nave2 != null;
        GestorPartida g = GestorPartida.Instancia;
        bool combate = g != null && g.EnCombate && !TiendaMercader.Abierta;

        // Aviso de rescate
        VidaNave caida = null;
        if (dos) foreach (VidaNave v in VidaNave.Activas) if (v != null && v.Derribada) { caida = v; break; }
        if (avisoRescate != null) avisoRescate.SetActive(caida != null);
        if (caida != null && textoRescate != null)
        {
            string quien = caida.Secundaria ? "<color=#FF9E40>NAVE 2</color>" : "<color=#59BFFF>NAVE 1</color>";
            textoRescate.text = "¡" + quien + " HA CAÍDO!\n<size=60%>La otra nave tiene que tocarla · " + Mathf.CeilToInt(caida.TiempoRescateRestante) + " s</size>";
            textoRescate.alpha = 0.7f + 0.3f * Mathf.Sin(Time.unscaledTime * 8f);
        }

        // Aviso de compuerta
        bool hayCompuerta = CompuertaDoble.Actual != null;
        if (avisoCompuerta != null) avisoCompuerta.SetActive(dos && hayCompuerta && caida == null);
        if (hayCompuerta && textoCompuerta != null)
            textoCompuerta.alpha = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 6f);

        if (!dos) return;
        if (!combate) { if (hayCompuerta && (g == null || !g.EnCombate)) CompuertaDoble.Quitar(); return; }

        // Presentar el rayo la primera vez que se juega en modo 2
        if (!presentadoRayo && rayo != null && rayo.Encendido)
        {
            presentadoRayo = true;
            PresentadorEnemigos.Presentar("rayounion", nave2.transform, "RAYO DE UNIÓN",
                "Entre las dos naves hay un rayo: lo que lo cruza recibe daño.\nSepara las naves para usarlo... ¡y es lo único que rompe las CORAZAS!", 160f);
        }

        // Compuertas dobles (no con un jefe en pantalla)
        tiempoCombate += Time.deltaTime;
        if (!hayCompuerta && tiempoCombate >= siguienteCompuerta && !PresentadorEnemigos.Activo)
        {
            siguienteCompuerta = tiempoCombate + cadaCompuerta;
            if (!HayJefe())
            {
                CompuertaDoble c = CompuertaDoble.Crear();
                if (c != null && !presentadaCompuerta)
                {
                    presentadaCompuerta = true;
                    PresentadorEnemigos.Presentar("compuerta", c.transform, "COMPUERTA DOBLE",
                        "Un muro baja y os empuja. Poneos CADA UNO en un interruptor A LA VEZ para romperlo.\nSi llega abajo, perdéis una vida.", 200f);
                }
            }
        }

        // Corazas y escudos
        if (Time.time >= siguienteRevision)
        {
            siguienteRevision = Time.time + 0.4f;
            Revisar();
        }
    }

    private static bool HayJefe()
    {
        foreach (MonoBehaviour m in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            if (m is IJefe j && j.Activo) return true;
        return false;
    }

    private void Revisar()
    {
        // Jefes: escudo cruzado en el cuerpo principal...
        foreach (HermanoAlien h in FindObjectsByType<HermanoAlien>(FindObjectsSortMode.None))
            if (h.Hermano == HermanoAlien.Quien.Bruto) Escudo(h.gameObject);
        foreach (JefeRadon j in FindObjectsByType<JefeRadon>(FindObjectsSortMode.None)) Escudo(j.gameObject);
        foreach (ParteJefe p in FindObjectsByType<ParteJefe>(FindObjectsSortMode.None))
            if (p.EsNucleo) Escudo(p.gameObject);
            else Una(p.gameObject, 5f, 1f);
        // ...y corazas en sus piezas (vuelven a salir)
        foreach (TorretaRecolector tr in FindObjectsByType<TorretaRecolector>(FindObjectsSortMode.None))
            if (tr.TipoTorreta == TorretaRecolector.Tipo.Laser || tr.TipoTorreta == TorretaRecolector.Tipo.Misil) Una(tr.gameObject, 6f, 1f);

        // Enemigos normales: algunos con coraza
        foreach (Escupidor e in FindObjectsByType<Escupidor>(FindObjectsSortMode.None)) Una(e.gameObject, 0f, probabilidadCoraza);
        foreach (VigiaLaser v in FindObjectsByType<VigiaLaser>(FindObjectsSortMode.None)) Una(v.gameObject, 0f, probabilidadCoraza);
        foreach (CazaDron c in FindObjectsByType<CazaDron>(FindObjectsSortMode.None)) Una(c.gameObject, 0f, probabilidadCoraza);
        foreach (MedusaRadiactiva m in FindObjectsByType<MedusaRadiactiva>(FindObjectsSortMode.None)) Una(m.gameObject, 0f, probabilidadCoraza);
        foreach (Asteroide a in FindObjectsByType<Asteroide>(FindObjectsSortMode.None))
            if (a.Tamanyo == TamanyoAsteroide.Grande || a.Tamanyo == TamanyoAsteroide.Gigante) Una(a.gameObject, 0f, probabilidadCoraza * 0.6f);
    }

    private void Una(GameObject go, float rearmar, float probabilidad)
    {
        if (go == null || !revisados.Add(go)) return;
        if (Random.value > probabilidad) return;
        Coraza.Poner(go, rearmar);
        if (!presentadaCoraza)
        {
            presentadaCoraza = true;
            PresentadorEnemigos.Presentar("coraza", go.transform, "CORAZA",
                "Las balas rebotan contra ella.\nSolo se rompe con el RAYO DE UNIÓN: ¡pasadlo por encima!", 170f);
        }
    }

    private void Escudo(GameObject go)
    {
        if (go == null || !revisados.Add(go)) return;
        EscudoCruzado.Poner(go, 4f);
        if (!presentadoEscudo)
        {
            presentadoEscudo = true;
            PresentadorEnemigos.Presentar("escudocruzado", go.transform, "ESCUDO CRUZADO",
                "Solo cae si las DOS naves le disparan a la vez desde LADOS OPUESTOS.\nSepararos y rodeadlo.", 200f);
        }
    }

    // ======================= INTERFAZ =======================

    private void PrepararCanvas()
    {
        if (canvas != null) return;
        foreach (TMP_Text t in FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (t.font != null && t.font.name.Contains("Lilita")) { fuente = t.font; break; }
        GameObject go = new GameObject("DosJugadoresUI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.transform.SetParent(transform, false);
        canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 42;
        CanvasScaler s = go.GetComponent<CanvasScaler>();
        s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        s.referenceResolution = new Vector2(1920, 1080);
        s.matchWidthOrHeight = 0.5f;

        avisoRescate = new GameObject("AvisoRescate", typeof(RectTransform));
        avisoRescate.transform.SetParent(canvas.transform, false);
        textoRescate = Texto(avisoRescate.transform, "", 80f, new Color(1f, 0.4f, 0.35f), new Vector2(0f, 250f), new Vector2(1600f, 220f));
        avisoRescate.SetActive(false);

        avisoCompuerta = new GameObject("AvisoCompuerta", typeof(RectTransform));
        avisoCompuerta.transform.SetParent(canvas.transform, false);
        textoCompuerta = Texto(avisoCompuerta.transform, "¡CADA NAVE A UN INTERRUPTOR!", 46f, new Color(0.45f, 1f, 0.55f), new Vector2(0f, 380f), new Vector2(1400f, 70f));
        avisoCompuerta.SetActive(false);
    }

    private GameObject Panel(string nombre)
    {
        GameObject p = new GameObject(nombre, typeof(RectTransform), typeof(Image));
        p.transform.SetParent(canvas.transform, false);
        RectTransform rt = p.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
        p.GetComponent<Image>().color = new Color(0.04f, 0.02f, 0.07f, 0.92f);
        return p;
    }

    private struct Boton { public Button boton; public RectTransform rt; }

    private Boton CrearBoton(Transform padre, string titulo, string sub, Vector2 pos, Color color)
    {
        GameObject go = new GameObject(titulo, typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
        go.transform.SetParent(padre, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(560f, 340f);
        go.GetComponent<Image>().color = new Color(color.r * 0.35f, color.g * 0.35f, color.b * 0.35f, 1f);
        Outline o = go.GetComponent<Outline>();
        o.effectColor = color; o.effectDistance = new Vector2(5f, -5f);
        Texto(go.transform, titulo, 60f, color, new Vector2(0f, 60f), new Vector2(520f, 90f));
        Texto(go.transform, sub, 30f, Color.white, new Vector2(0f, -60f), new Vector2(520f, 120f));
        return new Boton { boton = go.GetComponent<Button>(), rt = rt };
    }

    private TextMeshProUGUI Texto(Transform padre, string contenido, float tam, Color color, Vector2 pos, Vector2 tamRect)
    {
        GameObject go = new GameObject("Texto", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(padre, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = tamRect;
        TextMeshProUGUI t = go.GetComponent<TextMeshProUGUI>();
        if (fuente != null) t.font = fuente;
        t.text = contenido; t.fontSize = tam; t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.outlineWidth = 0.2f; t.outlineColor = new Color32(20, 10, 31, 255);
        t.raycastTarget = false;
        return t;
    }
}

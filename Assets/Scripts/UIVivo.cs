using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Piezas de interfaz compartidas por el menú, los ajustes y el lore:
// textos con la fuente del juego, paneles, teclas dibujadas, estrellas que parpadean, estrellas fugaces
// y la nave Centella dibujada con formas (para la interfaz, sin el modelo 3D).
public static class UIVivo
{
    public static readonly Color Oscuro = new Color(0.08f, 0.04f, 0.12f, 1f);
    public static readonly Color Ambar = new Color(0.95f, 0.76f, 0.19f, 1f);
    public static readonly Color Azul = new Color(0.35f, 0.75f, 1f, 1f);
    public static readonly Color Naranja = new Color(1f, 0.6f, 0.2f, 1f);

    private static TMP_FontAsset fuente;

    // La fuente del juego (Lilita) si está en la escena; si no, la primera que haya
    public static TMP_FontAsset Fuente()
    {
        if (fuente != null) return fuente;
        TMP_FontAsset cualquiera = null;
        foreach (TMP_Text t in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (t.font == null) continue;
            if (t.font.name.Contains("Lilita")) { fuente = t.font; return fuente; }
            if (cualquiera == null) cualquiera = t.font;
        }
        return cualquiera;
    }

    public static RectTransform Rect(string nombre, Transform padre)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform));
        go.transform.SetParent(padre, false);
        return go.GetComponent<RectTransform>();
    }

    public static void Llenar(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    // Coloca una imagen para que RELLENE toda la pantalla sin deformarse (como "cover"), con un poco de margen extra
    public static void Cubrir(RectTransform rt, Texture textura, Vector2 pantalla, float extra = 1f)
    {
        rt.localScale = Vector3.one;
        rt.localRotation = Quaternion.identity;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        float aspecto = textura != null && textura.height > 0 ? (float)textura.width / textura.height : 16f / 9f;
        Vector2 tam = pantalla.x / Mathf.Max(1f, pantalla.y) > aspecto
            ? new Vector2(pantalla.x, pantalla.x / aspecto)
            : new Vector2(pantalla.y * aspecto, pantalla.y);
        rt.sizeDelta = tam * extra;
    }

    // Igual que Cubrir, pero contra el rectángulo real del canvas (vale aunque la imagen esté dentro de otro objeto)
    // y con un desplazamiento: se llama cada fotograma para mover el fondo sin que se vean nunca los bordes
    public static void CubrirPantalla(RawImage imagen, RectTransform canvas, float margen, Vector2 desplazamiento)
    {
        if (imagen == null || canvas == null) return;
        RectTransform rt = imagen.rectTransform;
        Vector2 pantalla = canvas.rect.size;
        if (pantalla.x < 1f || pantalla.y < 1f) return;
        Texture tex = imagen.texture;
        float aspecto = tex != null && tex.height > 0 ? (float)tex.width / tex.height : 16f / 9f;
        Vector2 tam = pantalla.x / pantalla.y > aspecto ? new Vector2(pantalla.x, pantalla.x / aspecto) : new Vector2(pantalla.y * aspecto, pantalla.y);
        float rel = rt.parent != null && canvas.lossyScale.x > 0f ? rt.parent.lossyScale.x / canvas.lossyScale.x : 1f;
        if (rel <= 0.0001f) rel = 1f;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.localScale = Vector3.one;
        rt.localRotation = Quaternion.identity;
        rt.sizeDelta = tam * margen / rel;
        rt.position = canvas.TransformPoint((Vector3)(canvas.rect.center + desplazamiento));
    }

    public static Image Imagen(string nombre, Transform padre, Sprite sprite, Color color, Vector2 pos, Vector2 tam)
    {
        RectTransform rt = Rect(nombre, padre);
        rt.anchoredPosition = pos;
        rt.sizeDelta = tam;
        Image im = rt.gameObject.AddComponent<Image>();
        im.sprite = sprite; im.color = color; im.raycastTarget = false;
        return im;
    }

    public static TextMeshProUGUI Texto(Transform padre, string contenido, float tam, Color color, Vector2 pos, Vector2 tamRect)
    {
        RectTransform rt = Rect("Texto", padre);
        rt.anchoredPosition = pos;
        rt.sizeDelta = tamRect;
        TextMeshProUGUI t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        TMP_FontAsset f = Fuente();
        if (f != null) t.font = f;
        t.text = contenido; t.fontSize = tam; t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.outlineWidth = 0.22f; t.outlineColor = new Color32(20, 10, 31, 255);
        t.raycastTarget = false;
        return t;
    }

    // Panel a pantalla completa que tapa (y bloquea los clics de) lo de detrás
    public static RectTransform Panel(Transform padre, string nombre, float opacidad = 0.82f)
    {
        RectTransform rt = Rect(nombre, padre);
        Llenar(rt);
        Image im = rt.gameObject.AddComponent<Image>();
        im.color = new Color(0.03f, 0.01f, 0.07f, opacidad);
        im.raycastTarget = true;
        return rt;
    }

    // Una tecla dibujada: caja oscura con borde y el texto dentro
    public static RectTransform Tecla(Transform padre, string texto, Color color)
    {
        float ancho = Mathf.Max(64f, 30f + texto.Length * 22f);
        RectTransform rt = Rect("Tecla_" + texto, padre);
        rt.sizeDelta = new Vector2(ancho, 64f);
        Image fondo = rt.gameObject.AddComponent<Image>();
        fondo.color = new Color(color.r * 0.25f, color.g * 0.25f, color.b * 0.25f, 1f);
        fondo.raycastTarget = false;
        Outline borde = rt.gameObject.AddComponent<Outline>();
        borde.effectColor = color; borde.effectDistance = new Vector2(3f, -3f);
        LayoutElement le = rt.gameObject.AddComponent<LayoutElement>();
        le.preferredWidth = ancho; le.preferredHeight = 64f; le.minWidth = ancho;
        TextMeshProUGUI t = Texto(rt, texto, 30f, Color.white, Vector2.zero, rt.sizeDelta);
        t.outlineWidth = 0f;
        return rt;
    }

    // Fila horizontal (para teclas y etiquetas)
    public static RectTransform Fila(Transform padre, Vector2 pos)
    {
        RectTransform rt = Rect("Fila", padre);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(1600f, 70f);
        HorizontalLayoutGroup h = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.spacing = 10f;
        h.childAlignment = TextAnchor.MiddleCenter;
        h.childControlWidth = true; h.childControlHeight = true;
        h.childForceExpandWidth = false; h.childForceExpandHeight = false;
        return rt;
    }

    public static TextMeshProUGUI Etiqueta(Transform fila, string texto, Color color, float tam = 30f)
    {
        TextMeshProUGUI t = Texto(fila, texto, tam, color, Vector2.zero, new Vector2(300f, 64f));
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.margin = new Vector4(8f, 0f, 18f, 0f);
        return t;
    }

    // ----- Estrellas -----

    public static List<Image> Estrellas(Transform padre, int cantidad, Vector2 zona)
    {
        List<Image> lista = new List<Image>();
        for (int i = 0; i < cantidad; i++)
        {
            float tam = Random.Range(3f, 9f);
            Vector2 p = new Vector2(Random.Range(-zona.x, zona.x), Random.Range(-zona.y, zona.y));
            Image e = Imagen("Estrella", padre, SpritesRuntime.CirculoSuave(), new Color(1f, 1f, 1f, 0f), p, Vector2.one * tam * 2.2f);
            lista.Add(e);
        }
        return lista;
    }

    public static void Parpadear(List<Image> estrellas)
    {
        float t = Time.unscaledTime;
        for (int i = 0; i < estrellas.Count; i++)
        {
            if (estrellas[i] == null) continue;
            float a = 0.15f + 0.65f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(t * (1.3f + (i % 7) * 0.37f) + i * 2.1f), 3f);
            Color c = estrellas[i].color; c.a = a; estrellas[i].color = c;
        }
    }

    public static IEnumerator EstrellaFugaz(Transform padre, Vector2 zona)
    {
        Image e = Imagen("EstrellaFugaz", padre, SpritesRuntime.Rectangulo(), new Color(1f, 1f, 1f, 0f), Vector2.zero, new Vector2(160f, 3f));
        Vector2 inicio = new Vector2(Random.Range(-zona.x * 0.8f, zona.x * 0.2f), Random.Range(zona.y * 0.2f, zona.y * 0.9f));
        Vector2 dir = new Vector2(1f, -0.45f).normalized;
        e.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
        float dur = 0.9f;
        for (float t = 0f; t < dur && e != null; t += Time.unscaledDeltaTime)
        {
            float k = t / dur;
            e.rectTransform.anchoredPosition = inicio + dir * (k * 900f);
            e.color = new Color(1f, 1f, 1f, Mathf.Sin(k * Mathf.PI) * 0.9f);
            yield return null;
        }
        if (e != null) Object.Destroy(e.gameObject);
    }

    // ----- La nave Centella dibujada (apunta hacia arriba) -----

    public class Nave
    {
        public RectTransform raiz;
        public Image llama, llamaInterior;
        // Si es la nave 3D de Luis: su fuego de partículas
        public ParticleSystem[] fuegos;
        public float[] emisionBase;
    }

    private static int estudios;

    // La nave Centella: el modelo 3D de Luis (renderizado en una textura) o, si no está, dibujada con formas
    public static Nave DibujarNave(Transform padre, float tam)
    {
        Nave n3 = null;
        try { n3 = NaveLuis(padre, tam); }
        catch (System.Exception e)
        {
            Debug.LogWarning("SpaceDrift: no se ha podido mostrar la Centella 3D, se dibuja la 2D. " + e.Message);
            n3 = null;
        }
        if (n3 != null) return n3;
        Nave n = new Nave();
        n.raiz = Rect("Centella", padre);
        n.raiz.sizeDelta = new Vector2(tam, tam);
        Transform r = n.raiz;
        Sprite circulo = SpritesRuntime.CirculoSolido(), suave = SpritesRuntime.CirculoSuave(), rect = SpritesRuntime.Rectangulo();
        Color azulNave = new Color(0.2f, 0.45f, 0.95f, 1f);

        n.llama = Imagen("Llama", r, suave, new Color(1f, 0.55f, 0.15f, 0.95f), new Vector2(0f, -tam * 0.58f), new Vector2(tam * 0.36f, tam * 0.62f));
        n.llamaInterior = Imagen("LlamaInterior", r, suave, new Color(1f, 0.92f, 0.5f, 1f), new Vector2(0f, -tam * 0.5f), new Vector2(tam * 0.18f, tam * 0.34f));

        Image alaContornoI = Imagen("AlaContornoI", r, rect, Oscuro, new Vector2(-tam * 0.26f, -tam * 0.16f), new Vector2(tam * 0.5f, tam * 0.22f));
        Image alaContornoD = Imagen("AlaContornoD", r, rect, Oscuro, new Vector2(tam * 0.26f, -tam * 0.16f), new Vector2(tam * 0.5f, tam * 0.22f));
        Image alaI = Imagen("AlaI", r, rect, azulNave, new Vector2(-tam * 0.26f, -tam * 0.16f), new Vector2(tam * 0.44f, tam * 0.15f));
        Image alaD = Imagen("AlaD", r, rect, azulNave, new Vector2(tam * 0.26f, -tam * 0.16f), new Vector2(tam * 0.44f, tam * 0.15f));
        alaContornoI.rectTransform.localRotation = alaI.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 32f);
        alaContornoD.rectTransform.localRotation = alaD.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -32f);

        Imagen("Contorno", r, circulo, Oscuro, Vector2.zero, new Vector2(tam * 0.5f, tam * 1.08f));
        Imagen("Cuerpo", r, circulo, new Color(0.92f, 0.94f, 1f, 1f), Vector2.zero, new Vector2(tam * 0.42f, tam * 1f));
        Imagen("Franja", r, rect, azulNave, new Vector2(0f, -tam * 0.14f), new Vector2(tam * 0.4f, tam * 0.07f));
        Imagen("CabinaBorde", r, circulo, Oscuro, new Vector2(0f, tam * 0.18f), new Vector2(tam * 0.25f, tam * 0.31f));
        Imagen("Cabina", r, circulo, new Color(0.35f, 0.85f, 1f, 1f), new Vector2(0f, tam * 0.18f), new Vector2(tam * 0.2f, tam * 0.26f));
        Imagen("Brillo", r, circulo, new Color(1f, 1f, 1f, 0.8f), new Vector2(-tam * 0.035f, tam * 0.23f), new Vector2(tam * 0.06f, tam * 0.08f));
        return n;
    }

    // La Centella de Luis en 3D: una cámara propia la fotografía (lejos de todo) y se muestra en la interfaz
    private static Nave NaveLuis(Transform padre, float tam)
    {
        RecursosSpaceDrift rec = RecursosSpaceDrift.Cargar();
        if (rec == null || rec.naveCentella == null) return null;

        Nave n = new Nave();
        n.raiz = Rect("Centella", padre);
        n.raiz.sizeDelta = new Vector2(tam * 1.5f, tam * 1.5f);
        GameObject estudio = null;
        try
        {
            return MontarNaveLuis(n, rec, tam, ref estudio);
        }
        catch
        {
            if (estudio != null) Object.Destroy(estudio);
            if (n.raiz != null) Object.Destroy(n.raiz.gameObject);
            throw;
        }
    }

    private static Nave MontarNaveLuis(Nave n, RecursosSpaceDrift rec, float tam, ref GameObject estudio)
    {
        RawImage img = n.raiz.gameObject.AddComponent<RawImage>();
        img.raycastTarget = false;
        int px = Mathf.Clamp(Mathf.NextPowerOfTwo(Mathf.RoundToInt(tam * 3f)), 128, 1024);
        RenderTexture rt = new RenderTexture(px, px, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
        rt.Create();
        img.texture = rt;

        // Estudio lejos de la escena: el modelo con el morro hacia arriba y la cabina mirando a la cámara
        estudio = new GameObject("EstudioCentella");
        estudio.transform.position = new Vector3(5000f + (estudios++ % 20) * 60f, -5000f, 0f);
        GameObject modelo = Object.Instantiate(rec.naveCentella, estudio.transform);
        modelo.transform.localPosition = Vector3.zero;
        modelo.transform.localRotation = Quaternion.Euler(90f, 180f, 0f);
        modelo.transform.localScale = Vector3.one;
        foreach (Collider c in modelo.GetComponentsInChildren<Collider>(true)) Object.Destroy(c);

        Bounds b = new Bounds(modelo.transform.position, Vector3.zero);
        bool hay = false;
        foreach (Renderer r in modelo.GetComponentsInChildren<Renderer>(true))
        {
            if (r is ParticleSystemRenderer) continue;
            if (!hay) { b = r.bounds; hay = true; } else b.Encapsulate(r.bounds);
        }
        float radio = Mathf.Max(b.extents.x, b.extents.y) * 1.35f; // un poco de margen para el fuego
        if (!hay || radio < 0.01f) radio = 1f;

        Camera cam = new GameObject("CamaraCentella").AddComponent<Camera>();
        cam.transform.SetParent(estudio.transform, false);
        cam.transform.position = b.center + Vector3.back * (radio * 8f);
        cam.transform.rotation = Quaternion.identity;
        cam.orthographic = true;
        cam.orthographicSize = radio;
        cam.nearClipPlane = 0.01f;
        cam.farClipPlane = radio * 20f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
        cam.targetTexture = rt;

        // Luz propia para que se vea igual en cualquier escena
        Light luz = new GameObject("LuzCentella").AddComponent<Light>();
        luz.transform.SetParent(estudio.transform, false);
        luz.type = LightType.Directional;
        luz.transform.rotation = Quaternion.Euler(35f, 25f, 0f);
        luz.intensity = 1.2f;

        n.fuegos = modelo.GetComponentsInChildren<ParticleSystem>(true);
        n.emisionBase = new float[n.fuegos.Length];
        for (int i = 0; i < n.fuegos.Length; i++)
        {
            ParticleSystem.MainModule main = n.fuegos[i].main;
            main.useUnscaledTime = true; // el fuego sigue vivo aunque el juego esté en pausa
            n.emisionBase[i] = n.fuegos[i].emission.rateOverTimeMultiplier;
        }
        n.raiz.gameObject.AddComponent<Vista3D>().Preparar(estudio, rt);
        return n;
    }

    // Llama que parpadea; 'fuerza' 0 = apagada
    public static void Llama(Nave n, float fuerza)
    {
        if (n != null && n.llama == null && n.fuegos != null)
        {
            for (int i = 0; i < n.fuegos.Length; i++)
            {
                if (n.fuegos[i] == null) continue;
                ParticleSystem.EmissionModule em = n.fuegos[i].emission;
                em.rateOverTimeMultiplier = n.emisionBase[i] * Mathf.Clamp01(fuerza) * 1.3f;
            }
            return;
        }
        if (n == null || n.llama == null) return;
        float t = Time.unscaledTime;
        float parpadeo = 0.85f + 0.15f * Mathf.Sin(t * 37f) + 0.08f * Mathf.Sin(t * 61f);
        n.llama.rectTransform.localScale = new Vector3(1f, fuerza * parpadeo, 1f);
        n.llamaInterior.rectTransform.localScale = new Vector3(1f, fuerza * (parpadeo + 0.05f), 1f);
        Color c = n.llama.color; c.a = 0.95f * Mathf.Clamp01(fuerza * 1.5f); n.llama.color = c;
        c = n.llamaInterior.color; c.a = Mathf.Clamp01(fuerza * 1.5f); n.llamaInterior.color = c;
    }

    public static float SalidaRebote(float x)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
    }
}

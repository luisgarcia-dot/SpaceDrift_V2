using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Random = UnityEngine.Random;
using Object = UnityEngine.Object;

// Da vida a la pantalla de inicio SIN cambiar su diseño:
//  - El fondo rellena toda la pantalla y se mueve un poco con el ratón; estrellas que parpadean y fugaces.
//  - Entrada animada del título y los botones; el título flota y le pasa un brillo de vez en cuando.
//  - La nave Centella cruza la pantalla a la deriva de vez en cuando.
//  - Botones que crecen, se iluminan y suenan; también se usan con WASD/flechas + ENTER.
//  - JUGAR, INSTRUCCIONES...: "páginas" con el MISMO estilo que el menú (título grande y botones iguales),
//    que sustituyen al menú con una animación en lugar de taparlo con un panel.
// Lo añade EscenasVivas al cargar la escena PantallaInicio.
public class MenuVivo : MonoBehaviour
{
    public static MenuVivo Instancia { get; private set; }
    // El fondo del menú, para usarlo también en el lore
    public static Texture TexturaFondo { get; private set; }

    private Canvas canvas;
    private RectTransform raiz, capaCielo;
    private RawImage fondo;
    private readonly List<RectTransform> titulos = new List<RectTransform>();
    private readonly List<Vector2> posTitulos = new List<Vector2>();
    private readonly List<Color> coloresTitulos = new List<Color>();
    private readonly List<Button> botones = new List<Button>();
    private readonly List<Vector2> posBotones = new List<Vector2>();
    private readonly List<Vector3> escalasBotones = new List<Vector3>();
    private List<Image> estrellas;
    private Vector2 mitad;
    private bool animando = true, menuVisible = true;
    private float siguienteFugaz, siguienteNave, siguienteBrillo;
    private RectTransform pagina;
    private Vector2 suavizadoRaton;

    private void Awake() { Instancia = this; }
    private void OnDestroy() { if (Instancia == this) Instancia = null; }

    private void Start()
    {
        try { Preparar(); }
        catch (Exception e)
        {
            Debug.LogException(e);
            if (canvas != null) MostrarMenuYa(); // el menú se ve igual, aunque sin animaciones
            return;
        }
        StartCoroutine(EntrarMenu(true));
    }

    private void Preparar()
    {
        UIVivo.Fuente(); // se queda guardada para el lore y la partida
        Button cualquiera = FindAnyObjectByType<Button>();
        canvas = cualquiera != null ? cualquiera.GetComponentInParent<Canvas>().rootCanvas : FindAnyObjectByType<Canvas>();
        if (canvas == null) { enabled = false; return; }
        raiz = canvas.GetComponent<RectTransform>();
        mitad = raiz.rect.size * 0.5f;

        // Fondo: la imagen más grande del canvas, ajustada para rellenar TODA la pantalla (con margen para moverla)
        foreach (RawImage r in canvas.GetComponentsInChildren<RawImage>(true))
        {
            Vector2 a = Vector2.Scale(r.rectTransform.rect.size, r.rectTransform.lossyScale);
            Vector2 b = fondo != null ? Vector2.Scale(fondo.rectTransform.rect.size, fondo.rectTransform.lossyScale) : Vector2.zero;
            if (fondo == null || a.x * a.y > b.x * b.y) fondo = r;
        }
        if (fondo != null)
        {
            TexturaFondo = fondo.texture;
            UIVivo.CubrirPantalla(fondo, raiz, 1.08f, Vector2.zero);
        }

        // Capa de cielo (estrellas, fugaces y la nave) justo encima del fondo
        capaCielo = UIVivo.Rect("CieloVivo", canvas.transform);
        UIVivo.Llenar(capaCielo);
        Transform hermano = fondo != null ? fondo.transform : null;
        while (hermano != null && hermano.parent != canvas.transform) hermano = hermano.parent;
        capaCielo.SetSiblingIndex(hermano != null ? hermano.GetSiblingIndex() + 1 : 0);
        estrellas = UIVivo.Estrellas(capaCielo, 45, mitad);

        // Título
        foreach (TMP_Text t in canvas.GetComponentsInChildren<TMP_Text>(true))
        {
            if (t.GetComponentInParent<Button>() != null || !t.gameObject.name.StartsWith("Titulo")) continue;
            titulos.Add(t.rectTransform);
            posTitulos.Add(t.rectTransform.anchoredPosition);
            coloresTitulos.Add(t.color);
        }

        // Botones, de arriba a abajo
        botones.AddRange(canvas.GetComponentsInChildren<Button>(true));
        botones.Sort((a, b) => b.transform.position.y.CompareTo(a.transform.position.y));
        foreach (Button b in botones)
        {
            posBotones.Add(b.GetComponent<RectTransform>().anchoredPosition);
            escalasBotones.Add(b.transform.localScale);
            if (b.GetComponent<BotonVivo>() == null) b.gameObject.AddComponent<BotonVivo>();
        }

        siguienteFugaz = Time.unscaledTime + 2f;
        siguienteNave = Time.unscaledTime + 3.5f;
        siguienteBrillo = Time.unscaledTime + 2.5f;
    }

    // ======================= ENTRAR / SALIR DEL MENÚ =======================

    private void MostrarMenuYa()
    {
        StopAllCoroutines();
        for (int i = 0; i < titulos.Count; i++) { titulos[i].anchoredPosition = posTitulos[i]; Alfa(titulos[i], 1f); }
        for (int i = 0; i < botones.Count; i++)
        {
            if (botones[i] == null) continue;
            botones[i].GetComponent<RectTransform>().anchoredPosition = posBotones[i];
            GrupoAlfa(botones[i], 1f);
            GrupoBloquea(botones[i], true);
            botones[i].interactable = true;
        }
        animando = false;
        menuVisible = true;
    }

    private IEnumerator EntrarMenu(bool conTitulo)
    {
        inicioAnimacion = Time.unscaledTime;
        animando = true;
        menuVisible = true;
        if (conTitulo)
        {
            for (int i = 0; i < titulos.Count; i++) { titulos[i].anchoredPosition = posTitulos[i] + Vector2.up * 320f; Alfa(titulos[i], 0f); }
            float dur = 0.75f;
            for (float t = 0f; t < dur + 0.12f * (titulos.Count - 1); t += Time.unscaledDeltaTime)
            {
                for (int i = 0; i < titulos.Count; i++)
                {
                    float k = Mathf.Clamp01((t - i * 0.12f) / dur);
                    titulos[i].anchoredPosition = posTitulos[i] + Vector2.up * 320f * (1f - UIVivo.SalidaRebote(k));
                    Alfa(titulos[i], Mathf.Clamp01(k * 2.5f));
                }
                yield return null;
            }
        }
        foreach (Button b in botones) b.interactable = true;
        yield return Escalonar(botones, posBotones, true);
        animando = false;
    }

    private IEnumerator SalirMenu()
    {
        animando = true;
        menuVisible = false;
        foreach (Button b in botones) b.interactable = false;
        StartCoroutine(Escalonar(botones, posBotones, false));
        for (float t = 0f; t < 0.3f; t += Time.unscaledDeltaTime)
        {
            float k = t / 0.3f;
            for (int i = 0; i < titulos.Count; i++)
            {
                titulos[i].anchoredPosition = posTitulos[i] + Vector2.up * 200f * k * k;
                Alfa(titulos[i], 1f - k);
            }
            yield return null;
        }
        for (int i = 0; i < titulos.Count; i++) Alfa(titulos[i], 0f);
        yield return Esperar(0.15f);
    }

    // Botones entrando (desde abajo, con rebote) o saliendo, uno detrás de otro
    private static IEnumerator Escalonar(List<Button> lista, List<Vector2> posiciones, bool entrar)
    {
        float dur = entrar ? 0.5f : 0.25f, paso = entrar ? 0.09f : 0.05f;
        for (float t = 0f; t < dur + paso * lista.Count; t += Time.unscaledDeltaTime)
        {
            for (int i = 0; i < lista.Count; i++)
            {
                if (lista[i] == null) continue;
                float k = Mathf.Clamp01((t - i * paso) / dur);
                float desplaz = entrar ? (1f - UIVivo.SalidaRebote(k)) : k * k;
                lista[i].GetComponent<RectTransform>().anchoredPosition = posiciones[i] + Vector2.down * 260f * desplaz;
                GrupoAlfa(lista[i], entrar ? Mathf.Clamp01(k * 2f) : 1f - k);
                GrupoBloquea(lista[i], entrar);
            }
            yield return null;
        }
        for (int i = 0; i < lista.Count; i++)
        {
            if (lista[i] == null) continue;
            lista[i].GetComponent<RectTransform>().anchoredPosition = posiciones[i];
            GrupoAlfa(lista[i], entrar ? 1f : 0f);
        }
    }

    // ======================= CADA FOTOGRAMA =======================

    private float inicioAnimacion;

    private void Update()
    {
        if (canvas == null) return;
        float t = Time.unscaledTime;

        // Vigilante: si una animación se ha quedado a medias (por un error), se enseña el menú tal cual
        if (animando && menuVisible && actual == null && t - inicioAnimacion > 5f) MostrarMenuYa();
        UIVivo.Parpadear(estrellas);

        // Fondo: siempre rellenando toda la pantalla, con una deriva lenta, un leve "respirar" y algo de movimiento con el ratón
        if (Mouse.current != null)
        {
            Vector2 raton = Mouse.current.position.ReadValue();
            Vector2 norm = new Vector2(raton.x / Mathf.Max(1f, Screen.width) - 0.5f, raton.y / Mathf.Max(1f, Screen.height) - 0.5f);
            suavizadoRaton = Vector2.Lerp(suavizadoRaton, Vector2.ClampMagnitude(norm, 0.7f), 1f - Mathf.Exp(-3f * Time.unscaledDeltaTime));
        }
        Vector2 deriva = new Vector2(Mathf.Sin(t * 0.07f) * 24f, Mathf.Sin(t * 0.05f + 1.3f) * 12f);
        UIVivo.CubrirPantalla(fondo, raiz, 1.09f + 0.015f * Mathf.Sin(t * 0.2f), deriva - suavizadoRaton * 26f);
        capaCielo.anchoredPosition = deriva * 0.5f - suavizadoRaton * 14f;

        // Título flotando + brillo (solo con el menú a la vista)
        if (!animando && menuVisible)
        {
            bool brilla = t >= siguienteBrillo;
            float k = brilla ? Mathf.Clamp01((t - siguienteBrillo) / 0.5f) : 0f;
            if (brilla && k >= 1f) siguienteBrillo = t + Random.Range(3.5f, 5.5f);
            for (int i = 0; i < titulos.Count; i++)
            {
                titulos[i].anchoredPosition = posTitulos[i] + new Vector2(0f, Mathf.Sin(t * 1.4f + i * 0.9f) * 7f);
                titulos[i].localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 0.9f + i) * 1.2f);
                float luz = Mathf.Sin(Mathf.Clamp01(k * 2f - i * 0.6f) * Mathf.PI);
                TMP_Text tx = titulos[i].GetComponent<TMP_Text>();
                if (tx != null) tx.color = Color.Lerp(coloresTitulos[i], Color.white, luz * 0.6f);
            }
        }

        if (t >= siguienteFugaz) { siguienteFugaz = t + Random.Range(2.5f, 6f); StartCoroutine(UIVivo.EstrellaFugaz(capaCielo, mitad)); }
        if (t >= siguienteNave) { siguienteNave = t + Random.Range(10f, 15f); StartCoroutine(NaveCruzando()); }

        Teclado();
    }

    private void Teclado()
    {
        Keyboard k = Keyboard.current;
        EventSystem es = EventSystem.current;
        if (k == null || es == null) return;
        bool mueve = k.wKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame
                  || k.aKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame || k.leftArrowKey.wasPressedThisFrame || k.rightArrowKey.wasPressedThisFrame;
        GameObject sel = es.currentSelectedGameObject;
        if (mueve && (sel == null || !sel.activeInHierarchy || (sel.GetComponent<Selectable>() != null && !sel.GetComponent<Selectable>().IsInteractable())))
        {
            Button primero = PrimerBoton();
            if (primero != null) es.SetSelectedGameObject(primero.gameObject);
        }
        if (pagina != null && !animando && k.escapeKey.wasPressedThisFrame) VolverAlMenu();
    }

    private Button PrimerBoton()
    {
        if (pagina != null) { Button b = pagina.GetComponentInChildren<Button>(); if (b != null) return b; }
        foreach (Button b in botones) if (b != null && b.IsInteractable()) return b;
        return null;
    }

    private IEnumerator NaveCruzando()
    {
        bool izq = Random.value < 0.5f;
        UIVivo.Nave n = UIVivo.DibujarNave(capaCielo, Random.Range(60f, 85f));
        float y = Random.Range(-mitad.y * 0.75f, mitad.y * 0.75f);
        float desde = izq ? -mitad.x - 120f : mitad.x + 120f, hasta = -desde;
        float dur = Random.Range(9f, 13f), deriva = Random.Range(-25f, 25f);
        for (float t = 0f; t < dur && n.raiz != null; t += Time.unscaledDeltaTime)
        {
            float k = t / dur;
            n.raiz.anchoredPosition = new Vector2(Mathf.Lerp(desde, hasta, k), y + Mathf.Sin(t * 1.2f) * 14f + k * deriva);
            n.raiz.localRotation = Quaternion.Euler(0f, 0f, (izq ? -90f : 90f) + Mathf.Sin(t * 0.8f) * 8f);
            UIVivo.Llama(n, 0.6f + 0.25f * Mathf.Sin(t * 3f));
            yield return null;
        }
        if (n.raiz != null) Destroy(n.raiz.gameObject);
    }

    // ======================= PÁGINAS (mismo estilo que el menú) =======================

    private class Pagina
    {
        public RectTransform raiz;
        public readonly List<Button> botones = new List<Button>();
        public readonly List<Vector2> posiciones = new List<Vector2>();
        public readonly List<RectTransform> titulos = new List<RectTransform>();
        public readonly List<Vector2> posTitulos = new List<Vector2>();
        public CanvasGroup contenido;
    }

    private Pagina actual;

    // Cambia el menú (o la página que haya) por otra página, con animación
    private void IrA(Action<Pagina> construir)
    {
        if (animando) return;
        StartCoroutine(CambiarPagina(construir));
    }

    private IEnumerator CambiarPagina(Action<Pagina> construir)
    {
        if (menuVisible) yield return SalirMenu();
        else if (actual != null) yield return SalirPagina(actual);

        animando = true;
        Pagina p = new Pagina();
        p.raiz = UIVivo.Rect("Pagina", canvas.transform);
        UIVivo.Llenar(p.raiz);
        RectTransform cont = UIVivo.Rect("Contenido", p.raiz);
        UIVivo.Llenar(cont);
        p.contenido = cont.gameObject.AddComponent<CanvasGroup>();
        pagina = p.raiz;
        actual = p;
        construir(p);

        // Entrada: el título cae, el contenido aparece y los botones suben
        foreach (RectTransform t in p.titulos) t.anchoredPosition += Vector2.up * 260f;
        p.contenido.alpha = 0f;
        foreach (Button b in p.botones) GrupoAlfa(b, 0f);
        float dur = 0.6f;
        for (float t = 0f; t < dur; t += Time.unscaledDeltaTime)
        {
            float k = t / dur;
            for (int i = 0; i < p.titulos.Count; i++)
            {
                p.titulos[i].anchoredPosition = p.posTitulos[i] + Vector2.up * 260f * (1f - UIVivo.SalidaRebote(k));
                Alfa(p.titulos[i], Mathf.Clamp01(k * 2.5f));
            }
            p.contenido.alpha = Mathf.Clamp01(k * 1.6f - 0.3f);
            p.contenido.transform.localScale = Vector3.one * Mathf.Lerp(0.95f, 1f, UIVivo.SalidaRebote(k));
            yield return null;
        }
        p.contenido.alpha = 1f;
        p.contenido.transform.localScale = Vector3.one;
        yield return Escalonar(p.botones, p.posiciones, true);
        if (p.botones.Count > 0 && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(p.botones[0].gameObject);
        animando = false;
    }

    private IEnumerator SalirPagina(Pagina p)
    {
        animando = true;
        foreach (Button b in p.botones) b.interactable = false;
        StartCoroutine(Escalonar(p.botones, p.posiciones, false));
        for (float t = 0f; t < 0.3f; t += Time.unscaledDeltaTime)
        {
            float k = t / 0.3f;
            for (int i = 0; i < p.titulos.Count; i++) { p.titulos[i].anchoredPosition = p.posTitulos[i] + Vector2.up * 200f * k * k; Alfa(p.titulos[i], 1f - k); }
            p.contenido.alpha = 1f - k;
            yield return null;
        }
        yield return Esperar(0.12f);
        Destroy(p.raiz.gameObject);
        if (actual == p) { actual = null; pagina = null; }
    }

    private void VolverAlMenu()
    {
        if (animando || actual == null) return;
        StartCoroutine(VolverRutina());
    }

    private IEnumerator VolverRutina()
    {
        yield return SalirPagina(actual);
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        yield return EntrarMenu(true);
    }

    // Título de página con el mismo estilo que "SPACE DRIFT" (copia del título del menú)
    private void Titulo(Pagina p, string texto, float y)
    {
        if (titulos.Count == 0) { p.titulos.Add(UIVivo.Texto(p.raiz, texto, 110f, UIVivo.Azul, new Vector2(0f, y), new Vector2(1700f, 160f)).rectTransform); p.posTitulos.Add(new Vector2(0f, y)); return; }
        GameObject go = Instantiate(titulos[0].gameObject, p.raiz);
        go.name = "TituloPagina";
        TMP_Text t = go.GetComponent<TMP_Text>();
        float tam = t.fontSize;
        t.text = texto;
        t.color = coloresTitulos[0];
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.enableAutoSizing = true; t.fontSizeMax = tam; t.fontSizeMin = tam * 0.4f;
        RectTransform rt = t.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.localRotation = Quaternion.identity;
        rt.sizeDelta = new Vector2(1700f, Mathf.Max(rt.sizeDelta.y, tam * 1.3f));
        rt.anchoredPosition = new Vector2(0f, y);
        p.titulos.Add(rt);
        p.posTitulos.Add(rt.anchoredPosition);
    }

    // Copia uno de los botones del menú (mismo estilo) con otro texto
    private Button Boton(Pagina p, int indice, string texto, Vector2 pos, float escala, Color? color, Action alPulsar)
    {
        Button original = botones[Mathf.Clamp(indice, 0, botones.Count - 1)];
        GameObject go = Instantiate(original.gameObject, original.transform.parent);
        go.transform.SetParent(p.raiz, true);
        go.name = "Boton_" + texto;
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        Button b = go.GetComponent<Button>();
        b.onClick = new Button.ButtonClickedEvent();
        b.onClick.AddListener(() => { if (!animando) alPulsar(); });
        b.interactable = true;
        // Mismo tamaño que los botones del menú (su escala original), multiplicado por 'escala'
        Vector3 escalaOriginal = escalasBotones.Count > 0 ? escalasBotones[Mathf.Clamp(indice, 0, escalasBotones.Count - 1)] : Vector3.one;
        BotonVivo bv = go.GetComponent<BotonVivo>();
        if (bv != null) bv.PonerEscalaBase(escalaOriginal * escala); else go.transform.localScale = escalaOriginal * escala;
        RectTransform rtOriginal = original.GetComponent<RectTransform>();
        rt.sizeDelta = rtOriginal.sizeDelta;
        TMP_Text tx = go.GetComponentInChildren<TMP_Text>(true);
        if (tx != null) tx.text = texto;
        if (color.HasValue && b.targetGraphic != null) b.targetGraphic.color = color.Value;
        p.botones.Add(b);
        p.posiciones.Add(pos);
        return b;
    }

    private Vector2 PosBoton(int i) => posBotones.Count > 0 ? posBotones[Mathf.Clamp(i, 0, posBotones.Count - 1)] : new Vector2(0f, -100f * i);
    private float YTitulo => posTitulos.Count > 0 ? posTitulos[0].y : mitad.y * 0.45f;

    // Tarjeta semitransparente para que el texto se lea sobre el fondo
    private static RectTransform Tarjeta(Pagina p, Vector2 pos, Vector2 tam)
    {
        Image im = UIVivo.Imagen("Tarjeta", p.contenido.transform, SpritesRuntime.Rectangulo(), new Color(0.04f, 0.02f, 0.1f, 0.72f), pos, tam);
        Outline o = im.gameObject.AddComponent<Outline>();
        o.effectColor = new Color(0.55f, 0.45f, 1f, 0.6f); o.effectDistance = new Vector2(3f, -3f);
        return im.rectTransform;
    }

    // ----- JUGAR: 1 o 2 jugadores -----

    public void AbrirSelector() { IrA(ConstruirSelector); }

    private void ConstruirSelector(Pagina p)
    {
        Titulo(p, "MODO DE JUEGO", YTitulo);
        UIVivo.Texto(p.contenido.transform, "Elige cómo vais a jugar", 34f, Color.white, new Vector2(0f, YTitulo - 95f), new Vector2(1200f, 50f));
        Vector2 b0 = PosBoton(0), b1 = PosBoton(1), b3 = PosBoton(3);
        Boton(p, 0, "1 JUGADOR", b0, 1f, null, () => Empezar(false));
        Boton(p, 1, "2 JUGADORES", b1, 1f, UIVivo.Naranja, () => IrA(ConstruirControlesDos));
        float ancho = botones.Count > 0 ? botones[0].GetComponent<RectTransform>().rect.width : 380f;
        TextMeshProUGUI d1 = UIVivo.Texto(p.contenido.transform, "WASD + ratón", 28f, Color.white, b0 + new Vector2(ancho * 0.5f + 40f, 0f), new Vector2(420f, 50f));
        TextMeshProUGUI d2 = UIVivo.Texto(p.contenido.transform, "Dos naves, un teclado", 28f, Color.white, b1 + new Vector2(ancho * 0.5f + 40f, 0f), new Vector2(420f, 50f));
        d1.alignment = d2.alignment = TextAlignmentOptions.Left;
        d1.rectTransform.pivot = d2.rectTransform.pivot = new Vector2(0f, 0.5f);
        Boton(p, 3, "VOLVER", b3, 1f, null, VolverAlMenu);
    }

    private void ConstruirControlesDos(Pagina p)
    {
        float yt = YTitulo + 70f;
        Titulo(p, "2 JUGADORES", yt);
        float arriba = yt - 95f, abajo = PosBoton(3).y + 70f;
        float alto = arriba - abajo, centro = (arriba + abajo) * 0.5f;
        Tarjeta(p, new Vector2(-440f, centro), new Vector2(780f, alto));
        Tarjeta(p, new Vector2(440f, centro), new Vector2(780f, alto));
        Transform c = p.contenido.transform;
        float y0 = arriba - 55f, paso = (alto - 110f) / 3.4f;

        UIVivo.Texto(c, "NAVE 1", 46f, UIVivo.Azul, new Vector2(-440f, y0), new Vector2(700f, 60f));
        Fila(c, new Vector2(-440f, y0 - paso), UIVivo.Azul, "mover", "W", "A", "S", "D");
        Fila(c, new Vector2(-440f, y0 - paso * 2f), UIVivo.Azul, "disparar", "ESPACIO");
        Fila(c, new Vector2(-440f, y0 - paso * 3f), UIVivo.Azul, "habilidad", "E");

        UIVivo.Texto(c, "NAVE 2", 46f, UIVivo.Naranja, new Vector2(440f, y0), new Vector2(700f, 60f));
        Fila(c, new Vector2(440f, y0 - paso), UIVivo.Naranja, "mover", "FLECHAS");
        Fila(c, new Vector2(440f, y0 - paso * 2f), UIVivo.Naranja, "apuntar y disparar", "RATÓN", "CLIC");
        Fila(c, new Vector2(440f, y0 - paso * 3f), UIVivo.Naranja, "habilidad", "CLIC DER.");

        UIVivo.Texto(c, "Vidas compartidas · si una nave cae, la otra tiene 6 s para tocarla", 28f, UIVivo.Ambar, new Vector2(0f, abajo - 5f), new Vector2(1700f, 44f));

        Vector2 b3 = PosBoton(3);
        Boton(p, 0, "A JUGAR", b3 + new Vector2(-260f, -40f), 0.9f, null, () => Empezar(true));
        Boton(p, 3, "VOLVER", b3 + new Vector2(260f, -40f), 0.9f, null, () => IrA(ConstruirSelector));
    }

    private void Empezar(bool dos)
    {
        ModoJuego.DosJugadores = dos;
        ModoJuego.ElegidoEnMenu = true;
        animando = true;
        if (actual != null) foreach (Button b in actual.botones) b.interactable = false;
        Fundido.CargarEscena("ProyectoGuardado");
    }

    // ----- INSTRUCCIONES -----

    public void AbrirInstrucciones() { IrA(ConstruirInstrucciones); }

    private void ConstruirInstrucciones(Pagina p)
    {
        float yt = YTitulo + 70f;
        Titulo(p, "INSTRUCCIONES", yt);
        float arriba = yt - 95f, abajo = PosBoton(3).y + 70f;
        Tarjeta(p, new Vector2(0f, (arriba + abajo) * 0.5f), new Vector2(1720f, arriba - abajo));
        Transform c = p.contenido.transform;
        float y = arriba - 50f;

        UIVivo.Texto(c, "La Centella está a la deriva. Aguanta las oleadas de anomalías hasta que llegue el rescate.", 30f, Color.white, new Vector2(0f, y), new Vector2(1650f, 50f));
        UIVivo.Texto(c, "1 JUGADOR", 36f, UIVivo.Azul, new Vector2(0f, y - 70f), new Vector2(700f, 50f));
        RectTransform f = UIVivo.Fila(c, new Vector2(0f, y - 130f));
        Grupo(f, UIVivo.Azul, "mover", "W", "A", "S", "D");
        Grupo(f, UIVivo.Azul, "apuntar", "RATÓN");
        Grupo(f, UIVivo.Azul, "disparar", "CLIC");
        Grupo(f, UIVivo.Azul, "habilidad", "E");

        UIVivo.Texto(c, "2 JUGADORES", 36f, UIVivo.Naranja, new Vector2(0f, y - 205f), new Vector2(700f, 50f));
        RectTransform f1 = UIVivo.Fila(c, new Vector2(0f, y - 265f));
        UIVivo.Etiqueta(f1, "Nave 1:", UIVivo.Azul);
        Grupo(f1, UIVivo.Azul, "mover", "W", "A", "S", "D");
        Grupo(f1, UIVivo.Azul, "disparar", "ESPACIO");
        Grupo(f1, UIVivo.Azul, "habilidad", "E");
        RectTransform f2 = UIVivo.Fila(c, new Vector2(0f, y - 345f));
        UIVivo.Etiqueta(f2, "Nave 2:", UIVivo.Naranja);
        Grupo(f2, UIVivo.Naranja, "mover", "FLECHAS");
        Grupo(f2, UIVivo.Naranja, "apuntar y disparar", "RATÓN", "CLIC");
        Grupo(f2, UIVivo.Naranja, "habilidad", "CLIC DER.");

        UIVivo.Texto(c, "Mantén el disparo para un <color=#F2C230>tiro potente</color> · No te quedes quieto · Gasta la <color=#F2C230>chatarra</color> con el mercader",
            27f, Color.white, new Vector2(0f, abajo + 35f), new Vector2(1650f, 44f));

        Boton(p, 3, "ENTENDIDO", PosBoton(3) + new Vector2(0f, -40f), 0.9f, null, VolverAlMenu);
    }

    private static void Fila(Transform padre, Vector2 pos, Color color, string etiqueta, params string[] teclas)
    {
        Grupo(UIVivo.Fila(padre, pos), color, etiqueta, teclas);
    }

    private static void Grupo(RectTransform fila, Color color, string etiqueta, params string[] teclas)
    {
        foreach (string t in teclas) UIVivo.Tecla(fila, t, color);
        UIVivo.Etiqueta(fila, etiqueta, Color.white, 28f);
    }

    // ======================= AYUDAS =======================

    private static IEnumerator Esperar(float s) { for (float t = 0f; t < s; t += Time.unscaledDeltaTime) yield return null; }

    private static void Alfa(RectTransform rt, float a)
    {
        TMP_Text t = rt.GetComponent<TMP_Text>();
        if (t != null) t.alpha = a;
    }

    private static CanvasGroup GrupoDe(Component c)
    {
        CanvasGroup g = c.GetComponent<CanvasGroup>();
        if (g == null) g = c.gameObject.AddComponent<CanvasGroup>();
        return g;
    }

    private static void GrupoAlfa(Component c, float a) { GrupoDe(c).alpha = a; }
    private static void GrupoBloquea(Component c, bool si) { CanvasGroup g = GrupoDe(c); g.blocksRaycasts = si; }
}

using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Pantalla de DERROTA: sale cuando la nave se queda sin vidas (en la oleada 3 hay reintento propio).
// Muestra dónde ha caído la Centella y los datos de la partida, con dos botones:
//  - REINTENTAR: vuelve a empezar la parte en la que has caído (oleada 1 o oleada 2).
//  - MENÚ PRINCIPAL: vuelve a la pantalla de inicio.
// La crea sola el GestorPartida (no hace falta montarla en la escena).
public class PantallaDerrota : MonoBehaviour
{
    public static bool Visible { get; private set; }

    private GestorPartida partida;
    private Canvas canvas;
    private CanvasGroup grupo;
    private RectTransform panel;
    private TextMeshProUGUI titulo, subtitulo, datos;
    private Button botonReintentar, botonMenu;

    public void Preparar(GestorPartida p) { partida = p; }

    public void Mostrar(string dondeHaCaido)
    {
        StopAllCoroutines();
        StartCoroutine(Aparecer(dondeHaCaido));
    }

    public void Ocultar()
    {
        StopAllCoroutines();
        Visible = false;
        if (canvas != null) canvas.gameObject.SetActive(false);
    }

    private IEnumerator Aparecer(string donde)
    {
        Visible = true;
        // Un momento para ver la explosión de la nave
        for (float t = 0f; t < 1.3f; t += Time.unscaledDeltaTime) yield return null;
        Time.timeScale = 0f;
        Construir();
        canvas.gameObject.SetActive(true);

        float tiempo = EstadisticasPartida.Tiempo;
        int minutos = Mathf.FloorToInt(tiempo / 60f), segundos = Mathf.FloorToInt(tiempo % 60f);
        subtitulo.text = "La Centella ha caído en " + donde;
        datos.text =
            "Tiempo<pos=58%>" + minutos + ":" + segundos.ToString("00") + "\n" +
            "Precisión<pos=58%>" + Mathf.RoundToInt(EstadisticasPartida.Precision * 100f) + " %\n" +
            "Puntos<pos=58%>" + EstadisticasPartida.Puntos;

        // Entrada: fundido rojo oscuro y el título cae con rebote
        grupo.alpha = 0f;
        grupo.interactable = grupo.blocksRaycasts = false;
        Fundido.Sonar(Fundido.Generar("Derrota", 0.6f, 300f, 90f), 1f, 0.6f);
        for (float t = 0f; t < 0.7f; t += Time.unscaledDeltaTime)
        {
            float k = t / 0.7f;
            grupo.alpha = Mathf.Clamp01(k * 1.8f);
            titulo.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.8f, 1f, UIVivo.SalidaRebote(k));
            panel.localScale = Vector3.one * Mathf.Lerp(0.9f, 1f, UIVivo.SalidaRebote(k));
            yield return null;
        }
        grupo.alpha = 1f;
        titulo.rectTransform.localScale = Vector3.one;
        panel.localScale = Vector3.one;
        grupo.interactable = grupo.blocksRaycasts = true;
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(botonReintentar.gameObject);

        // El título late mientras espera
        while (Visible)
        {
            titulo.rectTransform.localScale = Vector3.one * (1f + 0.02f * Mathf.Sin(Time.unscaledTime * 3f));
            yield return null;
        }
    }

    private void Reintentar()
    {
        if (!Visible) return;
        Ocultar();
        Time.timeScale = 1f;
        if (partida != null) partida.Reintentar();
    }

    private void MenuPrincipal()
    {
        if (!Visible) return;
        Visible = false;
        grupo.interactable = false;
        Fundido.CargarEscena("PantallaInicio");
    }

    // ----- Interfaz (se crea por código la primera vez) -----

    private void Construir()
    {
        if (canvas != null) return;
        GameObject go = new GameObject("PantallaDerrota", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
        go.transform.SetParent(transform, false);
        canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 70;
        CanvasScaler cs = go.GetComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920, 1080);
        cs.matchWidthOrHeight = 0.5f;
        grupo = go.GetComponent<CanvasGroup>();

        // Fondo: oscuro con tinte rojo
        RectTransform fondo = UIVivo.Rect("Fondo", go.transform);
        UIVivo.Llenar(fondo);
        fondo.gameObject.AddComponent<Image>().color = new Color(0.12f, 0.01f, 0.03f, 0.82f);

        titulo = UIVivo.Texto(go.transform, "GAME OVER", 150f, new Color(1f, 0.28f, 0.25f), new Vector2(0f, 300f), new Vector2(1600f, 190f));
        subtitulo = UIVivo.Texto(go.transform, "", 40f, Color.white, new Vector2(0f, 185f), new Vector2(1600f, 60f));

        panel = UIVivo.Rect("Panel", go.transform);
        panel.anchoredPosition = new Vector2(0f, -10f);
        Image caja = UIVivo.Imagen("Caja", panel, SpritesRuntime.Rectangulo(), new Color(0.05f, 0.02f, 0.08f, 0.85f), Vector2.zero, new Vector2(700f, 250f));
        Outline o = caja.gameObject.AddComponent<Outline>();
        o.effectColor = new Color(1f, 0.3f, 0.28f, 0.7f); o.effectDistance = new Vector2(4f, -4f);
        datos = UIVivo.Texto(panel, "", 40f, Color.white, Vector2.zero, new Vector2(560f, 220f));
        datos.alignment = TextAlignmentOptions.Left;

        botonReintentar = CrearBoton(go.transform, "REINTENTAR", new Color(0.18f, 0.36f, 0.9f), new Vector2(-260f, -260f));
        botonMenu = CrearBoton(go.transform, "MENÚ PRINCIPAL", new Color(0.88f, 0.2f, 0.15f), new Vector2(260f, -260f));
        botonReintentar.onClick.AddListener(Reintentar);
        botonMenu.onClick.AddListener(MenuPrincipal);

        TextMeshProUGUI ayuda = UIVivo.Texto(go.transform, "Cada derrota también cuenta: ¡la Centella no se rinde!", 28f, new Color(1f, 1f, 1f, 0.6f), new Vector2(0f, -380f), new Vector2(1400f, 44f));
        ayuda.fontStyle = FontStyles.Italic;
        canvas.gameObject.SetActive(false);
    }

    // Botón con el estilo del menú: rectángulo de color, texto oscuro, borde y animación
    private static Button CrearBoton(Transform padre, string texto, Color color, Vector2 pos)
    {
        RectTransform rt = UIVivo.Rect("Boton_" + texto, padre);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(440f, 90f);
        Image im = rt.gameObject.AddComponent<Image>();
        im.color = color;
        Button b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = im;
        ColorBlock cb = b.colors;
        cb.highlightedColor = new Color(1.1f, 1.1f, 1.1f, 1f);
        cb.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
        cb.selectedColor = new Color(1.1f, 1.1f, 1.1f, 1f);
        b.colors = cb;
        TextMeshProUGUI t = UIVivo.Texto(rt, texto, 46f, new Color(0.16f, 0.14f, 0.2f), Vector2.zero, rt.sizeDelta);
        t.outlineWidth = 0f;
        rt.gameObject.AddComponent<BotonVivo>();
        return b;
    }
}

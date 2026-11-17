using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Vidas de la nave: UN corazón con el número al lado (x3, x5...).
//  - Al perder una: el corazón se hincha, tiembla y destella en blanco.
//  - Al ganar una: salta con un "pop" y el número también.
//  - Con más vidas de las iniciales, el corazón se vuelve dorado; con la última, late deprisa en rojo.
// Si había varios corazones en el HUD, usa el primero y oculta el resto.
public class HUDVidas : MonoBehaviour
{
    [SerializeField] private VidaNave nave;
    [Tooltip("El primero es el corazón que se usa. Si está vacío, usa la primera Image hija.")]
    [SerializeField] private Image[] iconos;
    [Tooltip("Texto del número. Si está vacío, se crea solo al lado del corazón.")]
    [SerializeField] private TMP_Text texto;

    [Header("Colores")]
    [SerializeField] private Color colorLlena = new Color(0.77f, 0.38f, 0.35f, 1f);
    [SerializeField] private Color colorExtra = new Color(0.95f, 0.76f, 0.19f, 1f);   // con vidas acumuladas, dorado
    [SerializeField] private Color colorVacia = new Color(0.25f, 0.2f, 0.3f, 0.55f);
    [SerializeField] private Color colorUltima = new Color(1f, 0.22f, 0.25f, 1f);

    [Header("Animación")]
    [SerializeField] private float escalaPop = 1.5f;
    [SerializeField] private float duracion = 0.35f;
    [SerializeField] private float intensidadTemblor = 8f;

    private Image corazon;
    private RectTransform rtCorazon, rtTexto;
    private Vector2 posCorazon;
    private Vector3 escalaCorazon = Vector3.one;
    private int vidas;
    private float pop = 1f, temblor, destello, popTexto = 1f;

    private void Awake()
    {
        if (iconos == null || iconos.Length == 0) iconos = GetComponentsInChildren<Image>(true);
        if (nave == null) nave = FindFirstObjectByType<VidaNave>();
        if (iconos.Length == 0) return;

        corazon = iconos[0];
        for (int i = 1; i < iconos.Length; i++) if (iconos[i] != null) iconos[i].gameObject.SetActive(false);
        rtCorazon = corazon.rectTransform;
        posCorazon = rtCorazon.anchoredPosition;
        escalaCorazon = rtCorazon.localScale;

        if (texto == null) texto = CrearTexto();
        if (texto != null) rtTexto = texto.rectTransform;
    }

    private TMP_Text CrearTexto()
    {
        GameObject go = new GameObject("NumeroVidas", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(rtCorazon.parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rtCorazon.anchorMin; rt.anchorMax = rtCorazon.anchorMax;
        rt.pivot = new Vector2(0f, 0.5f);
        float ancho = rtCorazon.rect.width * Mathf.Abs(rtCorazon.localScale.x);
        float alto = rtCorazon.rect.height * Mathf.Abs(rtCorazon.localScale.y);
        // a la derecha del corazón
        float bordeDerecho = rtCorazon.anchoredPosition.x + ancho * (1f - rtCorazon.pivot.x);
        float centroY = rtCorazon.anchoredPosition.y + alto * (0.5f - rtCorazon.pivot.y);
        rt.anchoredPosition = new Vector2(bordeDerecho + 10f, centroY);
        rt.sizeDelta = new Vector2(160f, alto * 1.2f);

        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        foreach (TMP_Text t in FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (t != tmp && t.font != null && t.font.name.Contains("Lilita")) { tmp.font = t.font; break; }
        tmp.fontSize = Mathf.Max(32f, alto * 0.8f);
        tmp.alignment = TextAlignmentOptions.Left;
        tmp.color = new Color(1f, 0.98f, 0.94f);
        tmp.outlineWidth = 0.25f;
        tmp.outlineColor = new Color32(20, 10, 31, 255);
        tmp.raycastTarget = false;
        return tmp;
    }

    private void OnEnable() { if (nave != null) nave.AlCambiarVida += Actualizar; }
    private void OnDisable() { if (nave != null) nave.AlCambiarVida -= Actualizar; }

    private void Start()
    {
        vidas = nave != null ? nave.Vidas : 3;
        Escribir();
    }

    private void Actualizar(int nuevas)
    {
        if (nuevas < vidas) { temblor = 1f; destello = 1f; pop = 0f; }
        else if (nuevas > vidas) { pop = 0f; }
        popTexto = 0f;
        vidas = nuevas;
        Escribir();
    }

    private void Escribir()
    {
        if (texto != null) texto.text = "x" + vidas;
    }

    private void LateUpdate()
    {
        if (corazon == null) return;
        float dt = Time.unscaledDeltaTime;
        int iniciales = nave != null ? nave.VidasMaximas : 3;

        // Color: dorado con vidas extra, rojo latiendo con la última
        Color c = vidas <= 0 ? colorVacia : vidas == 1 ? colorUltima : vidas > iniciales ? colorExtra : colorLlena;
        destello = Mathf.MoveTowards(destello, 0f, 5f * dt);
        corazon.color = Color.Lerp(c, Color.white, destello);

        // Escala: pop elástico al cambiar + latido (más rápido con la última vida)
        float s = 1f;
        if (pop < 1f)
        {
            pop = Mathf.Min(1f, pop + dt / duracion);
            s = Mathf.Lerp(escalaPop, 1f, Rebote(pop));
        }
        float ritmo = vidas == 1 ? 3.2f : 1.1f;
        float fase = (Time.unscaledTime * ritmo) % 1f;
        float latido = fase < 0.15f ? Mathf.Sin(fase / 0.15f * Mathf.PI) : 0f;
        s *= 1f + latido * (vidas == 1 ? 0.18f : 0.06f);
        rtCorazon.localScale = escalaCorazon * s;

        temblor = Mathf.MoveTowards(temblor, 0f, dt / duracion);
        rtCorazon.anchoredPosition = posCorazon + Random.insideUnitCircle * intensidadTemblor * temblor;

        if (rtTexto != null && popTexto < 1f)
        {
            popTexto = Mathf.Min(1f, popTexto + dt / 0.3f);
            rtTexto.localScale = Vector3.one * Mathf.Lerp(1.5f, 1f, Rebote(popTexto));
        }
    }

    // 0→1 con un pequeño rebote al final
    private static float Rebote(float x)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
    }
}

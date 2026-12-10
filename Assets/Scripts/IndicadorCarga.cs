using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Anillo alrededor de la nave que se llena mientras cargas el disparo potente.
// Cian mientras carga → amarillo, con un "pop" y latido, cuando está listo.
public class IndicadorCarga : MonoBehaviour
{
    [SerializeField] private DisparoNave disparo;
    [SerializeField] private CanvasGroup grupo;
    [SerializeField] private Image fondo;
    [SerializeField] private Image relleno;
    [SerializeField] private TMP_Text textoListo;

    [Header("Aspecto")]
    [SerializeField] private Color colorCargando = new Color(0.16f, 0.94f, 1f, 1f);   // cian de la nave
    [SerializeField] private Color colorListo = new Color(0.95f, 0.76f, 0.19f, 1f);   // amarillo
    [SerializeField] private float velocidadFundido = 10f;
    [SerializeField] private float fuerzaPop = 0.3f;
    [SerializeField] private float fuerzaLatido = 0.06f;

    private RectTransform rt;
    private RectTransform canvasRect;
    private Camera cam;
    private bool estabaListo;
    private float momentoListo;

    private void Awake()
    {
        rt = (RectTransform)transform;
        Canvas canvas = GetComponentInParent<Canvas>();
        canvasRect = canvas != null ? (RectTransform)canvas.transform : rt;
        cam = Camera.main;
        if (disparo == null && VidaNave.Buscar() != null) disparo = VidaNave.Buscar().GetComponent<DisparoNave>();
        if (grupo != null) grupo.alpha = 0f;
    }

    private void LateUpdate()
    {
        if (disparo == null || !disparo.isActiveAndEnabled || cam == null)
        {
            if (grupo != null) grupo.alpha = 0f;
            return;
        }

        // Seguir a la nave
        Vector3 pantalla = cam.WorldToScreenPoint(disparo.transform.position);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, pantalla, null, out Vector2 local);
        rt.anchoredPosition = local;

        float carga = disparo.Carga;
        bool listo = disparo.CargaCompleta;
        if (listo && !estabaListo) momentoListo = Time.unscaledTime;
        estabaListo = listo;

        if (relleno != null)
        {
            relleno.fillAmount = carga;
            relleno.color = listo ? colorListo : Color.Lerp(colorCargando * 0.75f, colorCargando, carga);
        }
        if (fondo != null)
        {
            Color c = listo ? colorListo : colorCargando;
            c.a = 0.22f;
            fondo.color = c;
        }

        // Pop al completarse + latido mientras está listo
        float escala = 1f;
        if (listo)
        {
            float t = Time.unscaledTime - momentoListo;
            float pop = fuerzaPop * Mathf.Clamp01(1f - t / 0.15f);
            float latido = fuerzaLatido * Mathf.Sin(t * 18f);
            escala += pop + latido;
        }
        rt.localScale = Vector3.one * escala;

        if (textoListo != null) textoListo.alpha = listo ? 1f : 0f;

        if (grupo != null)
        {
            float objetivo = carga > 0f ? 1f : 0f;
            grupo.alpha = Mathf.MoveTowards(grupo.alpha, objetivo, velocidadFundido * Time.unscaledDeltaTime);
        }
    }
}

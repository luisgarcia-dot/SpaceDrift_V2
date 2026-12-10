using TMPro;
using UnityEngine;

// Barra de radiación del HUD: amarilla → roja al acercarse al máximo, parpadea en peligro
// y tiembla mientras la nave está dentro de una zona tóxica. Solo se ve en la oleada 2.
public class BarraRadiacion : MonoBehaviour
{
    [SerializeField] private RadiacionNave radiacion;
    [SerializeField] private CanvasGroup grupo;
    [SerializeField] private RectTransform relleno;
    [SerializeField] private UnityEngine.UI.Image imagenRelleno;
    [SerializeField] private RectTransform caja;
    [SerializeField] private TMP_Text etiqueta;

    [SerializeField] private Color colorBajo = new Color(0.93f, 0.88f, 0.18f, 1f);
    [SerializeField] private Color colorAlto = new Color(1f, 0.32f, 0.15f, 1f);

    private Vector2 posCaja;
    private float pop;

    private void Awake()
    {
        if (radiacion == null) radiacion = FindFirstObjectByType<RadiacionNave>();
        if (caja != null) posCaja = caja.anchoredPosition;
        if (grupo != null) grupo.alpha = 0f;
    }

    private void OnEnable() { if (radiacion != null) radiacion.AlSobrecargar += Sobrecarga; }
    private void OnDisable() { if (radiacion != null) radiacion.AlSobrecargar -= Sobrecarga; }

    private void Sobrecarga() { pop = 1f; }

    private void LateUpdate()
    {
        bool visible = radiacion != null && radiacion.Activa;
        if (grupo != null) grupo.alpha = Mathf.MoveTowards(grupo.alpha, visible ? 1f : 0f, 4f * Time.unscaledDeltaTime);
        if (radiacion == null) return;

        float n = radiacion.Nivel;
        if (relleno != null) relleno.localScale = new Vector3(n, 1f, 1f);

        Color c = Color.Lerp(colorBajo, colorAlto, Mathf.InverseLerp(0.4f, 1f, n));
        if (n > 0.75f && Mathf.FloorToInt(Time.unscaledTime * 8f) % 2 == 0) c = Color.Lerp(c, Color.white, 0.5f);
        if (imagenRelleno != null) imagenRelleno.color = c;
        if (etiqueta != null) etiqueta.color = n > 0.75f ? c : colorBajo;

        if (caja != null)
        {
            Vector2 temblor = radiacion.Expuesta ? Random.insideUnitCircle * 3f : Vector2.zero;
            caja.anchoredPosition = posCaja + temblor;
            pop = Mathf.MoveTowards(pop, 0f, 3f * Time.unscaledDeltaTime);
            caja.localScale = Vector3.one * (1f + 0.25f * pop);
        }
    }
}

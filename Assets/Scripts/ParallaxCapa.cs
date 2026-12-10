using UnityEngine;

// Capa del fondo con parallax: se desplaza un poco en sentido contrario a la nave
// (las capas lejanas casi nada, las cercanas más), con un balanceo suave y, opcionalmente, "respira".
// Además se puede girar y ampliar alrededor de un punto (lo usa la transición del remolino).
public class ParallaxCapa : MonoBehaviour
{
    [SerializeField] private Transform objetivo;
    [Tooltip("Cuánto se mueve respecto a la nave. Lejos ≈ 0.01, cerca ≈ 0.1")]
    [SerializeField] private float intensidad = 0.05f;
    [SerializeField] private float suavizado = 4f;

    [Header("Balanceo (deriva lenta)")]
    [SerializeField] private Vector2 amplitudBalanceo = new Vector2(0.12f, 0.08f);
    [SerializeField] private float velocidadBalanceo = 0.2f;

    [Header("Respirar (escala)")]
    [SerializeField] private float amplitudRespirar = 0f;
    [SerializeField] private float velocidadRespirar = 0.25f;

    [Header("Giro / zoom (efectos)")]
    [Tooltip("Punto alrededor del que se gira y amplía, en unidades locales del sprite (sin escalar).")]
    [SerializeField] private Vector2 pivoteLocal = Vector2.zero;

    public float AnguloExtra { get; set; }
    public float EscalaExtra { get; set; } = 1f;
    // Desplazamiento añadido por efectos (p. ej. alejarse del planeta o bajar la nave nodriza)
    public Vector3 DesplazamientoExtra { get; set; }

    private Vector3 posicionBase;
    private Vector3 escalaBase;
    private Vector2 desplazamiento;
    private float fase;

    private void Awake()
    {
        posicionBase = transform.localPosition;
        escalaBase = transform.localScale;
        fase = Random.value * 10f;

        if (objetivo == null)
        {
            VidaNave nave = FindFirstObjectByType<VidaNave>();
            if (nave != null) objetivo = nave.transform;
        }
    }

    private void LateUpdate()
    {
        Vector2 meta = objetivo != null ? -(Vector2)objetivo.position * intensidad : Vector2.zero;
        desplazamiento = Vector2.Lerp(desplazamiento, meta, 1f - Mathf.Exp(-suavizado * Time.deltaTime));

        float t = Time.time * velocidadBalanceo + fase;
        Vector2 balanceo = new Vector2(Mathf.Sin(t) * amplitudBalanceo.x, Mathf.Sin(t * 1.37f + 1.3f) * amplitudBalanceo.y);
        Vector3 pos = posicionBase + (Vector3)(desplazamiento + balanceo) + DesplazamientoExtra;

        float respirar = amplitudRespirar > 0f
            ? 1f + Mathf.Sin(Time.time * velocidadRespirar * Mathf.PI * 2f) * amplitudRespirar
            : 1f;

        // Zoom y giro alrededor del pivote: el pivote se queda quieto en pantalla
        Vector3 pivoteSinZoom = pos + Vector3.Scale((Vector3)pivoteLocal, escalaBase * respirar);
        float zoom = EscalaExtra;
        Quaternion giro = Quaternion.Euler(0f, 0f, AnguloExtra);
        Vector3 desdePivote = (pos - pivoteSinZoom) * zoom;

        transform.localPosition = pivoteSinZoom + giro * desdePivote;
        transform.localRotation = giro;
        transform.localScale = escalaBase * respirar * zoom;
    }
}

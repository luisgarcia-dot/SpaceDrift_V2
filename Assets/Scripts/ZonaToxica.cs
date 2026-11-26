using UnityEngine;

// Mancha de baba corrosiva (amarilla) que queda flotando unos segundos.
// No quita vida directamente: mientras la nave está dentro, se le llena la barra de radiación.
// Se crea por código: ZonaToxica.Crear(posición, radio, duración).
public class ZonaToxica : MonoBehaviour
{
    private static readonly Color ColorExterior = new Color(0.93f, 0.88f, 0.18f, 0.5f);
    private static readonly Color ColorNucleo = new Color(1f, 1f, 0.55f, 0.6f);

    // Dificultad de la radiación: x1.8 respecto al principio (antes se llenaba muy despacio)
    private const float MultiplicadorRadiacion = 1.8f;

    private float radio, duracion, tasa, nacimiento, fase;
    private SpriteRenderer exterior, nucleo;

    public static ZonaToxica Crear(Vector3 posicion, float radio, float duracion, float tasaRadiacion = 0.55f)
    {
        GameObject go = new GameObject("ZonaToxica");
        go.transform.position = posicion;
        ZonaToxica z = go.AddComponent<ZonaToxica>();
        z.radio = radio; z.duracion = duracion; z.tasa = tasaRadiacion;

        SphereCollider col = go.AddComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = radio * 0.8f;
        go.AddComponent<IgnorarBalas>();

        z.exterior = SpritesRuntime.Hijo(go.transform, "Exterior", SpritesRuntime.CirculoSuave(), ColorExterior, radio * 2.4f, 2, 0.1f);
        z.nucleo = SpritesRuntime.Hijo(go.transform, "Nucleo", SpritesRuntime.CirculoSuave(), ColorNucleo, radio * 1.3f, 3);
        z.nacimiento = Time.time;
        z.fase = Random.value * 6f;
        return z;
    }

    private float Intensidad()
    {
        float t = Time.time - nacimiento;
        return Mathf.Clamp01(t / 0.25f) * Mathf.Clamp01((duracion - t) / 1f);
    }

    private void Update()
    {
        float t = Time.time - nacimiento;
        float k = Intensidad();
        float burbujeo = 1f + 0.07f * Mathf.Sin(t * 6f + fase);

        exterior.transform.localScale = Vector3.one * radio * 2.4f * burbujeo * Mathf.Lerp(0.6f, 1f, k);
        nucleo.transform.localScale = Vector3.one * radio * 1.3f * (2f - burbujeo) * Mathf.Lerp(0.6f, 1f, k);
        Color a = ColorExterior; a.a *= k; exterior.color = a;
        Color b = ColorNucleo; b.a *= k; nucleo.color = b;

        if (t >= duracion) Destroy(gameObject);
    }

    private void OnTriggerStay(Collider other)
    {
        RadiacionNave r = other.GetComponentInParent<RadiacionNave>();
        if (r != null) r.Exponer(tasa * MultiplicadorRadiacion * Intensidad() * Time.fixedDeltaTime);
    }
}

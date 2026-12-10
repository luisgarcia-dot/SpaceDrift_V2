using UnityEngine;

// Petardo de Pipo: vuela en arco hasta un punto, se queda chisporroteando (un círculo rojo marca
// hasta dónde llega la explosión) y revienta. Si le disparas, revienta antes (¡aléjate primero!).
[RequireComponent(typeof(Rigidbody))]
public class Petardo : MonoBehaviour, IDanyable
{
    private Vector3 desde, hasta;
    private float tiempoVuelo, mecha, radio, nacimiento;
    private bool exploto;
    private Transform cuerpo;
    private SpriteRenderer chispa, aviso, avisoBorde;

    public static Petardo Crear(Vector3 desde, Vector3 hasta, float tiempoVuelo, float mecha, float radio)
    {
        GameObject go = new GameObject("Petardo");
        go.transform.position = desde;
        Rigidbody rb = go.AddComponent<Rigidbody>();
        rb.isKinematic = true; rb.useGravity = false;
        SphereCollider c = go.AddComponent<SphereCollider>();
        c.isTrigger = true; c.radius = 0.35f;
        Petardo p = go.AddComponent<Petardo>();
        p.desde = desde; p.hasta = hasta; p.tiempoVuelo = tiempoVuelo; p.mecha = mecha; p.radio = radio;
        p.nacimiento = Time.time;

        SpriteRenderer contorno = SpritesRuntime.Hijo(go.transform, "Contorno", SpritesRuntime.Rectangulo(), new Color(0.08f, 0.04f, 0.12f), 1f, 54, 0.01f);
        p.cuerpo = contorno.transform;
        contorno.transform.localScale = new Vector3(0.34f, 0.6f, 1f);
        SpriteRenderer rojo = SpritesRuntime.Hijo(p.cuerpo, "Rojo", SpritesRuntime.Rectangulo(), new Color(0.9f, 0.2f, 0.25f), 1f, 55, -0.01f);
        rojo.transform.localScale = new Vector3(0.75f, 0.85f, 1f);
        SpriteRenderer franja = SpritesRuntime.Hijo(p.cuerpo, "Franja", SpritesRuntime.Rectangulo(), new Color(1f, 0.95f, 0.85f), 1f, 56, -0.02f);
        franja.transform.localScale = new Vector3(0.76f, 0.18f, 1f);
        p.chispa = SpritesRuntime.Hijo(go.transform, "Chispa", SpritesRuntime.CirculoSuave(), new Color(1f, 0.85f, 0.3f), 0.5f, 57, -0.03f);
        p.avisoBorde = Oleada3Util.Suelto("AvisoPetardoBorde", Estallido.Anillo(), new Color(0.08f, 0.04f, 0.12f, 0.8f), 52);
        p.aviso = Oleada3Util.Suelto("AvisoPetardo", Estallido.Anillo(), new Color(1f, 0.3f, 0.3f, 0.9f), 53);
        return p;
    }

    private void Update()
    {
        if (exploto) return;
        float t = Time.time - nacimiento;

        if (t < tiempoVuelo)
        {
            // Arco: sube y cae girando
            float k = t / tiempoVuelo;
            Vector3 p = Vector3.Lerp(desde, hasta, k);
            p.y += Mathf.Sin(k * Mathf.PI) * 2.2f;
            transform.position = p;
            if (cuerpo != null) cuerpo.localRotation = Quaternion.Euler(0f, 0f, k * 720f);
        }
        else
        {
            transform.position = hasta;
            if (cuerpo != null) cuerpo.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 40f) * 12f); // tiembla
            float m = Mathf.Clamp01((t - tiempoVuelo) / mecha);
            Mostrar(aviso, avisoBorde, hasta, radio * 2f, Mathf.FloorToInt(t / Mathf.Lerp(0.15f, 0.04f, m)) % 2 == 0);
            if (m >= 1f) Explotar();
        }

        if (chispa != null)
        {
            chispa.transform.localPosition = new Vector3(0f, 0.38f, -0.03f);
            chispa.transform.localScale = Vector3.one * (0.35f + 0.25f * Random.value);
        }
    }

    private static void Mostrar(SpriteRenderer a, SpriteRenderer b, Vector3 p, float d, bool brillante)
    {
        if (a == null) return;
        a.gameObject.SetActive(true); b.gameObject.SetActive(true);
        a.transform.position = new Vector3(p.x, p.y, p.z + 0.2f);
        b.transform.position = new Vector3(p.x, p.y, p.z + 0.21f);
        a.transform.localScale = Vector3.one * d;
        b.transform.localScale = Vector3.one * d * 1.06f;
        a.color = brillante ? Color.white : new Color(1f, 0.3f, 0.3f, 0.9f);
    }

    public void RecibirDanyo(int cantidad)
    {
        if (!exploto && Time.time - nacimiento > tiempoVuelo * 0.5f) Explotar();
    }

    private void Explotar()
    {
        exploto = true;
        Vector3 p = transform.position;
        Estallido.Explosion(p, radio * 2f, new Color(1f, 0.55f, 0.2f));
        Jugosidad.Trauma(0.2f);
        VidaNave n = Oleada3Util.Nave();
        if (n != null && n.isActiveAndEnabled && Vector2.Distance(n.transform.position, p) < radio) n.RecibirDanyo(1);
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (aviso != null) Destroy(aviso.gameObject);
        if (avisoBorde != null) Destroy(avisoBorde.gameObject);
    }
}

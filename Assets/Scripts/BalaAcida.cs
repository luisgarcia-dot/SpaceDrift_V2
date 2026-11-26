using UnityEngine;

// Gota de ácido con trayectoria en ARCO (sube y cae por gravedad).
// Si no toca a la nave, al final de su vida deja una pequeña mancha corrosiva.
[RequireComponent(typeof(Rigidbody))]
public class BalaAcida : MonoBehaviour
{
    private Vector3 velocidad;
    private float gravedad, vidaMaxima, nacimiento, alturaCharco = float.NegativeInfinity;
    private Rigidbody rb;

    // alturaCharco: si la gota baja hasta esa altura, se estrella y deja una mancha (para la lluvia del jefe)
    public static BalaAcida Crear(Vector3 posicion, Vector2 velocidadInicial, float gravedad = 6f, float vidaMaxima = 2.6f,
                                  float alturaCharco = float.NegativeInfinity, float escala = 1f)
    {
        GameObject go = new GameObject("BalaAcida");
        go.transform.position = posicion;
        go.AddComponent<Rigidbody>();
        BalaAcida b = go.AddComponent<BalaAcida>();
        b.velocidad = velocidadInicial;
        b.gravedad = gravedad;
        b.vidaMaxima = vidaMaxima;
        b.alturaCharco = alturaCharco;
        go.transform.localScale = Vector3.one * escala;

        SphereCollider col = go.AddComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = 0.2f;
        go.AddComponent<IgnorarBalas>();

        SpritesRuntime.Hijo(go.transform, "Brillo", SpritesRuntime.CirculoSuave(), new Color(1f, 0.7f, 0.15f, 0.45f), 1.1f, 7, 0.05f);
        SpritesRuntime.Hijo(go.transform, "Borde", SpritesRuntime.CirculoSolido(), new Color(0.2f, 0.12f, 0.04f, 1f), 0.5f, 8);
        SpritesRuntime.Hijo(go.transform, "Gota", SpritesRuntime.CirculoSolido(), new Color(1f, 0.72f, 0.2f, 1f), 0.4f, 9, -0.01f);
        return b;
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
        nacimiento = Time.time;
    }

    private void FixedUpdate()
    {
        velocidad += Vector3.down * gravedad * Time.fixedDeltaTime;
        rb.MovePosition(rb.position + velocidad * Time.fixedDeltaTime);

        if (rb.position.y <= alturaCharco)
        {
            ZonaToxica.Crear(rb.position, 0.9f * transform.localScale.x * 0.6f + 0.4f, 3.2f, 0.5f);
            Destroy(gameObject);
        }
        else if (Time.time - nacimiento >= vidaMaxima)
        {
            ZonaToxica.Crear(rb.position, 0.6f, 2.5f, 0.4f);
            Destroy(gameObject);
        }
        else if (rb.position.y < -14f) Destroy(gameObject);
    }

    private void OnTriggerEnter(Collider other)
    {
        VidaNave nave = other.GetComponentInParent<VidaNave>();
        if (nave != null)
        {
            nave.RecibirDanyo(1);
            Destroy(gameObject);
        }
    }
}

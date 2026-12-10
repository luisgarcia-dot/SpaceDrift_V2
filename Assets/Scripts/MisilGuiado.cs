using UnityEngine;

// Misil que persigue a la nave girando poco a poco (se puede esquivar con un giro brusco).
// Se puede derribar de un disparo. Se crea por código: MisilGuiado.Crear(...)
[RequireComponent(typeof(Rigidbody))]
public class MisilGuiado : MonoBehaviour, IDanyable
{
    private float velocidad = 4.6f, giro = 110f, vida = 4.5f;
    private Vector2 direccion;
    private float nacimiento;
    private Transform cuerpo;
    private GameObject prefabOnda;

    public static MisilGuiado Crear(Vector3 pos, Vector2 direccionInicial, GameObject onda)
    {
        GameObject go = new GameObject("MisilGuiado");
        go.transform.position = Oleada3Util.EnPlano(pos);
        Rigidbody rb = go.AddComponent<Rigidbody>();
        rb.isKinematic = true; rb.useGravity = false;
        SphereCollider c = go.AddComponent<SphereCollider>();
        c.isTrigger = true; c.radius = 0.3f;
        MisilGuiado m = go.AddComponent<MisilGuiado>();
        m.direccion = direccionInicial.normalized;
        m.prefabOnda = onda;
        m.cuerpo = SpritesRuntime.Hijo(go.transform, "Cuerpo", SpritesRuntime.Rectangulo(), new Color(0.85f, 0.85f, 0.9f), 1f, 22, 0f).transform;
        m.cuerpo.localScale = new Vector3(0.22f, 0.6f, 1f);
        SpriteRenderer punta = SpritesRuntime.Hijo(m.cuerpo, "Punta", SpritesRuntime.CirculoSolido(), Oleada3Util.Rojo, 1f, 23, -0.01f);
        punta.transform.localPosition = new Vector3(0f, -0.45f, -0.01f);
        punta.transform.localScale = new Vector3(1.4f, 0.5f, 1f);
        SpriteRenderer llama = SpritesRuntime.Hijo(m.cuerpo, "Llama", SpritesRuntime.CirculoSuave(), Oleada3Util.Naranja, 1f, 21, 0.01f);
        llama.transform.localPosition = new Vector3(0f, 0.6f, 0.01f);
        llama.transform.localScale = new Vector3(2.4f, 1.2f, 1f);
        return m;
    }

    private void Start() { nacimiento = Time.time; }

    private void Update()
    {
        Vector2 objetivo = Oleada3Util.HaciaNave(transform.position, direccion);
        float angulo = Vector2.SignedAngle(direccion, objetivo);
        direccion = Quaternion.Euler(0f, 0f, Mathf.Clamp(angulo, -giro * Time.deltaTime, giro * Time.deltaTime)) * direccion;
        transform.position += (Vector3)(direccion * velocidad * Time.deltaTime);
        if (cuerpo != null) cuerpo.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direccion.y, direccion.x) * Mathf.Rad2Deg + 90f);

        if (Time.time - nacimiento > vida) Explotar();
    }

    private void OnTriggerEnter(Collider other)
    {
        VidaNave nave = other.GetComponentInParent<VidaNave>();
        if (nave == null) return;
        nave.RecibirDanyo(1);
        Explotar();
    }

    public void RecibirDanyo(int cantidad)
    {
        EventosJuego.SumarPuntos(10);
        Explotar();
    }

    private void Explotar()
    {
        Oleada3Util.Onda(prefabOnda, transform.position, 0.5f);
        Destroy(gameObject);
    }
}

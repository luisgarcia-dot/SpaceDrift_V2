using System.Collections;
using UnityEngine;

// Burbuja morada que flota ondulando. Al reventar se parte en dos más pequeñas;
// las más pequeñas, al reventar, dejan una mancha corrosiva. Ojo con romperlas cerca de ti.
[RequireComponent(typeof(Rigidbody))]
public class BurbujaMutante : MonoBehaviour, IDanyable
{
    [SerializeField] private int nivel = 2;                         // 2 grande · 1 mediana · 0 pequeña
    [SerializeField] private int[] vidaPorNivel = { 1, 2, 4 };
    [SerializeField] private float[] escalaPorNivel = { 0.6f, 1f, 1.5f };
    [SerializeField] private float[] velocidadPorNivel = { 2.6f, 1.9f, 1.3f };
    [SerializeField] private int puntos = 30;
    [SerializeField] private float amplitudOndulacion = 0.8f;
    [SerializeField] private float frecuenciaOndulacion = 1.4f;
    [SerializeField] private float aperturaDivision = 40f;
    [SerializeField] private Transform visual;
    [SerializeField] private float limite = 16f;

    private int vida;
    private bool configurada, iniciada, reventada;
    private Vector3 centro, direccion;
    private float fase, nacimiento;
    private Vector3 escalaVisual = Vector3.one;
    private Coroutine golpe;

    private void Awake()
    {
        Rigidbody rb = GetComponent<Rigidbody>();
        rb.isKinematic = true; rb.useGravity = false;
        if (visual == null && transform.childCount > 0) visual = transform.GetChild(0);
        if (visual != null) escalaVisual = visual.localScale;
    }

    private void Start()
    {
        if (!configurada) Configurar(nivel);
        if (!iniciada) Iniciar(Vector2.down);
    }

    public void Configurar(int nuevoNivel)
    {
        nivel = Mathf.Clamp(nuevoNivel, 0, 2);
        vida = vidaPorNivel[nivel];
        transform.localScale = Vector3.one * escalaPorNivel[nivel];
        configurada = true;
    }

    public void Iniciar(Vector2 dir)
    {
        direccion = new Vector3(dir.x, dir.y, 0f).normalized;
        centro = transform.position;
        fase = Random.value * 6.28f;
        nacimiento = Time.time;
        iniciada = true;
    }

    private void Update()
    {
        if (!iniciada || reventada) return;
        centro += direccion * velocidadPorNivel[nivel] * Time.deltaTime;
        Vector3 perpendicular = new Vector3(-direccion.y, direccion.x, 0f);
        float onda = Mathf.Sin((Time.time - nacimiento) * frecuenciaOndulacion * Mathf.PI * 2f + fase) * amplitudOndulacion;
        transform.position = centro + perpendicular * onda;

        if (visual != null) // "respira" como una burbuja
        {
            float s = 1f + 0.06f * Mathf.Sin(Time.time * 5f + fase);
            visual.localScale = new Vector3(escalaVisual.x * s, escalaVisual.y * (2f - s), escalaVisual.z);
        }

        Vector3 p = transform.position;
        if (Mathf.Abs(p.x) > limite || p.y < -12f || p.y > 16f) Destroy(gameObject);
    }

    public void RecibirDanyo(int cantidad)
    {
        if (reventada) return;
        vida -= cantidad;
        if (vida <= 0) { Reventar(); return; }
        if (visual != null)
        {
            if (golpe != null) StopCoroutine(golpe);
            golpe = StartCoroutine(EfectosVisuales.Golpe(visual, escalaVisual, 1.2f, 0.12f));
        }
    }

    private void Reventar()
    {
        reventada = true;
        EventosJuego.SumarPuntos(puntos, transform.position);

        if (nivel > 0)
        {
            Vector3 perpendicular = new Vector3(-direccion.y, direccion.x, 0f);
            for (int i = -1; i <= 1; i += 2)
            {
                GameObject copia = Instantiate(gameObject, transform.position + perpendicular * 0.4f * i, Quaternion.identity);
                BurbujaMutante b = copia.GetComponent<BurbujaMutante>();
                b.Configurar(nivel - 1);
                b.Iniciar(Quaternion.Euler(0f, 0f, aperturaDivision * i) * direccion);
            }
        }
        else
        {
            ZonaToxica.Crear(transform.position, 0.9f, 3.5f);
        }
        Destroy(gameObject);
    }
}

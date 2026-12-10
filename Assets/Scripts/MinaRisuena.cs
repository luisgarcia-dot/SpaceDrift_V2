using System.Collections;
using UnityEngine;

// Mina que flota a la deriva. Si la nave se acerca, parpadea y explota en un anillo de balas.
// Si la revientas de un disparo antes, explota sin soltar balas.
[RequireComponent(typeof(Rigidbody))]
public class MinaRisuena : MonoBehaviour, IDanyable
{
    [Header("Detonación por proximidad")]
    [SerializeField] private float radioDeteccion = 2.2f;
    [SerializeField] private float tiempoAviso = 0.6f;
    [SerializeField] private int balasAnillo = 8;
    [SerializeField] private float velocidadBalas = 4.5f;
    [SerializeField] private BalaEnemiga prefabBala;

    [Header("Otros")]
    [SerializeField] private GameObject prefabOnda;
    [SerializeField] private int puntos = 40;
    [SerializeField] private Transform visual;
    [SerializeField] private float velocidadGiro = 60f;
    [SerializeField] private float intervaloParpadeo = 0.08f;
    [SerializeField] private float limiteInferior = -10f;
    [SerializeField] private float limiteSuperior = 15f;
    [SerializeField] private float limiteLateral = 16f;

    private Vector3 velocidad;
    private VidaNave nave => VidaNave.MasCercana(transform.position); // en 2 jugadores, la más cercana
    private bool activada;
    private bool muerta;
    private Renderer[] renderers;
    private Vector3 escalaVisual;

    private void Awake()
    {
        Rigidbody rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

        renderers = GetComponentsInChildren<Renderer>();
        if (visual == null && transform.childCount > 0) visual = transform.GetChild(0);
        if (visual != null) escalaVisual = visual.localScale;
    }

    private void Start()
    {
        
    }

    public void Iniciar(Vector2 direccion, float rapidez)
    {
        velocidad = new Vector3(direccion.x, direccion.y, 0f).normalized * rapidez;
    }

    private void Update()
    {
        if (muerta) return;

        transform.position += velocidad * Time.deltaTime;
        if (visual != null) visual.Rotate(Vector3.forward, velocidadGiro * Time.deltaTime, Space.Self);

        if (!activada && nave != null && nave.isActiveAndEnabled &&
            Vector2.Distance(nave.transform.position, transform.position) < radioDeteccion)
        {
            StartCoroutine(Detonar());
        }

        Vector3 p = transform.position;
        if (p.y < limiteInferior || p.y > limiteSuperior || Mathf.Abs(p.x) > limiteLateral) Destroy(gameObject);
    }

    private IEnumerator Detonar()
    {
        activada = true;
        velocidad *= 0.3f;

        for (float t = 0f; t < tiempoAviso; t += Time.deltaTime)
        {
            bool visible = Mathf.FloorToInt(t / intervaloParpadeo) % 2 == 0;
            foreach (Renderer r in renderers) if (r != null) r.enabled = visible;
            if (visual != null) visual.localScale = escalaVisual * (1f + 0.35f * t / tiempoAviso);
            yield return null;
        }
        foreach (Renderer r in renderers) if (r != null) r.enabled = true;

        if (muerta) yield break;
        muerta = true;

        if (prefabBala != null)
        {
            for (int i = 0; i < balasAnillo; i++)
            {
                float angulo = 360f * i / balasAnillo;
                Vector2 dir = Quaternion.Euler(0f, 0f, angulo) * Vector2.right;
                BalaEnemiga bala = Instantiate(prefabBala, transform.position, Quaternion.identity);
                bala.Iniciar(dir, velocidadBalas);
            }
        }
        Onda(1.2f);
        Destroy(gameObject);
    }

    public void RecibirDanyo(int cantidad)
    {
        if (muerta) return;
        muerta = true;
        Onda(0.8f);
        EventosJuego.SumarPuntos(puntos, transform.position);
        Destroy(gameObject);
    }

    private void Onda(float radio)
    {
        if (prefabOnda == null) return;
        GameObject o = Instantiate(prefabOnda, transform.position, Quaternion.identity);
        OndaExplosion efecto = o.GetComponent<OndaExplosion>();
        if (efecto != null) efecto.Configurar(radio);
    }
}

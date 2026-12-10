using System;
using UnityEngine;

public enum Especimen { Escupidor, Vigia, Mina }

// Cápsula de la colección del Recolector. Baja despacio y se queda flotando con una cuenta atrás
// (la luz parpadea cada vez más rápido). Si no la rompes a tiempo, se abre y suelta al espécimen
// que lleva dentro (un enemigo de las oleadas anteriores). El color del interior dice cuál es.
[RequireComponent(typeof(Rigidbody))]
public class JaulaEspecimen : MonoBehaviour, IDanyable
{
    public event Action<JaulaEspecimen> AlAbrirse;

    [SerializeField] private int vidaMaxima = 6;
    [SerializeField] private int puntos = 100;
    [SerializeField] private float velocidadCaida = 1.6f;
    [SerializeField] private Transform visual;
    [Tooltip("La esfera del interior: se tiñe según el espécimen.")]
    [SerializeField] private Renderer interior;
    [SerializeField] private GameObject prefabOnda;

    public Especimen Tipo { get; private set; }

    private int vida;
    private float tiempoTotal = 5f, restante, yParada;
    private bool lista, abierta;
    private SpriteRenderer luz;
    private Vector3 escalaVisual = Vector3.one;

    private void Awake()
    {
        Rigidbody rb = GetComponent<Rigidbody>();
        rb.isKinematic = true; rb.useGravity = false;
        vida = vidaMaxima;
        if (visual == null && transform.childCount > 0) visual = transform.GetChild(0);
        if (visual != null) escalaVisual = visual.localScale;
        luz = SpritesRuntime.Hijo(transform, "Luz", SpritesRuntime.CirculoSuave(), new Color(1f, 0.7f, 0.3f, 0.5f), 2.6f, -5, 0.5f);
    }

    public static Color ColorDe(Especimen e)
    {
        switch (e)
        {
            case Especimen.Vigia: return new Color(1f, 0.3f, 0.3f);
            case Especimen.Mina: return new Color(1f, 0.85f, 0.3f);
            default: return new Color(1f, 0.45f, 0.7f);
        }
    }

    public void Configurar(Especimen tipo, float segundos, float alturaParada)
    {
        Tipo = tipo;
        tiempoTotal = restante = segundos;
        yParada = alturaParada;
        lista = true;
        Color c = ColorDe(tipo);
        if (interior != null) Oleada3Util.Tintar(interior.gameObject, c);
        if (luz != null) { c.a = 0.5f; luz.color = c; }
    }

    private void Update()
    {
        if (!lista || abierta) return;

        Vector3 p = transform.position;
        if (p.y > yParada) p.y = Mathf.Max(yParada, p.y - velocidadCaida * Time.deltaTime);
        p.x += Mathf.Sin(Time.time * 1.3f) * 0.2f * Time.deltaTime;
        transform.position = p;

        // Cuenta atrás: parpadeo cada vez más rápido
        restante -= Time.deltaTime;
        float urgencia = 1f - Mathf.Clamp01(restante / tiempoTotal);
        float frecuencia = Mathf.Lerp(1.5f, 12f, urgencia * urgencia);
        float k = 0.5f + 0.5f * Mathf.Sin(Time.time * frecuencia * Mathf.PI * 2f);
        Oleada3Util.Alfa(luz, Mathf.Lerp(0.25f, 0.9f, k * (0.4f + 0.6f * urgencia)));
        if (visual != null) visual.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 20f) * 6f * urgencia * urgencia);

        if (restante <= 0f) Abrir();
    }

    private void Abrir()
    {
        abierta = true;
        Oleada3Util.Onda(prefabOnda, transform.position, 0.9f);
        AlAbrirse?.Invoke(this);
        Destroy(gameObject);
    }

    public void RecibirDanyo(int cantidad)
    {
        if (abierta) return;
        vida -= cantidad;
        if (vida <= 0)
        {
            abierta = true;
            EventosJuego.SumarPuntos(puntos, transform.position);
            Oleada3Util.Onda(prefabOnda, transform.position, 1.1f);
            Destroy(gameObject);
            return;
        }
        if (visual != null) StartCoroutine(EfectosVisuales.Golpe(visual, escalaVisual, 1.12f, 0.08f));
    }
}

using System.Collections;
using UnityEngine;

// Gusano naranja que se pega a un borde de la pantalla, sube y baja por él
// y escupe gotas de ácido en ARCO hacia la nave (se hincha antes: aviso).
[RequireComponent(typeof(Rigidbody))]
public class GusanoAcido : MonoBehaviour, IDanyable
{
    [SerializeField] private int vidaMaxima = 7;
    [SerializeField] private int puntos = 120;
    [SerializeField] private float velocidadPatrulla = 1.6f;
    [SerializeField] private float tiempoCarga = 0.5f;
    [SerializeField] private float gravedadAcido = 6f;
    [SerializeField] private Transform visual;
    [SerializeField] private Transform boca;

    private int vida;
    private bool izquierda, listo, inactivo, cargando;
    private float yMin, yMax, direccionY = 1f;
    private VidaNave nave => VidaNave.MasCercana(transform.position); // en 2 jugadores, la más cercana
    private Vector3 escalaVisual = Vector3.one;
    private Coroutine golpe;

    private void Awake()
    {
        Rigidbody rb = GetComponent<Rigidbody>();
        rb.isKinematic = true; rb.useGravity = false;
        vida = vidaMaxima;
        if (visual != null) escalaVisual = visual.localScale;
    }

    private void Start() {  }

    // Lo llama el gestor: en qué borde se pega y entre qué alturas patrulla
    public void Configurar(bool enIzquierda, float xPared, float yMinimo, float yMaximo)
    {
        izquierda = enIzquierda; yMin = yMinimo; yMax = yMaximo;
        if (visual != null)
        {
            escalaVisual = new Vector3(Mathf.Abs(escalaVisual.x) * (izquierda ? 1f : -1f), escalaVisual.y, escalaVisual.z);
            visual.localScale = escalaVisual;
        }
        StartCoroutine(Entrar(new Vector3(xPared, transform.position.y, transform.position.z), 1f));
    }

    private IEnumerator Entrar(Vector3 destino, float tiempo)
    {
        Vector3 origen = transform.position;
        for (float t = 0f; t < tiempo; t += Time.deltaTime)
        {
            transform.position = Vector3.Lerp(origen, destino, Mathf.SmoothStep(0f, 1f, t / tiempo));
            yield return null;
        }
        transform.position = destino;
        listo = true;
    }

    private void Update()
    {
        if (!listo || inactivo || cargando) return;
        Vector3 p = transform.position;
        p.y += direccionY * velocidadPatrulla * Time.deltaTime;
        if (p.y > yMax) { p.y = yMax; direccionY = -1f; }
        if (p.y < yMin) { p.y = yMin; direccionY = 1f; }
        transform.position = p;
    }

    public void Escupir(int gotas, float velocidad, float apertura)
    {
        if (!listo || inactivo || cargando) return;
        StartCoroutine(EscupirCo(gotas, velocidad, apertura));
    }

    private IEnumerator EscupirCo(int gotas, float velocidad, float apertura)
    {
        cargando = true;
        for (float t = 0f; t < tiempoCarga; t += Time.deltaTime)
        {
            if (visual != null) visual.localScale = Vector3.Scale(escalaVisual, new Vector3(1f + 0.35f * t / tiempoCarga, 1f, 1f));
            yield return null;
        }
        if (visual != null) visual.localScale = escalaVisual;

        Vector3 origen = boca != null ? boca.position : transform.position;
        Vector2 haciaNave = (nave != null && nave.isActiveAndEnabled) ? (Vector2)(nave.transform.position - origen) : (izquierda ? Vector2.right : Vector2.left);
        float baseAng = Mathf.Atan2(haciaNave.y, haciaNave.x) * Mathf.Rad2Deg;
        baseAng += izquierda ? 28f : -28f; // apunta un poco hacia arriba: la gravedad hace el resto
        for (int i = 0; i < gotas; i++)
        {
            float k = gotas == 1 ? 0.5f : i / (float)(gotas - 1);
            float ang = baseAng + Mathf.Lerp(-apertura * 0.5f, apertura * 0.5f, k);
            Vector2 v = new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad)) * velocidad;
            BalaAcida.Crear(origen, v, gravedadAcido);
        }
        cargando = false;
    }

    public void Salir()
    {
        if (inactivo) return;
        inactivo = true;
        StopAllCoroutines();
        StartCoroutine(SalirCo());
    }

    private IEnumerator SalirCo()
    {
        Vector3 destino = transform.position + (izquierda ? Vector3.left : Vector3.right) * 4f;
        yield return Entrar(destino, 0.8f);
        Destroy(gameObject);
    }

    public void RecibirDanyo(int cantidad)
    {
        if (inactivo) return;
        vida -= cantidad;
        if (vida <= 0)
        {
            inactivo = true;
            EventosJuego.SumarPuntos(puntos, transform.position);
            ZonaToxica.Crear(transform.position, 1f, 3f);
            Destroy(gameObject);
            return;
        }
        if (visual != null && !cargando)
        {
            if (golpe != null) StopCoroutine(golpe);
            golpe = StartCoroutine(EfectosVisuales.Golpe(visual, escalaVisual, 1.15f, 0.12f));
        }
    }
}

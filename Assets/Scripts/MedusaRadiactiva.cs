using System.Collections;
using UnityEngine;

// Medusa rosa: flota, te sigue con la mirada, BRILLA (aviso) y se lanza en línea recta hacia donde estabas,
// dejando un rastro de baba corrosiva. Luego frena y vuelve a empezar.
[RequireComponent(typeof(Rigidbody))]
public class MedusaRadiactiva : MonoBehaviour, IDanyable
{
    [SerializeField] private int vidaMaxima = 5;
    [SerializeField] private int puntos = 90;
    [SerializeField] private float tiempoFlotando = 1.5f;
    [SerializeField] private float tiempoAviso = 0.7f;
    [SerializeField] private float velocidadEmbestida = 13f;
    [SerializeField] private float duracionEmbestida = 0.45f;
    [SerializeField] private Transform visual;
    [SerializeField] private RastroCorrosivo rastro;

    private int vida;
    private bool inactiva;
    private VidaNave nave => VidaNave.MasCercana(transform.position); // en 2 jugadores, la más cercana
    private SpriteRenderer brillo;
    private Vector3 escalaVisual = Vector3.one;
    private Vector2 zonaMin = new Vector2(-8f, -3f), zonaMax = new Vector2(8f, 5f);

    private void Awake()
    {
        Rigidbody rb = GetComponent<Rigidbody>();
        rb.isKinematic = true; rb.useGravity = false;
        vida = vidaMaxima;
        if (visual != null) escalaVisual = visual.localScale;
        if (rastro != null) rastro.Activo = false;
        brillo = SpritesRuntime.Hijo(transform, "Brillo", SpritesRuntime.CirculoSuave(), new Color(1f, 0.45f, 0.75f, 0f), 3.2f, 4, 0.2f);
    }

    private void Start() {  }

    // Lo llama el gestor: dónde entra y por qué zona de la pantalla se mueve
    public void Configurar(Vector3 entrada, Vector2 minimo, Vector2 maximo)
    {
        zonaMin = minimo; zonaMax = maximo;
        StartCoroutine(Ciclo(entrada));
    }

    private IEnumerator Ciclo(Vector3 entrada)
    {
        yield return Mover(entrada, 1.2f);
        while (!inactiva)
        {
            // Flotar acercándose un poco a la nave en horizontal
            for (float t = 0f; t < tiempoFlotando; t += Time.deltaTime)
            {
                Vector3 p = transform.position;
                if (nave != null && nave.isActiveAndEnabled) p.x = Mathf.MoveTowards(p.x, nave.transform.position.x, 1.2f * Time.deltaTime);
                p.y += Mathf.Sin(Time.time * 3f) * 0.6f * Time.deltaTime;
                transform.position = Limitar(p);
                yield return null;
            }

            // Aviso: brilla y tiembla
            Vector3 fijo = transform.position;
            for (float t = 0f; t < tiempoAviso; t += Time.deltaTime)
            {
                float k = t / tiempoAviso;
                brillo.color = new Color(1f, 0.45f, 0.75f, 0.7f * k);
                transform.position = fijo + (Vector3)(Random.insideUnitCircle * 0.06f * k);
                yield return null;
            }
            transform.position = fijo;

            // Embestida con rastro corrosivo
            Vector3 dir = (nave != null && nave.isActiveAndEnabled) ? (nave.transform.position - transform.position).normalized : Vector3.down;
            dir.z = 0f;
            if (rastro != null) rastro.Activo = true;
            for (float t = 0f; t < duracionEmbestida; t += Time.deltaTime)
            {
                transform.position += dir * velocidadEmbestida * Time.deltaTime;
                yield return null;
            }
            for (float t = 0f; t < 0.4f; t += Time.deltaTime) // frenada
            {
                transform.position += dir * velocidadEmbestida * (1f - t / 0.4f) * 0.5f * Time.deltaTime;
                brillo.color = new Color(1f, 0.45f, 0.75f, 0.7f * (1f - t / 0.4f));
                yield return null;
            }
            if (rastro != null) rastro.Activo = false;
            brillo.color = new Color(1f, 0.45f, 0.75f, 0f);

            // Vuelve a su zona si se ha salido
            Vector3 dentro = Limitar(transform.position);
            if ((dentro - transform.position).sqrMagnitude > 0.01f) yield return Mover(dentro, 0.6f);
        }
    }

    private Vector3 Limitar(Vector3 p)
    {
        p.x = Mathf.Clamp(p.x, zonaMin.x, zonaMax.x);
        p.y = Mathf.Clamp(p.y, zonaMin.y, zonaMax.y);
        return p;
    }

    private IEnumerator Mover(Vector3 destino, float tiempo)
    {
        Vector3 origen = transform.position;
        for (float t = 0f; t < tiempo; t += Time.deltaTime)
        {
            transform.position = Vector3.Lerp(origen, destino, Mathf.SmoothStep(0f, 1f, t / tiempo));
            yield return null;
        }
        transform.position = destino;
    }

    public void Salir()
    {
        if (inactiva) return;
        inactiva = true;
        StopAllCoroutines();
        if (rastro != null) rastro.Activo = false;
        StartCoroutine(SalirCo());
    }

    private IEnumerator SalirCo()
    {
        yield return Mover(transform.position + Vector3.up * 10f, 1.2f);
        Destroy(gameObject);
    }

    public void RecibirDanyo(int cantidad)
    {
        if (inactiva) return;
        vida -= cantidad;
        if (vida <= 0)
        {
            inactiva = true;
            EventosJuego.SumarPuntos(puntos, transform.position);
            ZonaToxica.Crear(transform.position, 1.1f, 3f);
            Destroy(gameObject);
            return;
        }
        if (visual != null) StartCoroutine(EfectosVisuales.Golpe(visual, escalaVisual, 1.15f, 0.12f));
    }
}

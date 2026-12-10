using UnityEngine;

// COMPUERTA DOBLE (modo 2 jugadores): un muro de energía baja desde arriba y empuja a las naves hacia abajo.
// Hay dos interruptores, uno a cada lado: si cada nave se pone encima de uno A LA VEZ durante un momento,
// el muro se rompe y suelta chatarra. Si el muro llega abajo del todo, quita una vida a cada nave que pille.
public class CompuertaDoble : MonoBehaviour
{
    public static CompuertaDoble Actual { get; private set; }

    private const float Duracion = 15f;        // lo que tarda el muro en llegar abajo
    private const float RadioInterruptor = 0.9f;
    private const float TiempoPulsar = 0.8f;   // los dos a la vez durante este tiempo
    private const int Premio = 40;

    private static readonly Color Rojo = new Color(1f, 0.35f, 0.3f, 1f);
    private static readonly Color Verde = new Color(0.45f, 1f, 0.55f, 1f);

    private float xMin, xMax, yMin, yMax, z, yMuro, velocidad, progreso;
    private Vector3 posA, posB;
    private SpriteRenderer muro, muroHalo, padA, padB, aroA, aroB, rellenoA, rellenoB;
    private bool terminada;

    public float Progreso => progreso;

    public static CompuertaDoble Crear()
    {
        if (Actual != null) return null;
        GameObject go = new GameObject("CompuertaDoble");
        return go.AddComponent<CompuertaDoble>();
    }

    private void Awake()
    {
        Actual = this;
        VidaNave n = VidaNave.Buscar();
        z = n != null ? n.transform.position.z : 0f;
        Oleada3Util.Limites(z, out xMin, out xMax, out yMin, out yMax);
        yMuro = yMax + 0.5f;
        velocidad = (yMax - yMin) / Duracion;

        // Interruptores: uno en cada mitad, en la parte baja
        float y = yMin + Random.Range(1.6f, 2.8f);
        posA = new Vector3(Random.Range(xMin + 1.5f, Mathf.Lerp(xMin, xMax, 0.3f)), y, z);
        posB = new Vector3(Random.Range(Mathf.Lerp(xMin, xMax, 0.7f), xMax - 1.5f), yMin + Random.Range(1.6f, 2.8f), z);

        float ancho = xMax - xMin + 2f;
        muroHalo = Crear("MuroHalo", SpritesRuntime.Rectangulo(), new Color(1f, 0.35f, 0.3f, 0.3f), 44);
        muro = Crear("Muro", SpritesRuntime.Rectangulo(), Rojo, 45);
        muroHalo.transform.localScale = new Vector3(ancho, 0.9f, 1f);
        muro.transform.localScale = new Vector3(ancho, 0.22f, 1f);

        padA = Interruptor("InterruptorA", posA, out aroA, out rellenoA);
        padB = Interruptor("InterruptorB", posB, out aroB, out rellenoB);
    }

    private SpriteRenderer Crear(string n, Sprite s, Color c, int orden)
    {
        GameObject go = new GameObject(n);
        go.transform.SetParent(transform, false);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = s; sr.color = c; sr.sortingOrder = orden;
        return sr;
    }

    private SpriteRenderer Interruptor(string n, Vector3 pos, out SpriteRenderer aro, out SpriteRenderer relleno)
    {
        SpriteRenderer pad = Crear(n, SpritesRuntime.CirculoSolido(), new Color(0.08f, 0.04f, 0.12f, 0.85f), 20);
        pad.transform.position = pos + Vector3.forward * 0.3f;
        pad.transform.localScale = Vector3.one * RadioInterruptor * 2f;
        aro = Crear(n + "Aro", Estallido.Anillo(), Rojo, 21);
        aro.transform.position = pos + Vector3.forward * 0.29f;
        aro.transform.localScale = Vector3.one * RadioInterruptor * 2.1f;
        relleno = Crear(n + "Relleno", SpritesRuntime.CirculoSuave(), Verde, 22);
        relleno.transform.position = pos + Vector3.forward * 0.28f;
        relleno.transform.localScale = Vector3.zero;
        return pad;
    }

    private void Update()
    {
        if (terminada) return;
        float dt = Time.deltaTime;

        // ¿Hay una nave distinta encima de cada interruptor? (cualquiera de las dos en cualquiera de los dos)
        VidaNave n1 = null, n2 = null;
        foreach (VidaNave v in VidaNave.Activas)
        {
            if (v == null || v.Derribada) continue;
            if (n1 == null) n1 = v; else if (n2 == null) n2 = v;
        }
        bool n1A = Sobre(n1, posA), n1B = Sobre(n1, posB), n2A = Sobre(n2, posA), n2B = Sobre(n2, posB);
        bool a = n1A || n2A, b = n1B || n2B;
        bool juntos = (n1A && n2B) || (n2A && n1B);

        progreso = juntos ? progreso + dt / TiempoPulsar : Mathf.Max(0f, progreso - dt * 2f);
        float pulso = 1f + 0.08f * Mathf.Sin(Time.time * 8f);
        aroA.color = a ? Verde : Rojo; aroB.color = b ? Verde : Rojo;
        aroA.transform.localScale = aroB.transform.localScale = Vector3.one * RadioInterruptor * 2.1f * pulso;
        rellenoA.transform.localScale = rellenoB.transform.localScale = Vector3.one * RadioInterruptor * 2f * Mathf.Clamp01(progreso);
        if (progreso >= 1f) { Abrir(); return; }

        // El muro baja (no baja más allá de los interruptores... los tapa: hay que darse prisa)
        yMuro -= velocidad * dt;
        Vector3 p = new Vector3((xMin + xMax) * 0.5f, yMuro, z - 0.4f);
        muro.transform.position = p;
        muroHalo.transform.position = p + Vector3.forward * 0.01f;
        muro.color = Color.Lerp(Rojo, Color.white, 0.3f + 0.3f * Mathf.Sin(Time.time * 12f));

        // Interruptores tapados por el muro: se apagan
        padA.gameObject.SetActive(yMuro > posA.y + 0.6f);
        padB.gameObject.SetActive(yMuro > posB.y + 0.6f);

        if (yMuro <= yMin + 0.2f) Aplastar();
    }

    // El muro empuja a las naves hacia abajo (va después del movimiento de la nave)
    private void FixedUpdate()
    {
        if (terminada) return;
        foreach (VidaNave v in VidaNave.Activas)
        {
            if (v == null) continue;
            Rigidbody rb = v.GetComponent<Rigidbody>();
            if (rb == null) continue;
            float tope = yMuro - 0.55f;
            if (rb.position.y > tope)
            {
                Vector3 pos = rb.position; pos.y = tope; rb.position = pos;
                Vector3 vel = rb.linearVelocity; if (vel.y > 0f) vel.y = 0f; rb.linearVelocity = vel;
            }
        }
    }

    private bool Sobre(VidaNave v, Vector3 pos)
    {
        if (v == null || yMuro <= pos.y + 0.6f) return false; // tapado por el muro
        return Vector2.Distance(v.transform.position, pos) < RadioInterruptor;
    }

    private void Abrir()
    {
        terminada = true;
        Vector3 centro = new Vector3((xMin + xMax) * 0.5f, yMuro, z);
        for (int i = 0; i < 6; i++)
            Estallido.Explosion(new Vector3(Mathf.Lerp(xMin, xMax, (i + 0.5f) / 6f), yMuro, z), 1.6f, Verde);
        Estallido.Chispas(posA, Verde, 10, 0.8f);
        Estallido.Chispas(posB, Verde, 10, 0.8f);
        Jugosidad.Trauma(0.35f);
        Jugosidad.Cartel("¡COMPUERTA ABIERTA!  +" + Premio, Verde, 110f, 1f);
        Economia.Sumar(Premio);
        EventosJuego.SumarPuntos(250, centro);
        Destroy(gameObject);
    }

    private void Aplastar()
    {
        terminada = true;
        if (VidaNave.Activas.Count > 0 && VidaNave.Activas[0] != null) VidaNave.Activas[0].RecibirDanyo(1);
        Estallido.Explosion(new Vector3((xMin + xMax) * 0.5f, yMin, z), 3f, Rojo);
        Jugosidad.Trauma(0.5f);
        Destroy(gameObject);
    }

    // Si la partida cambia de parte (tienda, transición...), se quita
    public static void Quitar()
    {
        if (Actual != null) Destroy(Actual.gameObject);
    }

    private void OnDestroy() { if (Actual == this) Actual = null; }
}

using System;
using System.Collections;
using UnityEngine;

// Uno de los HERMANOS TRASTO, tres alienígenas gamberros en sus navecillas (jefe de la oleada 1).
//   BRUTO  (el mayor, rojo, gruñón)  → APLASTÓN: se coloca encima de ti, una columna roja avisa y cae de golpe;
//                                       al chocar abajo suelta un anillo de balas con un hueco.
//   CHISPA (el mediano, amarillo, chulito, con gafas) → PASADA RELÁMPAGO: una franja roja marca tu altura
//                                       y cruza la pantalla dejando chispas arriba y abajo.
//   PIPO   (el pequeño, morado, travieso) → PETARDOS: lanza petardos donde estás; un círculo rojo marca la explosión.
// Todos los ataques apuntan a donde estás: quedarse quieto es mala idea.
// La "furia" (0, 1, 2) sube cuando caen sus hermanos: avisos más cortos y más balas.
[RequireComponent(typeof(Rigidbody))]
public class HermanoAlien : MonoBehaviour, IDanyable
{
    public enum Quien { Bruto, Chispa, Pipo }

    public event Action<HermanoAlien> AlCaer;

    [SerializeField] private Quien quien;
    [SerializeField] private int vidaMaxima = 20;
    [SerializeField] private int puntos = 400;
    [SerializeField] private Transform visual;
    [SerializeField] private BalaEnemiga prefabBala;

    public Quien Hermano => quien;
    public int Vida { get; private set; }
    public int VidaMaxima => vidaMaxima;
    public bool Fuera { get; private set; }
    public bool Vulnerable { get; set; }
    public int Furia { get; set; }
    public Vector3 Puesto { get; set; }

    public string Nombre => quien == Quien.Bruto ? "BRUTO" : quien == Quien.Chispa ? "CHISPA" : "PIPO";
    public Color ColorNombre => quien == Quien.Bruto ? new Color(0.85f, 0.28f, 0.23f) : quien == Quien.Chispa ? new Color(0.85f, 0.62f, 0.05f) : new Color(0.54f, 0.35f, 0.82f);

    private float xMin = -10f, xMax = 10f, yMin = -5f, yMax = 7f, z;
    private bool atacando, entrando;
    private float fase, siguienteDisparo, siguienteRecolocar;
    private Collider col;
    private SpriteRenderer aviso;

    private void Awake()
    {
        Rigidbody rb = GetComponent<Rigidbody>();
        rb.isKinematic = true; rb.useGravity = false;
        Vida = vidaMaxima;
        col = GetComponent<Collider>();
        fase = UnityEngine.Random.value * 6f;
        aviso = Oleada3Util.Suelto("AvisoHermano", SpritesRuntime.Rectangulo(), new Color(1f, 0.25f, 0.2f, 0.3f), 28);
    }

    public void Configurar(float minX, float maxX, float minY, float maxY, float zJuego)
    {
        xMin = minX; xMax = maxX; yMin = minY; yMax = maxY; z = zJuego;
        siguienteDisparo = Time.time + 2f + UnityEngine.Random.value;
    }

    public void Decir(string frase, float segundos = 2.2f)
    {
        Bocadillo.Decir(transform, Nombre, ColorNombre, frase, segundos, quien == Quien.Bruto ? 2.3f : 1.7f);
    }

    // ---------------- MOVIMIENTO EN REPOSO ----------------

    public IEnumerator Entrar(float tiempo)
    {
        entrando = true;
        Vector3 desde = Puesto + Vector3.up * 8f;
        transform.position = desde;
        for (float t = 0f; t < tiempo; t += Time.deltaTime)
        {
            float k = t / tiempo;
            transform.position = Vector3.LerpUnclamped(desde, Puesto, VueltaAtras(k));
            yield return null;
        }
        transform.position = Puesto;
        entrando = false;
    }

    private void Update()
    {
        if (Fuera || atacando || entrando) return;

        // Flota alrededor de su puesto (Pipo no para quieto: cambia de sitio cada poco)
        if (quien == Quien.Pipo && Time.time > siguienteRecolocar)
        {
            siguienteRecolocar = Time.time + UnityEngine.Random.Range(1.4f, 2.2f);
            Puesto = new Vector3(UnityEngine.Random.Range(xMin + 2f, xMax - 2f), UnityEngine.Random.Range(yMax - 3.6f, yMax - 2f), z);
        }
        float t = Time.time + fase;
        Vector3 objetivo = Puesto + new Vector3(Mathf.Sin(t * 0.9f) * 0.6f, Mathf.Sin(t * 2.1f) * 0.25f, 0f);
        transform.position = Vector3.Lerp(transform.position, objetivo, 1f - Mathf.Exp(-(quien == Quien.Pipo ? 5f : 3f) * Time.deltaTime));

        // Disparo suelto de vez en cuando (Bruto y Chispa), para que no haya sitio seguro
        if (Vulnerable && quien != Quien.Pipo && Time.time > siguienteDisparo)
        {
            siguienteDisparo = Time.time + (quien == Quien.Bruto ? 2.8f : 2.2f) - 0.4f * Furia;
            Oleada3Util.Bala(prefabBala, transform.position + Vector3.down * 0.6f, Oleada3Util.HaciaNave(transform.position, Vector2.down), 5f);
        }
    }

    // ---------------- ATAQUES ----------------

    public IEnumerator Atacar()
    {
        if (Fuera) yield break;
        atacando = true;
        if (quien == Quien.Pipo) yield return Petardos();
        else if (quien == Quien.Chispa) yield return PasadaRelampago();
        else yield return Aplaston();
        if (aviso != null) aviso.gameObject.SetActive(false);
        atacando = false;
    }

    private IEnumerator Petardos()
    {
        if (UnityEngine.Random.value < 0.4f) Decir(UnityEngine.Random.value < 0.5f ? "¡Ji, ji! ¡Fiesta!" : "¡Toma petardo!", 1.4f);
        int n = 3 + Furia;
        for (int i = 0; i < n; i++)
        {
            if (Fuera) yield break;
            VidaNave nave = Oleada3Util.NaveCercana(transform.position);
            Vector3 destino = nave != null && nave.isActiveAndEnabled ? nave.transform.position : new Vector3(0f, yMin + 2f, z);
            destino += (Vector3)(UnityEngine.Random.insideUnitCircle * (i == 0 ? 0.2f : 1.4f));
            destino.x = Mathf.Clamp(destino.x, xMin + 1f, xMax - 1f);
            destino.y = Mathf.Clamp(destino.y, yMin + 1f, yMax - 3f);
            destino.z = z;
            Petardo.Crear(transform.position, destino, 0.7f, Mathf.Max(0.45f, 0.75f - 0.12f * Furia), 1.05f);
            if (visual != null) StartCoroutine(EfectosVisuales.Golpe(visual, visual.localScale, 1.15f, 0.08f));
            yield return new WaitForSeconds(0.3f);
        }
        siguienteRecolocar = 0f; // y sale disparado a otro sitio
        yield return new WaitForSeconds(0.6f);
    }

    private IEnumerator PasadaRelampago()
    {
        VidaNave nave = Oleada3Util.NaveCercana(transform.position);
        float y = nave != null && nave.isActiveAndEnabled ? nave.transform.position.y : 0f;
        y = Mathf.Clamp(y, yMin + 0.8f, yMax - 2.5f);
        bool desdeIzq = transform.position.x > (xMin + xMax) * 0.5f ? false : true;
        float xIni = desdeIzq ? xMin - 2f : xMax + 2f, xFin = desdeIzq ? xMax + 2f : xMin - 2f;

        if (Furia >= 1) // con furia: ráfaga triple antes de la pasada
            for (int i = -1; i <= 1; i++)
                Oleada3Util.Bala(prefabBala, transform.position, Quaternion.Euler(0f, 0f, i * 18f) * Oleada3Util.HaciaNave(transform.position, Vector2.down), 6f);

        // Aviso: franja roja a tu altura mientras se coloca en el lateral
        float tiempoAviso = Mathf.Max(0.5f, 0.95f - 0.17f * Furia);
        aviso.gameObject.SetActive(true);
        aviso.transform.position = new Vector3((xMin + xMax) * 0.5f, y, z + 0.4f);
        aviso.transform.localScale = new Vector3(xMax - xMin + 4f, 1.4f, 1f);
        Vector3 inicio = transform.position;
        for (float t = 0f; t < tiempoAviso; t += Time.deltaTime)
        {
            if (Fuera) yield break;
            transform.position = Vector3.Lerp(inicio, new Vector3(xIni, y, z), Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / (tiempoAviso * 0.8f))));
            aviso.color = new Color(1f, 0.25f, 0.2f, Mathf.FloorToInt(t / 0.1f) % 2 == 0 ? 0.35f : 0.12f);
            yield return null;
        }
        aviso.gameObject.SetActive(false);
        if (UnityEngine.Random.value < 0.35f) Decir("¡Demasiado rápido para ti!", 1.2f);

        // ¡Pasada! Deja chispas arriba y abajo
        float siguienteChispa = 0f;
        while (desdeIzq ? transform.position.x < xFin : transform.position.x > xFin)
        {
            if (Fuera) yield break;
            transform.position += Vector3.right * (desdeIzq ? 1f : -1f) * 20f * Time.deltaTime;
            siguienteChispa -= Time.deltaTime;
            if (siguienteChispa <= 0f && transform.position.x > xMin && transform.position.x < xMax)
            {
                siguienteChispa = 0.12f;
                Oleada3Util.Bala(prefabBala, transform.position, Vector2.up, 3.2f);
                Oleada3Util.Bala(prefabBala, transform.position, Vector2.down, 3.2f);
                if (Furia >= 2)
                {
                    Oleada3Util.Bala(prefabBala, transform.position, new Vector2(0.5f, 1f), 3f);
                    Oleada3Util.Bala(prefabBala, transform.position, new Vector2(-0.5f, -1f), 3f);
                }
            }
            yield return null;
        }

        // Vuelve a su sitio entrando por arriba
        transform.position = new Vector3(Puesto.x, yMax + 2.5f, z);
        for (float t = 0f; t < 0.6f; t += Time.deltaTime)
        {
            if (Fuera) yield break;
            transform.position = Vector3.Lerp(new Vector3(Puesto.x, yMax + 2.5f, z), Puesto, Mathf.SmoothStep(0f, 1f, t / 0.6f));
            yield return null;
        }
    }

    private IEnumerator Aplaston()
    {
        if (UnityEngine.Random.value < 0.4f) Decir("¡Quédate quieto, que te aplasto!", 1.6f);
        float yArriba = Puesto.y;
        float ancho = 3f;
        float tiempoAviso = Mathf.Max(0.55f, 1f - 0.17f * Furia);

        // Se coloca encima de ti; la columna te sigue un rato y luego se queda fija
        aviso.gameObject.SetActive(true);
        float x = transform.position.x;
        for (float t = 0f; t < tiempoAviso + 0.4f; t += Time.deltaTime)
        {
            if (Fuera) yield break;
            VidaNave nave = Oleada3Util.NaveCercana(transform.position);
            if (t < 0.4f + tiempoAviso * 0.55f && nave != null && nave.isActiveAndEnabled)
                x = Mathf.MoveTowards(x, Mathf.Clamp(nave.transform.position.x, xMin + 1.5f, xMax - 1.5f), 14f * Time.deltaTime);
            transform.position = new Vector3(x, yArriba + Mathf.Sin(t * 30f) * 0.05f, z);
            aviso.transform.position = new Vector3(x, (yArriba + yMin) * 0.5f, z + 0.4f);
            aviso.transform.localScale = new Vector3(ancho, yArriba - yMin, 1f);
            aviso.color = new Color(1f, 0.25f, 0.2f, Mathf.FloorToInt(t / 0.1f) % 2 == 0 ? 0.32f : 0.12f);
            yield return null;
        }
        aviso.gameObject.SetActive(false);

        // ¡Cae!
        float yAbajo = yMin + 1.3f;
        while (transform.position.y > yAbajo)
        {
            if (Fuera) yield break;
            transform.position = new Vector3(x, Mathf.MoveTowards(transform.position.y, yAbajo, 26f * Time.deltaTime), z);
            yield return null;
        }
        Jugosidad.Trauma(0.5f);
        Estallido.Explosion(transform.position + Vector3.down * 0.6f, 2.4f, new Color(1f, 0.6f, 0.25f));
        if (visual != null) StartCoroutine(EfectosVisuales.Golpe(visual, visual.localScale, 1.25f, 0.15f));

        // Anillo de balas con un hueco
        int n = 14 + 2 * Furia;
        float hueco = UnityEngine.Random.Range(30f, 150f); // el hueco siempre en la mitad de arriba
        for (int i = 0; i < n; i++)
        {
            float a = 360f * i / n;
            if (Mathf.Abs(Mathf.DeltaAngle(a, hueco)) < 360f / n * 1.6f) continue;
            Oleada3Util.Bala(prefabBala, transform.position, Quaternion.Euler(0f, 0f, a) * Vector2.right, 4f);
        }
        yield return new WaitForSeconds(0.45f);

        // Vuelve arriba
        Vector3 abajo = transform.position;
        for (float t = 0f; t < 0.8f; t += Time.deltaTime)
        {
            if (Fuera) yield break;
            transform.position = Vector3.Lerp(abajo, Puesto, Mathf.SmoothStep(0f, 1f, t / 0.8f));
            yield return null;
        }
    }

    // ---------------- DAÑO Y HUIDA ----------------

    public void RecibirDanyo(int cantidad)
    {
        if (Fuera || !Vulnerable) return;
        Vida -= cantidad;
        if (Vida <= 0) Caer();
    }

    private void Caer()
    {
        Fuera = true;
        Vida = 0;
        atacando = false;
        if (col != null) col.enabled = false;
        if (aviso != null) aviso.gameObject.SetActive(false);
        StopAllCoroutines();
        EventosJuego.SumarPuntos(puntos, transform.position);
        AlCaer?.Invoke(this);
        StartCoroutine(Huida());
    }

    // Sale dando vueltas, echando humo, hacia un lado de la pantalla
    private IEnumerator Huida()
    {
        Vector3 desde = transform.position;
        float lado = desde.x < (xMin + xMax) * 0.5f ? -1f : 1f;
        Vector3 hasta = new Vector3(lado * (xMax - xMin) * 0.75f, yMax + 3f, z);
        for (float t = 0f; t < 1.8f; t += Time.deltaTime)
        {
            float k = t / 1.8f;
            Vector3 p = Vector3.Lerp(desde, hasta, k * k);
            p.y += Mathf.Sin(k * Mathf.PI) * 1.5f;
            transform.position = p;
            if (visual != null) visual.localRotation = Quaternion.Euler(0f, 0f, t * 720f * lado);
            if (UnityEngine.Random.value < 0.25f) Estallido.Chispas(transform.position, new Color(0.6f, 0.6f, 0.65f), 3, 0.5f);
            yield return null;
        }
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (aviso != null) Destroy(aviso.gameObject);
    }

    private static float VueltaAtras(float x)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
    }
}

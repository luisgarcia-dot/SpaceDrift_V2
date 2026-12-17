using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Vidas de la nave: 3 golpes, invulnerable un momento tras cada golpe (parpadea).
// Modo 2 jugadores: hay una segunda nave (Secundaria) que COMPARTE las vidas de la principal.
// Si se acaban las vidas, la nave que recibió el golpe queda CAÍDA: la otra tiene unos segundos
// para tocarla y revivirla con 1 vida. Si no llega (o le dan a ella también), se acaba la partida.
public class VidaNave : MonoBehaviour, IDanyable
{
    public event Action<int> AlCambiarVida; // vidas restantes (para el HUD)
    public event Action AlMorir;            // para el game over

    [SerializeField] private int vidasMaximas = 3;
    [Tooltip("Las vidas que recoges se acumulan por encima de las iniciales hasta este máximo.")]
    [SerializeField] private int maximoAcumulable = 9;
    [SerializeField] private float tiempoInvulnerable = 1.5f;
    [SerializeField] private float intervaloParpadeo = 0.1f;
    [Tooltip("Si lo dejas vacío, usa todos los renderers de la nave y sus hijos.")]
    [SerializeField] private Renderer[] renderersParpadeo;
    [Header("Zona de impacto")]
    [Tooltip("Tamaño de la zona que recibe daño (más pequeña que la nave, como en los shmups). Se marca con un punto.")]
    [SerializeField] private float tamanyoZonaImpacto = 0.36f;
    [SerializeField] private bool mostrarPuntoImpacto = true;
    [Header("Modo 2 jugadores")]
    [SerializeField] private float tiempoParaRescate = 6f;
    [SerializeField] private float distanciaRescate = 1.4f;

    // ----- Las naves en juego -----
    public static VidaNave Principal { get; private set; }
    public static readonly List<VidaNave> Activas = new List<VidaNave>(); // las que están en pantalla
    public static bool CreandoSecundaria; // lo activa GestorDosJugadores justo al crear la nave 2

    public bool Secundaria { get; private set; }
    public bool Derribada { get; private set; }
    public float TiempoRescateRestante { get; private set; }

    private int vidas;
    private bool invulnerable;
    private bool inmune;

    // La nave 2 usa las vidas de la principal
    private VidaNave Duenya => Secundaria && Principal != null ? Principal : this;

    public int Vidas => Duenya.vidas;
    public int VidasMaximas => vidasMaximas;
    public bool EstaViva => Duenya.vidas > 0;
    // Habilidad de inmunidad: mientras esté activa, nada quita vidas (vale para las dos naves)
    public bool Inmune
    {
        get => Secundaria && Principal != null ? Principal.inmune : inmune;
        set => inmune = value;
    }

    // ----- Buscar naves -----

    // La nave principal (aunque esté desactivada)
    public static VidaNave Buscar()
    {
        if (Principal != null) return Principal;
        foreach (VidaNave v in FindObjectsByType<VidaNave>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (!v.Secundaria) { Principal = v; return v; }
        return null;
    }

    // La nave en pantalla más cercana a un punto (para que los enemigos apunten). Si no hay ninguna, la principal.
    public static VidaNave MasCercana(Vector3 pos)
    {
        VidaNave mejor = null;
        float mejorD = float.MaxValue;
        foreach (VidaNave v in Activas)
        {
            if (v == null || v.Derribada) continue;
            float d = ((Vector2)(v.transform.position - pos)).sqrMagnitude;
            if (d < mejorD) { mejorD = d; mejor = v; }
        }
        return mejor != null ? mejor : Buscar();
    }

    // La otra nave (modo 2 jugadores)
    public static VidaNave Otra(VidaNave v)
    {
        foreach (VidaNave o in Activas) if (o != null && o != v) return o;
        return null;
    }

    private void Awake()
    {
        Secundaria = CreandoSecundaria;
        if (!Secundaria) Principal = this;
        vidas = vidasMaximas;

        // Que el Rigidbody no "se duerma" estando quieto: si no, los láseres no detectarían a la nave
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null) rb.sleepThreshold = 0f;

        // La nave 2 es una copia: quita el punto de impacto copiado (se vuelve a crear abajo)
        Transform copiado = transform.Find("PuntoImpacto");
        if (copiado != null) { copiado.SetParent(null); Destroy(copiado.gameObject); }

        if (renderersParpadeo == null || renderersParpadeo.Length == 0)
        {
            renderersParpadeo = GetComponentsInChildren<Renderer>();
        }

        // Zona de impacto pequeña y centrada, y profunda en Z (para que nada "pase por detrás")
        BoxCollider caja = GetComponent<BoxCollider>();
        if (caja != null) { caja.center = Vector3.zero; caja.size = new Vector3(tamanyoZonaImpacto, tamanyoZonaImpacto, 2f); }
        if (mostrarPuntoImpacto) // se crea después de la lista de parpadeo: el punto nunca parpadea
        {
            SpriteRenderer borde = SpritesRuntime.Hijo(transform, "PuntoImpacto", SpritesRuntime.CirculoSolido(), new Color(0.08f, 0.04f, 0.12f, 1f), tamanyoZonaImpacto * 0.75f, 80, -0.8f);
            SpritesRuntime.Hijo(borde.transform, "Centro", SpritesRuntime.CirculoSolido(), Color.white, 0.6f, 81, -0.01f);
        }
    }

    // Vuelve a buscar las piezas que parpadean (p. ej. después de cambiar el modelo de la nave 2)
    public void RecogerRenderers()
    {
        List<Renderer> lista = new List<Renderer>();
        foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
        {
            if (r == null) continue;
            Transform t = r.transform;
            bool fuera = false;
            while (t != null && t != transform) { if (t.name == "PuntoImpacto" || t.name == "MarcaJugador" || t.name == "HaloNave") { fuera = true; break; } t = t.parent; }
            if (!fuera) lista.Add(r);
        }
        renderersParpadeo = lista.ToArray();
    }

    private void OnEnable() { if (!Activas.Contains(this)) Activas.Add(this); }
    private void OnDisable() { Activas.Remove(this); }
    private void OnDestroy() { if (Principal == this) Principal = null; }

    public void RecibirDanyo(int cantidad)
    {
        if (invulnerable || Inmune || Derribada) return;
        VidaNave d = Duenya;
        if (d.vidas <= 0)
        {
            // La otra nave está caída esperando rescate: si te dan a ti también, se acabó
            if (HayDerribada()) MorirTodas();
            return;
        }

        d.vidas = Mathf.Max(0, d.vidas - cantidad);
        d.AlCambiarVida?.Invoke(d.vidas);
        Jugosidad.JugadorGolpeado();

        if (d.vidas > 0)
        {
            StartCoroutine(Invulnerabilidad());
            return;
        }

        VidaNave otra = Otra(this);
        if (ModoJuego.DosJugadores && otra != null && !otra.Derribada) StartCoroutine(EsperarRescate(otra));
        else MorirTodas();
    }

    private static bool HayDerribada()
    {
        foreach (VidaNave v in Activas) if (v != null && v.Derribada) return true;
        return false;
    }

    // Modo 2 jugadores: la nave se queda quieta y parpadeando hasta que la otra la toque
    private IEnumerator EsperarRescate(VidaNave otra)
    {
        Derribada = true;
        TiempoRescateRestante = tiempoParaRescate;
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null) rb.linearVelocity = Vector3.zero;
        Jugosidad.Cartel("¡NAVE CAÍDA!", new Color(1f, 0.4f, 0.35f), 120f, 1f);

        float parpadeo = 0f;
        bool visible = true;
        while (TiempoRescateRestante > 0f)
        {
            TiempoRescateRestante -= Time.deltaTime;
            parpadeo += Time.deltaTime;
            if (parpadeo >= 0.15f)
            {
                parpadeo = 0f;
                visible = !visible;
                foreach (Renderer r in renderersParpadeo) if (r != null) r.enabled = visible;
            }
            if (otra == null || !otra.isActiveAndEnabled) break;
            if (Vector2.Distance(otra.transform.position, transform.position) < distanciaRescate)
            {
                Rescatar();
                yield break;
            }
            yield return null;
        }
        MorirTodas();
    }

    private void Rescatar()
    {
        Derribada = false;
        TiempoRescateRestante = 0f;
        VidaNave d = Duenya;
        d.vidas = 1;
        d.AlCambiarVida?.Invoke(d.vidas);
        foreach (Renderer r in renderersParpadeo) if (r != null) r.enabled = true;
        Estallido.Chispas(transform.position, new Color(0.5f, 1f, 0.6f), 12, 0.9f);
        Jugosidad.Cartel("¡RESCATADA!", new Color(0.5f, 1f, 0.6f), 110f, 0.9f);
        StartCoroutine(Invulnerabilidad());
    }

    // Fin de la partida: caen todas las naves
    private static void MorirTodas()
    {
        Debug.Log("Nave destruida");
        VidaNave principal = Buscar();
        if (principal != null) principal.AlMorir?.Invoke();
        foreach (VidaNave v in new List<VidaNave>(Activas))
        {
            if (v == null) continue;
            v.StopAllCoroutines();
            v.Derribada = false;
            v.invulnerable = false;
            foreach (Renderer r in v.renderersParpadeo) if (r != null) r.enabled = true;
            v.gameObject.SetActive(false); // provisional, hasta que haya pantalla de game over
        }
    }

    // Suma vidas (se acumulan por encima de las iniciales hasta 'maximoAcumulable').
    // Devuelve false si ya estaba en el tope (o muerta).
    public bool Curar(int cantidad)
    {
        VidaNave d = Duenya;
        if (d.vidas <= 0 || d.vidas >= maximoAcumulable) return false;

        d.vidas = Mathf.Min(maximoAcumulable, d.vidas + cantidad);
        d.AlCambiarVida?.Invoke(d.vidas);
        return true;
    }

    // Vuelve a poner la nave en juego (reintentos y "volver a jugar"). Si estaba destruida, la coloca en 'posicion'.
    // En la nave 2 solo la recoloca (las vidas son las de la principal).
    public void Revivir(int cantidad, Vector3 posicion)
    {
        bool estabaMuerta = !gameObject.activeSelf || Derribada || (!Secundaria && vidas <= 0);
        if (estabaMuerta)
        {
            transform.position = posicion;
            Rigidbody rb = GetComponent<Rigidbody>();
            if (rb != null) { rb.position = posicion; rb.linearVelocity = Vector3.zero; }
        }
        gameObject.SetActive(true);
        StopAllCoroutines();
        invulnerable = false;
        Derribada = false;
        TiempoRescateRestante = 0f;
        foreach (Renderer r in renderersParpadeo) if (r != null) r.enabled = true;
        if (!Secundaria)
        {
            vidas = Mathf.Max(1, cantidad);
            AlCambiarVida?.Invoke(vidas);
        }
        if (estabaMuerta) StartCoroutine(Invulnerabilidad());
    }

    private IEnumerator Invulnerabilidad()
    {
        invulnerable = true;
        float tiempo = 0f;
        bool visible = true;

        while (tiempo < tiempoInvulnerable)
        {
            visible = !visible;
            foreach (Renderer r in renderersParpadeo) if (r != null) r.enabled = visible;
            yield return new WaitForSeconds(intervaloParpadeo);
            tiempo += intervaloParpadeo;
        }

        foreach (Renderer r in renderersParpadeo) if (r != null) r.enabled = true;
        invulnerable = false;
    }
}

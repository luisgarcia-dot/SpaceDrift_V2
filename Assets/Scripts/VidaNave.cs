using System;
using System.Collections;
using UnityEngine;

// Vidas de la nave: 3 golpes, invulnerable un momento tras cada golpe (parpadea).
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

    private int vidas;
    private bool invulnerable;

    public int Vidas => vidas;
    public int VidasMaximas => vidasMaximas;
    public bool EstaViva => vidas > 0;
    // Habilidad de inmunidad: mientras esté activa, nada quita vidas
    public bool Inmune { get; set; }

    private void Awake()
    {
        vidas = vidasMaximas;

        // Que el Rigidbody no "se duerma" estando quieto: si no, los láseres no detectarían a la nave
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null) rb.sleepThreshold = 0f;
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

    public void RecibirDanyo(int cantidad)
    {
        if (invulnerable || Inmune || vidas <= 0) return;

        vidas = Mathf.Max(0, vidas - cantidad);
        AlCambiarVida?.Invoke(vidas);
        Jugosidad.JugadorGolpeado();

        if (vidas == 0)
        {
            Debug.Log("Nave destruida");
            AlMorir?.Invoke();
            gameObject.SetActive(false); // provisional, hasta que haya pantalla de game over
        }
        else
        {
            StartCoroutine(Invulnerabilidad());
        }
    }

    // Suma vidas (se acumulan por encima de las iniciales hasta 'maximoAcumulable').
    // Devuelve false si ya estaba en el tope (o muerta).
    public bool Curar(int cantidad)
    {
        if (vidas <= 0 || vidas >= maximoAcumulable) return false;

        vidas = Mathf.Min(maximoAcumulable, vidas + cantidad);
        AlCambiarVida?.Invoke(vidas);
        return true;
    }

    // Vuelve a poner la nave en juego (reintentos y "volver a jugar"). Si estaba destruida, la coloca en 'posicion'.
    public void Revivir(int cantidad, Vector3 posicion)
    {
        bool estabaMuerta = !gameObject.activeSelf || vidas <= 0;
        if (estabaMuerta)
        {
            transform.position = posicion;
            Rigidbody rb = GetComponent<Rigidbody>();
            if (rb != null) { rb.position = posicion; rb.linearVelocity = Vector3.zero; }
        }
        gameObject.SetActive(true);
        StopAllCoroutines();
        invulnerable = false;
        foreach (Renderer r in renderersParpadeo) if (r != null) r.enabled = true;
        vidas = Mathf.Max(1, cantidad);
        AlCambiarVida?.Invoke(vidas);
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

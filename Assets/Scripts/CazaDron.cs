using System;
using System.Collections;
using UnityEngine;

// Caza de la nodriza: entra en formación, se coloca, avisa (la cabina brilla) y suelta
// una ráfaga corta apuntada a la nave. Después se va por arriba.
[RequireComponent(typeof(Rigidbody))]
public class CazaDron : MonoBehaviour, IDanyable
{
    public event Action<CazaDron> AlMorir; // solo si lo destruye el jugador

    [SerializeField] private int vidaMaxima = 2;
    [SerializeField] private int puntos = 60;
    [SerializeField] private BalaEnemiga prefabBala;
    [SerializeField] private GameObject prefabOnda;
    [SerializeField] private Transform visual;

    [Header("Ataque")]
    [SerializeField] private float tiempoAviso = 0.45f;
    [SerializeField] private float intervaloRafaga = 0.14f;
    [SerializeField] private float velocidadBala = 7f;

    private int vida;
    private bool muerto;
    private Vector3 escalaVisual = Vector3.one;
    private SpriteRenderer brillo;
    private Coroutine golpe;

    private void Awake()
    {
        Rigidbody rb = GetComponent<Rigidbody>();
        rb.isKinematic = true; rb.useGravity = false;
        vida = vidaMaxima;
        if (visual == null && transform.childCount > 0) visual = transform.GetChild(0);
        if (visual != null) escalaVisual = visual.localScale;
        brillo = SpritesRuntime.Hijo(transform, "Brillo", SpritesRuntime.CirculoSuave(), new Color(1f, 0.3f, 0.25f, 0f), 1.8f, 20, -0.6f);
    }

    // entrada → puesto (se queda) → dispara 'balas' veces → salida
    public void Iniciar(Vector3 entrada, Vector3 puesto, Vector3 salida, float espera, int balas)
    {
        transform.position = entrada;
        StartCoroutine(Vuelo(entrada, puesto, salida, espera, balas));
    }

    private IEnumerator Vuelo(Vector3 entrada, Vector3 puesto, Vector3 salida, float espera, int balas)
    {
        yield return Mover(entrada, puesto, 1.1f, false);

        float fase = UnityEngine.Random.value * 6f;
        float fin = Time.time + espera;
        while (Time.time < fin) { Flotar(puesto, fase); yield return null; }

        // Aviso: la cabina brilla
        for (float t = 0f; t < tiempoAviso; t += Time.deltaTime)
        {
            Oleada3Util.Alfa(brillo, 0.85f * (t / tiempoAviso));
            Flotar(puesto, fase);
            yield return null;
        }
        for (int i = 0; i < balas; i++)
        {
            Oleada3Util.Bala(prefabBala, transform.position + Vector3.down * 0.5f, Oleada3Util.HaciaNave(transform.position, Vector2.down), velocidadBala);
            yield return new WaitForSeconds(intervaloRafaga);
        }
        Oleada3Util.Alfa(brillo, 0f);
        yield return new WaitForSeconds(0.5f);

        yield return Mover(transform.position, salida, 1.3f, true);
        Destroy(gameObject);
    }

    private void Flotar(Vector3 puesto, float fase)
    {
        transform.position = puesto + new Vector3(Mathf.Sin(Time.time * 1.7f + fase) * 0.15f, Mathf.Sin(Time.time * 2.3f + fase) * 0.1f, 0f);
    }

    private IEnumerator Mover(Vector3 desde, Vector3 hasta, float tiempo, bool acelerando)
    {
        for (float t = 0f; t < tiempo; t += Time.deltaTime)
        {
            float p = t / tiempo;
            transform.position = Vector3.Lerp(desde, hasta, acelerando ? p * p : 1f - (1f - p) * (1f - p));
            yield return null;
        }
        transform.position = hasta;
    }

    public void RecibirDanyo(int cantidad)
    {
        if (muerto) return;
        vida -= cantidad;
        if (vida <= 0)
        {
            muerto = true;
            EventosJuego.SumarPuntos(puntos, transform.position);
            Oleada3Util.Onda(prefabOnda, transform.position, 0.8f);
            AlMorir?.Invoke(this);
            Destroy(gameObject);
            return;
        }
        if (visual != null)
        {
            if (golpe != null) StopCoroutine(golpe);
            golpe = StartCoroutine(EfectosVisuales.Golpe(visual, escalaVisual, 1.2f, 0.1f));
        }
    }
}

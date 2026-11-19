using System;
using System.Collections;
using UnityEngine;

public enum TamanyoAsteroide { Pequeno, Mediano, Grande, Gigante }

// Asteroide gritón: cae girando, recibe disparos y al romperse se parte en trozos más pequeños.
// Necesita un Collider marcado como "Is Trigger" (el prefab ya lo trae).
[RequireComponent(typeof(Rigidbody))]
public class Asteroide : MonoBehaviour, IDanyable
{
    // Se lanza cada vez que un asteroide se rompe por disparos (para puntuación, estadísticas...)
    public static event Action<Asteroide> AlDestruirse;

    // Se lanza en ESTE asteroide justo antes de romperse (lo usan el explosivo y el cristal)
    public event Action<Asteroide> AlRomperse;

    // Cuántos asteroides hay ahora mismo en la escena (para no saturar la pantalla)
    public static int Activos { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ReiniciarContador() { Activos = 0; }

    [Header("Tipo")]
    [SerializeField] private TamanyoAsteroide tamanyo = TamanyoAsteroide.Grande;
    [SerializeField] private int vidaMaxima = 3;
    [SerializeField] private int puntos = 30;

    [Header("Movimiento")]
    [SerializeField] private float velocidad = 2f;
    [Tooltip("Si nadie le da dirección (p. ej. lo arrastras a la escena), cae con esta inclinación aleatoria máxima.")]
    [SerializeField] private float inclinacionMaxima = 20f;
    [SerializeField] private float velocidadGiroMin = 30f;
    [SerializeField] private float velocidadGiroMax = 120f;

    [Header("Al romperse")]
    [SerializeField] private Asteroide prefabTrozo;
    [SerializeField] private int numeroTrozos = 2;
    [Tooltip("Ángulo total de la 'V' en la que salen los trozos.")]
    [SerializeField] private float aperturaTrozos = 70f;
    [SerializeField] private float separacionTrozos = 0.4f;

    [Header("Daño y límites")]
    [SerializeField] private int danyoAlJugador = 1;
    [SerializeField] private float limiteInferior = -9f;
    [SerializeField] private float limiteSuperior = 14f;
    [SerializeField] private float limiteLateral = 15f;

    [Header("Visual")]
    [Tooltip("Hijo con el modelo (aquí irá el de Blender). Es lo que gira y rebota al recibir disparos.")]
    [SerializeField] private Transform visual;
    [SerializeField] private float escalaGolpe = 1.18f;
    [SerializeField] private float duracionGolpe = 0.12f;

    private Rigidbody rb;
    private Vector3 velocidadActual;
    private Vector3 ejeGiro;
    private float velocidadGiro;
    private Vector3 escalaVisualOriginal;
    private int vida;
    private bool iniciado;
    private bool destruido;
    private Coroutine golpeEnCurso;

    public TamanyoAsteroide Tamanyo => tamanyo;
    public int Puntos => puntos;
    public float Velocidad => velocidad;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;   // se mueve por código
        rb.useGravity = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;

        if (visual == null && transform.childCount > 0) visual = transform.GetChild(0);
        escalaVisualOriginal = visual != null ? visual.localScale : Vector3.one;

        vida = vidaMaxima;
        ejeGiro = UnityEngine.Random.onUnitSphere;
        velocidadGiro = UnityEngine.Random.Range(velocidadGiroMin, velocidadGiroMax);
    }

    private void OnEnable() { Activos++; }
    private void OnDisable() { Activos--; }

    private void Start()
    {
        if (!iniciado)
        {
            float angulo = UnityEngine.Random.Range(-inclinacionMaxima, inclinacionMaxima);
            Iniciar(Quaternion.Euler(0f, 0f, angulo) * Vector2.down);
        }
    }

    // El gestor de oleadas (o el asteroide padre al romperse) llama a esto justo después de crearlo.
    public void Iniciar(Vector2 direccion, float multiplicadorVelocidad = 1f)
    {
        Vector2 dir = direccion.sqrMagnitude > 0.0001f ? direccion.normalized : Vector2.down;
        velocidadActual = new Vector3(dir.x, dir.y, 0f) * velocidad * multiplicadorVelocidad;
        iniciado = true;
    }

    private void FixedUpdate()
    {
        rb.MovePosition(rb.position + velocidadActual * Time.fixedDeltaTime);

        Vector3 p = rb.position;
        if (p.y < limiteInferior || p.y > limiteSuperior || Mathf.Abs(p.x) > limiteLateral)
        {
            Destroy(gameObject); // ha salido de la pantalla: desaparece sin dar puntos
        }
    }

    private void Update()
    {
        Transform t = visual != null ? visual : transform;
        t.Rotate(ejeGiro, velocidadGiro * Time.deltaTime, Space.World);
    }

    public void RecibirDanyo(int cantidad)
    {
        if (destruido) return;

        vida -= cantidad;
        if (vida <= 0)
        {
            Romper();
        }
        else if (visual != null)
        {
            if (golpeEnCurso != null) StopCoroutine(golpeEnCurso);
            golpeEnCurso = StartCoroutine(EfectoGolpe());
        }
    }

    // Destruye el asteroide sin soltar trozos (lo usa la explosión)
    public void Desintegrar()
    {
        if (!destruido) Romper(false);
    }

    private void Romper(bool soltarTrozos = true)
    {
        destruido = true;
        AlDestruirse?.Invoke(this);
        AlRomperse?.Invoke(this);

        if (soltarTrozos && prefabTrozo != null && numeroTrozos > 0)
        {
            Vector2 direccionBase = velocidadActual.sqrMagnitude > 0.0001f
                ? (Vector2)velocidadActual.normalized
                : Vector2.down;

            for (int i = 0; i < numeroTrozos; i++)
            {
                float t = numeroTrozos == 1 ? 0.5f : i / (float)(numeroTrozos - 1);
                float angulo = Mathf.Lerp(-aperturaTrozos * 0.5f, aperturaTrozos * 0.5f, t);
                Vector2 dir = Quaternion.Euler(0f, 0f, angulo) * direccionBase;

                Vector3 posicion = transform.position + (Vector3)(dir * separacionTrozos);
                Asteroide trozo = Instantiate(prefabTrozo, posicion, Quaternion.identity);
                trozo.Iniciar(dir);
            }
        }

        // Aquí irán más adelante: partículas de polvo, sonido de grito, etc.
        Destroy(gameObject);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (destruido) return;

        // Solo daña a la nave; el asteroide sigue su camino (la nave queda invulnerable un momento)
        VidaNave nave = other.GetComponentInParent<VidaNave>();
        if (nave != null)
        {
            nave.RecibirDanyo(danyoAlJugador);
        }
    }

    // Pequeño "rebote" cartoon al recibir un disparo
    private IEnumerator EfectoGolpe()
    {
        float mitad = duracionGolpe * 0.5f;
        Vector3 grande = escalaVisualOriginal * escalaGolpe;

        for (float t = 0f; t < mitad; t += Time.deltaTime)
        {
            visual.localScale = Vector3.Lerp(escalaVisualOriginal, grande, t / mitad);
            yield return null;
        }
        for (float t = 0f; t < mitad; t += Time.deltaTime)
        {
            visual.localScale = Vector3.Lerp(grande, escalaVisualOriginal, t / mitad);
            yield return null;
        }
        visual.localScale = escalaVisualOriginal;
        golpeEnCurso = null;
    }
}

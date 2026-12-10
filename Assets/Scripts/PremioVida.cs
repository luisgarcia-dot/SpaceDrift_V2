using System;
using UnityEngine;

// Corazón que suelta el asteroide de cristal: +1 vida (sin pasar del máximo).
// Si la nave ya tiene todas las vidas, da puntos. Flota unos segundos y desaparece.
[RequireComponent(typeof(Rigidbody))]
public class PremioVida : MonoBehaviour
{
    public static event Action<int> AlDarPuntos;

    [SerializeField] private int vidasQueCura = 1;
    [SerializeField] private int puntosSiLleno = 200;

    [Header("Tiempo en pantalla")]
    [SerializeField] private float duracion = 7f;
    [SerializeField] private float tiempoParpadeo = 2f;

    [Header("Movimiento")]
    [SerializeField] private float velocidadCaida = 0.6f;
    [SerializeField] private float amplitudFlotar = 0.25f;
    [SerializeField] private float frecuenciaFlotar = 0.8f;
    [SerializeField] private float velocidadGiro = 120f;
    [SerializeField] private Transform visual;

    private Rigidbody rb;
    private Renderer[] renderers;
    private Vector3 posicionBase;
    private float inicio;
    private bool recogido;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
        renderers = GetComponentsInChildren<Renderer>();
        if (visual == null && transform.childCount > 0) visual = transform.GetChild(0);
    }

    private void Start()
    {
        posicionBase = transform.position;
        inicio = Time.time;
    }

    private void FixedUpdate()
    {
        float t = Time.time - inicio;
        posicionBase += Vector3.down * velocidadCaida * Time.fixedDeltaTime;
        Vector3 flotar = Vector3.up * Mathf.Sin(t * frecuenciaFlotar * Mathf.PI * 2f) * amplitudFlotar;
        rb.MovePosition(posicionBase + flotar);
    }

    private void Update()
    {
        float t = Time.time - inicio;

        if (visual != null) visual.Rotate(Vector3.up, velocidadGiro * Time.deltaTime, Space.Self);

        if (t > duracion - tiempoParpadeo)
        {
            bool visible = Mathf.FloorToInt(t * 10f) % 2 == 0;
            foreach (Renderer r in renderers) if (r != null) r.enabled = visible;
        }

        if (t >= duracion) Destroy(gameObject);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (recogido) return;

        VidaNave nave = other.GetComponentInParent<VidaNave>();
        if (nave == null) return;

        recogido = true;
        if (!nave.Curar(vidasQueCura))
        {
            AlDarPuntos?.Invoke(puntosSiLleno);
        }
        Destroy(gameObject);
    }
}

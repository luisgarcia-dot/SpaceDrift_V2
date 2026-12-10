using System;
using System.Collections;
using UnityEngine;

// Alien de un solo ojo que dispara un láser.
// Primero dibuja una línea fina que parpadea (aviso) y después dispara el láser grueso.
// El GestorOleada le dice dónde moverse y cuándo disparar. Si muere mientras carga, el láser se cancela.
[RequireComponent(typeof(Rigidbody))]
public class VigiaLaser : MonoBehaviour, IDanyable
{
    public event Action<VigiaLaser> AlMorir;

    [SerializeField] private int vidaMaxima = 8;
    [SerializeField] private int puntos = 120;

    [Header("Láser")]
    [SerializeField] private Transform pivoteLaser;
    [SerializeField] private GameObject aviso;
    [SerializeField] private GameObject rayo;
    [SerializeField] private float intervaloParpadeo = 0.06f;

    [Header("Visual")]
    [SerializeField] private Transform visual;
    [SerializeField] private float escalaGolpe = 1.15f;

    private int vida;
    private bool inactivo;
    private Coroutine rutinaLaser, rutinaMover, rutinaGolpe;
    private Vector3 escalaVisual;

    public bool Disparando { get; private set; }

    private void Awake()
    {
        Rigidbody rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

        vida = vidaMaxima;
        if (visual != null) escalaVisual = visual.localScale;
        ApagarLaser();
    }

    public void MoverA(Vector3 destino, float tiempo)
    {
        if (inactivo) return;
        if (rutinaMover != null) StopCoroutine(rutinaMover);
        rutinaMover = StartCoroutine(Mover(destino, tiempo));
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
        rutinaMover = null;
    }

    // Ángulos en grados: 0 = derecha, 90 = arriba, 180 = izquierda. Si inicio != fin, el láser hace un barrido.
    public void Laser(float anguloInicio, float anguloFin, float carga, float duracion)
    {
        if (inactivo) return;
        if (rutinaLaser != null) StopCoroutine(rutinaLaser);
        rutinaLaser = StartCoroutine(CicloLaser(anguloInicio, anguloFin, carga, duracion));
    }

    private IEnumerator CicloLaser(float anguloInicio, float anguloFin, float carga, float duracion)
    {
        Disparando = true;
        if (pivoteLaser != null) pivoteLaser.rotation = Quaternion.Euler(0f, 0f, anguloInicio);
        if (rayo != null) rayo.SetActive(false);

        // Aviso: línea fina parpadeando
        for (float t = 0f; t < carga; t += Time.deltaTime)
        {
            if (aviso != null) aviso.SetActive(Mathf.FloorToInt(t / intervaloParpadeo) % 2 == 0);
            yield return null;
        }
        if (aviso != null) aviso.SetActive(false);

        // Disparo (con barrido si los ángulos son distintos)
        if (rayo != null) rayo.SetActive(true);
        for (float t = 0f; t < duracion; t += Time.deltaTime)
        {
            if (pivoteLaser != null)
                pivoteLaser.rotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(anguloInicio, anguloFin, t / duracion));
            yield return null;
        }

        ApagarLaser();
        rutinaLaser = null;
    }

    private void ApagarLaser()
    {
        if (aviso != null) aviso.SetActive(false);
        if (rayo != null) rayo.SetActive(false);
        Disparando = false;
    }

    // Se va de la pantalla y desaparece
    public void Salir(Vector3 destino, float tiempo)
    {
        if (inactivo) return;
        inactivo = true;
        StopAllCoroutines();
        ApagarLaser();
        StartCoroutine(SalirYDestruir(destino, tiempo));
    }

    private IEnumerator SalirYDestruir(Vector3 destino, float tiempo)
    {
        yield return Mover(destino, tiempo);
        Destroy(gameObject);
    }

    public void RecibirDanyo(int cantidad)
    {
        if (inactivo) return;

        vida -= cantidad;
        if (vida <= 0)
        {
            Morir();
            return;
        }

        if (visual != null)
        {
            if (rutinaGolpe != null) StopCoroutine(rutinaGolpe);
            rutinaGolpe = StartCoroutine(EfectosVisuales.Golpe(visual, escalaVisual, escalaGolpe, 0.12f));
        }
    }

    private void Morir()
    {
        inactivo = true;
        StopAllCoroutines();
        ApagarLaser();
        EventosJuego.SumarPuntos(puntos, transform.position);
        AlMorir?.Invoke(this);
        Destroy(gameObject);
    }
}

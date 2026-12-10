using System;
using UnityEngine;

// Barra de radiación de la nave (oleada 2).
//  - Dentro de las zonas tóxicas se llena rápido.
//  - El planeta emite radiación: si te quedas QUIETO, también se llena (poco a poco). Moverse "ventila" la nave.
//  - Fuera de las zonas y en movimiento, baja sola.
//  - Si se llena del todo: pierdes una vida y la barra se vacía.
[RequireComponent(typeof(VidaNave))]
public class RadiacionNave : MonoBehaviour
{
    public event Action AlSobrecargar;

    [Header("Bajada")]
    [SerializeField] private float bajadaPorSegundo = 0.14f;
    [SerializeField] private float esperaAntesDeBajar = 1f;

    [Header("Quedarse quieto")]
    [Tooltip("Radiación por segundo si te quedas quieto (0.15 = la barra entera en unos 7 s).")]
    [SerializeField] private float radiacionQuieto = 0.15f;
    [Tooltip("Por debajo de esta velocidad (unidades/s) se considera que estás quieto.")]
    [SerializeField] private float velocidadQuieto = 1.2f;

    private VidaNave vida;
    private float ultimaExposicion = -10f;
    private Vector3 posAnterior;
    private float velocidadSuave = 10f;

    public float Nivel { get; private set; }
    public bool Activa { get; set; }
    public bool Expuesta => Time.time - ultimaExposicion < 0.15f;
    public bool Quieta { get; private set; }

    private void Awake()
    {
        vida = GetComponent<VidaNave>();
        posAnterior = transform.position;
    }

    public void Exponer(float cantidad)
    {
        if (!Activa || cantidad <= 0f) return;
        ultimaExposicion = Time.time;
        Sumar(cantidad);
    }

    private void Sumar(float cantidad)
    {
        Nivel = Mathf.Min(1f, Nivel + cantidad);
        if (Nivel >= 1f)
        {
            vida.RecibirDanyo(1);
            Nivel = 0f;
            AlSobrecargar?.Invoke();
        }
    }

    public void Reiniciar()
    {
        Nivel = 0f;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        if (dt > 0f)
        {
            float v = (transform.position - posAnterior).magnitude / dt;
            velocidadSuave = Mathf.Lerp(velocidadSuave, v, 1f - Mathf.Exp(-6f * dt));
        }
        posAnterior = transform.position;
        Quieta = velocidadSuave < velocidadQuieto;

        if (Activa && Quieta && !Expuesta && !PresentadorEnemigos.Activo)
        {
            Sumar(radiacionQuieto * dt);
            return;
        }
        if (Time.time - ultimaExposicion > esperaAntesDeBajar)
            Nivel = Mathf.MoveTowards(Nivel, 0f, bajadaPorSegundo * dt);
    }
}

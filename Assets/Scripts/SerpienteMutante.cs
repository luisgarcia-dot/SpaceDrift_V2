using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Serpiente morada de segmentos que cruza la pantalla haciendo eses, da la vuelta y vuelve a otra altura.
// El cuerpo bloquea las balas y hace daño; solo la CABEZA es vulnerable. Deja baba corrosiva por donde pasa.
[RequireComponent(typeof(Rigidbody))]
public class SerpienteMutante : MonoBehaviour, IDanyable
{
    [SerializeField] private SegmentoSerpiente prefabSegmento;
    [SerializeField] private int numSegmentos = 12;
    [SerializeField] private float separacion = 0.6f;
    [SerializeField] private int vidaMaxima = 30;
    [SerializeField] private int puntos = 400;
    [SerializeField] private float velocidad = 4.5f;
    [SerializeField] private float amplitud = 1.8f;
    [SerializeField] private float frecuencia = 0.35f;
    [SerializeField] private Transform visual;
    [SerializeField] private GameObject prefabOnda;

    // Alturas por las que va pasando (-1 abajo, 1 arriba): siempre el mismo patrón
    private static readonly float[] Alturas = { 0.3f, -0.4f, 0.6f, -0.1f, -0.6f, 0.45f };

    private readonly List<Vector3> historial = new List<Vector3>();
    private readonly List<SegmentoSerpiente> segmentos = new List<SegmentoSerpiente>();
    private int vida, indiceAltura;
    private float xMin, xMax, yMin, yMax, direccionX = 1f, yBase, recorrido;
    private bool saliendo, muerta, configurada;
    private Vector3 escalaVisual = Vector3.one;

    public float MultiplicadorVelocidad { get; set; } = 1f;

    private void Awake()
    {
        Rigidbody rb = GetComponent<Rigidbody>();
        rb.isKinematic = true; rb.useGravity = false;
        vida = vidaMaxima;
        if (visual != null) escalaVisual = visual.localScale;
    }

    public void Configurar(float minX, float maxX, float minY, float maxY, bool desdeIzquierda)
    {
        xMin = minX; xMax = maxX; yMin = minY; yMax = maxY;
        direccionX = desdeIzquierda ? 1f : -1f;
        yBase = Altura(Alturas[0]);
        transform.position = new Vector3(desdeIzquierda ? xMin - 2f : xMax + 2f, yBase, transform.position.z);
        historial.Clear();
        historial.Add(transform.position);
        for (int i = 0; i < numSegmentos && prefabSegmento != null; i++)
        {
            SegmentoSerpiente s = Instantiate(prefabSegmento, transform.position, Quaternion.identity);
            float k = 1f - 0.35f * i / Mathf.Max(1, numSegmentos - 1); // la cola se estrecha
            s.transform.localScale *= k;
            segmentos.Add(s);
        }
        configurada = true;
    }

    private float Altura(float rel) { return Mathf.Lerp(yMin + 1.5f, yMax - 1.5f, (rel + 1f) * 0.5f); }

    private void Update()
    {
        if (!configurada || muerta) return;

        float v = velocidad * MultiplicadorVelocidad;
        recorrido += v * Time.deltaTime;
        Vector3 p = transform.position;
        p.x += direccionX * v * Time.deltaTime;
        float yObjetivo = yBase + Mathf.Sin(recorrido * frecuencia * Mathf.PI * 2f / 4f) * amplitud;
        p.y = Mathf.MoveTowards(p.y, yObjetivo, 6f * Time.deltaTime);
        Vector3 anterior = transform.position;
        transform.position = p;

        // La cabeza mira hacia donde va
        Vector3 mov = p - anterior;
        if (visual != null && mov.sqrMagnitude > 0.0001f)
            visual.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(mov.y, mov.x) * Mathf.Rad2Deg - 90f);

        // Al salir por un lado, da la vuelta a otra altura (salvo que se esté marchando)
        bool fuera = (direccionX > 0f && p.x > xMax + 3f) || (direccionX < 0f && p.x < xMin - 3f);
        if (fuera)
        {
            if (saliendo && SegmentosFuera()) { Destruir(false); return; }
            if (!saliendo)
            {
                direccionX = -direccionX;
                indiceAltura = (indiceAltura + 1) % Alturas.Length;
                yBase = Altura(Alturas[indiceAltura]);
            }
        }

        ActualizarCuerpo();
    }

    // Cada segmento sigue el camino que ha dejado la cabeza
    private void ActualizarCuerpo()
    {
        if ((transform.position - historial[0]).sqrMagnitude > 0.0025f) historial.Insert(0, transform.position);

        float acumulado = 0f;
        int j = 0;
        for (int i = 0; i < segmentos.Count; i++)
        {
            float objetivo = separacion * (i + 1);
            while (j < historial.Count - 1)
            {
                float tramo = Vector3.Distance(historial[j], historial[j + 1]);
                if (acumulado + tramo >= objetivo)
                {
                    float k = (objetivo - acumulado) / Mathf.Max(0.0001f, tramo);
                    if (segmentos[i] != null) segmentos[i].transform.position = Vector3.Lerp(historial[j], historial[j + 1], k);
                    break;
                }
                acumulado += tramo;
                j++;
            }
        }

        int maximo = Mathf.CeilToInt(separacion * (segmentos.Count + 2) / 0.05f) + 20;
        if (historial.Count > maximo) historial.RemoveRange(maximo, historial.Count - maximo);
    }

    private bool SegmentosFuera()
    {
        foreach (SegmentoSerpiente s in segmentos)
            if (s != null && s.transform.position.x > xMin - 1f && s.transform.position.x < xMax + 1f) return false;
        return true;
    }

    public void Salir() { saliendo = true; }

    public void RecibirDanyo(int cantidad)
    {
        if (muerta) return;
        vida -= cantidad;
        if (vida <= 0) { Destruir(true); return; }
        if (visual != null) StartCoroutine(EfectosVisuales.Golpe(visual, escalaVisual, 1.2f, 0.12f));
    }

    private void Destruir(bool derrotada)
    {
        muerta = true;
        if (derrotada)
        {
            EventosJuego.SumarPuntos(puntos, transform.position);
            StartCoroutine(ExplotarCuerpo());
        }
        else
        {
            foreach (SegmentoSerpiente s in segmentos) if (s != null) Destroy(s.gameObject);
            Destroy(gameObject);
        }
    }

    // Los segmentos revientan uno tras otro, de la cabeza a la cola
    private IEnumerator ExplotarCuerpo()
    {
        if (visual != null) visual.gameObject.SetActive(false);
        Onda(transform.position, 1.4f);
        foreach (SegmentoSerpiente s in segmentos)
        {
            if (s == null) continue;
            Onda(s.transform.position, 0.8f);
            Destroy(s.gameObject);
            yield return new WaitForSeconds(0.06f);
        }
        Destroy(gameObject);
    }

    private void Onda(Vector3 pos, float radio)
    {
        if (prefabOnda == null) return;
        GameObject o = Instantiate(prefabOnda, pos, Quaternion.identity);
        OndaExplosion e = o.GetComponent<OndaExplosion>();
        if (e != null) e.Configurar(radio);
    }

    private void OnDestroy()
    {
        if (!muerta) foreach (SegmentoSerpiente s in segmentos) if (s != null) Destroy(s.gameObject);
    }
}

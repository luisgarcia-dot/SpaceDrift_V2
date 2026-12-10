using System.Collections.Generic;
using UnityEngine;

// RAYO DE UNIÓN (modo 2 jugadores): un rayo de energía une las dos naves.
//  - Lo que cruza el rayo recibe daño poco a poco.
//  - Es lo ÚNICO que rompe las CORAZAS.
//  - Solo funciona a media distancia: si las naves están pegadas o muy lejos, se apaga.
public class RayoUnion : MonoBehaviour
{
    public const float DistanciaMinima = 1.6f;
    public const float DistanciaMaxima = 12f;
    private const float Grosor = 0.32f;
    private const float CadaCuanto = 0.4f; // segundos entre daños al mismo enemigo

    private static readonly Color Azul = new Color(0.35f, 0.75f, 1f, 1f);
    private static readonly Color Naranja = new Color(1f, 0.6f, 0.2f, 1f);

    public VidaNave NaveA { get; set; }
    public VidaNave NaveB { get; set; }
    public bool Encendido { get; private set; }

    private SpriteRenderer nucleo, halo, chispaA, chispaB;
    private readonly Dictionary<IDanyable, float> ultimoDanyo = new Dictionary<IDanyable, float>();
    private readonly HashSet<IDanyable> tocadosAhora = new HashSet<IDanyable>();

    private void Awake()
    {
        halo = Crear("RayoHalo", SpritesRuntime.Rectangulo(), new Color(0.6f, 0.75f, 1f, 0.35f), 45);
        nucleo = Crear("RayoNucleo", SpritesRuntime.Rectangulo(), Color.white, 46);
        chispaA = Crear("RayoPuntaA", SpritesRuntime.CirculoSuave(), Azul, 46);
        chispaB = Crear("RayoPuntaB", SpritesRuntime.CirculoSuave(), Naranja, 46);
        Mostrar(false);
    }

    private SpriteRenderer Crear(string n, Sprite s, Color c, int orden)
    {
        GameObject go = new GameObject(n);
        go.transform.SetParent(transform, false);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = s; sr.color = c; sr.sortingOrder = orden;
        return sr;
    }

    private void Mostrar(bool si)
    {
        foreach (SpriteRenderer s in new[] { nucleo, halo, chispaA, chispaB })
            if (s != null && s.gameObject.activeSelf != si) s.gameObject.SetActive(si);
    }

    private bool NaveLista(VidaNave v) => v != null && v.isActiveAndEnabled && !v.Derribada;

    private void Update()
    {
        Encendido = false;
        if (!ModoJuego.DosJugadores || !NaveLista(NaveA) || !NaveLista(NaveB) || TiendaMercader.Abierta)
        {
            Mostrar(false);
            return;
        }

        Vector3 a = NaveA.transform.position, b = NaveB.transform.position;
        float dist = Vector2.Distance(a, b);
        if (dist < DistanciaMinima || dist > DistanciaMaxima)
        {
            Mostrar(false);
            return;
        }
        Encendido = true;
        Dibujar(a, b, dist);

        if (Time.timeScale <= 0f || PresentadorEnemigos.Activo) return;
        Danyar(a, b);
    }

    private void Dibujar(Vector3 a, Vector3 b, float dist)
    {
        Mostrar(true);
        Vector3 medio = (a + b) * 0.5f + Vector3.back * 0.5f;
        float angulo = Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg;
        Quaternion rot = Quaternion.Euler(0f, 0f, angulo);

        // Más fino y tembloroso cuanto más lejos (aviso de que se va a cortar)
        float tension = Mathf.InverseLerp(DistanciaMaxima * 0.7f, DistanciaMaxima, dist);
        float pulso = 1f + 0.25f * Mathf.Sin(Time.time * 30f) + tension * 0.4f * Mathf.Sin(Time.time * 70f);
        float grosor = Grosor * Mathf.Lerp(1f, 0.45f, tension) * pulso;

        nucleo.transform.SetPositionAndRotation(medio, rot);
        nucleo.transform.localScale = new Vector3(dist, grosor * 0.35f, 1f);
        halo.transform.SetPositionAndRotation(medio + Vector3.forward * 0.01f, rot);
        halo.transform.localScale = new Vector3(dist, grosor, 1f);
        halo.color = Color.Lerp(new Color(0.6f, 0.75f, 1f, 0.4f), new Color(1f, 0.45f, 0.4f, 0.5f), tension);

        float punta = 0.7f + 0.15f * Mathf.Sin(Time.time * 18f);
        chispaA.transform.position = a + Vector3.back * 0.5f; chispaA.transform.localScale = Vector3.one * punta;
        chispaB.transform.position = b + Vector3.back * 0.5f; chispaB.transform.localScale = Vector3.one * punta;
    }

    private void Danyar(Vector3 a, Vector3 b)
    {
        tocadosAhora.Clear();
        foreach (Collider c in Physics.OverlapCapsule(a, b, Grosor * 0.5f, ~0, QueryTriggerInteraction.Collide))
        {
            if (c == null || !c.enabled) continue;
            if (c.GetComponentInParent<VidaNave>() != null || c.GetComponentInParent<Proyectil>() != null) continue;
            if (c.GetComponentInParent<PremioVida>() != null) continue;

            IDanyable objetivo = c.GetComponentInParent<IDanyable>();
            if (objetivo == null || !tocadosAhora.Add(objetivo)) continue;
            Component comp = objetivo as Component;
            Vector3 punto = c.ClosestPoint((a + b) * 0.5f);

            // Coraza: el rayo la rompe al momento
            Coraza coraza = comp != null ? comp.GetComponent<Coraza>() : null;
            if (coraza != null && coraza.Activa) { coraza.Romper(); continue; }

            // Escudo cruzado: el rayo no pasa
            EscudoCruzado escudo = comp != null ? comp.GetComponentInParent<EscudoCruzado>() : null;
            if (escudo != null && escudo.Activo) { escudo.Rebote(punto); continue; }

            if (ultimoDanyo.TryGetValue(objetivo, out float t) && Time.time - t < CadaCuanto) continue;
            ultimoDanyo[objetivo] = Time.time;
            objetivo.RecibirDanyo(1);
            DestelloGolpe.Aplicar(comp);
            Jugosidad.Impacto(punto, new Color(0.7f, 0.85f, 1f));
        }

        // Limpieza de enemigos que ya no existen
        if (ultimoDanyo.Count > 64)
        {
            List<IDanyable> viejos = new List<IDanyable>();
            foreach (KeyValuePair<IDanyable, float> kv in ultimoDanyo)
                if (kv.Key == null || (kv.Key as Component) == null || Time.time - kv.Value > 2f) viejos.Add(kv.Key);
            foreach (IDanyable v in viejos) ultimoDanyo.Remove(v);
        }
    }
}

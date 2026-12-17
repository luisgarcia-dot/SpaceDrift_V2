using System.Collections.Generic;
using UnityEngine;

// Aspecto de la nave del jugador (el diseño de Luis):
//  - FUEGO con física: las partículas se quedan en el mundo (dejan estela al moverse), heredan parte del
//    movimiento de la nave, tiemblan con ruido, se encogen al apagarse y crecen al acelerar.
//    Con la nave caída (2 jugadores) el motor se apaga.
//  - Nave más CLARA para que no se confunda con el fondo: colores y sombras más luminosos
//    y un halo suave detrás.
// La añade sola el GestorPartida (la nave 2, al ser una copia, también la lleva).
[RequireComponent(typeof(Rigidbody))]
public class AspectoNave : MonoBehaviour
{
    [Header("Fuego")]
    [SerializeField] private float velocidadMaxima = 7f;
    [Range(0f, 1f)] [SerializeField] private float heredarMovimiento = 0.35f;
    [SerializeField] private float temblor = 0.35f;

    [Header("Color")]
    [Tooltip("Cuánto se aclara la nave (1 = como en el modelo).")]
    [SerializeField] private float brillo = 1.35f;
    [Range(0f, 1f)] [SerializeField] private float aclararSombras = 0.45f;
    [SerializeField] private Color colorHalo = new Color(0.55f, 0.8f, 1f, 0.28f);
    [SerializeField] private float tamanyoHalo = 2.4f;

    private class Fuego
    {
        public ParticleSystem ps;
        public float emision, velocidad, tamanyo;
    }

    private readonly List<Fuego> fuegos = new List<Fuego>();
    private Rigidbody rb;
    private VidaNave vida;
    private SpriteRenderer halo;
    private float suavizado;

    private void Start()
    {
        rb = GetComponent<Rigidbody>();
        vida = GetComponent<VidaNave>();
        PrepararFuego();
        Aclarar();
        CrearHalo();
    }

    // ----- Fuego -----

    private void PrepararFuego()
    {
        foreach (ParticleSystem ps in GetComponentsInChildren<ParticleSystem>(true))
        {
            ParticleSystem.MainModule main = ps.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World; // estela: lo que sale se queda atrás
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;

            ParticleSystem.InheritVelocityModule herencia = ps.inheritVelocity;
            herencia.enabled = true;
            herencia.mode = ParticleSystemInheritVelocityMode.Initial;
            herencia.curveMultiplier = heredarMovimiento;

            ParticleSystem.NoiseModule ruido = ps.noise;
            ruido.enabled = true;
            ruido.strength = temblor;
            ruido.frequency = 2.5f;
            ruido.scrollSpeed = 1.5f;
            ruido.damping = true;

            ParticleSystem.SizeOverLifetimeModule tam = ps.sizeOverLifetime;
            if (!tam.enabled)
            {
                tam.enabled = true;
                tam.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.6f, 0.7f), new Keyframe(1f, 0f)));
            }

            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            if (!col.enabled)
            {
                col.enabled = true;
                Gradient g = new Gradient();
                g.SetKeys(
                    new[] { new GradientColorKey(new Color(1f, 0.95f, 0.6f), 0f), new GradientColorKey(new Color(1f, 0.55f, 0.15f), 0.4f), new GradientColorKey(new Color(0.8f, 0.15f, 0.1f), 1f) },
                    new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.5f), new GradientAlphaKey(0f, 1f) });
                col.color = new ParticleSystem.MinMaxGradient(g);
            }

            fuegos.Add(new Fuego
            {
                ps = ps,
                emision = ps.emission.rateOverTimeMultiplier,
                velocidad = main.startSpeedMultiplier,
                tamanyo = main.startSizeMultiplier,
            });
        }
    }

    private void Update()
    {
        if (fuegos.Count == 0) return;
        bool apagado = vida != null && vida.Derribada;
        float v = rb != null ? new Vector2(rb.linearVelocity.x, rb.linearVelocity.y).magnitude : 0f;
        float k = Mathf.Clamp01(v / Mathf.Max(0.1f, velocidadMaxima));
        suavizado = Mathf.Lerp(suavizado, apagado ? -1f : k, 1f - Mathf.Exp(-6f * Time.deltaTime));
        float parpadeo = 1f + 0.12f * Mathf.Sin(Time.time * 31f) + 0.08f * Mathf.Sin(Time.time * 53f);
        float fuerza = Mathf.Max(0f, suavizado);

        foreach (Fuego f in fuegos)
        {
            if (f.ps == null) continue;
            ParticleSystem.EmissionModule em = f.ps.emission;
            em.rateOverTimeMultiplier = suavizado < 0f ? 0f : f.emision * (0.6f + 1.2f * fuerza);
            ParticleSystem.MainModule main = f.ps.main;
            main.startSpeedMultiplier = f.velocidad * (1f + 0.9f * fuerza);
            main.startSizeMultiplier = f.tamanyo * (0.85f + 0.45f * fuerza) * parpadeo;
        }

        if (halo != null)
        {
            Color c = colorHalo;
            c.a *= 0.85f + 0.15f * Mathf.Sin(Time.time * 2.5f);
            halo.color = c;
        }
    }

    // ----- Color -----

    private void Aclarar()
    {
        MaterialPropertyBlock mpb = new MaterialPropertyBlock();
        foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
        {
            if (r is ParticleSystemRenderer || r is SpriteRenderer || r.sharedMaterial == null) continue;
            Material m = r.sharedMaterial;
            r.GetPropertyBlock(mpb);
            // Si ya tiene un color propio (p. ej. el naranja de la nave 2) se aclara ese
            if (m.HasProperty("_Color"))
            {
                Color baseC = mpb.HasColor("_Color") ? mpb.GetColor("_Color") : m.GetColor("_Color");
                mpb.SetColor("_Color", new Color(baseC.r * brillo, baseC.g * brillo, baseC.b * brillo, baseC.a));
            }
            if (m.HasProperty("_BaseColor"))
            {
                Color baseC = mpb.HasColor("_BaseColor") ? mpb.GetColor("_BaseColor") : m.GetColor("_BaseColor");
                mpb.SetColor("_BaseColor", new Color(baseC.r * brillo, baseC.g * brillo, baseC.b * brillo, baseC.a));
            }
            if (m.HasProperty("_ShadowColor"))
                mpb.SetColor("_ShadowColor", Color.Lerp(m.GetColor("_ShadowColor"), Color.white, aclararSombras));
            r.SetPropertyBlock(mpb);
        }
    }

    // Halo suave detrás de la nave: la separa del fondo
    private void CrearHalo()
    {
        if (transform.Find("HaloNave") != null) { halo = transform.Find("HaloNave").GetComponent<SpriteRenderer>(); return; }
        halo = SpritesRuntime.Hijo(transform, "HaloNave", SpritesRuntime.CirculoSuave(), colorHalo, tamanyoHalo, -5, 0.6f);
    }
}

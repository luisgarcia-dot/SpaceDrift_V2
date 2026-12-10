using UnityEngine;

// Efectos de explosión con formas claras y duras (estilo dibujo animado, no realista):
// destello blanco de un instante + anillo que se expande + chispas en estrella que frenan.
// Todo con sprites creados por código y tiempo real, para que se vea igual durante el hitstop.
public class Estallido : MonoBehaviour
{
    private struct Pieza { public Transform t; public SpriteRenderer sr; public Vector3 vel; public float largo, ancho; public Color color; }

    private Pieza[] chispas;
    private SpriteRenderer destello, anillo, contornoAnillo;
    private float inicio, duracion, radio;
    private Color colorAnillo;

    private static Sprite spriteAnillo;
    private static readonly Color Contorno = new Color(0.08f, 0.04f, 0.12f, 1f);

    // Anillo blanco con el centro vacío (para la onda)
    public static Sprite Anillo()
    {
        if (spriteAnillo != null) return spriteAnillo;
        const int n = 128;
        Texture2D t = new Texture2D(n, n, TextureFormat.RGBA32, false);
        Color[] px = new Color[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n * 0.5f, n * 0.5f)) / (n * 0.5f);
                float a = Mathf.Clamp01((1f - d) * 30f) * Mathf.Clamp01((d - 0.78f) * 30f);
                px[y * n + x] = new Color(1f, 1f, 1f, a);
            }
        t.SetPixels(px); t.Apply();
        spriteAnillo = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
        return spriteAnillo;
    }

    // Explosión completa (la usa OndaExplosion). 'diametro' en unidades del mundo.
    public static void Explosion(Vector3 pos, float diametro, Color color)
    {
        Estallido e = Crear(pos, 0.45f);
        e.radio = diametro * 0.5f;
        e.colorAnillo = color;
        e.destello = NuevaPieza(e.transform, SpritesRuntime.CirculoSolido(), Color.white, diametro * 0.75f, 46);
        e.contornoAnillo = NuevaPieza(e.transform, Anillo(), Contorno, diametro * 0.3f, 44);
        e.anillo = NuevaPieza(e.transform, Anillo(), color, diametro * 0.3f, 45);
        e.CrearChispas(Mathf.Clamp(Mathf.RoundToInt(6 + diametro * 2f), 6, 14), diametro * 3.2f, color, 0.12f * diametro + 0.08f);
    }

    // Chispas sueltas (impacto de una bala)
    public static void Chispas(Vector3 pos, Color color, int cantidad, float fuerza)
    {
        Estallido e = Crear(pos, 0.18f);
        e.destello = NuevaPieza(e.transform, SpritesRuntime.CirculoSolido(), Color.white, 0.35f, 46);
        e.CrearChispas(cantidad, 6f * fuerza, color, 0.06f);
    }

    // Fogonazo del cañón: un destello alargado en la dirección del disparo
    public static void Fogonazo(Vector3 pos, Vector2 dir, float tamanyo)
    {
        Estallido e = Crear(pos, 0.07f);
        float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        e.destello = NuevaPieza(e.transform, SpritesRuntime.CirculoSolido(), new Color(1f, 0.97f, 0.8f, 1f), 0.45f * tamanyo, 46);
        e.destello.transform.localScale = new Vector3(0.7f * tamanyo, 0.35f * tamanyo, 1f);
        e.destello.transform.rotation = Quaternion.Euler(0f, 0f, ang);
        e.destello.transform.position = pos + (Vector3)(dir.normalized * 0.2f * tamanyo);
    }

    private static Estallido Crear(Vector3 pos, float duracion)
    {
        GameObject go = new GameObject("Estallido");
        go.transform.position = new Vector3(pos.x, pos.y, pos.z - 0.3f);
        Estallido e = go.AddComponent<Estallido>();
        e.inicio = Time.unscaledTime;
        e.duracion = duracion;
        return e;
    }

    private static SpriteRenderer NuevaPieza(Transform padre, Sprite s, Color c, float tam, int orden)
    {
        GameObject go = new GameObject("Pieza");
        go.transform.SetParent(padre, false);
        go.transform.localScale = new Vector3(tam, tam, 1f);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = s; sr.color = c; sr.sortingOrder = orden;
        return sr;
    }

    private void CrearChispas(int n, float velocidad, Color color, float ancho)
    {
        chispas = new Pieza[n];
        float desfase = Random.value * 360f;
        for (int i = 0; i < n; i++)
        {
            float a = (desfase + 360f * i / n + Random.Range(-12f, 12f)) * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
            SpriteRenderer sr = NuevaPieza(transform, SpritesRuntime.Rectangulo(), i % 2 == 0 ? Color.white : color, 1f, 47);
            chispas[i] = new Pieza { t = sr.transform, sr = sr, vel = dir * velocidad * Random.Range(0.7f, 1.2f), largo = ancho * 4f, ancho = ancho, color = sr.color };
            sr.transform.rotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
        }
    }

    private void Update()
    {
        float edad = Time.unscaledTime - inicio;
        float k = Mathf.Clamp01(edad / duracion);
        float dt = Time.unscaledDeltaTime;

        // Destello: solo los primeros instantes, encogiéndose
        if (destello != null)
        {
            float d = Mathf.Clamp01(edad / 0.07f);
            destello.enabled = d < 1f;
            destello.transform.localScale *= 1f - 0.5f * d * dt * 30f;
        }

        // Anillo: crece rápido y frena, y se va adelgazando
        if (anillo != null)
        {
            float r = radio * 2f * (0.3f + 0.75f * (1f - (1f - k) * (1f - k)));
            anillo.transform.localScale = new Vector3(r, r, 1f);
            contornoAnillo.transform.localScale = new Vector3(r * 1.06f, r * 1.06f, 1f);
            Color c = Color.Lerp(Color.white, colorAnillo, k * 2f); c.a = 1f - k;
            anillo.color = c;
            contornoAnillo.color = new Color(Contorno.r, Contorno.g, Contorno.b, (1f - k) * 0.8f);
        }

        // Chispas: salen disparadas, frenan y se acortan
        if (chispas != null)
            for (int i = 0; i < chispas.Length; i++)
            {
                Pieza p = chispas[i];
                if (p.t == null) continue;
                p.t.position += p.vel * dt;
                p.vel *= Mathf.Exp(-7f * dt);
                float vida = 1f - k;
                p.t.localScale = new Vector3(Mathf.Max(0.02f, p.largo * vida * (0.4f + p.vel.magnitude * 0.08f)), p.ancho, 1f);
                chispas[i] = p;
            }

        if (edad >= duracion) Destroy(gameObject);
    }
}

using System.Collections.Generic;
using UnityEngine;

// ESCUDO CRUZADO (solo en modo 2 jugadores, en los jefes): las balas rebotan contra él.
// Solo cae si las DOS naves le aciertan casi a la vez desde LADOS OPUESTOS (fuego cruzado).
// Al caer se queda abierto unos segundos y luego vuelve a salir.
public class EscudoCruzado : MonoBehaviour
{
    private const float Ventana = 1.2f;          // segundos entre el disparo de una nave y el de la otra
    private const float AnguloMinimo = 75f;      // diferencia mínima entre las dos direcciones de disparo

    private static readonly Color ColorEscudo = new Color(0.8f, 0.45f, 1f, 1f);

    public bool Activo => !abierto && ModoJuego.DosJugadores;

    private float duracionAbierto = 4f;
    private bool abierto;
    private float finAbierto, golpe, radio = 1f;
    private Color colorGolpe = Color.white;
    private SpriteRenderer anillo, anillo2, contorno, brillo;
    private Collider[] cols;
    private readonly Dictionary<Transform, Disparo> ultimos = new Dictionary<Transform, Disparo>();

    private struct Disparo { public Vector2 dir; public float t; }

    public static EscudoCruzado Poner(GameObject objetivo, float segundosAbierto = 4f)
    {
        if (objetivo == null) return null;
        EscudoCruzado e = objetivo.GetComponent<EscudoCruzado>();
        if (e == null) e = objetivo.AddComponent<EscudoCruzado>();
        e.duracionAbierto = segundosAbierto;
        return e;
    }

    private void Start()
    {
        Bounds b = new Bounds(transform.position, Vector3.zero);
        bool hay = false;
        cols = GetComponentsInChildren<Collider>(true);
        foreach (Collider col in cols)
        {
            if (!col.enabled) continue;
            if (!hay) { b = col.bounds; hay = true; } else b.Encapsulate(col.bounds);
        }
        radio = hay ? Mathf.Max(b.extents.x, b.extents.y) + 0.35f : 1.2f;

        contorno = Oleada3Util.Suelto("EscudoContorno", Estallido.Anillo(), new Color(0.08f, 0.04f, 0.12f, 0.9f), 48);
        anillo = Oleada3Util.Suelto("EscudoCruzado", Estallido.Anillo(), ColorEscudo, 49);
        anillo2 = Oleada3Util.Suelto("EscudoCruzado2", Estallido.Anillo(), new Color(1f, 1f, 1f, 0.5f), 49);
        brillo = Oleada3Util.Suelto("EscudoBrillo", SpritesRuntime.CirculoSuave(), new Color(0.8f, 0.45f, 1f, 0.2f), 47);
    }

    private void Mostrar(bool si)
    {
        foreach (SpriteRenderer s in new[] { anillo, anillo2, contorno, brillo }) if (s != null && s.gameObject.activeSelf != si) s.gameObject.SetActive(si);
    }

    private void LateUpdate()
    {
        if (anillo == null) return;
        bool golpeable = false;
        if (cols != null) foreach (Collider c in cols) if (c != null && c.enabled && c.gameObject.activeInHierarchy) { golpeable = true; break; }
        if (!golpeable || !ModoJuego.DosJugadores) { Mostrar(false); return; }

        if (abierto)
        {
            if (Time.time < finAbierto) { Mostrar(false); return; }
            abierto = false;
            golpe = 1f;
            ultimos.Clear();
            Estallido.Chispas(transform.position, ColorEscudo, 8, 0.7f);
        }

        Mostrar(true);
        golpe = Mathf.MoveTowards(golpe, 0f, Time.deltaTime * 4f);
        float d = radio * 2f * (1f + 0.05f * Mathf.Sin(Time.time * 5f) + 0.12f * golpe);
        Vector3 p = transform.position + Vector3.back * 0.95f;
        anillo.transform.position = p; anillo.transform.localScale = Vector3.one * d;
        anillo.transform.rotation = Quaternion.Euler(0f, 0f, Time.time * 60f);
        anillo2.transform.position = p + Vector3.forward * 0.005f; anillo2.transform.localScale = Vector3.one * d * 0.9f;
        anillo2.transform.rotation = Quaternion.Euler(0f, 0f, -Time.time * 90f);
        contorno.transform.position = p + Vector3.forward * 0.01f; contorno.transform.localScale = Vector3.one * d * 1.06f;
        brillo.transform.position = p + Vector3.forward * 0.02f; brillo.transform.localScale = Vector3.one * d * 1.25f;
        anillo.color = Color.Lerp(ColorEscudo, colorGolpe, golpe);
    }

    // Una bala de una nave ha chocado contra el escudo
    public void Impacto(Transform quien, Vector2 direccionBala, Vector3 pos, Color colorNave)
    {
        golpe = 1f;
        colorGolpe = colorNave;
        Estallido.Chispas(pos, colorNave, 3, 0.5f);
        if (quien == null || direccionBala.sqrMagnitude < 0.0001f) return;

        Vector2 dir = direccionBala.normalized;
        ultimos[quien] = new Disparo { dir = dir, t = Time.time };
        foreach (KeyValuePair<Transform, Disparo> otro in ultimos)
        {
            if (otro.Key == quien || otro.Key == null) continue;
            if (Time.time - otro.Value.t > Ventana) continue;
            if (Vector2.Angle(otro.Value.dir, dir) >= AnguloMinimo) { Abrir(); return; }
        }
    }

    // Lo toca el rayo de unión: rebota
    public void Rebote(Vector3 pos)
    {
        golpe = 1f;
        colorGolpe = Color.white;
        Estallido.Chispas(pos, ColorEscudo, 2, 0.4f);
    }

    private void Abrir()
    {
        abierto = true;
        finAbierto = Time.time + duracionAbierto;
        Estallido.Explosion(transform.position, radio * 2.2f, ColorEscudo);
        Jugosidad.Trauma(0.35f);
        Jugosidad.Cartel("¡FUEGO CRUZADO!", ColorEscudo, 120f, 0.9f);
        Mostrar(false);
    }

    private void OnDisable() { Mostrar(false); }

    private void OnDestroy()
    {
        foreach (SpriteRenderer s in new[] { anillo, anillo2, contorno, brillo }) if (s != null) Destroy(s.gameObject);
    }
}

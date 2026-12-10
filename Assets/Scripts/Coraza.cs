using UnityEngine;

// CORAZA (solo en modo 2 jugadores): las balas de la nave rebotan contra ella.
// Solo se rompe con el RAYO DE UNIÓN entre las dos naves. En los jefes vuelve a salir al cabo de unos segundos.
public class Coraza : MonoBehaviour
{
    public bool Activa { get; private set; } = true;

    private float radio = 1f, rearmar, finRoto, golpe;
    private SpriteRenderer anillo, contorno, brillo;
    private Collider[] cols;

    // rearmarSegundos = 0 → no vuelve a salir
    public static Coraza Poner(GameObject objetivo, float rearmarSegundos)
    {
        if (objetivo == null) return null;
        Coraza c = objetivo.GetComponent<Coraza>();
        if (c == null) c = objetivo.AddComponent<Coraza>();
        c.rearmar = rearmarSegundos;
        return c;
    }

    private void Start()
    {
        // Tamaño según lo que ocupa el objeto
        Bounds b = new Bounds(transform.position, Vector3.zero);
        bool hay = false;
        cols = GetComponentsInChildren<Collider>(true);
        foreach (Collider col in cols)
        {
            if (!col.enabled) continue;
            if (!hay) { b = col.bounds; hay = true; } else b.Encapsulate(col.bounds);
        }
        radio = hay ? Mathf.Max(b.extents.x, b.extents.y) + 0.25f : 1f;

        contorno = Oleada3Util.Suelto("CorazaContorno", Estallido.Anillo(), new Color(0.08f, 0.04f, 0.12f, 0.9f), 48);
        anillo = Oleada3Util.Suelto("Coraza", Estallido.Anillo(), new Color(0.7f, 0.78f, 0.9f, 1f), 49);
        brillo = Oleada3Util.Suelto("CorazaBrillo", SpritesRuntime.CirculoSuave(), new Color(0.6f, 0.75f, 1f, 0.18f), 47);
        Mostrar(true);
    }

    private void Mostrar(bool si)
    {
        foreach (SpriteRenderer s in new[] { anillo, contorno, brillo }) if (s != null) s.gameObject.SetActive(si);
    }

    private void LateUpdate()
    {
        if (anillo == null) return;
        // Solo se ve si el objeto se puede golpear ahora mismo (p. ej. el ojo del jefe solo en su fase)
        bool golpeable = false;
        if (cols != null) foreach (Collider c in cols) if (c != null && c.enabled && c.gameObject.activeInHierarchy) { golpeable = true; break; }
        if (!golpeable || !ModoJuego.DosJugadores) { Mostrar(false); return; }
        if (!Activa)
        {
            if (rearmar > 0f && Time.time >= finRoto)
            {
                Activa = true;
                golpe = 1f;
                Mostrar(true);
                Estallido.Chispas(transform.position, new Color(0.7f, 0.8f, 1f), 6, 0.6f);
            }
            else return;
        }
        Mostrar(true);
        golpe = Mathf.MoveTowards(golpe, 0f, Time.deltaTime * 5f);
        float d = radio * 2f * (1f + 0.04f * Mathf.Sin(Time.time * 6f) + 0.12f * golpe);
        Vector3 p = transform.position + Vector3.back * 0.9f;
        anillo.transform.position = p; anillo.transform.localScale = Vector3.one * d;
        anillo.transform.rotation = Quaternion.Euler(0f, 0f, Time.time * 40f);
        contorno.transform.position = p + Vector3.forward * 0.01f; contorno.transform.localScale = Vector3.one * d * 1.06f;
        brillo.transform.position = p + Vector3.forward * 0.02f; brillo.transform.localScale = Vector3.one * d * 1.2f;
        anillo.color = Color.Lerp(new Color(0.7f, 0.78f, 0.9f, 1f), Color.white, golpe);
    }

    // Una bala de la nave ha chocado: rebota
    public void Rebote(Vector3 pos)
    {
        golpe = 1f;
        Estallido.Chispas(pos, new Color(0.75f, 0.8f, 0.95f), 3, 0.5f);
    }

    // Rayo de unión
    public void Romper()
    {
        if (!Activa) return;
        Activa = false;
        Estallido.Explosion(transform.position, radio * 1.6f, new Color(0.7f, 0.8f, 1f));
        Jugosidad.Trauma(0.25f);
        Mostrar(false);
        if (rearmar > 0f) finRoto = Time.time + rearmar;
        else Destroy(this);
    }

    private void OnDisable() { Mostrar(false); }

    private void OnDestroy()
    {
        foreach (SpriteRenderer s in new[] { anillo, contorno, brillo }) if (s != null) Destroy(s.gameObject);
    }
}

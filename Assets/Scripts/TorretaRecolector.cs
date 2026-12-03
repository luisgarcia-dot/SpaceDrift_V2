using System;
using System.Collections;
using UnityEngine;

// Torreta colgada del casco del Recolector (fase 1). Cada una tiene SU ataque, siempre el mismo:
//   Ráfaga  → 3 balas apuntadas            Abanico → abanico de 7 balas
//   Misil   → misil que te persigue        Láser   → columna de láser hacia abajo
// Aviso: la punta del cañón brilla antes de disparar. Cuando caen otras torretas, se vuelve "furiosa".
public class TorretaRecolector : MonoBehaviour, IDanyable
{
    public enum Tipo { Rafaga, Abanico, Misil, Laser }

    public event Action<TorretaRecolector> AlDestruirse;

    [SerializeField] private Tipo tipo;
    [SerializeField] private int vidaMaxima = 14;
    [SerializeField] private Transform visual;
    [Tooltip("Pieza que gira para apuntar (apunta hacia abajo en reposo).")]
    [SerializeField] private Transform canon;
    [SerializeField] private Transform punta;

    public Tipo TipoTorreta => tipo;
    public bool Viva => vida > 0;
    public float Fraccion => Mathf.Clamp01(vida / (float)Mathf.Max(1, vidaMaxima));

    private int vida;
    private JefeRecolector jefe;
    private Collider[] colliders;
    private SpriteRenderer brillo, avisoLaser, rayoLaser;
    private Vector3 escalaVisual = Vector3.one;

    private void Awake()
    {
        jefe = GetComponentInParent<JefeRecolector>();
        colliders = GetComponents<Collider>();
        vida = vidaMaxima;
        if (visual != null) escalaVisual = visual.localScale;
        Transform t = punta != null ? punta : transform;
        brillo = SpritesRuntime.Hijo(t, "Brillo", SpritesRuntime.CirculoSuave(), new Color(1f, 0.5f, 0.15f, 0f), 2.4f, 30, -0.3f);

        avisoLaser = Oleada3Util.Suelto("AvisoLaserTorreta", SpritesRuntime.Rectangulo(), new Color(1f, 0.25f, 0.2f, 0.9f), 30);
        rayoLaser = Oleada3Util.Suelto("LaserTorreta", SpritesRuntime.Rectangulo(), new Color(1f, 0.6f, 0.4f, 1f), 31);
        BoxCollider col = rayoLaser.gameObject.AddComponent<BoxCollider>();
        col.isTrigger = true; col.size = new Vector3(0.75f, 1f, 2f);
        Rigidbody rb = rayoLaser.gameObject.AddComponent<Rigidbody>();
        rb.isKinematic = true; rb.useGravity = false;
        rayoLaser.gameObject.AddComponent<DanoContacto>();
        rayoLaser.gameObject.AddComponent<IgnorarBalas>();
    }

    private void Update()
    {
        if (!Viva || canon == null) return;
        // El cañón apunta a la nave (en reposo mira hacia abajo)
        Vector2 d = Oleada3Util.HaciaNave(canon.position, Vector2.down);
        float objetivo = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg + 90f;
        canon.rotation = Quaternion.Lerp(canon.rotation, Quaternion.Euler(0f, 0f, objetivo), 6f * Time.deltaTime);
    }

    public void Revivir()
    {
        StopAllCoroutines();
        Apagar();
        vida = vidaMaxima;
        if (visual != null) { visual.gameObject.SetActive(true); visual.localScale = escalaVisual; }
        foreach (Collider c in colliders) c.enabled = true;
    }

    // Quita la torreta sin explosión (para las fases 2 y 3)
    public void Ocultar()
    {
        StopAllCoroutines();
        Apagar();
        vida = 0;
        if (visual != null) visual.gameObject.SetActive(false);
        foreach (Collider c in colliders) c.enabled = false;
    }

    public void Apagar()
    {
        Oleada3Util.Alfa(brillo, 0f);
        if (avisoLaser != null) avisoLaser.gameObject.SetActive(false);
        if (rayoLaser != null) rayoLaser.gameObject.SetActive(false);
    }

    public void Atacar(bool furiosa)
    {
        if (!Viva) return;
        StartCoroutine(Ataque(furiosa));
    }

    private IEnumerator Ataque(bool furiosa)
    {
        float aviso = furiosa ? 0.4f : 0.6f;
        for (float t = 0f; t < aviso; t += Time.deltaTime)
        {
            Oleada3Util.Alfa(brillo, 0.9f * t / aviso);
            yield return null;
        }
        Oleada3Util.Alfa(brillo, 0f);
        Vector3 origen = punta != null ? punta.position : transform.position;
        BalaEnemiga bala = jefe != null ? jefe.PrefabBala : null;

        switch (tipo)
        {
            case Tipo.Rafaga:
                for (int i = 0; i < (furiosa ? 5 : 3); i++)
                {
                    origen = punta != null ? punta.position : transform.position;
                    Oleada3Util.Bala(bala, origen, Oleada3Util.HaciaNave(origen, Vector2.down), 7.5f);
                    yield return new WaitForSeconds(0.14f);
                }
                break;

            case Tipo.Abanico:
                for (int r = 0; r < (furiosa ? 2 : 1); r++)
                {
                    Vector2 centro = Oleada3Util.HaciaNave(origen, Vector2.down);
                    int n = furiosa ? 9 : 7;
                    float apertura = 75f;
                    for (int i = 0; i < n; i++)
                    {
                        float a = -apertura * 0.5f + apertura * i / (n - 1) + (r == 1 ? apertura / (n - 1) * 0.5f : 0f);
                        Oleada3Util.Bala(bala, origen, Quaternion.Euler(0f, 0f, a) * centro, 5.5f);
                    }
                    yield return new WaitForSeconds(0.45f);
                }
                break;

            case Tipo.Misil:
                for (int i = 0; i < (furiosa ? 2 : 1); i++)
                {
                    MisilGuiado.Crear(origen, Vector2.down, jefe != null ? jefe.PrefabOnda : null);
                    yield return new WaitForSeconds(0.5f);
                }
                break;

            case Tipo.Laser:
                yield return Laser(furiosa);
                break;
        }
    }

    // Columna de láser hacia abajo desde la torreta: línea de aviso que parpadea → láser
    private IEnumerator Laser(bool furiosa)
    {
        float aviso = furiosa ? 0.6f : 0.9f;
        float duracion = 1.1f;
        float yAbajo = jefe != null ? jefe.YMin - 2f : -8f;

        avisoLaser.gameObject.SetActive(true);
        for (float t = 0f; t < aviso; t += Time.deltaTime)
        {
            ColocarColumna(avisoLaser.transform, 0.07f, yAbajo);
            avisoLaser.enabled = Mathf.FloorToInt(t / 0.07f) % 2 == 0;
            yield return null;
        }
        avisoLaser.gameObject.SetActive(false);

        rayoLaser.gameObject.SetActive(true);
        if (jefe != null && jefe.Temblor != null) jefe.Temblor.Temblar(duracion, 0.1f, false);
        for (float t = 0f; t < duracion; t += Time.deltaTime)
        {
            ColocarColumna(rayoLaser.transform, 0.75f + 0.08f * Mathf.Sin(t * 40f), yAbajo);
            yield return null;
        }
        rayoLaser.gameObject.SetActive(false);
    }

    private void ColocarColumna(Transform t, float ancho, float yAbajo)
    {
        Vector3 o = punta != null ? punta.position : transform.position;
        float largo = Mathf.Max(0.1f, o.y - yAbajo);
        t.position = new Vector3(o.x, o.y - largo * 0.5f, Oleada3Util.ZJuego - 0.1f);
        t.localScale = new Vector3(ancho, largo, 1f);
        t.rotation = Quaternion.identity;
    }

    public void RecibirDanyo(int cantidad)
    {
        if (!Viva || jefe == null || !jefe.TorretasVulnerables) return;
        vida -= cantidad;
        if (vida > 0)
        {
            if (visual != null) StartCoroutine(EfectosVisuales.Golpe(visual, escalaVisual, 1.15f, 0.08f));
            return;
        }
        StopAllCoroutines();
        Apagar();
        EventosJuego.SumarPuntos(300, transform.position);
        Oleada3Util.Onda(jefe.PrefabOnda, transform.position, 1.6f);
        if (visual != null) visual.gameObject.SetActive(false);
        foreach (Collider c in colliders) c.enabled = false;
        AlDestruirse?.Invoke(this);
    }

    private void OnDestroy()
    {
        if (avisoLaser != null) Destroy(avisoLaser.gameObject);
        if (rayoLaser != null) Destroy(rayoLaser.gameObject);
    }
}

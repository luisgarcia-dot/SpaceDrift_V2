using UnityEngine;

// Castiga quedarse quieto (en las oleadas 1 y 3; en la 2 ya lo hace la radiación del planeta).
// Si la nave se mueve poco durante unos segundos, aparece una MIRILLA sobre ella que se va cerrando;
// al cerrarse, cae un golpe justo ahí. Basta con moverse un poco para esquivarlo.
//  - Oleada 1: un rayo de la anomalía (azul).   - Oleada 3: un disparo de la nodriza (rojo, baja desde arriba).
[RequireComponent(typeof(VidaNave))]
public class AntiCampeo : MonoBehaviour
{
    public static bool Pausado { get; set; }

    [SerializeField] private float tiempoQuieto = 2.2f;
    [Tooltip("Si en los últimos segundos te has movido menos que esto, cuentas como quieto.")]
    [SerializeField] private float radioQuieto = 1.1f;
    [SerializeField] private float tiempoMirilla = 1f;
    [SerializeField] private float radioGolpe = 1.1f;

    private VidaNave vida;
    private Vector3 ancla;
    private float quietoDesde;
    private bool apuntando, presentado;
    private float inicioMirilla;
    private Vector3 objetivo;
    private SpriteRenderer anillo, contorno, cruzH, cruzV, rayoAviso;

    private void Awake()
    {
        vida = GetComponent<VidaNave>();
        anillo = Suelto("MirillaAnillo", Estallido.Anillo(), 61);
        contorno = Suelto("MirillaContorno", Estallido.Anillo(), 60);
        cruzH = Suelto("MirillaH", SpritesRuntime.Rectangulo(), 62);
        cruzV = Suelto("MirillaV", SpritesRuntime.Rectangulo(), 62);
        rayoAviso = Suelto("RayoAviso", SpritesRuntime.Rectangulo(), 59);
        Mostrar(false);
    }

    private SpriteRenderer Suelto(string n, Sprite s, int orden)
    {
        GameObject go = new GameObject(n);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = s; sr.sortingOrder = orden;
        return sr;
    }

    private bool Activo()
    {
        GestorPartida g = GestorPartida.Instancia;
        if (g == null || !g.EnCombate || Pausado) return false;
        if (PresentadorEnemigos.Activo || TiendaMercader.Abierta || Time.timeScale < 0.5f) return false;
        RadiacionNave r = VidaNave.Buscar() != null ? VidaNave.Buscar().GetComponent<RadiacionNave>() : null;
        return r == null || !r.Activa; // en el planeta tóxico se encarga la radiación
    }

    private Color ColorTema()
    {
        GestorPartida g = GestorPartida.Instancia;
        return g != null && g.ParteActual == GestorPartida.Parte.Oleada3 ? new Color(1f, 0.25f, 0.25f) : new Color(0.35f, 0.85f, 1f);
    }

    private void Update()
    {
        if (!Activo())
        {
            apuntando = false;
            Mostrar(false);
            ancla = transform.position;
            quietoDesde = Time.time;
            return;
        }

        if (!apuntando)
        {
            if (Vector2.Distance(transform.position, ancla) > radioQuieto)
            {
                ancla = transform.position;
                quietoDesde = Time.time;
            }
            else if (Time.time - quietoDesde > tiempoQuieto)
            {
                apuntando = true;
                inicioMirilla = Time.time;
                if (!presentado)
                {
                    presentado = true;
                    PresentadorEnemigos.Presentar("quieto", transform, "¡NO TE QUEDES QUIETO!",
                        "Si te paras demasiado, te apuntan.\nMuévete antes de que se cierre la mirilla.", 130f);
                }
            }
            return;
        }

        // La mirilla sigue a la nave hasta el último cuarto de segundo y luego se queda clavada
        float k = Mathf.Clamp01((Time.time - inicioMirilla) / tiempoMirilla);
        if (k < 0.75f) objetivo = transform.position;
        DibujarMirilla(k);

        if (k >= 1f)
        {
            Golpear();
            apuntando = false;
            ancla = transform.position;
            quietoDesde = Time.time - tiempoQuieto * 0.45f; // si sigues quieto, la siguiente llega antes
        }
    }

    private void DibujarMirilla(float k)
    {
        Color c = ColorTema();
        float r = Mathf.Lerp(radioGolpe * 3.2f, radioGolpe * 2f, k);
        bool parpadeo = k > 0.75f && Mathf.FloorToInt(Time.time / 0.05f) % 2 == 0;
        Vector3 p = new Vector3(objetivo.x, objetivo.y, objetivo.z - 0.5f);

        Mostrar(true);
        anillo.transform.position = p; anillo.transform.localScale = Vector3.one * r;
        contorno.transform.position = p + Vector3.forward * 0.01f; contorno.transform.localScale = Vector3.one * r * 1.08f;
        anillo.color = parpadeo ? Color.white : c;
        contorno.color = new Color(0.08f, 0.04f, 0.12f, 0.9f);
        cruzH.transform.position = p; cruzH.transform.localScale = new Vector3(r * 1.3f, 0.05f, 1f);
        cruzV.transform.position = p; cruzV.transform.localScale = new Vector3(0.05f, r * 1.3f, 1f);
        Color cc = c; cc.a = 0.8f; cruzH.color = cc; cruzV.color = cc;

        // Oleada 3: una línea fina desde arriba marca de dónde viene el disparo
        bool nodriza = c.r > 0.9f;
        rayoAviso.gameObject.SetActive(nodriza);
        if (nodriza)
        {
            rayoAviso.transform.position = new Vector3(p.x, p.y + 15f, p.z);
            rayoAviso.transform.localScale = new Vector3(0.06f + 0.1f * k, 30f, 1f);
            rayoAviso.color = new Color(c.r, c.g, c.b, 0.3f + 0.5f * k);
        }
    }

    private void Golpear()
    {
        Mostrar(false);
        Color c = ColorTema();
        Estallido.Explosion(objetivo, radioGolpe * 2f, c);
        Jugosidad.Trauma(0.3f);
        if (vida != null && vida.isActiveAndEnabled && Vector2.Distance(vida.transform.position, objetivo) < radioGolpe)
            vida.RecibirDanyo(1);
    }

    private void Mostrar(bool si)
    {
        if (anillo == null) return;
        anillo.gameObject.SetActive(si); contorno.gameObject.SetActive(si);
        cruzH.gameObject.SetActive(si); cruzV.gameObject.SetActive(si);
        if (!si) rayoAviso.gameObject.SetActive(false);
    }

    private void OnDisable() { Mostrar(false); apuntando = false; }

    private void OnDestroy()
    {
        foreach (SpriteRenderer s in new[] { anillo, contorno, cruzH, cruzV, rayoAviso })
            if (s != null) Destroy(s.gameObject);
    }
}

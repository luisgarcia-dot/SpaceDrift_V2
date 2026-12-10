using System;
using System.Collections;
using UnityEngine;

// JEFE FINAL: EL RECOLECTOR (la parte baja de la nave nodriza).
// Fases (cada una es un tercio de la barra). Si mueres, vuelves al PRINCIPIO de la fase en la que estabas.
//   1 · TORRETAS → 4 torretas, cada una con su ataque (ráfaga, abanico, misil, láser). Cuantas menos quedan,
//                  más rápido atacan. Al caer la última, suelta una vida.
//   2 · EL OJO   → solo recibe daño con la compuerta ABIERTA. Orden fijo: láser de barrido → rayo tractor
//                  gigante → lluvia de jaulas (con la compuerta cerrada). A partir de la segunda vuelta,
//                  las jaulas caen a la vez que el barrido.
//   3 · EL NÚCLEO → el casco revienta y el núcleo te persigue: anillos de balas con hueco → espiral →
//                  embestida (una línea roja marca por dónde). Al 25 % se protege con un escudo: solo lo
//                  rompe un SÚPER DISPARO (la célula de energía que lanza la Centella + disparo cargado).
[RequireComponent(typeof(Rigidbody))]
public class JefeRecolector : MonoBehaviour, IJefe
{
    public event Action<float> AlCambiarVida;
    public event Action<int> AlCambiarFase;
    public event Action AlPedirCelula;
    public event Action AlMorir;

    [Header("Vida")]
    [SerializeField] private int vidaOjo = 60;
    [SerializeField] private int vidaNucleo = 48;
    [SerializeField] private float umbralEscudo = 0.25f;
    [SerializeField] private int puntos = 5000;

    [Header("Partes (las asigna el menú)")]
    [SerializeField] private Transform casco;
    [SerializeField] private TorretaRecolector[] torretas;
    [SerializeField] private Transform ojo;
    [SerializeField] private Transform compuerta;
    [SerializeField] private Transform nucleo;
    [SerializeField] private Collider colOjo;
    [SerializeField] private Collider colNucleo;

    [Header("Prefabs")]
    [SerializeField] private BalaEnemiga prefabBala;
    [SerializeField] private GameObject prefabOnda;
    [SerializeField] private PremioVida prefabPremio;

    public BalaEnemiga PrefabBala => prefabBala;
    public GameObject PrefabOnda => prefabOnda;
    public TemblorCamara Temblor { get; private set; }
    public float YMin => yMin;

    public string Nombre => "EL RECOLECTOR";
    public bool Activo { get; private set; }
    public bool Muerto { get; private set; }
    public int Fase { get; private set; } = 1;
    public bool Escudo { get; private set; }
    public bool TorretasVulnerables => Activo && Fase == 1 && !invulnerable;

    public float Porcentaje
    {
        get
        {
            if (Muerto) return 0f;
            if (Fase == 1)
            {
                float suma = 0f;
                foreach (TorretaRecolector t in torretas) if (t != null) suma += t.Fraccion;
                return (2f + suma / Mathf.Max(1, torretas.Length)) / 3f;
            }
            if (Fase == 2) return (1f + Mathf.Clamp01(ojoVida / (float)vidaOjo)) / 3f;
            return Mathf.Clamp01(nucleoVida / (float)vidaNucleo) / 3f;
        }
    }

    private float xMin = -10f, xMax = 10f, yMin = -5f, yMax = 7f, zJuego;
    private GestorOleada3 gestor;
    private int ojoVida, nucleoVida;
    private bool invulnerable, ojoAbierto, libre, embistiendo;
    private float destello;
    private Vector3 escalaCompuerta = Vector3.one, escalaNucleo = Vector3.one;
    private SpriteRenderer auraOjo, auraNucleo, anilloEscudo, avisoBarrido, rayoBarrido, avisoEmbestida;

    private Vector3 PosicionArriba => new Vector3(0f, yMax - 1.3f, zJuego);
    private Vector3 PosicionNucleo => new Vector3(0f, yMax - 3.5f, zJuego);

    // ======================= PREPARACIÓN =======================

    private void Awake()
    {
        Rigidbody rb = GetComponent<Rigidbody>();
        rb.isKinematic = true; rb.useGravity = false;
        ojoVida = vidaOjo;
        nucleoVida = vidaNucleo;
        if (compuerta != null) escalaCompuerta = compuerta.localScale;
        if (nucleo != null) escalaNucleo = nucleo.localScale;

        if (ojo != null) auraOjo = SpritesRuntime.Hijo(ojo, "Aura", SpritesRuntime.CirculoSuave(), new Color(1f, 0.2f, 0.25f, 0.15f), 3.2f, 15, 0.5f);
        if (nucleo != null)
        {
            auraNucleo = SpritesRuntime.Hijo(nucleo, "Aura", SpritesRuntime.CirculoSuave(), new Color(1f, 0.6f, 0.25f, 0.5f), 3.5f, 15, 0.5f);
            anilloEscudo = SpritesRuntime.Hijo(nucleo, "Escudo", SpritesRuntime.CirculoSuave(), new Color(0.45f, 0.9f, 1f, 0f), 4.5f, 40, -0.6f);
        }

        avisoBarrido = Oleada3Util.Suelto("AvisoBarrido", SpritesRuntime.Rectangulo(), new Color(1f, 0.25f, 0.2f, 0.9f), 30);
        rayoBarrido = Oleada3Util.Suelto("LaserBarrido", SpritesRuntime.Rectangulo(), new Color(1f, 0.7f, 0.75f, 1f), 31);
        SpriteRenderer brillo = SpritesRuntime.Hijo(rayoBarrido.transform, "Brillo", SpritesRuntime.Rectangulo(), new Color(1f, 0.25f, 0.3f, 0.4f), 1f, 29, 0.05f);
        brillo.transform.localScale = new Vector3(1f, 2.4f, 1f);
        BoxCollider col = rayoBarrido.gameObject.AddComponent<BoxCollider>();
        col.isTrigger = true; col.size = new Vector3(1f, 0.8f, 2f);
        Rigidbody rbl = rayoBarrido.gameObject.AddComponent<Rigidbody>();
        rbl.isKinematic = true; rbl.useGravity = false;
        rayoBarrido.gameObject.AddComponent<DanoContacto>();
        rayoBarrido.gameObject.AddComponent<IgnorarBalas>();
        avisoEmbestida = Oleada3Util.Suelto("AvisoEmbestida", SpritesRuntime.Rectangulo(), new Color(1f, 0.25f, 0.2f, 0.8f), 30);

        foreach (TorretaRecolector t in torretas) if (t != null) t.AlDestruirse += AlDestruirseTorreta;
        AlinearColliders();
    }

    // Las piezas están adelantadas en Z para verse en relieve, pero sus colliders tienen que quedar
    // en el plano del juego (la Z de la raíz); si no, ni las balas ni la nave los tocan.
    private void AlinearColliders()
    {
        foreach (Collider c in GetComponentsInChildren<Collider>(true))
        {
            if (c.transform == transform) continue;
            float dz = c.transform.position.z - transform.position.z;
            float escala = Mathf.Abs(c.transform.lossyScale.z) > 0.0001f ? c.transform.lossyScale.z : 1f;
            if (c is SphereCollider s) { Vector3 k = s.center; k.z -= dz / escala; s.center = k; }
            else if (c is BoxCollider b) { Vector3 k = b.center; k.z -= dz / escala; b.center = k; }
        }
    }

    public void Configurar(float minX, float maxX, float minY, float maxY, float z, GestorOleada3 quien)
    {
        xMin = minX; xMax = maxX; yMin = minY; yMax = maxY; zJuego = z;
        gestor = quien;
        Temblor = FindFirstObjectByType<TemblorCamara>();
    }

    // ======================= ENTRADA =======================

    public IEnumerator Entrar()
    {
        PonerFase1();
        Vector3 desde = PosicionArriba + Vector3.up * 6f;
        transform.position = desde;
        if (Temblor != null) Temblor.Temblar(3f, 0.25f, false);
        for (float t = 0f; t < 3f; t += Time.deltaTime)
        {
            transform.position = Vector3.Lerp(desde, PosicionArriba, Mathf.SmoothStep(0f, 1f, t / 3f));
            yield return null;
        }
        transform.position = PosicionArriba;
        Activo = true;
        AlCambiarVida?.Invoke(Porcentaje);
        AlCambiarFase?.Invoke(1);
    }

    public void EmpezarCombate()
    {
        StartCoroutine(Combate());
    }

    private IEnumerator Combate()
    {
        if (Fase == 1) yield return FaseTorretas();
        else if (Fase == 2) yield return FaseOjo();
        else yield return FaseNucleo();
    }

    private void Update()
    {
        if (!Activo || Muerto) return;

        // Deriva lenta del casco (fases 1 y 2)
        if (!libre)
        {
            float amplitud = Fase == 1 ? 1.6f : 0.8f;
            Vector3 p = transform.position;
            p.x = Mathf.Sin(Time.time * 0.35f) * amplitud;
            transform.position = p;
        }

        destello = Mathf.MoveTowards(destello, 0f, 6f * Time.deltaTime);
        if (auraOjo != null) Oleada3Util.Alfa(auraOjo, (ojoAbierto ? 0.45f : 0.12f) + destello * 0.5f);
        if (auraNucleo != null) Oleada3Util.Alfa(auraNucleo, 0.45f + 0.15f * Mathf.Sin(Time.time * 6f) + destello * 0.5f);
        if (anilloEscudo != null)
        {
            Oleada3Util.Alfa(anilloEscudo, Escudo ? 0.55f + 0.2f * Mathf.Sin(Time.time * 10f) : 0f);
            anilloEscudo.transform.localScale = Vector3.one * (4.2f + 0.3f * Mathf.Sin(Time.time * 5f));
        }
    }

    // ======================= FASE 1 · TORRETAS =======================

    private IEnumerator FaseTorretas()
    {
        int turno = 0;
        while (true)
        {
            int vivas = Vivas();
            if (vivas == 0) yield break;
            TorretaRecolector t = torretas[turno % torretas.Length];
            turno++;
            if (t == null || !t.Viva) continue;
            t.Atacar(vivas < torretas.Length);
            yield return new WaitForSeconds(Mathf.Lerp(0.7f, 1.2f, (vivas - 1) / 3f));
        }
    }

    private void AlDestruirseTorreta(TorretaRecolector t)
    {
        if (Fase == 1 && Vivas() == 0) PasarAFase(2);
    }

    private int Vivas()
    {
        int n = 0;
        foreach (TorretaRecolector t in torretas) if (t != null && t.Viva) n++;
        return n;
    }

    // ======================= FASE 2 · EL OJO =======================

    private IEnumerator FaseOjo()
    {
        int paso = 0;
        float vel = 1f;
        while (true)
        {
            int k = paso % 3;
            if (k == 0) yield return LaserBarrido(vel, paso / 3);
            else if (k == 1) yield return TractorGigante(vel);
            else if (paso < 3) yield return LluviaJaulas();
            else
            {
                StartCoroutine(LluviaJaulas());
                yield return LaserBarrido(vel * 1.1f, paso / 3);
            }
            paso++;
            if (paso % 3 == 0) vel = Mathf.Min(1.35f, vel + 0.12f);
            yield return new WaitForSeconds(1f / vel);
        }
    }

    private IEnumerator AbrirOjo(bool abrir)
    {
        if (compuerta == null) { ojoAbierto = abrir; yield break; }
        Vector3 desde = compuerta.localScale, hasta = abrir ? Vector3.zero : escalaCompuerta;
        if (!abrir) ojoAbierto = false;
        for (float t = 0f; t < 0.35f; t += Time.deltaTime)
        {
            compuerta.localScale = Vector3.Lerp(desde, hasta, t / 0.35f);
            yield return null;
        }
        compuerta.localScale = hasta;
        if (abrir) ojoAbierto = true;
    }

    // Láser desde el ojo que barre la pantalla de un lado a otro
    private IEnumerator LaserBarrido(float vel, int vuelta)
    {
        yield return AbrirOjo(true);
        float desde = vuelta % 2 == 0 ? -165f : -15f;
        float hasta = vuelta % 2 == 0 ? -15f : -165f;

        float aviso = 1f / vel;
        avisoBarrido.gameObject.SetActive(true);
        for (float t = 0f; t < aviso; t += Time.deltaTime)
        {
            ColocarRayo(avisoBarrido.transform, desde, 0.07f);
            avisoBarrido.enabled = Mathf.FloorToInt(t / 0.07f) % 2 == 0;
            destello = Mathf.Max(destello, t / aviso);
            yield return null;
        }
        avisoBarrido.gameObject.SetActive(false);

        rayoBarrido.gameObject.SetActive(true);
        float duracion = 2.4f / vel;
        if (Temblor != null) Temblor.Temblar(duracion, 0.12f, false);
        for (float t = 0f; t < duracion; t += Time.deltaTime)
        {
            float a = Mathf.Lerp(desde, hasta, Mathf.SmoothStep(0f, 1f, t / duracion));
            ColocarRayo(rayoBarrido.transform, a, 0.8f + 0.08f * Mathf.Sin(t * 40f));
            yield return null;
        }
        rayoBarrido.gameObject.SetActive(false);

        yield return new WaitForSeconds(1.2f); // "cansado": momento para dispararle
        yield return AbrirOjo(false);
    }

    private void ColocarRayo(Transform t, float angulo, float ancho)
    {
        const float largo = 32f;
        Vector3 o = ojo != null ? ojo.position : transform.position;
        Vector3 dir = Quaternion.Euler(0f, 0f, angulo) * Vector3.right;
        t.position = new Vector3(o.x, o.y, zJuego - 0.1f) + dir * largo * 0.5f;
        t.rotation = Quaternion.Euler(0f, 0f, angulo);
        t.localScale = new Vector3(largo, ancho, 1f);
    }

    // Rayo tractor gigante que te sigue despacio, mientras el ojo dispara
    private IEnumerator TractorGigante(float vel)
    {
        yield return AbrirOjo(true);
        VidaNave n = Oleada3Util.NaveCercana(transform.position);
        float x = n != null && n.isActiveAndEnabled ? n.transform.position.x : 0f;
        RayoTractor.Crear(x, 3.4f, 1f, 4f, zJuego, 0f, 1.5f * vel);
        float fin = Time.time + 5f;
        while (Time.time < fin)
        {
            yield return new WaitForSeconds(0.75f / vel);
            Vector3 o = ojo != null ? ojo.position : transform.position;
            Oleada3Util.Bala(prefabBala, o, Oleada3Util.HaciaNave(o, Vector2.down), 6f);
        }
        yield return AbrirOjo(false);
    }

    // Con la compuerta cerrada, la nodriza suelta tres jaulas
    private IEnumerator LluviaJaulas()
    {
        if (ojoAbierto) yield return AbrirOjo(false);
        Especimen[] tipos = { Especimen.Escupidor, Especimen.Mina, Especimen.Vigia };
        float[] xs = { -0.6f, 0.6f, 0f };
        for (int i = 0; i < 3; i++)
        {
            if (gestor != null) gestor.SoltarJaula(xs[i], tipos[i], 3.4f);
            yield return new WaitForSeconds(0.45f);
        }
        yield return new WaitForSeconds(2.6f);
    }

    // ======================= FASE 3 · EL NÚCLEO =======================

    private IEnumerator FaseNucleo()
    {
        libre = true;
        StartCoroutine(Perseguir());
        int paso = 0;
        while (true)
        {
            int k = paso % 3;
            if (k == 0) yield return Anillos();
            else if (k == 1) yield return Espiral();
            else yield return Embestida();
            paso++;
            yield return new WaitForSeconds(Escudo ? 1.3f : 0.9f);
        }
    }

    private IEnumerator Perseguir()
    {
        while (true)
        {
            if (!embistiendo)
            {
                VidaNave n = Oleada3Util.NaveCercana(transform.position);
                Vector3 meta = PosicionNucleo;
                if (n != null && n.isActiveAndEnabled)
                    meta = new Vector3(Mathf.Clamp(n.transform.position.x, xMin + 2f, xMax - 2f),
                        Mathf.Clamp(n.transform.position.y + 4.5f, yMin + 3.5f, yMax - 2f), zJuego);
                transform.position = Vector3.MoveTowards(transform.position, meta, 2f * Time.deltaTime);
            }
            yield return null;
        }
    }

    private IEnumerator Inflar(float tiempo)
    {
        for (float t = 0f; t < tiempo; t += Time.deltaTime)
        {
            if (nucleo != null) nucleo.localScale = escalaNucleo * (1f + 0.25f * Mathf.Sin(t / tiempo * Mathf.PI));
            destello = Mathf.Max(destello, 0.6f);
            yield return null;
        }
        if (nucleo != null) nucleo.localScale = escalaNucleo;
    }

    // Anillos de balas con un hueco por donde pasar
    private IEnumerator Anillos()
    {
        yield return Inflar(0.7f);
        Vector3 o = nucleo != null ? nucleo.position : transform.position;
        Vector2 haciaNave = Oleada3Util.HaciaNave(o, Vector2.down);
        float hueco = Mathf.Atan2(haciaNave.y, haciaNave.x) * Mathf.Rad2Deg + UnityEngine.Random.Range(-30f, 30f);
        const int balas = 26;
        for (int r = 0; r < 3; r++)
        {
            o = nucleo != null ? nucleo.position : transform.position;
            for (int i = 0; i < balas; i++)
            {
                float a = hueco + 360f * i / balas;
                float distancia = Mathf.Abs(Mathf.DeltaAngle(a, hueco));
                if (distancia < 360f / balas * 2.1f) continue; // el hueco (unas 4 balas)
                Oleada3Util.Bala(prefabBala, o, Quaternion.Euler(0f, 0f, a) * Vector2.right, 4.2f);
            }
            hueco += r % 2 == 0 ? 28f : -28f;
            yield return new WaitForSeconds(0.75f);
        }
    }

    // Espiral de dos brazos
    private IEnumerator Espiral()
    {
        yield return Inflar(0.5f);
        float a = UnityEngine.Random.value * 360f;
        for (float t = 0f; t < 2.6f; t += 0.09f)
        {
            Vector3 o = nucleo != null ? nucleo.position : transform.position;
            Oleada3Util.Bala(prefabBala, o, Quaternion.Euler(0f, 0f, a) * Vector2.right, 4f);
            Oleada3Util.Bala(prefabBala, o, Quaternion.Euler(0f, 0f, a + 180f) * Vector2.right, 4f);
            a += 13f;
            yield return new WaitForSeconds(0.09f);
        }
    }

    // Embestida: línea roja de aviso → se lanza por ella
    private IEnumerator Embestida()
    {
        embistiendo = true;
        Vector3 inicio = transform.position;
        VidaNave n = Oleada3Util.NaveCercana(transform.position);
        Vector3 objetivo = n != null && n.isActiveAndEnabled ? n.transform.position : new Vector3(0f, yMin + 2f, zJuego);
        Vector3 dir = objetivo - inicio; dir.z = 0f;
        if (dir.sqrMagnitude < 0.01f) dir = Vector3.down;
        dir.Normalize();
        Vector3 fin = inicio + dir * (Vector3.Distance(inicio, objetivo) + 2.5f);
        fin.x = Mathf.Clamp(fin.x, xMin + 1f, xMax - 1f);
        fin.y = Mathf.Clamp(fin.y, yMin + 1f, yMax - 1f);
        fin.z = zJuego;

        avisoEmbestida.gameObject.SetActive(true);
        float largo = Vector3.Distance(inicio, fin);
        avisoEmbestida.transform.position = (inicio + fin) * 0.5f + Vector3.back * 0.1f;
        avisoEmbestida.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
        avisoEmbestida.transform.localScale = new Vector3(largo, 1.4f, 1f);
        for (float t = 0f; t < 0.8f; t += Time.deltaTime)
        {
            Oleada3Util.Alfa(avisoEmbestida, Mathf.FloorToInt(t / 0.1f) % 2 == 0 ? 0.35f : 0.12f);
            transform.position = inicio + (Vector3)UnityEngine.Random.insideUnitCircle * 0.08f;
            yield return null;
        }
        avisoEmbestida.gameObject.SetActive(false);

        if (Temblor != null) Temblor.Temblar(0.4f, 0.3f, false);
        while (Vector3.Distance(transform.position, fin) > 0.05f)
        {
            transform.position = Vector3.MoveTowards(transform.position, fin, 16f * Time.deltaTime);
            yield return null;
        }
        yield return new WaitForSeconds(0.5f);
        embistiendo = false;
    }

    // ======================= DAÑO =======================

    public void DanyoParte(ParteJefe.Tipo tipo, int cantidad)
    {
        if (!Activo || Muerto || invulnerable) return;

        if (tipo == ParteJefe.Tipo.Ojo && Fase == 2)
        {
            if (!ojoAbierto) return; // compuerta cerrada: no le hace nada
            ojoVida -= cantidad;
            destello = 1f;
            AlCambiarVida?.Invoke(Porcentaje);
            if (ojoVida <= 0) PasarAFase(3);
        }
        else if (tipo == ParteJefe.Tipo.Nucleo && Fase == 3)
        {
            destello = 1f;
            if (Escudo) return; // solo el súper disparo
            nucleoVida = Mathf.Max(1, nucleoVida - cantidad);
            AlCambiarVida?.Invoke(Porcentaje);
            if (nucleoVida <= vidaNucleo * umbralEscudo)
            {
                Escudo = true;
                AlPedirCelula?.Invoke();
            }
        }
    }

    // Lo llama el súper disparo al tocar el núcleo
    public void GolpeFinal()
    {
        if (Muerto || Fase != 3 || !Escudo) return;
        Morir();
    }

    // ======================= CAMBIOS DE FASE =======================

    private void PasarAFase(int nueva)
    {
        StopAllCoroutines();
        OcultarAtaques();
        StartCoroutine(Transicion(nueva));
    }

    private IEnumerator Transicion(int nueva)
    {
        invulnerable = true;
        Fase = nueva; // si mueres durante la transición, reintentas ya la fase nueva
        if (nueva == 2)
        {
            if (prefabPremio != null) Instantiate(prefabPremio, transform.position + Vector3.down * 2.5f, Quaternion.identity);
            if (Temblor != null) Temblor.Temblar(1.5f, 0.3f, false);
            for (float t = 0f; t < 1.5f; t += Time.deltaTime)
            {
                destello = Mathf.FloorToInt(t / 0.15f) % 2 == 0 ? 1f : 0f; // el ojo parpadea: "se despierta"
                yield return null;
            }
            PonerFase2();
        }
        else if (nueva == 3)
        {
            if (Temblor != null) Temblor.Temblar(2.6f, 0.4f, true);
            for (int i = 0; i < 14; i++)
            {
                Oleada3Util.Onda(prefabOnda, transform.position + new Vector3(UnityEngine.Random.Range(-7f, 7f), UnityEngine.Random.Range(-0.5f, 1.5f), -1.5f), UnityEngine.Random.Range(1f, 2f));
                yield return new WaitForSeconds(0.16f);
            }
            PonerFase3();
            // El núcleo aparece y baja un poco
            Vector3 desde = transform.position;
            for (float t = 0f; t < 1.2f; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / 1.2f);
                transform.position = Vector3.Lerp(desde, PosicionNucleo, k);
                if (nucleo != null) nucleo.localScale = escalaNucleo * k;
                yield return null;
            }
            if (nucleo != null) nucleo.localScale = escalaNucleo;
        }
        AlCambiarVida?.Invoke(Porcentaje);
        AlCambiarFase?.Invoke(Fase);
        invulnerable = false;
        StartCoroutine(Combate());
    }

    private void PonerFase1()
    {
        Fase = 1; libre = false; Escudo = false;
        if (casco != null) casco.gameObject.SetActive(true);
        foreach (TorretaRecolector t in torretas) if (t != null) t.Revivir();
        if (ojo != null) ojo.gameObject.SetActive(true);
        if (colOjo != null) colOjo.enabled = false;
        if (compuerta != null) compuerta.localScale = escalaCompuerta;
        ojoAbierto = false;
        if (nucleo != null) nucleo.localScale = Vector3.zero;
        if (colNucleo != null) colNucleo.enabled = false;
    }

    private void PonerFase2()
    {
        Fase = 2; libre = false; Escudo = false;
        ojoVida = vidaOjo;
        if (casco != null) casco.gameObject.SetActive(true);
        foreach (TorretaRecolector t in torretas) if (t != null) t.Ocultar();
        if (ojo != null) ojo.gameObject.SetActive(true);
        if (colOjo != null) colOjo.enabled = true;
        if (compuerta != null) compuerta.localScale = escalaCompuerta;
        ojoAbierto = false;
        if (nucleo != null) nucleo.localScale = Vector3.zero;
        if (colNucleo != null) colNucleo.enabled = false;
    }

    private void PonerFase3()
    {
        Fase = 3; libre = true; Escudo = false; embistiendo = false;
        nucleoVida = vidaNucleo;
        if (casco != null) casco.gameObject.SetActive(false);
        foreach (TorretaRecolector t in torretas) if (t != null) t.Ocultar();
        if (ojo != null) ojo.gameObject.SetActive(false);
        ojoAbierto = false;
        if (nucleo != null) nucleo.localScale = escalaNucleo;
        if (colNucleo != null) colNucleo.enabled = true;
    }

    // ======================= REINTENTOS =======================

    // Para todos los ataques (la nave ha caído)
    public void Detener()
    {
        StopAllCoroutines();
        OcultarAtaques();
    }

    // Vuelve al principio de la fase actual y sigue peleando
    public void ReiniciarFase()
    {
        if (Muerto) return;
        StopAllCoroutines();
        OcultarAtaques();
        if (Fase == 1) { PonerFase1(); transform.position = PosicionArriba; }
        else if (Fase == 2) { PonerFase2(); transform.position = PosicionArriba; }
        else { PonerFase3(); transform.position = PosicionNucleo; }
        invulnerable = false;
        AlCambiarVida?.Invoke(Porcentaje);
        StartCoroutine(Combate());
    }

    private void OcultarAtaques()
    {
        foreach (TorretaRecolector t in torretas) if (t != null) { t.StopAllCoroutines(); t.Apagar(); }
        if (avisoBarrido != null) avisoBarrido.gameObject.SetActive(false);
        if (rayoBarrido != null) rayoBarrido.gameObject.SetActive(false);
        if (avisoEmbestida != null) avisoEmbestida.gameObject.SetActive(false);
        foreach (RayoTractor r in FindObjectsByType<RayoTractor>(FindObjectsSortMode.None)) Destroy(r.gameObject);
        embistiendo = false;
        if (compuerta != null && Fase == 2) { compuerta.localScale = escalaCompuerta; ojoAbierto = false; }
        if (nucleo != null && Fase == 3) nucleo.localScale = escalaNucleo;
    }

    // ======================= MUERTE =======================

    private void Morir()
    {
        Muerto = true;
        Activo = false;
        Escudo = false;
        StopAllCoroutines();
        OcultarAtaques();
        EventosJuego.SumarPuntos(puntos, transform.position);
        StartCoroutine(Muerte());
    }

    private IEnumerator Muerte()
    {
        if (Temblor != null) Temblor.Temblar(3f, 0.5f, true);
        for (float t = 0f; t < 2.6f; t += 0.12f)
        {
            Oleada3Util.Onda(prefabOnda, transform.position + (Vector3)UnityEngine.Random.insideUnitCircle * 1.5f + Vector3.back, UnityEngine.Random.Range(0.6f, 1.4f));
            if (nucleo != null) nucleo.localScale = escalaNucleo * (1f + t * 0.4f + 0.1f * Mathf.Sin(t * 50f));
            yield return new WaitForSeconds(0.12f);
        }
        Oleada3Util.Onda(prefabOnda, transform.position + Vector3.back, 5f);
        AlMorir?.Invoke();
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (avisoBarrido != null) Destroy(avisoBarrido.gameObject);
        if (rayoBarrido != null) Destroy(rayoBarrido.gameObject);
        if (avisoEmbestida != null) Destroy(avisoEmbestida.gameObject);
    }
}

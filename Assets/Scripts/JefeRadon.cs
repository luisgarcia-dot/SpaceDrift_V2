using System;
using System.Collections;
using UnityEngine;

// JEFE de la oleada 2: RADÓN, EL MUTANTE.
// Emerge desde abajo y ataca siguiendo SIEMPRE el mismo orden; cada ataque tiene un aviso propio:
//   LLUVIA DE BABAS → echa la cabeza atrás e hincha la cara; sombras amarillas marcan las columnas donde caerán
//   MIRADA LÁSER    → los ojos brillan en rojo y una línea marca la altura del láser horizontal
//   MANOTAZO        → una franja roja parpadea en el lado donde va a golpear; deja gas tóxico abajo
//   NÚCLEO EXPUESTO → (fase 3) abre la boca y enseña su núcleo: recibe el DOBLE de daño
// Fases por vida: 1 (100–66 %) · 2 (66–33 %, más rápido + manotazo) · 3 (33–0 %, furia + núcleo)
[RequireComponent(typeof(Rigidbody))]
public class JefeRadon : MonoBehaviour, IDanyable, IJefe
{
    public event Action<float> AlCambiarVida;   // porcentaje 0..1
    public event Action<int> AlCambiarFase;
    public event Action AlMorir;

    [Header("Vida")]
    [SerializeField] private int vidaMaxima = 150;
    [SerializeField] private int puntos = 2000;

    [Header("Partes (las asigna el menú)")]
    [SerializeField] private Transform visual;
    [SerializeField] private Transform cabeza;
    [SerializeField] private Transform ojoIzq;
    [SerializeField] private Transform ojoDer;
    [SerializeField] private Transform boca;
    [SerializeField] private GameObject nucleo;
    [SerializeField] private Transform mano;
    [SerializeField] private GameObject prefabOnda;

    [Header("Ritmo por fase (1, 2, 3)")]
    [SerializeField] private float[] avisoPorFase = { 1.0f, 0.8f, 0.65f };
    [SerializeField] private float[] pausaPorFase = { 1.6f, 1.2f, 0.9f };
    [SerializeField] private float duracionLaser = 1.0f;
    [SerializeField] private float duracionNucleo = 2.6f;

    // Columnas de la lluvia de babas (-1 izquierda, 1 derecha): siempre las mismas
    private static readonly float[] ColumnasA = { -0.8f, -0.27f, 0.27f, 0.8f };
    private static readonly float[] ColumnasB = { -0.53f, 0f, 0.53f };

    private int vida, manotazos;
    private bool invulnerable, nucleoAbierto;
    private float xMin = -10f, xMax = 10f, yMin = -5f, yMax = 7f, zJuego;
    private Vector3 escalaVisual = Vector3.one, escalaCabeza = Vector3.one, escalaBoca = Vector3.one;
    private SpriteRenderer aura, brilloOjoI, brilloOjoD, avisoLaser, rayoLaser, brilloRayo, avisoMano;
    private TemblorCamara temblor;
    private VidaNave nave => VidaNave.MasCercana(transform.position); // en 2 jugadores, la más cercana

    public string Nombre => "RADÓN, EL MUTANTE";
    public bool Activo { get; private set; }
    public bool Muerto { get; private set; }
    public int Fase { get; private set; } = 1;
    public float Porcentaje => Mathf.Clamp01(vida / (float)vidaMaxima);

    private void Awake()
    {
        Rigidbody rb = GetComponent<Rigidbody>();
        rb.isKinematic = true; rb.useGravity = false;
        vida = vidaMaxima;
        if (visual != null) escalaVisual = visual.localScale;
        if (cabeza != null) escalaCabeza = cabeza.localScale;
        if (boca != null) escalaBoca = boca.localScale;
        if (nucleo != null) nucleo.SetActive(false);
        if (mano != null) mano.gameObject.SetActive(false);

        aura = SpritesRuntime.Hijo(transform, "Aura", SpritesRuntime.CirculoSuave(), new Color(0.95f, 0.88f, 0.25f, 0.22f), 10f, -50, 1f);
        aura.transform.localPosition = new Vector3(0f, -0.5f, 1.5f);
        if (ojoIzq != null) brilloOjoI = SpritesRuntime.Hijo(ojoIzq, "Brillo", SpritesRuntime.CirculoSuave(), new Color(1f, 0.25f, 0.2f, 0f), 2.6f, 20, -0.4f);
        if (ojoDer != null) brilloOjoD = SpritesRuntime.Hijo(ojoDer, "Brillo", SpritesRuntime.CirculoSuave(), new Color(1f, 0.25f, 0.2f, 0f), 2.6f, 20, -0.4f);

        // Láser horizontal y avisos: objetos sueltos (no hijos), para colocarlos en cualquier punto de la pantalla
        avisoLaser = Suelto("AvisoLaser", SpritesRuntime.Rectangulo(), new Color(1f, 0.2f, 0.2f, 0.9f), 30);
        rayoLaser = Suelto("RayoLaser", SpritesRuntime.Rectangulo(), new Color(1f, 0.75f, 0.8f, 1f), 31);
        brilloRayo = SpritesRuntime.Hijo(rayoLaser.transform, "Brillo", SpritesRuntime.Rectangulo(), new Color(1f, 0.3f, 0.35f, 0.4f), 1f, 29, 0.05f);
        brilloRayo.transform.localScale = new Vector3(1f, 2.4f, 1f);
        BoxCollider col = rayoLaser.gameObject.AddComponent<BoxCollider>();
        col.isTrigger = true; col.size = new Vector3(1f, 0.8f, 2f);
        rayoLaser.gameObject.AddComponent<DanoContacto>();
        rayoLaser.gameObject.AddComponent<IgnorarBalas>();
        avisoMano = Suelto("AvisoManotazo", SpritesRuntime.Rectangulo(), new Color(1f, 0.25f, 0.2f, 0.3f), 28);
    }

    private SpriteRenderer Suelto(string nombre, Sprite sprite, Color color, int orden)
    {
        GameObject go = new GameObject(nombre);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite; sr.color = color; sr.sortingOrder = orden;
        go.SetActive(false);
        return sr;
    }

    public void Configurar(float minX, float maxX, float minY, float maxY, float z)
    {
        xMin = minX; xMax = maxX; yMin = minY; yMax = maxY; zJuego = z;
        temblor = FindFirstObjectByType<TemblorCamara>();
        
    }

    // ---------------- ENTRADA ----------------

    public IEnumerator Entrar()
    {
        Vector3 desde = new Vector3(0f, yMin - 7f, zJuego);
        Vector3 hasta = new Vector3(0f, yMin + 1.6f, zJuego);
        transform.position = desde;
        if (temblor != null) temblor.Temblar(3f, 0.25f, false);
        for (float t = 0f; t < 3f; t += Time.deltaTime)
        {
            transform.position = Vector3.Lerp(desde, hasta, Mathf.SmoothStep(0f, 1f, t / 3f));
            yield return null;
        }
        transform.position = hasta;
        Activo = true;
        AlCambiarVida?.Invoke(1f);
        yield return Rugido(false);
    }

    // ---------------- COMBATE ----------------

    public IEnumerator Combate()
    {
        int paso = 0;
        while (!Muerto)
        {
            int f = Porcentaje > 2f / 3f ? 1 : (Porcentaje > 1f / 3f ? 2 : 3);
            if (f != Fase)
            {
                Fase = f;
                paso = 0;
                yield return Rugido(true);
                continue;
            }

            float aviso = avisoPorFase[Fase - 1];
            if (Fase == 1)
            {
                if (paso % 2 == 0) yield return LluviaBabas(1, aviso);
                else yield return MiradaLaser(1, aviso);
            }
            else if (Fase == 2)
            {
                int k = paso % 3;
                if (k == 0) yield return LluviaBabas(2, aviso);
                else if (k == 1) yield return MiradaLaser(2, aviso);
                else yield return Manotazo(aviso);
            }
            else
            {
                int k = paso % 4;
                if (k == 0) yield return Furia(aviso);
                else if (k == 2) yield return Manotazo(aviso);
                else yield return NucleoExpuesto();
            }
            paso++;
            yield return new WaitForSeconds(pausaPorFase[Fase - 1]);
        }
    }

    private IEnumerator Rugido(bool cambioDeFase)
    {
        invulnerable = true;
        if (temblor != null) temblor.Temblar(1.2f, 0.35f, false);
        if (cambioDeFase) AlCambiarFase?.Invoke(Fase);
        for (float t = 0f; t < 1.2f; t += Time.deltaTime)
        {
            float k = Mathf.Sin(t / 1.2f * Mathf.PI);
            if (cabeza != null) cabeza.localScale = escalaCabeza * (1f + 0.12f * k);
            if (boca != null) boca.localScale = Vector3.Scale(escalaBoca, new Vector3(1f, 1f + 1.8f * k, 1f));
            aura.color = new Color(0.95f, 0.88f, 0.25f, 0.22f + 0.4f * k);
            yield return null;
        }
        RestaurarPose();
        invulnerable = false;
    }

    // 1) Lluvia de babas: sombras arriba → gotas que caen en esas columnas y dejan charcos abajo
    private IEnumerator LluviaBabas(int fase, float aviso)
    {
        float[][] tandas = fase == 1 ? new[] { ColumnasA } : fase == 2 ? new[] { ColumnasA, ColumnasB } : new[] { ColumnasB, ColumnasA, ColumnasB };
        for (int i = 0; i < tandas.Length; i++)
        {
            float tiempoAviso = i == 0 ? aviso : aviso * 0.7f;
            SpriteRenderer[] sombras = new SpriteRenderer[tandas[i].Length];
            for (int c = 0; c < sombras.Length; c++)
            {
                sombras[c] = Suelto("SombraBaba", SpritesRuntime.CirculoSuave(), new Color(0.95f, 0.88f, 0.2f, 0.8f), 32);
                sombras[c].transform.position = new Vector3(X(tandas[i][c]), yMax - 0.6f, zJuego);
                sombras[c].transform.localScale = new Vector3(1.8f, 1f, 1f);
                sombras[c].gameObject.SetActive(true);
            }
            for (float t = 0f; t < tiempoAviso; t += Time.deltaTime)
            {
                float k = t / tiempoAviso;
                if (cabeza != null) cabeza.localScale = Vector3.Scale(escalaCabeza, new Vector3(1f + 0.15f * k, 1f - 0.05f * k, 1f));
                bool visible = Mathf.FloorToInt(t / 0.08f) % 2 == 0;
                foreach (SpriteRenderer s in sombras) s.enabled = visible;
                yield return null;
            }
            foreach (SpriteRenderer s in sombras) Destroy(s.gameObject);
            RestaurarPose();
            foreach (float col in tandas[i])
                BalaAcida.Crear(new Vector3(X(col), yMax + 1f, zJuego), new Vector2(0f, -2.5f), 7f, 6f, yMin + 0.7f, 2f);
            yield return new WaitForSeconds(0.5f);
        }
    }

    // 2) Mirada láser: ojos rojos + línea fina a la altura de la nave → láser horizontal de lado a lado
    private IEnumerator MiradaLaser(int veces, float aviso)
    {
        float ancho = (xMax - xMin) + 6f;
        float cx = (xMin + xMax) * 0.5f;
        for (int v = 0; v < veces; v++)
        {
            float y = nave != null && nave.isActiveAndEnabled ? Mathf.Clamp(nave.transform.position.y, yMin + 0.8f, yMax - 0.8f) : 0f;
            avisoLaser.transform.position = new Vector3(cx, y, zJuego - 0.1f);
            avisoLaser.transform.localScale = new Vector3(ancho, 0.07f, 1f);
            avisoLaser.gameObject.SetActive(true);
            for (float t = 0f; t < aviso; t += Time.deltaTime)
            {
                float k = t / aviso;
                Color c = new Color(1f, 0.25f, 0.2f, 0.9f * k);
                if (brilloOjoI != null) brilloOjoI.color = c;
                if (brilloOjoD != null) brilloOjoD.color = c;
                avisoLaser.enabled = Mathf.FloorToInt(t / 0.07f) % 2 == 0;
                yield return null;
            }
            avisoLaser.gameObject.SetActive(false);

            rayoLaser.transform.position = new Vector3(cx, y, zJuego - 0.1f);
            rayoLaser.transform.localScale = new Vector3(ancho, 0.7f, 1f);
            rayoLaser.gameObject.SetActive(true);
            if (temblor != null) temblor.Temblar(duracionLaser, 0.12f, false);
            for (float t = 0f; t < duracionLaser; t += Time.deltaTime)
            {
                rayoLaser.transform.localScale = new Vector3(ancho, 0.7f + 0.08f * Mathf.Sin(t * 40f), 1f);
                yield return null;
            }
            rayoLaser.gameObject.SetActive(false);
            if (brilloOjoI != null) brilloOjoI.color = new Color(1f, 0.25f, 0.2f, 0f);
            if (brilloOjoD != null) brilloOjoD.color = new Color(1f, 0.25f, 0.2f, 0f);
            yield return new WaitForSeconds(0.35f);
        }
    }

    // 3) Manotazo: franja roja en un tercio de la pantalla → la mano baja de golpe y deja gas tóxico
    private IEnumerator Manotazo(float aviso)
    {
        bool izquierda = manotazos++ % 2 == 0;
        float ancho = (xMax - xMin) / 3f;
        float cx = izquierda ? xMin + ancho * 0.5f : xMax - ancho * 0.5f;
        float alto = yMax - yMin;

        avisoMano.transform.position = new Vector3(cx, (yMin + yMax) * 0.5f, zJuego + 0.5f);
        avisoMano.transform.localScale = new Vector3(ancho * 0.95f, alto, 1f);
        avisoMano.gameObject.SetActive(true);
        for (float t = 0f; t < aviso; t += Time.deltaTime)
        {
            avisoMano.color = new Color(1f, 0.25f, 0.2f, Mathf.FloorToInt(t / 0.1f) % 2 == 0 ? 0.35f : 0.15f);
            yield return null;
        }
        avisoMano.gameObject.SetActive(false);

        if (mano == null) yield break;
        mano.gameObject.SetActive(true);
        mano.localScale = new Vector3(ancho * 0.9f, 2.4f, 1.2f);
        Vector3 arriba = new Vector3(cx, yMax + 2.5f, zJuego);
        Vector3 abajo = new Vector3(cx, yMin + 1.1f, zJuego);
        for (float t = 0f; t < 0.18f; t += Time.deltaTime)
        {
            mano.position = Vector3.Lerp(arriba, abajo, t / 0.18f);
            yield return null;
        }
        mano.position = abajo;
        if (temblor != null) temblor.Temblar(0.4f, 0.45f, false);
        for (int k = -1; k <= 1; k++)
            ZonaToxica.Crear(new Vector3(cx + k * ancho * 0.3f, yMin + 0.8f, zJuego), 1f, 3.2f);
        yield return new WaitForSeconds(0.45f);
        for (float t = 0f; t < 0.5f; t += Time.deltaTime)
        {
            mano.position = Vector3.Lerp(abajo, arriba, t / 0.5f);
            yield return null;
        }
        mano.gameObject.SetActive(false);
    }

    // Fase 3: babas y láser a la vez
    private IEnumerator Furia(float aviso)
    {
        Coroutine babas = StartCoroutine(LluviaBabas(3, aviso));
        yield return MiradaLaser(1, aviso * 1.1f);
        yield return babas;
    }

    // Fase 3: abre la boca y enseña el núcleo (doble de daño)
    private IEnumerator NucleoExpuesto()
    {
        nucleoAbierto = true;
        if (nucleo != null) nucleo.SetActive(true);
        Vector3 escalaNucleo = nucleo != null ? nucleo.transform.localScale : Vector3.one;
        for (float t = 0f; t < duracionNucleo; t += Time.deltaTime)
        {
            float abrir = Mathf.Clamp01(t / 0.3f) * Mathf.Clamp01((duracionNucleo - t) / 0.3f);
            if (boca != null) boca.localScale = Vector3.Scale(escalaBoca, new Vector3(1.1f, 1f + 2.4f * abrir, 1f));
            if (nucleo != null) nucleo.transform.localScale = escalaNucleo * (0.9f + 0.15f * Mathf.Sin(t * 12f)) * abrir;
            yield return null;
        }
        if (nucleo != null) { nucleo.transform.localScale = escalaNucleo; nucleo.SetActive(false); }
        RestaurarPose();
        nucleoAbierto = false;
    }

    // ---------------- DAÑO Y MUERTE ----------------

    public void RecibirDanyo(int cantidad)
    {
        if (Muerto || invulnerable || !Activo) return;
        vida -= nucleoAbierto ? cantidad * 2 : cantidad;
        AlCambiarVida?.Invoke(Porcentaje);
        if (vida <= 0) { Morir(); return; }
        if (visual != null && !nucleoAbierto) StartCoroutine(EfectosVisuales.Golpe(visual, escalaVisual, 1.03f, 0.08f));
    }

    private void Morir()
    {
        Muerto = true;
        Activo = false;
        StopAllCoroutines();
        OcultarAtaques();
        RestaurarPose();
        EventosJuego.SumarPuntos(puntos, transform.position);
        StartCoroutine(Muerte());
    }

    private IEnumerator Muerte()
    {
        if (temblor != null) temblor.Temblar(2.4f, 0.4f, false);
        for (float t = 0f; t < 2.2f; t += 0.15f)
        {
            Onda(transform.position + new Vector3(UnityEngine.Random.Range(-3f, 3f), UnityEngine.Random.Range(-2.5f, 2f), -1f), UnityEngine.Random.Range(0.8f, 1.6f));
            yield return new WaitForSeconds(0.15f);
        }
        Vector3 desde = transform.position, hasta = desde + Vector3.down * 9f;
        for (float t = 0f; t < 2f; t += Time.deltaTime)
        {
            transform.position = Vector3.Lerp(desde, hasta, t / 2f);
            yield return null;
        }
        AlMorir?.Invoke();
        Destroy(gameObject);
    }

    // ---------------- UTILIDADES ----------------

    private float X(float relativo) { return Mathf.Lerp(xMin + 1f, xMax - 1f, (relativo + 1f) * 0.5f); }

    private void RestaurarPose()
    {
        if (cabeza != null) cabeza.localScale = escalaCabeza;
        if (boca != null) boca.localScale = escalaBoca;
        if (aura != null) aura.color = new Color(0.95f, 0.88f, 0.25f, 0.22f);
    }

    private void OcultarAtaques()
    {
        if (avisoLaser != null) avisoLaser.gameObject.SetActive(false);
        if (rayoLaser != null) rayoLaser.gameObject.SetActive(false);
        if (avisoMano != null) avisoMano.gameObject.SetActive(false);
        if (mano != null) mano.gameObject.SetActive(false);
        if (nucleo != null) nucleo.SetActive(false);
        nucleoAbierto = false;
        foreach (SpriteRenderer s in FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
            if (s != null && s.name == "SombraBaba") Destroy(s.gameObject);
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
        if (avisoLaser != null) Destroy(avisoLaser.gameObject);
        if (rayoLaser != null) Destroy(rayoLaser.gameObject);
        if (avisoMano != null) Destroy(avisoMano.gameObject);
    }
}

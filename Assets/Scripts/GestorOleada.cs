using System;
using System.Collections;
using UnityEngine;

// Guion de la Oleada 1 · MINUTO 1 (estilo Cuphead: patrones fijos que se aceleran)
//
//  FASE 1 · TORMENTA   (0–20 s)  lluvia densa de asteroides + cometas con línea de aviso (cada vez más seguidos)
//  FASE 2 · VIGILANCIA (20–40 s) dos vigías láser disparando por turnos (cada vez más rápido) + minas + cristal
//  FASE 3 · CAOS       (40–60 s) escupidores + barridos láser + lluvia con explosivos → tijera de láseres final
//
// Los patrones (alturas de los láseres, trayectorias de los cometas) son SIEMPRE los mismos:
// así el jugador puede aprenderlos intento tras intento.
public class GestorOleada : MonoBehaviour
{
    public event Action AlTerminarMinuto1;

    [Header("Prefabs · asteroides")]
    [SerializeField] private Asteroide pequeno;
    [SerializeField] private Asteroide mediano;
    [SerializeField] private Asteroide grande;
    [SerializeField] private Asteroide explosivo;
    [SerializeField] private Asteroide cristal;

    [Header("Prefabs · enemigos y obstáculos")]
    [SerializeField] private VigiaLaser prefabVigia;
    [SerializeField] private Escupidor prefabEscupidor;
    [SerializeField] private MinaRisuena prefabMina;
    [SerializeField] private Cometa prefabCometa;
    [SerializeField] private AvisoEntrada prefabAviso;

    [Header("Ajustes generales")]
    [SerializeField] private bool empezarAlArrancar = true;
    [SerializeField] private float tiempoAviso = 0.5f;
    [Tooltip("Distancia fuera de la pantalla a la que aparecen los asteroides.")]
    [SerializeField] private float margenFuera = 1.5f;
    [Tooltip("Distancia desde el borde (hacia dentro) a la que se dibuja el aviso.")]
    [SerializeField] private float margenAviso = 0.6f;
    [SerializeField] private float inclinacionLluvia = 15f;
    [SerializeField] private int maxEnPantalla = 12;
    [SerializeField] private Vector3 escalaLaterales = new Vector3(2f, 2f, 1f);

    [Header("Enemigos")]
    [SerializeField] private float velocidadCometa = 24f;
    [SerializeField] private float avisoCometa = 0.6f;
    [SerializeField] private float velocidadMinas = 1.2f;
    [SerializeField] private float velocidadGrupo = 2.2f;

    // x: 1 = desde la izquierda, 0 = desde la derecha · y: altura de entrada · z: altura de salida (-1 abajo, 1 arriba)
    private static readonly Vector3[] PatronCometas =
    {
        new Vector3(1, 0.6f, -0.2f), new Vector3(0, -0.4f, 0.3f), new Vector3(1, -0.7f, 0.7f), new Vector3(0, 0.8f, -0.6f),
        new Vector3(1, 0.1f, 0.1f),  new Vector3(0, 0.3f, -0.9f), new Vector3(1, 0.9f, -0.3f), new Vector3(0, -0.8f, 0.5f)
    };

    // Alturas a las que se colocan los vigías antes de cada disparo (-1 abajo, 1 arriba)
    private static readonly float[] PatronAlturas = { 0.5f, -0.3f, 0.1f, -0.7f, 0.7f, -0.1f, 0.3f, -0.5f };

    private float zJuego;
    private float xMin = -10f, xMax = 10f, yMin = -5f, yMax = 7f;
    private int indiceCometa;
    private VigiaLaser vigiaIzq, vigiaDer;
    private Escupidor escupidorA, escupidorB;

    private void Start()
    {
        VidaNave nave = VidaNave.Buscar();
        zJuego = nave != null ? nave.transform.position.z : transform.position.z;
        CalcularLimitesPantalla();

        if (empezarAlArrancar) StartCoroutine(Minuto1());
    }

    // =====================================================================
    //  GUION
    // =====================================================================

    public IEnumerator Minuto1()
    {
        float t0 = Time.time;
        CalcularLimitesPantalla(); // por si la cámara se ha alejado (modo 2 jugadores)
        Debug.Log("Oleada 1 · Minuto 1 · Fase 1: Tormenta");

        // ---------- FASE 1 · TORMENTA (0–20 s) ----------
        VidaNave naveJugador = VidaNave.Buscar();
        if (naveJugador != null)
        {
            PresentadorEnemigos.Presentar("controles", naveJugador.transform, "CONTROLES",
                "WASD para moverte · Clic para disparar\nMantén el clic para cargar un disparo potente", 180f);
        }

        // Los primeros segundos con poca lluvia, para que el primer cometa se vea bien
        StartCoroutine(Lluvia(6f, 1.8f, 0f, 0f));
        StartCoroutine(EnSegundo(t0 + 6f, () => StartCoroutine(Lluvia(14f, 1.0f, 0.15f, 0.25f))));
        StartCoroutine(EnSegundo(t0 + 8f, () => GrupoConExplosivo(0f)));
        foreach (float segundo in new[] { 5f, 8.5f, 11f, 13.5f, 16f, 18f })
        {
            StartCoroutine(EnSegundo(t0 + segundo, LanzarCometa));
        }
        StartCoroutine(EnSegundo(t0 + 19.2f, () => { LanzarCometa(); LanzarCometa(); })); // doble
        yield return EsperarHasta(t0 + 20f);

        // ---------- FASE 2 · VIGILANCIA (20–40 s) ----------
        Debug.Log("Oleada 1 · Minuto 1 · Fase 2: Vigilancia");
        vigiaIzq = CrearVigia(true, PatronAlturas[0]);
        vigiaDer = CrearVigia(false, PatronAlturas[1]);
        StartCoroutine(Lluvia(20f, 2.2f, 0.1f, 0f));
        StartCoroutine(Minas(18f, 3f));
        StartCoroutine(EnSegundo(t0 + 30f, () => LanzarDesdeArriba(cristal, 0f, 1f)));
        yield return new WaitForSeconds(1.3f); // entrada de los vigías

        // Disparos por turnos, cada vez más rápidos; en la segunda mitad con un pequeño barrido
        float inicioCiclos = Time.time;
        float finCiclos = t0 + 36f;
        bool turnoIzq = true;
        int paso = 2;
        while (Time.time < finCiclos)
        {
            float p = Mathf.InverseLerp(inicioCiclos, finCiclos, Time.time);
            float ciclo = Mathf.Lerp(3f, 1.8f, p);
            float carga = Mathf.Lerp(0.8f, 0.6f, p);
            float barrido = p > 0.5f ? 8f : 0f;

            VigiaLaser v = turnoIzq ? vigiaIzq : vigiaDer;
            if (v != null)
            {
                StartCoroutine(ReposicionarYDisparar(v, turnoIzq, PatronAlturas[paso % PatronAlturas.Length], carga, 0.8f, barrido));
            }
            turnoIzq = !turnoIzq;
            paso++;
            // El primer disparo va solo y con más margen, para que se entienda el patrón
            yield return new WaitForSeconds(paso == 3 ? ciclo + 1.2f : ciclo);
        }

        // 36–40 s: los dos a la vez
        float[,] alturasDobles = { { 0.6f, -0.6f }, { -0.1f, 0.75f } };
        for (int i = 0; i < 2; i++)
        {
            if (vigiaIzq != null) StartCoroutine(ReposicionarYDisparar(vigiaIzq, true, alturasDobles[i, 0], 0.6f, 0.9f, 0f));
            if (vigiaDer != null) StartCoroutine(ReposicionarYDisparar(vigiaDer, false, alturasDobles[i, 1], 0.6f, 0.9f, 0f));
            yield return new WaitForSeconds(2f);
        }
        yield return EsperarHasta(t0 + 40f);

        // ---------- FASE 3 · CAOS (40–60 s) ----------
        Debug.Log("Oleada 1 · Minuto 1 · Fase 3: Caos");
        if (vigiaIzq == null) vigiaIzq = CrearVigia(true, 0.3f);   // si los mataste, vuelven otros
        if (vigiaDer == null) vigiaDer = CrearVigia(false, -0.3f);
        escupidorA = CrearEscupidor(-0.5f);
        escupidorB = CrearEscupidor(0.5f);
        StartCoroutine(Lluvia(15f, 1.5f, 0.3f, 0.2f));
        StartCoroutine(EnSegundo(t0 + 50f, () => StartCoroutine(Minas(5f, 1.8f))));
        StartCoroutine(EnSegundo(t0 + 50f, () => StartCoroutine(Cometas(5f, 2.5f))));
        yield return new WaitForSeconds(1.3f);

        int ciclo3 = 0;
        float inicio3 = Time.time;
        float fin3 = t0 + 55f;
        while (Time.time < fin3)
        {
            float p = Mathf.InverseLerp(inicio3, fin3, Time.time);

            // Escupidores por turnos: 2 ráfagas, 2 abanicos, y vuelta a empezar
            Escupidor e = ciclo3 % 2 == 0 ? escupidorA : escupidorB;
            if (e != null)
            {
                if (ciclo3 % 4 < 2) e.Rafaga(3, 0.18f, 6.5f);
                else e.Abanico(5, 70f, 5f);
            }

            // A partir del segundo 45, barridos láser alternos
            if (Time.time >= t0 + 45f)
            {
                bool izq = ciclo3 % 2 == 1;
                VigiaLaser v = izq ? vigiaIzq : vigiaDer;
                if (v != null)
                {
                    float baseAng = izq ? 0f : 180f;
                    float sentido = ciclo3 % 4 < 2 ? 1f : -1f;
                    v.Laser(baseAng - 25f * sentido, baseAng + 25f * sentido, 0.7f, 1.2f);
                }
            }

            ciclo3++;
            yield return new WaitForSeconds(Mathf.Lerp(2.4f, 1.6f, p));
        }

        // 55–60 s: tijera de láseres (los dos barren toda la pantalla en sentidos opuestos)
        for (int i = 0; i < 2; i++)
        {
            if (vigiaIzq != null) vigiaIzq.MoverA(new Vector3(vigiaIzq.transform.position.x, YRelativa(0f), zJuego), 0.3f);
            if (vigiaDer != null) vigiaDer.MoverA(new Vector3(vigiaDer.transform.position.x, YRelativa(0f), zJuego), 0.3f);
            yield return new WaitForSeconds(0.35f);

            float s = i == 0 ? 1f : -1f;
            if (vigiaIzq != null) vigiaIzq.Laser(55f * s, -55f * s, 0.8f, 1.6f);
            if (vigiaDer != null) vigiaDer.Laser(180f + 55f * s, 180f - 55f * s, 0.8f, 1.6f);
            if (escupidorA != null) escupidorA.Abanico(5, 80f, 4.5f);
            yield return new WaitForSeconds(2.5f);
        }

        // Fin: los enemigos se marchan
        if (vigiaIzq != null) vigiaIzq.Salir(vigiaIzq.transform.position + Vector3.left * 4f, 1f);
        if (vigiaDer != null) vigiaDer.Salir(vigiaDer.transform.position + Vector3.right * 4f, 1f);
        if (escupidorA != null) escupidorA.Salir(escupidorA.transform.position + Vector3.up * 4f, 1f);
        if (escupidorB != null) escupidorB.Salir(escupidorB.transform.position + Vector3.up * 4f, 1f);

        float limite = Time.time + 5f;
        while (Asteroide.Activos > 0 && Time.time < limite) yield return null;

        Debug.Log("Oleada 1 · Minuto 1 completado");
        AlTerminarMinuto1?.Invoke();
    }

    // =====================================================================
    //  RUTINAS
    // =====================================================================

    private IEnumerator Lluvia(float duracion, float intervalo, float probExplosivo, float probLateral)
    {
        float fin = Time.time + duracion;
        while (Time.time < fin)
        {
            if (Asteroide.Activos < maxEnPantalla)
            {
                if (UnityEngine.Random.value < probLateral)
                {
                    LanzarDesdeLateral(pequeno);
                }
                else
                {
                    Asteroide tipo = UnityEngine.Random.value < probExplosivo
                        ? explosivo
                        : (UnityEngine.Random.value < 0.5f ? grande : mediano);
                    LanzarDesdeArriba(tipo, UnityEngine.Random.Range(-1f, 1f), UnityEngine.Random.Range(0.9f, 1.15f));
                }
            }
            yield return new WaitForSeconds(intervalo * UnityEngine.Random.Range(0.8f, 1.2f));
        }
    }

    private IEnumerator Minas(float duracion, float intervalo)
    {
        float fin = Time.time + duracion;
        while (Time.time < fin)
        {
            if (prefabMina != null)
            {
                float x = XRelativa(UnityEngine.Random.Range(-0.9f, 0.9f));
                MinaRisuena mina = Instantiate(prefabMina, new Vector3(x, yMax + 1f, zJuego), Quaternion.identity);
                Vector2 dir = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(-25f, 25f)) * Vector2.down;
                mina.Iniciar(dir, velocidadMinas);
            }
            yield return new WaitForSeconds(intervalo);
        }
    }

    private IEnumerator Cometas(float duracion, float intervalo)
    {
        float fin = Time.time + duracion;
        while (Time.time < fin)
        {
            LanzarCometa();
            yield return new WaitForSeconds(intervalo);
        }
    }

    private IEnumerator ReposicionarYDisparar(VigiaLaser v, bool izquierda, float alturaRelativa, float carga, float duracion, float barrido)
    {
        if (v == null) yield break;
        v.MoverA(new Vector3(v.transform.position.x, YRelativa(alturaRelativa), zJuego), 0.4f);
        yield return new WaitForSeconds(0.4f);
        if (v == null) yield break;

        float baseAng = izquierda ? 0f : 180f;
        v.Laser(baseAng - barrido, baseAng + barrido, carga, duracion);
    }

    // =====================================================================
    //  CREAR ENEMIGOS / LANZAR OBSTÁCULOS
    // =====================================================================

    private VigiaLaser CrearVigia(bool izquierda, float alturaRelativa)
    {
        if (prefabVigia == null) return null;
        float y = YRelativa(alturaRelativa);
        VigiaLaser v = Instantiate(prefabVigia, new Vector3(izquierda ? xMin - 2f : xMax + 2f, y, zJuego), Quaternion.identity);
        v.MoverA(new Vector3(izquierda ? xMin + 1.3f : xMax - 1.3f, y, zJuego), 1.2f);
        return v;
    }

    private Escupidor CrearEscupidor(float xRelativo)
    {
        if (prefabEscupidor == null) return null;
        float x = XRelativa(xRelativo);
        Escupidor e = Instantiate(prefabEscupidor, new Vector3(x, yMax + 2f, zJuego), Quaternion.identity);
        e.MoverA(new Vector3(x, yMax - 1.3f, zJuego), 1.2f);
        return e;
    }

    private void LanzarCometa()
    {
        if (prefabCometa == null) return;

        Vector3 patron = PatronCometas[indiceCometa % PatronCometas.Length];
        indiceCometa++;

        bool desdeIzquierda = patron.x > 0.5f;
        float x0 = desdeIzquierda ? xMin - 2f : xMax + 2f;
        float x1 = desdeIzquierda ? xMax + 2f : xMin - 2f;
        Vector3 inicio = new Vector3(x0, YRelativa(patron.y, 0.4f), zJuego);
        Vector3 fin = new Vector3(x1, YRelativa(patron.z, 0.4f), zJuego);

        Cometa c = Instantiate(prefabCometa, inicio, Quaternion.identity);
        c.Lanzar(inicio, fin, avisoCometa, velocidadCometa);
    }

    private void GrupoConExplosivo(float xRelativo)
    {
        float cx = XRelativa(xRelativo);
        float y = yMax + margenFuera;
        Vector2[] huecos = { new Vector2(-1.3f, 0.3f), new Vector2(1.3f, 0.2f), new Vector2(-0.6f, 1.3f), new Vector2(0.7f, 1.4f) };

        StartCoroutine(Formacion(
            new[] { explosivo, mediano, mediano, mediano, mediano },
            new[]
            {
                new Vector3(cx, y, zJuego),
                new Vector3(cx + huecos[0].x, y + huecos[0].y, zJuego),
                new Vector3(cx + huecos[1].x, y + huecos[1].y, zJuego),
                new Vector3(cx + huecos[2].x, y + huecos[2].y, zJuego),
                new Vector3(cx + huecos[3].x, y + huecos[3].y, zJuego)
            },
            new[] { new Vector3(cx, yMax - margenAviso, zJuego) },
            velocidadGrupo));
    }

    private IEnumerator Formacion(Asteroide[] tipos, Vector3[] posiciones, Vector3[] avisos, float velocidad)
    {
        if (prefabAviso != null)
        {
            foreach (Vector3 p in avisos)
            {
                AvisoEntrada a = Instantiate(prefabAviso, p, Quaternion.identity);
                a.Configurar(tiempoAviso);
            }
        }
        yield return new WaitForSeconds(tiempoAviso);

        for (int i = 0; i < tipos.Length; i++)
        {
            if (tipos[i] == null) continue;
            Asteroide a = Instantiate(tipos[i], posiciones[i], Quaternion.identity);
            a.Iniciar(Vector2.down, velocidad / Mathf.Max(0.01f, tipos[i].Velocidad)); // todos a la misma velocidad
        }
    }

    private void LanzarDesdeArriba(Asteroide prefab, float xRelativo, float multiplicadorVelocidad)
    {
        float x = XRelativa(xRelativo);
        Vector3 salida = new Vector3(x, yMax + margenFuera, zJuego);
        Vector3 aviso = new Vector3(x, yMax - margenAviso, zJuego);
        Vector2 dir = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(-inclinacionLluvia, inclinacionLluvia)) * Vector2.down;
        StartCoroutine(LanzarConAviso(prefab, salida, aviso, dir, multiplicadorVelocidad, null));
    }

    private void LanzarDesdeLateral(Asteroide prefab)
    {
        bool izquierda = UnityEngine.Random.value < 0.5f;
        float y = UnityEngine.Random.Range(yMin + 1f, yMax - 1f);
        Vector3 salida = new Vector3(izquierda ? xMin - margenFuera : xMax + margenFuera, y, zJuego);
        Vector3 aviso = new Vector3(izquierda ? xMin + margenAviso : xMax - margenAviso, y, zJuego);
        Vector2 dir = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(-inclinacionLluvia, inclinacionLluvia))
                      * (izquierda ? Vector2.right : Vector2.left);
        StartCoroutine(LanzarConAviso(prefab, salida, aviso, dir, UnityEngine.Random.Range(0.8f, 1.2f), escalaLaterales));
    }

    private IEnumerator LanzarConAviso(Asteroide prefab, Vector3 salida, Vector3 posAviso, Vector2 dir, float mult, Vector3? escala)
    {
        if (prefab == null) yield break;

        if (prefabAviso != null && tiempoAviso > 0f)
        {
            AvisoEntrada aviso = Instantiate(prefabAviso, posAviso, Quaternion.identity);
            aviso.Configurar(tiempoAviso);
            yield return new WaitForSeconds(tiempoAviso);
        }

        Asteroide a = Instantiate(prefab, salida, Quaternion.identity);
        if (escala.HasValue) a.transform.localScale = escala.Value;
        a.Iniciar(dir, mult);
    }

    // =====================================================================
    //  UTILIDADES
    // =====================================================================

    private IEnumerator EsperarHasta(float momento)
    {
        while (Time.time < momento) yield return null;
    }

    private IEnumerator EnSegundo(float momento, Action accion)
    {
        yield return EsperarHasta(momento);
        accion?.Invoke();
    }

    // -1 = borde izquierdo, 0 = centro, 1 = borde derecho
    private float XRelativa(float xRelativo, float margen = 1f)
    {
        return Mathf.Lerp(xMin + margen, xMax - margen, (Mathf.Clamp(xRelativo, -1f, 1f) + 1f) * 0.5f);
    }

    // -1 = abajo, 0 = centro, 1 = arriba
    private float YRelativa(float yRelativo, float margen = 1.2f)
    {
        return Mathf.Lerp(yMin + margen, yMax - margen, (Mathf.Clamp(yRelativo, -1f, 1f) + 1f) * 0.5f);
    }

    private void CalcularLimitesPantalla()
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        Vector3 abajoIzq = PuntoEnPlano(cam, new Vector2(0f, 0f));
        Vector3 arribaDer = PuntoEnPlano(cam, new Vector2(1f, 1f));
        xMin = abajoIzq.x; yMin = abajoIzq.y;
        xMax = arribaDer.x; yMax = arribaDer.y;

        if (yMax + margenFuera > 13.5f || Mathf.Max(-xMin, xMax) + margenFuera > 14.5f)
        {
            Debug.LogWarning("GestorOleada: la pantalla es más grande que los límites de los asteroides. " +
                             "Sube 'Límite Superior' y 'Límite Lateral' en los prefabs de asteroides.");
        }
    }

    private Vector3 PuntoEnPlano(Camera cam, Vector2 viewport)
    {
        Ray rayo = cam.ViewportPointToRay(new Vector3(viewport.x, viewport.y, 0f));
        Plane plano = new Plane(Vector3.forward, new Vector3(0f, 0f, zJuego));
        return plano.Raycast(rayo, out float d) ? rayo.GetPoint(d) : Vector3.zero;
    }
}

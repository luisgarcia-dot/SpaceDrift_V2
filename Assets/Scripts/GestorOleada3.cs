using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Guion de la OLEADA 3 (final) · "El último muro"
//
//  PARTE A · EL ASEDIO (1 minuto), en tres bloques, cada mecánica se presenta sola antes de mezclarse:
//     0–20 s  CAZAS en formación (si destruyes una formación entera, cae un premio)
//    20–40 s  JAULAS: si no las rompes a tiempo, sueltan un enemigo de las oleadas anteriores
//    40–60 s  RAYO TRACTOR: tira de ti hacia la nodriza, ¡sal por los lados!
//  ALERTA · el ojo de la nodriza se enciende
//  PARTE B · JEFE "EL RECOLECTOR" (ver JefeRecolector.cs). Si mueres, vuelves al principio de la fase.
//  FINAL   · la nodriza cae, la Centella entra en la Tierra y salen los resultados.
public class GestorOleada3 : MonoBehaviour
{
    public event Action AlTerminar;

    [Header("Prefabs")]
    [SerializeField] private CazaDron prefabCaza;
    [SerializeField] private JaulaEspecimen prefabJaula;
    [SerializeField] private JefeRecolector prefabJefe;
    [SerializeField] private Escupidor prefabEscupidor;
    [SerializeField] private VigiaLaser prefabVigia;
    [SerializeField] private MinaRisuena prefabMina;
    [SerializeField] private PremioVida prefabPremio;
    [SerializeField] private GameObject prefabOnda;

    [Header("Referencias")]
    [SerializeField] private AvisoFase aviso;
    [SerializeField] private CanvasGroup grupoRadio;
    [SerializeField] private TMP_Text textoRadio;
    [SerializeField] private Image destello;
    [SerializeField] private GameObject fondoTierra;
    [SerializeField] private ParallaxCapa capaTierra;
    [SerializeField] private ParallaxCapa capaNodriza;
    [SerializeField] private PantallaFinal pantallaFinal;

    [Header("Ajustes")]
    [SerializeField] private int premiosMaximosParteA = 2;
    [SerializeField] private float segundosPorLetra = 0.03f;

    private float zJuego, xMin = -10f, xMax = 10f, yMin = -5f, yMax = 7f;
    private VidaNave nave;
    private JefeRecolector jefe;
    private TemblorCamara temblor;
    private bool enCurso, reviviendo, celulaPresentada, celulasActivadas;
    private int premiosDados;
    private Coroutine rutinaFrase;

    private void Start()
    {
        nave = Oleada3Util.Nave();
        zJuego = nave != null ? nave.transform.position.z : 0f;
        Oleada3Util.Limites(zJuego, out xMin, out xMax, out yMin, out yMax);
        temblor = FindFirstObjectByType<TemblorCamara>();
        if (nave != null) nave.AlMorir += AlMorirNave;
        if (grupoRadio != null) grupoRadio.alpha = 0f;
    }

    private void OnDestroy()
    {
        if (nave != null) nave.AlMorir -= AlMorirNave;
    }

    // Para todo (lo usa el GestorPartida al saltar de parte)
    public void Detener()
    {
        enCurso = false;
        reviviendo = false;
        StopAllCoroutines();
        DisparoNave.SuperCarga = false;
        if (grupoRadio != null) grupoRadio.alpha = 0f;
        if (destello != null) destello.color = new Color(1f, 1f, 1f, 0f);
        Oscurecer(0f);
        if (pantallaFinal != null) pantallaFinal.Ocultar();
    }

    public IEnumerator Oleada(bool mostrarAviso)
    {
        enCurso = true;
        premiosDados = 0;
        celulaPresentada = celulasActivadas = false;
        DisparoNave.SuperCarga = false;
        Oleada3Util.Limites(zJuego, out xMin, out xMax, out yMin, out yMax);
        if (mostrarAviso && aviso != null) aviso.Mostrar("OLEADA 3", "El último muro");
        yield return new WaitForSeconds(2.5f);

        // ================= PARTE A · EL ASEDIO =================
        float inicio = Time.time;

        // --- Bloque 1: cazas ---
        Formacion("V", 5, 0f);
        yield return Hasta(inicio, 6.5f);
        Formacion("linea", 4, 0f);
        yield return Hasta(inicio, 12.5f);
        Formacion("V", 3, -0.55f);
        Formacion("V", 3, 0.55f);
        yield return Hasta(inicio, 20f);

        // --- Bloque 2: jaulas ---
        SoltarJaula(0f, Especimen.Escupidor, 5f);
        yield return Hasta(inicio, 26f);
        SoltarJaula(-0.6f, Especimen.Vigia, 4.5f);
        SoltarJaula(0.6f, Especimen.Mina, 4.5f);
        yield return Hasta(inicio, 32f);
        Formacion("linea", 4, 0f);
        SoltarJaula(0f, Especimen.Escupidor, 4f);
        yield return Hasta(inicio, 40f);

        // --- Bloque 3: rayo tractor ---
        RayoTractor rayo = RayoTractor.Crear(XNave(), 2.6f, 1.2f, 4f, zJuego);
        PresentadorEnemigos.Presentar("tractor", rayo.transform, "RAYO TRACTOR",
            "Tira de ti hacia la nodriza. Si te quedas dentro,\nte absorbe y pierdes una vida. ¡Sal por los lados!", 220f);
        yield return Hasta(inicio, 47f);
        RayoTractor.Crear(Mathf.Lerp(xMin, xMax, 0.2f), 2.4f, 1f, 4.5f, zJuego, 2.2f);
        Formacion("V", 5, 0f);
        yield return Hasta(inicio, 53.5f);
        RayoTractor.Crear(Mathf.Lerp(xMin, xMax, 0.25f), 2.2f, 1f, 4f, zJuego);
        RayoTractor.Crear(Mathf.Lerp(xMin, xMax, 0.75f), 2.2f, 1f, 4f, zJuego);
        Formacion("linea", 4, 0f);
        SoltarJaula(0f, Especimen.Mina, 4f);
        yield return Hasta(inicio, 60f);
        yield return EsperarMientras(() => Contar<CazaDron>() + Contar<JaulaEspecimen>() + Contar<RayoTractor>() > 0, 6f);

        // ================= ALERTA =================
        yield return MostrarRadio(true);
        yield return Frase("¡Algo se abre bajo la nodriza! ¡Preparaos!");
        if (aviso != null) aviso.Mostrar("¡ALERTA!", "El Recolector viene a por su núcleo");
        if (temblor != null) temblor.Temblar(2.5f, 0.25f, true);
        yield return new WaitForSeconds(1.5f);
        yield return MostrarRadio(false);

        // ================= PARTE B · JEFE =================
        if (prefabJefe != null)
        {
            jefe = Instantiate(prefabJefe, new Vector3(0f, yMax + 6f, zJuego), Quaternion.identity);
            jefe.Configurar(xMin, xMax, yMin, yMax, zJuego, this);
            jefe.AlCambiarFase += AlCambiarFaseJefe;
            jefe.AlPedirCelula += () => { if (!celulasActivadas) { celulasActivadas = true; StartCoroutine(BucleCelulas()); } };
            yield return jefe.StartCoroutine(jefe.Entrar());
            Jugosidad.Cartel("¡A POR ÉL!", new Color(0.95f, 0.76f, 0.19f));
            yield return new WaitForSecondsRealtime(1.3f);
            jefe.EmpezarCombate();
            while (jefe != null && !jefe.Muerto) yield return null;
            if (jefe != null)
            {
                Jugosidad.Cartel("¡K.O.!", new Color(1f, 0.3f, 0.25f), 230f, 1.4f);
                Jugosidad.Hitstop(1.3f, 0.25f);
            }
            while (jefe != null) yield return null; // animación de muerte
        }

        // ================= FINAL =================
        yield return Final();
        enCurso = false;
        AlTerminar?.Invoke();
    }

    // ---------------- JEFE ----------------

    private void AlCambiarFaseJefe(int fase)
    {
        if (jefe == null) return;
        if (fase >= 2)
        {
            Jugosidad.Flash(new Color(1f, 1f, 1f, 0.5f), 0.3f);
            Jugosidad.Hitstop(0.15f);
            Jugosidad.Trauma(0.5f);
        }
        if (fase == 1)
            PresentadorEnemigos.Presentar("recolector1", jefe.transform, "EL RECOLECTOR · TORRETAS",
                "Cuatro torretas, cada una con su ataque: ráfaga, abanico, misil y láser.\nLa punta brilla antes de disparar. ¡Revienta las cuatro!", 300f);
        else if (fase == 2)
            PresentadorEnemigos.Presentar("recolector2", jefe.transform, "EL OJO",
                "Solo le haces daño con la compuerta ABIERTA.\nOrden: barrido láser → rayo tractor → jaulas.", 220f);
        else if (fase == 3)
        {
            Oscurecer(0.55f);
            StartCoroutine(Radio("¡El casco ha reventado! ¡Cuidado con el núcleo!"));
            PresentadorEnemigos.Presentar("recolector3", jefe.transform, "EL NÚCLEO",
                "Te persigue. Busca el HUECO en los anillos\ny apártate de la línea roja antes de que embista.", 170f);
        }
    }

    // A partir del escudo: la Centella manda células hasta que el súper disparo dé en el blanco
    private IEnumerator BucleCelulas()
    {
        while (jefe != null && !jefe.Muerto)
        {
            if (jefe.Escudo && !DisparoNave.SuperCarga && CelulaEnergia.Activas == 0 && SuperDisparo.Activos == 0 && !reviviendo)
            {
                yield return new WaitForSeconds(celulaPresentada ? 2.5f : 0.5f);
                if (jefe == null || jefe.Muerto) yield break;
                if (!jefe.Escudo || DisparoNave.SuperCarga || CelulaEnergia.Activas > 0) continue;
                if (!celulaPresentada) StartCoroutine(Radio("¡Tiene un escudo! ¡Os mando una célula de energía!"));
                CelulaEnergia c = CelulaEnergia.Crear(new Vector3(UnityEngine.Random.Range(xMin + 3f, xMax - 3f), yMax + 0.8f, zJuego));
                if (!celulaPresentada)
                {
                    celulaPresentada = true;
                    yield return new WaitForSeconds(1.2f);
                    if (c != null)
                        PresentadorEnemigos.Presentar("celula", c.transform, "CÉLULA DE ENERGÍA",
                            "¡Cógela! Tu próximo DISPARO CARGADO será un súper disparo:\nsuéltalo sobre el núcleo para acabar con él.", 150f);
                }
            }
            yield return null;
        }
    }

    // ---------------- MUERTE DE LA NAVE: REINTENTO ----------------

    private void AlMorirNave()
    {
        if (!enCurso || reviviendo) return;
        StartCoroutine(Revivir());
    }

    private IEnumerator Revivir()
    {
        reviviendo = true;
        bool hayJefe = jefe != null && !jefe.Muerto;
        if (hayJefe) jefe.Detener();
        yield return new WaitForSeconds(1.2f);
        LimpiarAtaques();
        DisparoNave.SuperCarga = false;
        if (aviso != null)
            aviso.Mostrar("¡OTRA VEZ!", hayJefe ? "Vuelves al principio de la fase " + jefe.Fase : "La Centella te manda otra nave");
        yield return new WaitForSeconds(1.5f);
        if (nave != null) nave.Revivir(nave.VidasMaximas, new Vector3(0f, yMin + 2f, zJuego));
        yield return new WaitForSeconds(0.8f);
        if (jefe != null && !jefe.Muerto) jefe.ReiniciarFase();
        reviviendo = false;
    }

    private void LimpiarAtaques()
    {
        Destruir<BalaEnemiga>();
        Destruir<MisilGuiado>();
        Destruir<RayoTractor>();
        Destruir<CelulaEnergia>();
        Destruir<SuperDisparo>();
        if (jefe != null)
        {
            Destruir<JaulaEspecimen>();
            Destruir<Escupidor>();
            Destruir<VigiaLaser>();
            Destruir<MinaRisuena>();
        }
    }

    // ---------------- FINAL ----------------

    private IEnumerator Final()
    {
        AntiCampeo.Pausado = true;
        // Destello blanco
        if (destello != null)
        {
            for (float t = 0f; t < 0.15f; t += Time.deltaTime) { destello.color = new Color(1f, 1f, 1f, t / 0.15f); yield return null; }
            destello.color = Color.white;
        }
        Oscurecer(0f);
        LimpiarAtaques();
        Destruir<CazaDron>(); Destruir<JaulaEspecimen>(); Destruir<Escupidor>(); Destruir<VigiaLaser>(); Destruir<MinaRisuena>();
        if (destello != null)
        {
            for (float t = 0f; t < 1f; t += Time.deltaTime) { destello.color = new Color(1f, 1f, 1f, 1f - t); yield return null; }
            destello.color = new Color(1f, 1f, 1f, 0f);
        }

        yield return MostrarRadio(true);
        StartCoroutine(Frase("¡LO HABÉIS CONSEGUIDO! ¡El Recolector ha caído!"));

        // La nodriza del fondo se rompe y se aleja hacia arriba
        SpriteRenderer srNodriza = capaNodriza != null ? capaNodriza.GetComponent<SpriteRenderer>() : null;
        for (float t = 0f; t < 3f; t += Time.deltaTime)
        {
            float k = t / 3f;
            if (capaNodriza != null) capaNodriza.DesplazamientoExtra = Vector3.up * 30f * k * k;
            if (srNodriza != null) Oleada3Util.Alfa(srNodriza, 1f - k);
            if (UnityEngine.Random.value < 0.15f)
                Oleada3Util.Onda(prefabOnda, new Vector3(UnityEngine.Random.Range(xMin, xMax), yMax - UnityEngine.Random.Range(0f, 2f) + 3f * k, zJuego + 2f), UnityEngine.Random.Range(0.8f, 1.8f));
            yield return null;
        }
        if (capaNodriza != null) capaNodriza.gameObject.SetActive(false);

        // Rumbo a la Tierra
        yield return Frase("Centella a base: vamos a entrar. ¡Volvemos a casa!");
        for (float t = 0f; t < 4f; t += Time.deltaTime)
        {
            if (capaTierra != null) capaTierra.EscalaExtra = Mathf.Lerp(1f, 2.6f, Mathf.SmoothStep(0f, 1f, t / 4f));
            yield return null;
        }
        yield return Frase("Gracias, escolta. Sin vosotros no lo habríamos contado.");
        yield return MostrarRadio(false);

        if (pantallaFinal != null) pantallaFinal.Mostrar(nave);
    }

    // Deja el fondo del final como al principio (para volver a jugar)
    public void RestaurarFondo()
    {
        if (capaNodriza != null)
        {
            capaNodriza.gameObject.SetActive(true);
            capaNodriza.DesplazamientoExtra = Vector3.zero;
            SpriteRenderer sr = capaNodriza.GetComponent<SpriteRenderer>();
            if (sr != null) Oleada3Util.Alfa(sr, 1f);
        }
        if (capaTierra != null) capaTierra.EscalaExtra = 1f;
        Oscurecer(0f);
    }

    private void Oscurecer(float k)
    {
        if (fondoTierra == null) return;
        Color c = Color.Lerp(Color.white, new Color(0.45f, 0.4f, 0.55f), k);
        foreach (SpriteRenderer sr in fondoTierra.GetComponentsInChildren<SpriteRenderer>(true))
        {
            c.a = sr.color.a;
            sr.color = c;
        }
    }

    // ---------------- CREACIÓN ----------------

    // Formaciones de cazas: "V" o "linea". xRelativo: -1 izquierda … 1 derecha
    private void Formacion(string forma, int n, float xRelativo)
    {
        if (prefabCaza == null) return;
        float cx = Mathf.Lerp(xMin + 3f, xMax - 3f, (xRelativo + 1f) * 0.5f);
        List<CazaDron> grupo = new List<CazaDron>();
        int muertos = 0;
        for (int i = 0; i < n; i++)
        {
            float offset = i - (n - 1) * 0.5f;
            float separacion = forma == "V" ? 1.7f : 2.1f;
            float subida = forma == "V" ? Mathf.Abs(offset) * 0.8f : 0f;
            Vector3 puesto = new Vector3(cx + offset * separacion, yMax - 2.4f + subida, zJuego);
            Vector3 entrada = puesto + Vector3.up * 8f;
            Vector3 salida = puesto + new Vector3(offset * 1.5f, 10f, 0f);
            CazaDron c = Instantiate(prefabCaza, entrada, Quaternion.identity);
            c.Iniciar(entrada, puesto, salida, 0.6f + i * 0.25f, forma == "V" ? 2 : 3);
            grupo.Add(c);
            c.AlMorir += muerto =>
            {
                muertos++;
                if (muertos == n && premiosDados < premiosMaximosParteA && prefabPremio != null && jefe == null)
                {
                    premiosDados++;
                    Instantiate(prefabPremio, muerto.transform.position, Quaternion.identity);
                }
            };
        }
    }

    // También lo usa el jefe (fase 2)
    public void SoltarJaula(float xRelativo, Especimen tipo, float segundos)
    {
        if (prefabJaula == null) return;
        float x = Mathf.Lerp(xMin + 2f, xMax - 2f, (xRelativo + 1f) * 0.5f);
        JaulaEspecimen j = Instantiate(prefabJaula, new Vector3(x, yMax + 1.5f, zJuego), Quaternion.identity);
        j.Configurar(tipo, segundos, yMax - 3.2f - UnityEngine.Random.Range(0f, 1f));
        j.AlAbrirse += Liberar;
    }

    // La jaula se abre: sale un enemigo de las oleadas anteriores
    private void Liberar(JaulaEspecimen jaula)
    {
        Vector3 p = jaula.transform.position;
        switch (jaula.Tipo)
        {
            case Especimen.Escupidor:
                if (prefabEscupidor != null) StartCoroutine(ComportarEscupidor(Instantiate(prefabEscupidor, p, Quaternion.identity)));
                break;
            case Especimen.Vigia:
                if (prefabVigia != null) StartCoroutine(ComportarVigia(Instantiate(prefabVigia, p, Quaternion.identity)));
                break;
            case Especimen.Mina:
                if (prefabMina != null)
                {
                    MinaRisuena m = Instantiate(prefabMina, p, Quaternion.identity);
                    m.Iniciar(Oleada3Util.HaciaNave(p, Vector2.down), 2.6f);
                }
                break;
        }
    }

    private IEnumerator ComportarEscupidor(Escupidor e)
    {
        for (int i = 0; i < 3; i++)
        {
            yield return new WaitForSeconds(1.6f);
            if (e == null) yield break;
            if (i % 2 == 0) e.Rafaga(3, 0.18f, 6.5f); else e.Abanico(5, 70f, 5f);
        }
        yield return new WaitForSeconds(1.2f);
        if (e != null) e.Salir(e.transform.position + Vector3.up * 8f, 1.2f);
    }

    private IEnumerator ComportarVigia(VigiaLaser v)
    {
        yield return new WaitForSeconds(0.6f);
        if (v == null) yield break;
        v.Laser(-150f, -30f, 0.8f, 1.6f);
        yield return new WaitForSeconds(3.2f);
        if (v == null) yield break;
        v.Laser(-30f, -150f, 0.7f, 1.6f);
        yield return new WaitForSeconds(3f);
        if (v != null) v.Salir(v.transform.position + Vector3.up * 8f, 1.2f);
    }

    // ---------------- RADIO ----------------

    private IEnumerator Radio(string frase)
    {
        yield return MostrarRadio(true);
        yield return Frase(frase);
        yield return MostrarRadio(false);
    }

    private IEnumerator MostrarRadio(bool visible)
    {
        if (grupoRadio == null) yield break;
        float desde = grupoRadio.alpha, hasta = visible ? 1f : 0f;
        for (float t = 0f; t < 0.25f; t += Time.deltaTime)
        {
            grupoRadio.alpha = Mathf.Lerp(desde, hasta, t / 0.25f);
            yield return null;
        }
        grupoRadio.alpha = hasta;
    }

    private IEnumerator Frase(string frase)
    {
        if (textoRadio == null) yield break;
        textoRadio.text = frase;
        textoRadio.maxVisibleCharacters = 0;
        textoRadio.ForceMeshUpdate();
        int total = textoRadio.textInfo.characterCount;
        for (int i = 1; i <= total; i++)
        {
            textoRadio.maxVisibleCharacters = i;
            yield return new WaitForSeconds(segundosPorLetra);
        }
        yield return new WaitForSeconds(1.3f);
    }

    // ---------------- UTILIDADES ----------------

    private float XNave()
    {
        return nave != null && nave.isActiveAndEnabled ? nave.transform.position.x : 0f;
    }

    private IEnumerator Hasta(float inicio, float segundo)
    {
        while (Time.time - inicio < segundo) yield return null;
    }

    private IEnumerator EsperarMientras(Func<bool> condicion, float maximo)
    {
        float limite = Time.time + maximo;
        while (condicion() && Time.time < limite) yield return null;
    }

    private static int Contar<T>() where T : Component
    {
        return FindObjectsByType<T>(FindObjectsSortMode.None).Length;
    }

    private static void Destruir<T>() where T : Component
    {
        foreach (T obj in FindObjectsByType<T>(FindObjectsSortMode.None)) Destroy(obj.gameObject);
    }
}

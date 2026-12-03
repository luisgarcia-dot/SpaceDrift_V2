using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Transición entre la oleada 2 y la 3: "Rumbo a casa"
//  1. (Opcional) aviso de oleada superada
//  2. Radio: el núcleo de Radón es combustible, ¡volvemos a casa!
//  3. Salida del planeta: la cámara tiembla, estelas de velocidad y el planeta tóxico se aleja hacia abajo
//     mientras se desvanece y deja ver el espacio profundo
//  4. La Tierra aparece pequeña y va creciendo
//  5. Una nave nodriza baja desde arriba y tapa el paso (temblor y pulso rojo)
//  6. Aviso "OLEADA 3 · El último muro"
public class TransicionTierra : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private AvisoFase aviso;
    [SerializeField] private TemblorCamara temblor;

    [Header("Fondos")]
    [Tooltip("Fondo de la oleada 2 (planeta tóxico).")]
    [SerializeField] private GameObject fondoToxico;
    [Tooltip("Fondo de la oleada 3 (espacio, Tierra y nodriza). Empieza desactivado.")]
    [SerializeField] private GameObject fondoTierra;
    [SerializeField] private ParallaxCapa capaTierra;
    [SerializeField] private ParallaxCapa capaNodriza;

    [Header("Radio (la misma de la otra transición)")]
    [SerializeField] private CanvasGroup grupoRadio;
    [SerializeField] private TMP_Text textoRadio;
    [SerializeField] private float segundosPorLetra = 0.03f;
    [SerializeField] private float pausaTrasFrase = 1.3f;

    [Header("Pulso de pantalla")]
    [SerializeField] private Image destello;
    [SerializeField] private Color colorAlarma = new Color(1f, 0.15f, 0.2f, 1f);

    [Header("Salida del planeta")]
    [SerializeField] private float duracionSalida = 4f;
    [Tooltip("Cuánto bajan el cielo y el planeta tóxico al alejarnos (unidades).")]
    [SerializeField] private float bajadaCielo = 6f;
    [SerializeField] private float bajadaPlaneta = 22f;
    [SerializeField] private int numeroEstelas = 40;
    [SerializeField] private Color colorEstela = new Color(0.85f, 0.95f, 1f, 0.55f);

    [Header("La Tierra")]
    [SerializeField] private float escalaTierraInicial = 0.35f;
    [SerializeField] private float duracionCrecer = 3f;

    [Header("La nodriza")]
    [SerializeField] private float alturaNodriza = 24f;
    [SerializeField] private float duracionBajada = 3f;

    [Header("Textos")]
    [SerializeField] private string tituloFase = "¡OLEADA 2 SUPERADA!";
    [SerializeField] private string subtituloFase = "Radón ha caído... la Centella sigue a salvo";
    [SerializeField] private string[] frasesAntes =
    {
        "¡Escolta! Los sensores no mienten: el núcleo de Radón es energía pura.",
        "¡Tenemos combustible! ¡Volvemos a casa!"
    };
    [SerializeField] private string fraseSalida = "¡Motores al máximo! ¡Salimos de aquí!";
    [SerializeField] private string fraseTierra = "¡Mirad! ¡Es la Tierra!";
    [SerializeField] private string fraseNodriza = "¿Qué es eso...? ¡Una nave enorme nos cierra el paso!";
    [SerializeField] private string tituloOleada = "OLEADA 3";
    [SerializeField] private string subtituloOleada = "El último muro";

    private readonly List<GameObject> estelas = new List<GameObject>();

    private void Awake()
    {
        if (grupoRadio != null) grupoRadio.alpha = 0f;
    }

    // Vuelve al estado del principio (fondo tóxico puesto, sin Tierra)
    public void Reiniciar()
    {
        StopAllCoroutines();
        BorrarEstelas();
        if (fondoTierra != null) fondoTierra.SetActive(false);
        ResetCapa(capaTierra);
        ResetCapa(capaNodriza);
        if (fondoToxico != null)
        {
            foreach (ParallaxCapa c in fondoToxico.GetComponentsInChildren<ParallaxCapa>(true)) ResetCapa(c);
            PonerAlfa(fondoToxico.GetComponentsInChildren<SpriteRenderer>(true), 1f);
        }
        if (destello != null) destello.color = Transparente(colorAlarma);
        if (temblor != null) temblor.Parar();
    }

    // Deja puesto directamente el fondo de la oleada 3 (para saltar a ella al probar)
    public void PonerFondoFinal()
    {
        BorrarEstelas();
        EstiloDisparo.Quitar();
        if (fondoToxico != null) fondoToxico.SetActive(false);
        if (fondoTierra != null)
        {
            fondoTierra.SetActive(true);
            PonerAlfa(fondoTierra.GetComponentsInChildren<SpriteRenderer>(true), 1f);
        }
        ResetCapa(capaTierra);
        ResetCapa(capaNodriza);
    }

    public IEnumerator Ejecutar(bool mostrarAviso)
    {
        // 1. Aviso (si venimos de la oleada 2 normal, ya lo ha sacado GestorOleada2)
        if (mostrarAviso && aviso != null) aviso.Mostrar(tituloFase, subtituloFase);
        yield return new WaitForSeconds(3.2f);

        // 2. Radio: ¡combustible!
        yield return MostrarRadio(true);
        foreach (string f in frasesAntes) yield return Frase(f);

        // 3 y 4. Salimos del planeta y aparece la Tierra
        StartCoroutine(Frase(fraseSalida));
        yield return Salida();

        // La Tierra sigue creciendo
        StartCoroutine(Frase(fraseTierra));
        yield return CrecerTierra();

        // 5. La nodriza baja y tapa el paso
        StartCoroutine(Frase(fraseNodriza));
        yield return BajarNodriza();
        yield return new WaitForSeconds(1.2f);
        yield return MostrarRadio(false);

        // 6. Aviso de la última oleada
        if (aviso != null) aviso.Mostrar(tituloOleada, subtituloOleada);
        yield return new WaitForSeconds(3f);
    }

    private IEnumerator Salida()
    {
        SpriteRenderer[] capasToxico = fondoToxico != null ? fondoToxico.GetComponentsInChildren<SpriteRenderer>(true) : new SpriteRenderer[0];
        ParallaxCapa[] parallaxToxico = fondoToxico != null ? fondoToxico.GetComponentsInChildren<ParallaxCapa>(true) : new ParallaxCapa[0];

        // El espacio está DETRÁS del tóxico: al desvanecer el tóxico, aparece solo
        if (fondoTierra != null)
        {
            fondoTierra.SetActive(true);
            PonerAlfa(fondoTierra.GetComponentsInChildren<SpriteRenderer>(true), 1f);
        }
        if (capaTierra != null) capaTierra.EscalaExtra = escalaTierraInicial;
        if (capaNodriza != null) capaNodriza.DesplazamientoExtra = Vector3.up * alturaNodriza;
        EstiloDisparo.Quitar();

        if (temblor != null) temblor.Temblar(duracionSalida, 0.25f, true);
        CrearEstelas();

        for (float t = 0f; t < duracionSalida; t += Time.deltaTime)
        {
            float p = t / duracionSalida;
            float e = p * p; // acelera

            // El planeta tóxico se aleja hacia abajo (el más cercano, más rápido) y se desvanece
            for (int i = 0; i < parallaxToxico.Length; i++)
            {
                float bajada = i == 0 ? bajadaCielo : bajadaPlaneta;
                parallaxToxico[i].DesplazamientoExtra = Vector3.down * bajada * e;
            }
            PonerAlfa(capasToxico, 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.25f, 0.9f, p)));

            // Las estelas aparecen y desaparecen con la velocidad
            float intensidadEstelas = Mathf.Sin(p * Mathf.PI);
            MoverEstelas(intensidadEstelas, 18f + 40f * e);

            // La Tierra empieza a crecer en cuanto se ve
            if (capaTierra != null)
                capaTierra.EscalaExtra = Mathf.Lerp(escalaTierraInicial, 0.6f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 1f, p)));
            yield return null;
        }

        BorrarEstelas();
        if (fondoToxico != null) fondoToxico.SetActive(false);
        foreach (ParallaxCapa c in parallaxToxico) ResetCapa(c);
        PonerAlfa(capasToxico, 1f);
    }

    private IEnumerator CrecerTierra()
    {
        float desde = capaTierra != null ? capaTierra.EscalaExtra : 1f;
        for (float t = 0f; t < duracionCrecer; t += Time.deltaTime)
        {
            if (capaTierra != null) capaTierra.EscalaExtra = Mathf.Lerp(desde, 1f, Mathf.SmoothStep(0f, 1f, t / duracionCrecer));
            yield return null;
        }
        if (capaTierra != null) capaTierra.EscalaExtra = 1f;
    }

    private IEnumerator BajarNodriza()
    {
        if (temblor != null) temblor.Temblar(duracionBajada + 0.6f, 0.2f, false);
        for (float t = 0f; t < duracionBajada; t += Time.deltaTime)
        {
            float p = t / duracionBajada;
            // Baja rápido y frena al final (como algo muy pesado)
            float e = 1f - Mathf.Pow(1f - p, 3f);
            if (capaNodriza != null) capaNodriza.DesplazamientoExtra = Vector3.up * alturaNodriza * (1f - e);

            // Dos pulsos rojos de alarma
            if (destello != null)
            {
                Color c = colorAlarma;
                c.a = 0.22f * Mathf.Max(0f, Mathf.Sin(p * Mathf.PI * 4f)) * (1f - p * 0.5f);
                destello.color = c;
            }
            yield return null;
        }
        if (capaNodriza != null) capaNodriza.DesplazamientoExtra = Vector3.zero;
        if (destello != null) destello.color = Transparente(colorAlarma);
    }

    // --- Estelas de velocidad: rayas finas que caen rápido por detrás de la acción ---
    private void CrearEstelas()
    {
        BorrarEstelas();
        Camera cam = Camera.main;
        if (cam == null) return;
        Sprite rect = SpritesRuntime.Rectangulo();
        for (int i = 0; i < numeroEstelas; i++)
        {
            GameObject go = new GameObject("Estela");
            go.transform.SetParent(transform, false);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = rect;
            sr.color = Transparente(colorEstela);
            sr.sortingOrder = -80;
            go.transform.localScale = new Vector3(Random.Range(0.04f, 0.09f), Random.Range(1.5f, 4f), 1f);
            go.transform.position = PuntoAleatorio(cam, Random.Range(-1f, 1f));
            estelas.Add(go);
        }
    }

    private void MoverEstelas(float intensidad, float velocidad)
    {
        Camera cam = Camera.main;
        if (cam == null) return;
        Vector3 abajo = cam.ViewportToWorldPoint(new Vector3(0.5f, -0.15f, 20f - cam.transform.position.z));
        foreach (GameObject go in estelas)
        {
            if (go == null) continue;
            go.transform.position += Vector3.down * velocidad * Time.deltaTime;
            if (go.transform.position.y < abajo.y) go.transform.position = PuntoAleatorio(cam, 1.1f);
            SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
            Color c = colorEstela;
            c.a *= intensidad;
            sr.color = c;
        }
    }

    private static Vector3 PuntoAleatorio(Camera cam, float yViewport)
    {
        float distancia = 20f - cam.transform.position.z;
        return cam.ViewportToWorldPoint(new Vector3(Random.Range(-0.05f, 1.05f), 0.5f + yViewport * 0.6f, distancia));
    }

    private void BorrarEstelas()
    {
        foreach (GameObject go in estelas) if (go != null) Destroy(go);
        estelas.Clear();
    }

    // --- Utilidades ---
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
        yield return new WaitForSeconds(pausaTrasFrase);
    }

    private static void ResetCapa(ParallaxCapa c)
    {
        if (c == null) return;
        c.AnguloExtra = 0f;
        c.EscalaExtra = 1f;
        c.DesplazamientoExtra = Vector3.zero;
    }

    private static void PonerAlfa(SpriteRenderer[] capas, float alfa)
    {
        foreach (SpriteRenderer sr in capas)
        {
            Color c = sr.color;
            c.a = alfa;
            sr.color = c;
        }
    }

    private static Color Transparente(Color c) { c.a = 0f; return c; }
}

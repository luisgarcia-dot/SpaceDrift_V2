using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Transición entre la oleada 1 y la 2: "La anomalía nos arrastra al planeta tóxico"
//  1. Aviso de oleada superada
//  2. Radio de la Centella (texto letra a letra) + botiquín (una vida)
//  3. El remolino del cielo despierta: gira, se acerca, se tiñe de verde radiactivo y la cámara tiembla
//  4. Fundido continuo: el planeta tóxico aparece a través del remolino y se "desenrosca" hasta su sitio
//  5. Última frase de radio avisando de la radiación
public class TransicionAnomalia : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private AvisoFase aviso;
    [SerializeField] private ParallaxCapa cielo;
    [SerializeField] private SpriteRenderer spriteCielo;
    [SerializeField] private TemblorCamara temblor;
    [SerializeField] private PremioVida prefabBotiquin;

    [Header("Fondos")]
    [Tooltip("Fondo de la oleada 1 (el cielo con el remolino).")]
    [SerializeField] private GameObject fondoInicial;
    [Tooltip("Fondo de la oleada 2 (el planeta tóxico). Empieza desactivado.")]
    [SerializeField] private GameObject fondoFinal;

    [Header("Radio")]
    [SerializeField] private CanvasGroup grupoRadio;
    [SerializeField] private TMP_Text textoRadio;
    [SerializeField] private float segundosPorLetra = 0.03f;
    [SerializeField] private float pausaTrasFrase = 1.3f;

    [Header("Destello")]
    [SerializeField] private Image destello;
    [SerializeField] private Color colorDestello = new Color(0.9f, 1f, 0.75f, 1f); // blanco verdoso

    [Header("Fundido al planeta tóxico")]
    [Tooltip("En qué momento del giro (0-1) empieza a aparecer el planeta tóxico.")]
    [SerializeField] private float inicioFundido = 0.45f;
    [Tooltip("Segundos extra, tras el giro, hasta que el planeta queda asentado.")]
    [SerializeField] private float duracionAsentar = 1.4f;
    [SerializeField] private float giroEntrada = -18f;
    [SerializeField] private float zoomEntrada = 1.4f;
    [SerializeField] private float intensidadPulso = 0.3f;

    [Header("Remolino")]
    [SerializeField] private float duracionRemolino = 3.5f;
    [SerializeField] private float giroMaximo = 140f;
    [SerializeField] private float zoomMaximo = 3.2f;
    [SerializeField] private Color colorRadiactivo = new Color(0.7f, 1f, 0.45f, 1f);

    [Header("Textos")]
    [SerializeField] private string tituloFase = "¡OLEADA 1 SUPERADA!";
    [SerializeField] private string subtituloFase = "Respira... la Centella aún necesita tiempo";
    [SerializeField] private string[] frasesAntes =
    {
        "¡Escolta, aquí la Centella! Buen trabajo ahí fuera.",
        "Os lanzamos un botiquín. ¡No lo perdáis!",
        "Esperad... ¿qué es ese brillo verde en el cielo?"
    };
    [SerializeField] private string fraseRemolino = "¡La anomalía nos arrastra! ¡Agarraos!";
    [SerializeField] private string fraseDespues = "Los sensores se vuelven locos: radiación por todas partes. ¡No toquéis nada verde!";

    private Color colorOriginal = Color.white;

    private void Awake()
    {
        if (spriteCielo != null) colorOriginal = spriteCielo.color;
        if (grupoRadio != null) grupoRadio.alpha = 0f;
        if (destello != null) destello.color = Transparente(colorDestello);
    }

    // Vuelve al estado del principio (para repetir la transición al probar)
    public void Reiniciar()
    {
        StopAllCoroutines();
        EstiloDisparo.Quitar();
        if (fondoInicial != null) fondoInicial.SetActive(true);
        if (fondoFinal != null) fondoFinal.SetActive(false);
        ResetCielo();
        if (spriteCielo != null) spriteCielo.color = colorOriginal;
        if (grupoRadio != null) grupoRadio.alpha = 0f;
        if (destello != null) destello.color = Transparente(colorDestello);
        if (temblor != null) temblor.Parar();
    }

    // Deja puesto directamente el fondo de la oleada 2 (para saltar a ella al probar)
    public void PonerFondoFinal()
    {
        EstiloDisparo.PonerToxico();
        ResetCielo();
        if (fondoInicial != null) fondoInicial.SetActive(false);
        if (fondoFinal != null)
        {
            fondoFinal.SetActive(true);
            PonerAlfa(fondoFinal.GetComponentsInChildren<SpriteRenderer>(true), 1f);
        }
    }

    public IEnumerator Ejecutar(bool mostrarAviso)
    {
        // 1. Aviso (si venimos de la oleada 1 normal, el AvisoFase ya lo ha mostrado él solo)
        if (mostrarAviso && aviso != null) aviso.Mostrar(tituloFase, subtituloFase);
        yield return new WaitForSeconds(3.2f);

        // 2. Radio + botiquín
        yield return MostrarRadio(true);
        if (frasesAntes.Length > 0) yield return Frase(frasesAntes[0]);
        if (frasesAntes.Length > 1)
        {
            LanzarBotiquin();
            yield return Frase(frasesAntes[1]);
        }
        yield return new WaitForSeconds(1f);
        if (frasesAntes.Length > 2) yield return Frase(frasesAntes[2]);

        // 3 y 4. El remolino nos arrastra y el planeta tóxico aparece a través de él (fundido continuo)
        if (temblor != null) temblor.Temblar(duracionRemolino, 0.3f, true);
        StartCoroutine(Frase(fraseRemolino));
        yield return RemolinoYFundido();

        // 5. Aviso de la radiación
        yield return Frase(fraseDespues);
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
        yield return new WaitForSeconds(pausaTrasFrase);
    }

    private void LanzarBotiquin()
    {
        if (prefabBotiquin == null) return;
        VidaNave nave = FindFirstObjectByType<VidaNave>();
        Vector3 pos = nave != null ? nave.transform.position + Vector3.up * 3.5f : new Vector3(0f, 4f, 0f);
        Instantiate(prefabBotiquin, pos, Quaternion.identity);
    }

    // El cielo gira y se acerca al remolino; a mitad de giro el planeta tóxico empieza a aparecer
    // (transparente, girado y ampliado) y se va "desenroscando" hasta quedar en su sitio.
    private IEnumerator RemolinoYFundido()
    {
        SpriteRenderer[] capasFinal = fondoFinal != null ? fondoFinal.GetComponentsInChildren<SpriteRenderer>(true) : new SpriteRenderer[0];
        ParallaxCapa[] parallaxFinal = fondoFinal != null ? fondoFinal.GetComponentsInChildren<ParallaxCapa>(true) : new ParallaxCapa[0];
        PonerAlfa(capasFinal, 0f);
        if (fondoFinal != null) fondoFinal.SetActive(true);

        float total = duracionRemolino + duracionAsentar;
        float desdeFundido = duracionRemolino * inicioFundido;
        bool temblorFinal = false;

        for (float t = 0f; t < total; t += Time.deltaTime)
        {
            // Cielo: giro y zoom acelerando, tinte radiactivo
            float p = Mathf.Clamp01(t / duracionRemolino);
            float e = p * p;
            if (cielo != null)
            {
                cielo.AnguloExtra = giroMaximo * e;
                cielo.EscalaExtra = Mathf.Lerp(1f, zoomMaximo, e);
            }
            if (spriteCielo != null) spriteCielo.color = Color.Lerp(colorOriginal, colorRadiactivo, p);

            // Planeta tóxico: aparece y se desenrosca
            float f = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(desdeFundido, total, t));
            PonerAlfa(capasFinal, f);
            foreach (ParallaxCapa capa in parallaxFinal)
            {
                capa.AnguloExtra = Mathf.Lerp(giroEntrada, 0f, f);
                capa.EscalaExtra = Mathf.Lerp(zoomEntrada, 1f, f);
            }

            // Pulso suave de luz verdosa justo al cruzar el remolino
            if (destello != null)
            {
                float d = (t - duracionRemolino) / 0.3f;
                Color c = colorDestello;
                c.a = intensidadPulso * Mathf.Exp(-d * d);
                destello.color = c;
            }

            // Al cruzar, el temblor pasa a ir calmándose
            if (!temblorFinal && t >= duracionRemolino)
            {
                temblorFinal = true;
                if (temblor != null) temblor.Temblar(duracionAsentar, 0.3f, false);
            }
            yield return null;
        }

        PonerAlfa(capasFinal, 1f);
        foreach (ParallaxCapa capa in parallaxFinal) { capa.AnguloExtra = 0f; capa.EscalaExtra = 1f; }
        if (destello != null) destello.color = Transparente(colorDestello);
        PonerFondoFinal();
        if (spriteCielo != null) spriteCielo.color = colorOriginal;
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

    private IEnumerator Remolino()
    {
        for (float t = 0f; t < duracionRemolino; t += Time.deltaTime)
        {
            float p = t / duracionRemolino;
            float e = p * p; // empieza despacio y se acelera
            if (cielo != null)
            {
                cielo.AnguloExtra = giroMaximo * e;
                cielo.EscalaExtra = Mathf.Lerp(1f, zoomMaximo, e);
            }
            if (spriteCielo != null) spriteCielo.color = Color.Lerp(colorOriginal, colorRadiactivo, p);
            yield return null;
        }
    }

    private IEnumerator Destello()
    {
        if (destello == null) { PonerFondoFinal(); yield break; }

        for (float t = 0f; t < 0.15f; t += Time.deltaTime)
        {
            destello.color = new Color(colorDestello.r, colorDestello.g, colorDestello.b, t / 0.15f);
            yield return null;
        }
        destello.color = colorDestello;

        // Cambio de escenario oculto bajo el destello
        PonerFondoFinal();
        if (spriteCielo != null) spriteCielo.color = colorOriginal;
        if (temblor != null) temblor.Parar();
        yield return new WaitForSeconds(0.15f);

        for (float t = 0f; t < 0.8f; t += Time.deltaTime)
        {
            destello.color = new Color(colorDestello.r, colorDestello.g, colorDestello.b, 1f - t / 0.8f);
            yield return null;
        }
        destello.color = Transparente(colorDestello);
    }

    private void ResetCielo()
    {
        if (cielo == null) return;
        cielo.AnguloExtra = 0f;
        cielo.EscalaExtra = 1f;
    }

    private static Color Transparente(Color c) { c.a = 0f; return c; }
}

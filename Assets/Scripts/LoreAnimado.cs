using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Random = UnityEngine.Random;

// INTRO (escena ProyectoGuardado): una pequeña "cinemática" contada con diálogos por radio.
// La Centella vuelve a casa tras la misión B.L.V. → se queda sin combustible → a la deriva →
// el rescate tardará → aparecen las anomalías → "cargad los cañones" → título SPACE DRIFT → partida.
//  - Los diálogos salen letra a letra, con un pitido distinto para cada personaje, y pasan solos.
//  - ESPACIO / clic: acabar la frase o pasar a la siguiente · mantener ESC: saltar la intro.
// Lo añade EscenasVivas (sustituye al texto que subía y a ContinuarLore).
public class LoreAnimado : MonoBehaviour
{
    public static bool Activo { get; private set; }

    private const string ClaveVisto = "SpaceDrift_LoreVisto";
    private const float LetrasPorSegundo = 42f;
    private const float TiempoSaltar = 0.8f;

    private static readonly Color ColCapitana = new Color(0.35f, 0.75f, 1f);
    private static readonly Color ColControl = new Color(0.45f, 1f, 0.55f);
    private static readonly Color ColOrdenador = new Color(1f, 0.42f, 0.36f);
    private static readonly Color ColRegistro = new Color(0.95f, 0.76f, 0.19f);
    private static readonly Color ColAnomalia = new Color(0.8f, 0.4f, 1f);

    private class Paso
    {
        public string quien;   // "" = narrador
        public string texto;
        public Action alEmpezar;
        public float pausaAntes;
        public bool radio;     // con interferencias
    }

    // Texto del título final (se puede cambiar en Lore.txt con una línea TITULO | ... | ...)
    private string tituloFinal = "SPACE DRIFT", subtituloFinal = "Aguanta hasta el rescate";

    private Canvas canvas;
    private RectTransform capa, escena, cielo;
    private RawImage fondo;
    private Vector2 mitad;

    // Escena
    private readonly List<RectTransform> estrellas = new List<RectTransform>();
    private readonly List<float> velEstrella = new List<float>();
    private RectTransform tierra;
    private UIVivo.Nave nave;
    private Image cargaCanones;
    private readonly List<Image> anomalias = new List<Image>();
    private Image alarma, estatica, vineta;
    private RectTransform medidor;
    private Image rellenoMedidor;
    private TextMeshProUGUI textoMedidor;

    // Diálogo
    private RectTransform caja;
    private CanvasGroup grupoCaja;
    private Image barraColor;
    private TextMeshProUGUI nombre, texto, registro, ayuda;
    private Image barraSaltar;

    // Estado de la cinemática (los pasos cambian estos valores; Update los anima)
    private float viaje = 1f, viajeObj = 1f;          // velocidad de las estrellas
    private float llama = 1f, llamaObj = 1f;
    private float giro, giroVel, giroVelObj;
    private Vector2 posNave, posNaveObj;
    private float tierraEsc = 0.5f, tierraEscObj = 0.5f;
    private Vector2 posTierra, posTierraObj;
    private bool alarmaActiva;
    private float estaticaObj, anomaliasObj, anomaliasVal, cercoObj, cercoVal, temblorObj, temblor, canonesObj, canonesVal;
    private float combustible = 0.03f, combustibleObj = 0.03f, medidorObj, medidorVal;
    private float tiempoEsc, desplazViaje;
    private bool terminado, radioActual;

    private AudioClip pitidoCapitana, pitidoControl, pitidoOrdenador, pitidoAlarma, ruido;

    private void Awake() { Activo = true; }
    private void OnDestroy() { Activo = false; }

    // ======================= MONTAJE =======================

    private void Start()
    {
        // Pase lo que pase al montar la escena, la historia arranca (y si falla, se puede saltar)
        try { Montar(); }
        catch (Exception e) { Debug.LogException(e); }
        if (texto != null) StartCoroutine(Cinematica());
        else Terminar();
    }

    private void Montar()
    {
        canvas = FindAnyObjectByType<Canvas>();
        if (canvas == null) { enabled = false; return; }
        foreach (Animator a in canvas.GetComponentsInChildren<Animator>(true)) a.enabled = false;
        foreach (TMP_Text t in canvas.GetComponentsInChildren<TMP_Text>(true)) t.gameObject.SetActive(false);

        capa = UIVivo.Rect("Intro", canvas.transform);
        UIVivo.Llenar(capa);
        mitad = canvas.GetComponent<RectTransform>().rect.size * 0.5f;
        capa.gameObject.AddComponent<Image>().color = Color.black;

        // Fondo: el del menú, rellenando toda la pantalla
        if (MenuVivo.TexturaFondo != null)
        {
            RectTransform rf = UIVivo.Rect("Fondo", capa);
            fondo = rf.gameObject.AddComponent<RawImage>();
            fondo.texture = MenuVivo.TexturaFondo;
            fondo.raycastTarget = false;
            fondo.color = new Color(0.75f, 0.75f, 0.85f, 1f);
            UIVivo.CubrirPantalla(fondo, capa, 1.16f, Vector2.zero);
        }

        escena = UIVivo.Rect("Escena", capa);
        UIVivo.Llenar(escena);
        cielo = UIVivo.Rect("Estrellas", escena);
        UIVivo.Llenar(cielo);
        for (int i = 0; i < 90; i++)
        {
            float tam = Random.Range(2f, 7f);
            Image e = UIVivo.Imagen("Estrella", cielo, SpritesRuntime.CirculoSuave(), new Color(1f, 1f, 1f, Random.Range(0.3f, 0.9f)),
                new Vector2(Random.Range(-mitad.x, mitad.x), Random.Range(-mitad.y, mitad.y)), new Vector2(tam * 4f, tam * 1.6f));
            estrellas.Add(e.rectTransform);
            velEstrella.Add(tam * 60f);
        }

        tierra = Tierra(escena, 260f);
        posTierra = posTierraObj = new Vector2(mitad.x * 0.62f, mitad.y * 0.35f);

        for (int i = 0; i < 8; i++)
            anomalias.Add(UIVivo.Imagen("Anomalia", escena, SpritesRuntime.CirculoSuave(), new Color(ColAnomalia.r, ColAnomalia.g, ColAnomalia.b, 0f), Vector2.zero, Vector2.one * Random.Range(110f, 180f)));

        nave = UIVivo.DibujarNave(escena, 200f);
        cargaCanones = UIVivo.Imagen("CargaCanones", nave.raiz, SpritesRuntime.CirculoSuave(), new Color(0.4f, 0.9f, 1f, 0f), new Vector2(0f, 120f), Vector2.one * 120f);
        posNave = posNaveObj = new Vector2(-mitad.x * 0.35f, -20f);

        // Efectos de pantalla
        vineta = UIVivo.Imagen("Vineta", capa, SpritesRuntime.CirculoSuave(), new Color(0f, 0f, 0f, 0f), Vector2.zero, mitad * 4.2f);
        alarma = UIVivo.Imagen("Alarma", capa, SpritesRuntime.Rectangulo(), new Color(1f, 0.1f, 0.1f, 0f), Vector2.zero, mitad * 2f);
        estatica = UIVivo.Imagen("Estatica", capa, SpritesRuntime.Rectangulo(), new Color(1f, 1f, 1f, 0f), Vector2.zero, mitad * 2f);

        // Medidor de combustible
        medidor = UIVivo.Rect("Medidor", capa);
        medidor.anchoredPosition = new Vector2(-mitad.x + 230f, mitad.y - 120f);
        Image fm = UIVivo.Imagen("Caja", medidor, SpritesRuntime.Rectangulo(), new Color(0.05f, 0.02f, 0.08f, 0.85f), Vector2.zero, new Vector2(360f, 110f));
        fm.gameObject.AddComponent<Outline>().effectColor = ColOrdenador;
        UIVivo.Texto(medidor, "COMBUSTIBLE", 28f, ColOrdenador, new Vector2(0f, 26f), new Vector2(340f, 40f));
        UIVivo.Imagen("Barra", medidor, SpritesRuntime.Rectangulo(), new Color(0.2f, 0.05f, 0.05f, 1f), new Vector2(-30f, -18f), new Vector2(240f, 22f));
        rellenoMedidor = UIVivo.Imagen("Relleno", medidor, SpritesRuntime.Rectangulo(), ColOrdenador, new Vector2(-150f, -18f), new Vector2(240f, 22f));
        rellenoMedidor.rectTransform.pivot = new Vector2(0f, 0.5f);
        textoMedidor = UIVivo.Texto(medidor, "3 %", 28f, Color.white, new Vector2(130f, -18f), new Vector2(100f, 40f));
        medidor.localScale = Vector3.zero;

        // Registro de a bordo (arriba)
        registro = UIVivo.Texto(capa, "", 30f, ColRegistro, new Vector2(0f, mitad.y - 60f), new Vector2(1600f, 50f));
        registro.alpha = 0f;

        // Caja de diálogo
        caja = UIVivo.Rect("Dialogo", capa);
        caja.anchoredPosition = new Vector2(0f, -mitad.y + 150f);
        Image fondoCaja = UIVivo.Imagen("Fondo", caja, SpritesRuntime.Rectangulo(), new Color(0.04f, 0.02f, 0.1f, 0.85f), Vector2.zero, new Vector2(1500f, 200f));
        fondoCaja.gameObject.AddComponent<Outline>().effectColor = new Color(0.55f, 0.45f, 1f, 0.5f);
        barraColor = UIVivo.Imagen("Barra", caja, SpritesRuntime.Rectangulo(), Color.white, new Vector2(-744f, 0f), new Vector2(12f, 200f));
        nombre = UIVivo.Texto(caja, "", 34f, Color.white, new Vector2(-480f, 72f), new Vector2(500f, 50f));
        nombre.alignment = TextAlignmentOptions.Left;
        texto = UIVivo.Texto(caja, "", 42f, Color.white, new Vector2(20f, -15f), new Vector2(1420f, 140f));
        texto.alignment = TextAlignmentOptions.TopLeft;
        texto.textWrappingMode = TextWrappingModes.Normal;
        grupoCaja = caja.gameObject.AddComponent<CanvasGroup>();
        grupoCaja.alpha = 0f;

        bool visto = PlayerPrefs.GetInt(ClaveVisto, 0) == 1;
        ayuda = UIVivo.Texto(capa, visto ? "ESPACIO avanzar · ESC saltar" : "ESPACIO avanzar · mantén ESC para saltar", 22f, new Color(1f, 1f, 1f, 0.55f),
            new Vector2(mitad.x - 280f, -mitad.y + 28f), new Vector2(520f, 36f));
        ayuda.alignment = TextAlignmentOptions.Right;
        barraSaltar = UIVivo.Imagen("BarraSaltar", capa, SpritesRuntime.Rectangulo(), UIVivo.Ambar, new Vector2(mitad.x - 20f, -mitad.y + 8f), new Vector2(520f, 5f));
        barraSaltar.rectTransform.pivot = new Vector2(1f, 0.5f);
        barraSaltar.rectTransform.localScale = new Vector3(0f, 1f, 1f);

        // Sonidos (generados por código)
        pitidoCapitana = Fundido.Generar("Capitana", 0.035f, 720f, 680f);
        pitidoControl = Fundido.Generar("Control", 0.035f, 520f, 500f);
        pitidoOrdenador = Fundido.Generar("Ordenador", 0.04f, 980f, 980f);
        pitidoAlarma = Fundido.Generar("Alarma", 0.35f, 900f, 600f);
        ruido = Ruido();
    }

    // Planeta Tierra dibujado con círculos
    private static RectTransform Tierra(Transform padre, float tam)
    {
        RectTransform r = UIVivo.Rect("Tierra", padre);
        Sprite c = SpritesRuntime.CirculoSolido(), s = SpritesRuntime.CirculoSuave();
        UIVivo.Imagen("Halo", r, s, new Color(0.4f, 0.7f, 1f, 0.45f), Vector2.zero, Vector2.one * tam * 1.5f);
        UIVivo.Imagen("Mar", r, c, new Color(0.15f, 0.45f, 0.95f, 1f), Vector2.zero, Vector2.one * tam);
        UIVivo.Imagen("Tierra1", r, c, new Color(0.3f, 0.8f, 0.4f, 1f), new Vector2(-tam * 0.18f, tam * 0.12f), new Vector2(tam * 0.38f, tam * 0.3f));
        UIVivo.Imagen("Tierra2", r, c, new Color(0.3f, 0.8f, 0.4f, 1f), new Vector2(tam * 0.2f, -tam * 0.16f), new Vector2(tam * 0.3f, tam * 0.36f));
        UIVivo.Imagen("Nube", r, c, new Color(1f, 1f, 1f, 0.75f), new Vector2(tam * 0.05f, tam * 0.3f), new Vector2(tam * 0.4f, tam * 0.1f));
        UIVivo.Imagen("Sombra", r, c, new Color(0f, 0f, 0.1f, 0.45f), new Vector2(tam * 0.12f, -tam * 0.08f), Vector2.one * tam * 0.92f);
        return r;
    }

    // ======================= GUION =======================

    // El guion se lee de Assets/Resources/Lore.txt (SpaceDrift → Modificar lore). Si no está, el de siempre.
    private List<Paso> Guion()
    {
        List<Paso> deArchivo = GuionDeArchivo();
        if (deArchivo != null && deArchivo.Count > 0) return deArchivo;
        return GuionPorDefecto();
    }

    private List<Paso> GuionDeArchivo()
    {
        TextAsset archivo = Resources.Load<TextAsset>("Lore");
        if (archivo == null) return null;
        List<Paso> pasos = new List<Paso>();
        foreach (string bruta in archivo.text.Split('\n'))
        {
            string linea = bruta.Trim('\r', ' ', '\t');
            if (linea.Length == 0 || linea.StartsWith("#")) continue;
            string[] partes = linea.Split('|');
            string quien = partes[0].Trim().ToUpperInvariant();
            string frase = partes.Length > 1 ? partes[1].Trim() : "";
            if (quien == "TITULO")
            {
                if (frase.Length > 0) tituloFinal = frase;
                if (partes.Length > 2 && partes[2].Trim().Length > 0) subtituloFinal = partes[2].Trim();
                continue;
            }
            if (frase.Length == 0) continue;
            Paso p = new Paso { quien = quien == "NARRADOR" ? "" : quien, texto = frase };
            if (quien == "RADIO") { p.quien = "CONTROL"; p.radio = true; }
            if (partes.Length > 2) p.alEmpezar = Efectos(partes[2]);
            if (partes.Length > 3 && float.TryParse(partes[3].Trim().Replace(',', '.'), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float pausa)) p.pausaAntes = pausa;
            pasos.Add(p);
        }
        return pasos;
    }

    // Efectos que puede llevar cada frase en Lore.txt
    private Action Efectos(string lista)
    {
        Action a = null;
        foreach (string bruto in lista.Split(','))
        {
            string e = bruto.Trim().ToLowerInvariant().Replace("ñ", "n");
            switch (e)
            {
                case "tierra_cerca": a += () => { tierraEscObj = 0.55f; }; break;
                case "alarma": a += () => { alarmaActiva = true; medidorObj = 1f; Fundido.Sonar(pitidoAlarma, 1f, 0.5f); }; break;
                case "sin_combustible": a += () => { combustibleObj = 0f; llamaObj = 0f; viajeObj = 0f; Fundido.Sonar(pitidoAlarma, 0.7f, 0.5f); }; break;
                case "deriva": a += () => { alarmaActiva = false; medidorObj = 0f; giroVelObj = 9f; tierraEscObj = 0.3f; posTierraObj = new Vector2(mitad.x * 0.8f, mitad.y * 0.55f); posNaveObj = new Vector2(0f, 10f); }; break;
                case "interferencias": a += () => { estaticaObj = 1f; }; break;
                case "fin_interferencias": a += () => { estaticaObj = 0f; }; break;
                case "anomalias": a += () => { anomaliasObj = 1f; cercoObj = 0.25f; }; break;
                case "cerco": a += () => { cercoObj = 0.6f; temblorObj = 0.4f; }; break;
                case "canones": a += () => { giroVelObj = 0f; canonesObj = 1f; temblorObj = 0.8f; cercoObj = 0.85f; }; break;
                case "temblor": a += () => { temblorObj = 0.6f; }; break;
                case "calma": a += () => { temblorObj = 0f; }; break;
            }
        }
        return a;
    }

    private List<Paso> GuionPorDefecto()
    {
        return new List<Paso>
        {
            new Paso { quien = "REGISTRO", texto = "Nave CENTELLA · Día 214 de la misión B.L.V. · Rumbo a casa", pausaAntes = 1f },
            new Paso { quien = "CAPITANA", texto = "Control, aquí la Centella. Misión cumplida: volvemos a casa con las muestras.",
                alEmpezar = () => { tierraEscObj = 0.55f; } },
            new Paso { quien = "CONTROL", texto = "Recibido, Centella. Aquí os espera todo el mundo. ¡Buen viaje!", radio = true },
            new Paso { quien = "ORDENADOR", texto = "AVISO. Combustible: 3 %.", pausaAntes = 0.6f,
                alEmpezar = () => { alarmaActiva = true; medidorObj = 1f; Fundido.Sonar(pitidoAlarma, 1f, 0.5f); } },
            new Paso { quien = "CAPITANA", texto = "¿Tres? ¡Si esta mañana el depósito estaba lleno!" },
            new Paso { quien = "ORDENADOR", texto = "Corrección. Combustible: 0 %.",
                alEmpezar = () => { combustibleObj = 0f; llamaObj = 0f; viajeObj = 0f; Fundido.Sonar(pitidoAlarma, 0.7f, 0.5f); } },
            new Paso { quien = "", texto = "El motor se apaga. Sin nada que la empuje, la Centella empieza a girar... a la deriva.", pausaAntes = 0.8f,
                alEmpezar = () => { alarmaActiva = false; medidorObj = 0f; giroVelObj = 9f; tierraEscObj = 0.3f; posTierraObj = new Vector2(mitad.x * 0.8f, mitad.y * 0.55f); posNaveObj = new Vector2(0f, 10f); } },
            new Paso { quien = "CONTROL", texto = "...Centella... el rescate... tardará... aguantad todo lo que... podáis...", radio = true, pausaAntes = 0.6f,
                alEmpezar = () => { estaticaObj = 1f; } },
            new Paso { quien = "CAPITANA", texto = "¿Control? ¿Control? ...Genial. Solos en mitad de la nada.",
                alEmpezar = () => { estaticaObj = 0f; } },
            new Paso { quien = "ORDENADOR", texto = "Detecto energía desconocida. Mucha. Y se acerca.", pausaAntes = 0.5f,
                alEmpezar = () => { anomaliasObj = 1f; cercoObj = 0.25f; } },
            new Paso { quien = "", texto = "De la oscuridad surgen las ANOMALÍAS: luces vivas que no salen en ningún mapa.",
                alEmpezar = () => { cercoObj = 0.6f; temblorObj = 0.4f; } },
            new Paso { quien = "CAPITANA", texto = "Nadie dijo que volver a casa fuera fácil. Desviad toda la energía a los cañones.",
                alEmpezar = () => { giroVelObj = 0f; canonesObj = 1f; temblorObj = 0.8f; cercoObj = 0.85f; } },
            new Paso { quien = "CAPITANA", texto = "Vamos a aguantar hasta que llegue el rescate. Cueste lo que cueste." },
        };
    }

    private IEnumerator Cinematica()
    {
        // Primero el prólogo: el texto del lore sobre negro (Assets/Resources/LoreTexto.txt)
        yield return Prologo.Reproducir(capa, mitad, () => terminado, Fundido.Generar("Zumbido", 2.5f, 65f, 52f));
        if (terminado) yield break;
        // Entrada a la cinemática
        yield return Esperar(0.4f);
        foreach (Paso p in Guion())
        {
            if (terminado) yield break;
            if (p.pausaAntes > 0f) yield return Esperar(p.pausaAntes);
            p.alEmpezar?.Invoke();
            if (p.quien == "REGISTRO") yield return Registro(p.texto);
            else yield return Dialogo(p);
        }
        if (terminado) yield break;
        yield return TituloFinal();
        Terminar();
    }

    private IEnumerator Registro(string frase)
    {
        registro.text = frase;
        registro.maxVisibleCharacters = 0;
        registro.ForceMeshUpdate();
        int total = registro.textInfo.characterCount;
        for (float t = 0f; t < 0.4f; t += Time.unscaledDeltaTime) { registro.alpha = t / 0.4f; yield return null; }
        registro.alpha = 1f;
        yield return Escribir(registro, total, pitidoOrdenador, 1.2f);
        yield return EsperarLectura(total);
    }

    private IEnumerator Dialogo(Paso p)
    {
        Color color = p.quien == "CAPITANA" ? ColCapitana : p.quien == "CONTROL" ? ColControl : p.quien == "ORDENADOR" ? ColOrdenador : Color.white;
        AudioClip voz = p.quien == "CAPITANA" ? pitidoCapitana : p.quien == "CONTROL" ? pitidoControl : p.quien == "ORDENADOR" ? pitidoOrdenador : null;
        radioActual = p.radio;
        barraColor.color = color;
        nombre.text = p.quien == "" ? "" : p.quien + (p.radio ? "  <size=70%><color=#FFFFFF99>(radio)</color></size>" : "");
        nombre.color = color;
        texto.text = p.texto;
        texto.fontStyle = p.quien == "" ? FontStyles.Italic : FontStyles.Normal;
        texto.color = p.quien == "" ? new Color(0.9f, 0.9f, 1f) : Color.white;
        texto.maxVisibleCharacters = 0;
        texto.ForceMeshUpdate();
        int total = texto.textInfo.characterCount;

        // La caja "salta" un poco al cambiar de personaje
        caja.localScale = new Vector3(1f, 0.85f, 1f);
        for (float t = 0f; t < 0.18f; t += Time.unscaledDeltaTime)
        {
            float k = t / 0.18f;
            grupoCaja.alpha = Mathf.Max(grupoCaja.alpha, k);
            caja.localScale = new Vector3(1f, Mathf.Lerp(0.85f, 1f, UIVivo.SalidaRebote(k)), 1f);
            yield return null;
        }
        caja.localScale = Vector3.one;
        grupoCaja.alpha = 1f;

        yield return Escribir(texto, total, voz, p.quien == "ORDENADOR" ? 1f : Random.Range(0.95f, 1.05f));
        yield return EsperarLectura(total);
        radioActual = false;
    }

    private IEnumerator Escribir(TMP_Text t, int total, AudioClip voz, float tono)
    {
        float visibles = 0f;
        int ultimo = 0;
        while (!terminado && visibles < total)
        {
            if (Pulsa()) break;
            visibles += LetrasPorSegundo * Time.unscaledDeltaTime;
            int ahora = Mathf.Min(total, Mathf.FloorToInt(visibles));
            if (ahora > ultimo && voz != null && ahora % 2 == 0) Fundido.Sonar(voz, tono * Random.Range(0.94f, 1.06f), 0.35f);
            if (ahora > ultimo && radioActual && Random.value < 0.25f) Fundido.Sonar(ruido, Random.Range(0.8f, 1.2f), 0.18f);
            ultimo = ahora;
            t.maxVisibleCharacters = ahora;
            yield return null;
        }
        t.maxVisibleCharacters = total;
        yield return null;
    }

    // Tiempo para leer (más largo cuanto más texto); ESPACIO pasa antes
    private IEnumerator EsperarLectura(int letras)
    {
        float fin = Time.unscaledTime + 1.1f + letras * 0.035f;
        while (!terminado && Time.unscaledTime < fin && !Pulsa()) yield return null;
        yield return null;
    }

    private IEnumerator TituloFinal()
    {
        // Fuera la caja, la cámara "se acerca" y aparece el título
        for (float t = 0f; t < 0.4f; t += Time.unscaledDeltaTime) { grupoCaja.alpha = 1f - t / 0.4f; registro.alpha = 1f - t / 0.4f; yield return null; }
        grupoCaja.alpha = 0f;
        Fundido.Sonar(pitidoAlarma, 0.5f, 0.6f);
        Jugosidad_Flash();

        TextMeshProUGUI titulo = UIVivo.Texto(capa, tituloFinal, 170f, new Color(0.25f, 0.4f, 1f), new Vector2(0f, 60f), new Vector2(1800f, 220f));
        TextMeshProUGUI sub = UIVivo.Texto(capa, subtituloFinal, 44f, Color.white, new Vector2(0f, -70f), new Vector2(1400f, 70f));
        sub.alpha = 0f;
        for (float t = 0f; t < 0.7f; t += Time.unscaledDeltaTime)
        {
            float k = t / 0.7f;
            titulo.rectTransform.localScale = Vector3.one * Mathf.Lerp(2.2f, 1f, UIVivo.SalidaRebote(k));
            titulo.alpha = Mathf.Clamp01(k * 3f);
            sub.alpha = Mathf.Clamp01(k * 2f - 1f);
            yield return null;
        }
        titulo.rectTransform.localScale = Vector3.one;
        sub.alpha = 1f;
        float fin = Time.unscaledTime + 2.2f;
        while (!terminado && Time.unscaledTime < fin && !Pulsa()) yield return null;
    }

    private void Jugosidad_Flash()
    {
        if (alarma == null) return;
        alarma.color = new Color(1f, 1f, 1f, 0.8f);
        alarmaActiva = false;
    }

    // ======================= ANIMACIÓN =======================

    private void Update()
    {
        if (capa == null || nave == null || nave.raiz == null || tierra == null || alarma == null || medidor == null) { SaltarConEsc(); return; }
        float t = Time.unscaledTime, dt = Time.unscaledDeltaTime;
        float suave = 1f - Mathf.Exp(-2.5f * dt);

        viaje = Mathf.Lerp(viaje, viajeObj, 1f - Mathf.Exp(-1.2f * dt));
        llama = Mathf.MoveTowards(llama, llamaObj, dt * (llamaObj < llama ? 0.6f : 2f));
        giroVel = Mathf.Lerp(giroVel, giroVelObj, 1f - Mathf.Exp(-0.8f * dt));
        giro += giroVel * dt;
        if (giroVelObj == 0f && canonesObj > 0f) giro = Mathf.LerpAngle(giro, 0f, 1f - Mathf.Exp(-2f * dt)); // apunta al frente para disparar
        posNave = Vector2.Lerp(posNave, posNaveObj, suave * 0.6f);
        tierraEsc = Mathf.Lerp(tierraEsc, tierraEscObj, 1f - Mathf.Exp(-0.7f * dt));
        posTierra = Vector2.Lerp(posTierra, posTierraObj, 1f - Mathf.Exp(-0.7f * dt));
        anomaliasVal = Mathf.MoveTowards(anomaliasVal, anomaliasObj, dt * 0.5f);
        cercoVal = Mathf.Lerp(cercoVal, cercoObj, 1f - Mathf.Exp(-0.6f * dt));
        temblor = Mathf.Lerp(temblor, temblorObj, suave);
        canonesVal = Mathf.MoveTowards(canonesVal, canonesObj, dt * 0.6f);
        combustible = Mathf.MoveTowards(combustible, combustibleObj, dt * 0.03f);
        medidorVal = Mathf.MoveTowards(medidorVal, medidorObj, dt * 4f);

        // Estrellas: pasan de derecha a izquierda mientras se viaja (y se paran a la deriva)
        for (int i = 0; i < estrellas.Count; i++)
        {
            Vector2 p = estrellas[i].anchoredPosition;
            p.x -= velEstrella[i] * viaje * dt;
            if (p.x < -mitad.x - 20f) { p.x = mitad.x + 20f; p.y = Random.Range(-mitad.y, mitad.y); }
            estrellas[i].anchoredPosition = p;
            estrellas[i].localScale = new Vector3(Mathf.Lerp(0.4f, 1f, viaje), 1f, 1f); // estelas cuando va rápido
        }
        // Fondo: deriva lenta y, mientras se viaja, se desliza hacia la izquierda (sin que se vean los bordes)
        desplazViaje = Mathf.Max(-90f, desplazViaje - 9f * viaje * dt);
        Vector2 deriva = new Vector2(Mathf.Sin(t * 0.08f) * 30f + desplazViaje, Mathf.Sin(t * 0.06f + 0.7f) * 16f) + new Vector2(0f, -temblor * 4f * Mathf.Sin(t * 40f));
        UIVivo.CubrirPantalla(fondo, capa, 1.16f + 0.02f * Mathf.Sin(t * 0.15f) + 0.04f * anomaliasVal, deriva);

        // Tierra
        tierra.anchoredPosition = posTierra + new Vector2(0f, Mathf.Sin(t * 0.3f) * 6f);
        tierra.localScale = Vector3.one * tierraEsc;

        // Nave
        Vector2 sacudida = temblor > 0.01f ? new Vector2(Mathf.Sin(t * 47f), Mathf.Sin(t * 53f)) * 5f * temblor : Vector2.zero;
        nave.raiz.anchoredPosition = posNave + new Vector2(Mathf.Sin(t * 0.5f) * 15f, Mathf.Sin(t * 0.9f) * 12f) + sacudida;
        float rumbo = viaje > 0.05f ? -90f * Mathf.Clamp01(viaje * 1.5f) : 0f; // mientras viaja mira hacia la Tierra (derecha)
        nave.raiz.localRotation = Quaternion.Euler(0f, 0f, rumbo + giro + Mathf.Sin(t * 0.7f) * 3f);
        float tos = llamaObj == 0f && llama > 0.05f ? (Mathf.Sin(t * 26f) > 0.4f ? 0.25f : 1f) : 1f; // el motor tose al apagarse
        UIVivo.Llama(nave, llama * tos);
        float carga = canonesVal * (0.8f + 0.2f * Mathf.Sin(t * 12f));
        cargaCanones.color = new Color(0.4f, 0.9f, 1f, 0.85f * carga);
        cargaCanones.rectTransform.localScale = Vector3.one * (0.4f + carga);

        // Anomalías: aparecen alrededor y se van acercando
        for (int i = 0; i < anomalias.Count; i++)
        {
            float ang = i * Mathf.PI * 2f / anomalias.Count + t * 0.2f * (i % 2 == 0 ? 1f : -1f);
            float radio = Mathf.Lerp(Mathf.Max(mitad.x, mitad.y) * 1.2f, 240f, cercoVal) + Mathf.Sin(t * 1.3f + i) * 30f;
            anomalias[i].rectTransform.anchoredPosition = posNave + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang) * 0.65f) * radio;
            float aparece = Mathf.Clamp01(anomaliasVal * anomalias.Count - i);
            float pulso = 0.8f + 0.2f * Mathf.Sin(t * 3f + i * 1.7f);
            anomalias[i].rectTransform.localScale = Vector3.one * aparece * pulso;
            anomalias[i].color = new Color(ColAnomalia.r, ColAnomalia.g, ColAnomalia.b, 0.8f * aparece);
        }

        // Efectos de pantalla
        float alarmaAlfa = alarmaActiva ? 0.12f + 0.12f * Mathf.Sin(t * 9f) : 0f;
        alarma.color = new Color(alarma.color.r, alarma.color.g, alarma.color.b, Mathf.Lerp(alarma.color.a, alarmaAlfa, 1f - Mathf.Exp(-6f * dt)));
        if (!alarmaActiva) alarma.color = Color.Lerp(alarma.color, new Color(1f, 0.1f, 0.1f, 0f), 1f - Mathf.Exp(-4f * dt));
        float est = (estaticaObj > 0f || radioActual) ? Random.Range(0.02f, 0.12f) : 0f;
        estatica.color = new Color(1f, 1f, 1f, est);
        vineta.color = new Color(0.05f, 0f, 0.1f, Mathf.Lerp(0f, 0.55f, anomaliasVal));

        // Medidor de combustible
        medidor.localScale = Vector3.one * UIVivo.SalidaRebote(Mathf.Clamp01(medidorVal));
        rellenoMedidor.rectTransform.localScale = new Vector3(Mathf.Clamp01(combustible / 0.03f) * 0.12f, 1f, 1f);
        rellenoMedidor.color = Color.Lerp(ColOrdenador, Color.white, alarmaActiva ? 0.5f + 0.5f * Mathf.Sin(t * 12f) : 0f);
        textoMedidor.text = Mathf.CeilToInt(combustible * 100f) + " %";

        // Saltar: mantener ESC (si ya se vio, basta con pulsarlo)
        Keyboard k = Keyboard.current;
        bool visto = PlayerPrefs.GetInt(ClaveVisto, 0) == 1;
        if (k != null && k.escapeKey.isPressed && !terminado)
        {
            tiempoEsc += dt;
            if (visto || tiempoEsc >= TiempoSaltar) Terminar();
        }
        else tiempoEsc = 0f;
        barraSaltar.rectTransform.localScale = new Vector3(Mathf.Clamp01(tiempoEsc / TiempoSaltar), 1f, 1f);
    }

    // Si algo no se ha podido montar, al menos se puede saltar la intro
    private void SaltarConEsc()
    {
        Keyboard k = Keyboard.current;
        if (k != null && (k.escapeKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame)) Terminar();
    }

    // ======================= AYUDAS =======================

    private static bool Pulsa()
    {
        Keyboard k = Keyboard.current;
        Mouse m = Mouse.current;
        return (k != null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame))
            || (m != null && m.leftButton.wasPressedThisFrame);
    }

    private IEnumerator Esperar(float s)
    {
        for (float t = 0f; t < s && !terminado; t += Time.unscaledDeltaTime) yield return null;
    }

    private static AudioClip Ruido()
    {
        int n = 44100 / 20;
        float[] d = new float[n];
        for (int i = 0; i < n; i++) d[i] = Random.Range(-1f, 1f) * (1f - (float)i / n) * 0.6f;
        AudioClip c = AudioClip.Create("Ruido", n, 1, 44100, false);
        c.SetData(d, 0);
        return c;
    }

    private void Terminar()
    {
        if (terminado) return;
        terminado = true;
        PlayerPrefs.SetInt(ClaveVisto, 1);
        Fundido.CargarEscena("EscenaOleada1");
    }
}

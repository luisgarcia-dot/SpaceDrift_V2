using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// "Game feel": todos los efectos que hacen que cada golpe se SIENTA. Se crea solo la primera vez que se usa.
//  - Hitstop: el juego se congela unas centésimas al dar un golpe fuerte (el impacto "pesa").
//  - Sacudida de cámara por "trauma" (se acumula y se apaga sola).
//  - Destello de pantalla (rojo al recibir daño, blanco en los cambios de fase).
//  - Chispas al impactar, fogonazo al disparar y carteles grandes ("¡A POR ÉL!", "¡K.O.!").
// Todo usa tiempo real (unscaled), así funciona aunque el juego esté congelado o a cámara lenta.
public class Jugosidad : MonoBehaviour
{
    private static Jugosidad instancia;

    private float finCongelado, escalaCongelado = 0.05f;
    private bool congelando;
    private Canvas canvas;
    private Image flash;
    private float alfaFlash, velocidadFlash;
    private TMP_FontAsset fuente;

    private static Jugosidad I
    {
        get
        {
            if (instancia == null)
            {
                GameObject go = new GameObject("Jugosidad");
                instancia = go.AddComponent<Jugosidad>();
            }
            return instancia;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Arrancar() { _ = I; }

    private void Awake()
    {
        canvas = new GameObject("JugosidadUI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler)).GetComponent<Canvas>();
        canvas.transform.SetParent(transform, false);
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 45;
        CanvasScaler s = canvas.GetComponent<CanvasScaler>();
        s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        s.referenceResolution = new Vector2(1920, 1080);
        s.matchWidthOrHeight = 0.5f;

        flash = new GameObject("Flash", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        flash.transform.SetParent(canvas.transform, false);
        RectTransform rt = flash.rectTransform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
        flash.color = Color.clear;
        flash.raycastTarget = false;
    }

    private void OnEnable() { EventosJuego.AlDerrotarEnemigo += AlDerrotar; }
    private void OnDisable() { EventosJuego.AlDerrotarEnemigo -= AlDerrotar; }

    // Cuanto más vale lo que destruyes, más se nota
    private void AlDerrotar(Vector3 pos, int puntos)
    {
        if (puntos >= 1000) { Hitstop(0.22f); Trauma(0.7f); Flash(new Color(1f, 1f, 1f, 0.6f), 0.35f); }
        else if (puntos >= 200) { Hitstop(0.07f); Trauma(0.35f); }
        else if (puntos >= 60) { Hitstop(0.03f); Trauma(0.15f); }
    }

    private void Update()
    {
        // Hitstop
        if (congelando)
        {
            if (Time.unscaledTime >= finCongelado || !PuedeCongelar(true))
            {
                congelando = false;
                if (Time.timeScale > 0f && Time.timeScale < 1f && !Bloqueado()) Time.timeScale = 1f;
            }
            else Time.timeScale = escalaCongelado;
        }

        // Destello de pantalla
        if (alfaFlash > 0f)
        {
            alfaFlash = Mathf.MoveTowards(alfaFlash, 0f, velocidadFlash * Time.unscaledDeltaTime);
            Color c = flash.color; c.a = alfaFlash; flash.color = c;
        }
    }

    private static bool Bloqueado()
    {
        return PresentadorEnemigos.Activo || TiendaMercader.Abierta || HabilidadNave.CompensacionTiempo != 1f;
    }

    private bool PuedeCongelar(bool yaCongelando)
    {
        if (Bloqueado() || Time.timeScale <= 0f) return false;
        return yaCongelando || Time.timeScale >= 0.999f;
    }

    // ======================= API =======================

    // Congela (o ralentiza mucho) el juego unos segundos de tiempo real
    public static void Hitstop(float segundos, float escala = 0.05f)
    {
        Jugosidad j = I;
        if (!j.PuedeCongelar(j.congelando)) return;
        // Manda la petición que acaba más tarde (p. ej. el K.O. lento sustituye al congelado corto del golpe)
        float nuevoFin = Time.unscaledTime + segundos;
        if (!j.congelando || nuevoFin > j.finCongelado) { j.escalaCongelado = escala; j.finCongelado = nuevoFin; }
        j.congelando = true;
        Time.timeScale = j.escalaCongelado;
    }

    public static void Trauma(float cantidad)
    {
        TemblorCamara t = TemblorCamara.Instancia;
        if (t != null) t.Trauma(cantidad);
    }

    public static void Flash(Color color, float duracion)
    {
        Jugosidad j = I;
        j.flash.color = color;
        j.alfaFlash = color.a;
        j.velocidadFlash = color.a / Mathf.Max(0.01f, duracion);
    }

    // La nave ha recibido un golpe
    public static void JugadorGolpeado()
    {
        Flash(new Color(1f, 0.15f, 0.2f, 0.35f), 0.3f);
        Trauma(0.55f);
        Hitstop(0.09f);
    }

    // Chispas al impactar una bala
    public static void Impacto(Vector3 pos, Color color)
    {
        Estallido.Chispas(pos, color, 5, 0.9f);
    }

    // Fogonazo en la boca del cañón al disparar
    public static void Fogonazo(Vector3 pos, Vector2 direccion, bool cargado)
    {
        Estallido.Fogonazo(pos, direccion, cargado ? 1.8f : 1f);
    }

    // Cartel grande en el centro (estilo dibujos de los años 30)
    public static void Cartel(string texto, Color color, float tamanyo = 150f, float duracion = 1.2f)
    {
        I.StartCoroutine(I.MostrarCartel(texto, color, tamanyo, duracion));
    }

    private IEnumerator MostrarCartel(string texto, Color color, float tamanyo, float duracion)
    {
        if (fuente == null)
            foreach (TMP_Text t in FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (t.font != null && t.font.name.Contains("Lilita")) { fuente = t.font; break; }

        GameObject go = new GameObject("Cartel", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(canvas.transform, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(1800f, 400f);
        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        if (fuente != null) tmp.font = fuente;
        tmp.text = texto;
        tmp.fontSize = tamanyo;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
        tmp.outlineWidth = 0.28f;
        tmp.outlineColor = new Color32(20, 10, 31, 255);
        tmp.characterSpacing = 4f;

        // Entra con un "pop" (pasa de tamaño y vuelve), se queda, y sale creciendo y desvaneciéndose
        for (float t = 0f; t < 0.28f; t += Time.unscaledDeltaTime)
        {
            float k = t / 0.28f;
            float s = k < 0.6f ? Mathf.Lerp(0f, 1.25f, k / 0.6f) : Mathf.Lerp(1.25f, 1f, (k - 0.6f) / 0.4f);
            rt.localScale = new Vector3(s, s, 1f);
            rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-8f, 0f, k));
            yield return null;
        }
        rt.localScale = Vector3.one;
        rt.localRotation = Quaternion.identity;
        for (float t = 0f; t < duracion; t += Time.unscaledDeltaTime)
        {
            float s = 1f + 0.03f * Mathf.Sin(t * 12f);
            rt.localScale = new Vector3(s, s, 1f);
            yield return null;
        }
        for (float t = 0f; t < 0.25f; t += Time.unscaledDeltaTime)
        {
            float k = t / 0.25f;
            rt.localScale = Vector3.one * (1f + 0.3f * k);
            tmp.alpha = 1f - k;
            yield return null;
        }
        Destroy(go);
    }
}

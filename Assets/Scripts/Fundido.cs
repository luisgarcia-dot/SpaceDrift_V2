using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Fundido a negro entre escenas y sonidos de la interfaz. Se crea solo y sobrevive a los cambios de escena.
public class Fundido : MonoBehaviour
{
    private static Fundido instancia;
    private CanvasGroup grupo;
    private AudioSource audioUI;
    private bool cargando;

    private static AudioClip clip, clipSuave;

    public static Fundido Instancia
    {
        get
        {
            if (instancia == null)
            {
                GameObject go = new GameObject("Fundido");
                DontDestroyOnLoad(go);
                instancia = go.AddComponent<Fundido>();
            }
            return instancia;
        }
    }

    private void Awake()
    {
        Canvas c = gameObject.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 1000;
        grupo = gameObject.AddComponent<CanvasGroup>();
        grupo.alpha = 0f;
        grupo.blocksRaycasts = false;
        grupo.interactable = false;
        GameObject negro = new GameObject("Negro", typeof(RectTransform), typeof(Image));
        negro.transform.SetParent(transform, false);
        RectTransform rt = negro.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
        negro.GetComponent<Image>().color = Color.black;
        audioUI = gameObject.AddComponent<AudioSource>();
        audioUI.playOnAwake = false;
        audioUI.ignoreListenerPause = true;
    }

    public static void CargarEscena(string nombre)
    {
        Instancia.StartCoroutine(Instancia.Cargar(nombre));
    }

    private IEnumerator Cargar(string nombre)
    {
        if (cargando) yield break;
        cargando = true;
        grupo.blocksRaycasts = true;
        yield return Fundir(0f, 1f, 0.45f);
        Time.timeScale = 1f;
        SceneManager.LoadScene(nombre);
        yield return null;
        yield return Fundir(1f, 0f, 0.5f);
        grupo.blocksRaycasts = false;
        cargando = false;
    }

    private IEnumerator Fundir(float desde, float hasta, float segundos)
    {
        for (float t = 0f; t < segundos; t += Time.unscaledDeltaTime)
        {
            grupo.alpha = Mathf.Lerp(desde, hasta, Mathf.SmoothStep(0f, 1f, t / segundos));
            yield return null;
        }
        grupo.alpha = hasta;
    }

    // ----- Sonidos de interfaz (generados por código: no hace falta ningún archivo) -----

    public static void Clic(float tono = 1f) { Instancia.SonarInterno(ClipClic(), tono, 0.5f); }
    public static void Roce(float tono = 1f) { Instancia.SonarInterno(ClipSuave(), tono, 0.25f); }

    public static void Sonar(AudioClip c, float tono, float volumen) { Instancia.SonarInterno(c, tono, volumen); }

    private void SonarInterno(AudioClip c, float tono, float volumen)
    {
        if (c == null) return;
        audioUI.pitch = tono;
        audioUI.PlayOneShot(c, volumen);
    }

    private static AudioClip ClipClic()
    {
        if (clip == null) clip = Generar("Clic", 0.09f, 880f, 440f);
        return clip;
    }

    private static AudioClip ClipSuave()
    {
        if (clipSuave == null) clipSuave = Generar("Roce", 0.05f, 1320f, 1100f);
        return clipSuave;
    }

    // Pitido corto que baja de tono, con caída suave
    public static AudioClip Generar(string nombre, float duracion, float tonoInicio, float tonoFin)
    {
        int frecuencia = 44100;
        int n = Mathf.CeilToInt(frecuencia * duracion);
        float[] datos = new float[n];
        float fase = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / n;
            float tono = Mathf.Lerp(tonoInicio, tonoFin, t);
            fase += 2f * Mathf.PI * tono / frecuencia;
            float envolvente = (1f - t) * (1f - t) * Mathf.Clamp01(i / 60f);
            datos[i] = (Mathf.Sin(fase) * 0.7f + Mathf.Sign(Mathf.Sin(fase)) * 0.15f) * envolvente;
        }
        AudioClip c = AudioClip.Create(nombre, n, 1, frecuencia, false);
        c.SetData(datos, 0);
        return c;
    }
}

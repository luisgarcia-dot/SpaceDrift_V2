using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Escena de ajustes: hace que funcionen los sliders de música y sonido (y los recuerda),
// añade el botón de pantalla completa y anima los botones. Lo añade EscenasVivas.
public class AjustesVivo : MonoBehaviour
{
    private TMP_Text textoMusica, textoSonido, textoPantalla;

    private void Start()
    {
        Slider musica = Buscar<Slider>("Slider_musica");
        Slider sonido = Buscar<Slider>("Slider_Sonido");
        textoMusica = Buscar<TMP_Text>("VolumeMusic_text");
        textoSonido = Buscar<TMP_Text>("VolumeSonido_text");

        Preparar(musica, AjustesJuego.Musica, v => { AjustesJuego.Musica = v; Escribir(textoMusica, v); });
        Preparar(sonido, AjustesJuego.Sonido, v => { AjustesJuego.Sonido = v; Escribir(textoSonido, v); Fundido.Roce(1f); });
        Escribir(textoMusica, AjustesJuego.Musica);
        Escribir(textoSonido, AjustesJuego.Sonido);

        // Botón de pantalla completa: copia del botón ATRÁS, un poco más arriba
        Button atras = null;
        foreach (Button b in FindObjectsByType<Button>(FindObjectsSortMode.None)) { atras = b; break; }
        if (atras != null)
        {
            GameObject go = Instantiate(atras.gameObject, atras.transform.parent);
            go.name = "BotonPantallaCompleta";
            RectTransform rt = go.GetComponent<RectTransform>();
            RectTransform rtAtras = atras.GetComponent<RectTransform>();
            rt.anchoredPosition = new Vector2(rtAtras.anchoredPosition.x, Mathf.Lerp(rtAtras.anchoredPosition.y, 0f, 0.55f));
            rt.sizeDelta = new Vector2(Mathf.Max(rtAtras.sizeDelta.x, 420f), Mathf.Max(rtAtras.sizeDelta.y, 50f));
            Button bp = go.GetComponent<Button>();
            bp.onClick = new Button.ButtonClickedEvent();
            bp.onClick.AddListener(() => { AjustesJuego.PantallaCompleta = !AjustesJuego.PantallaCompleta; EscribirPantalla(); });
            textoPantalla = go.GetComponentInChildren<TMP_Text>(true);
            EscribirPantalla();
        }

        foreach (Button b in FindObjectsByType<Button>(FindObjectsSortMode.None))
            if (b.GetComponent<BotonVivo>() == null) b.gameObject.AddComponent<BotonVivo>();
    }

    private static T Buscar<T>(string nombre) where T : Component
    {
        foreach (T c in FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (c.gameObject.name == nombre) return c;
        return null;
    }

    private static void Preparar(Slider s, float valor, UnityEngine.Events.UnityAction<float> alCambiar)
    {
        if (s == null) return;
        s.minValue = 0f; s.maxValue = 1f; s.wholeNumbers = false;
        s.SetValueWithoutNotify(valor);
        s.onValueChanged.AddListener(alCambiar);
    }

    private static void Escribir(TMP_Text t, float v)
    {
        if (t != null) t.text = Mathf.RoundToInt(v * 100f).ToString();
    }

    private void EscribirPantalla()
    {
        if (textoPantalla != null) textoPantalla.text = "PANTALLA COMPLETA: " + (AjustesJuego.PantallaCompleta ? "SÍ" : "NO");
    }
}

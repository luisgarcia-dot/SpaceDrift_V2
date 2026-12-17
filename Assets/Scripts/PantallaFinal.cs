using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Pantalla de resultados al acabar el juego: tiempo, vidas, precisión, puntos y un rango (S, A, B, C).
// El botón "Volver a jugar" reinicia la partida desde la oleada 1 sin recargar la escena,
// y "Menú principal" (se crea solo, copiando el otro botón) vuelve a la pantalla de inicio.
public class PantallaFinal : MonoBehaviour
{
    [SerializeField] private CanvasGroup grupo;
    [SerializeField] private RectTransform panel;
    [SerializeField] private TMP_Text titulo;
    [SerializeField] private TMP_Text datos;
    [SerializeField] private TMP_Text rango;
    [SerializeField] private Button botonRepetir;
    [SerializeField] private GestorPartida partida;

    private void Awake()
    {
        Ocultar();
        if (botonRepetir != null)
        {
            botonRepetir.onClick.AddListener(Repetir);
            CrearBotonMenu();
        }
    }

    // Copia del botón "Volver a jugar" al lado, con el texto MENÚ PRINCIPAL
    private void CrearBotonMenu()
    {
        RectTransform rtRepetir = botonRepetir.GetComponent<RectTransform>();
        GameObject go = Instantiate(botonRepetir.gameObject, botonRepetir.transform.parent);
        go.name = "BotonMenuPrincipal";
        Button b = go.GetComponent<Button>();
        b.onClick = new Button.ButtonClickedEvent();
        b.onClick.AddListener(MenuPrincipal);
        TMP_Text t = go.GetComponentInChildren<TMP_Text>(true);
        if (t != null) t.text = "MENÚ PRINCIPAL";
        Image im = go.GetComponent<Image>();
        if (im != null) im.color = new Color(0.88f, 0.2f, 0.15f, im.color.a);

        // Los dos botones, uno al lado del otro
        float separacion = rtRepetir.rect.width * 0.5f + 20f;
        Vector2 pos = rtRepetir.anchoredPosition;
        rtRepetir.anchoredPosition = pos + Vector2.left * separacion;
        go.GetComponent<RectTransform>().anchoredPosition = pos + Vector2.right * separacion;
        if (botonRepetir.GetComponent<BotonVivo>() == null) botonRepetir.gameObject.AddComponent<BotonVivo>();
        if (go.GetComponent<BotonVivo>() == null) go.AddComponent<BotonVivo>();
    }

    private void MenuPrincipal()
    {
        if (grupo != null) grupo.interactable = false;
        Fundido.CargarEscena("PantallaInicio");
    }

    public void Ocultar()
    {
        StopAllCoroutines();
        if (grupo == null) return;
        grupo.alpha = 0f;
        grupo.interactable = false;
        grupo.blocksRaycasts = false;
    }

    public void Mostrar(VidaNave nave)
    {
        int vidas = nave != null ? nave.Vidas : 0;
        float tiempo = EstadisticasPartida.Tiempo;
        float precision = EstadisticasPartida.Precision * 100f;
        int minutos = Mathf.FloorToInt(tiempo / 60f), segundos = Mathf.FloorToInt(tiempo % 60f);

        if (titulo != null) titulo.text = "¡LA CENTELLA ESTÁ EN CASA!";
        if (datos != null)
            datos.text =
                "Tiempo<pos=58%>" + minutos + ":" + segundos.ToString("00") + "\n" +
                "Vidas<pos=58%>" + vidas + "\n" +
                "Precisión<pos=58%>" + Mathf.RoundToInt(precision) + " %\n" +
                "Puntos<pos=58%>" + EstadisticasPartida.Puntos;
        if (rango != null)
        {
            string r = vidas >= 5 && precision >= 55f ? "S" : vidas >= 3 ? "A" : vidas >= 2 ? "B" : "C";
            rango.text = r;
        }
        StartCoroutine(Aparecer());
    }

    private IEnumerator Aparecer()
    {
        if (grupo == null) yield break;
        for (float t = 0f; t < 0.6f; t += Time.unscaledDeltaTime)
        {
            float k = t / 0.6f;
            grupo.alpha = k;
            if (panel != null) panel.localScale = Vector3.one * (0.85f + 0.15f * (1f - (1f - k) * (1f - k)));
            yield return null;
        }
        grupo.alpha = 1f;
        if (panel != null) panel.localScale = Vector3.one;
        grupo.interactable = true;
        grupo.blocksRaycasts = true;
        Time.timeScale = 0f; // todo se queda quieto detrás de los resultados
    }

    private void Repetir()
    {
        Time.timeScale = 1f;
        Ocultar();
        if (partida != null) partida.VolverAEmpezar();
    }
}

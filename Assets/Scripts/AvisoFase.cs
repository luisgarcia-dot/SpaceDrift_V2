using System.Collections;
using TMPro;
using UnityEngine;

// Aviso grande en el centro de la pantalla al terminar una parte de la oleada.
// No para el juego: entra con un "pop", se queda un momento y se va.
public class AvisoFase : MonoBehaviour
{
    [SerializeField] private GestorOleada gestor;
    [SerializeField] private CanvasGroup grupo;
    [SerializeField] private RectTransform bloque;
    [SerializeField] private TMP_Text titulo;
    [SerializeField] private TMP_Text subtitulo;

    [Header("Textos al acabar el minuto 1")]
    [SerializeField] private string tituloMinuto1 = "¡MINUTO 1 SUPERADO!";
    [SerializeField] private string subtituloMinuto1 = "Respira... la Centella aún necesita tiempo";

    [Header("Ritmo")]
    [SerializeField] private float tiempoEntrada = 0.35f;
    [SerializeField] private float tiempoVisible = 2.4f;
    [SerializeField] private float tiempoSalida = 0.4f;

    private void Awake()
    {
        if (gestor == null) gestor = FindFirstObjectByType<GestorOleada>();
        if (grupo != null) grupo.alpha = 0f;
    }

    private void OnEnable()
    {
        if (gestor != null) gestor.AlTerminarMinuto1 += AlTerminarMinuto1;
    }

    private void OnDisable()
    {
        if (gestor != null) gestor.AlTerminarMinuto1 -= AlTerminarMinuto1;
    }

    private void AlTerminarMinuto1()
    {
        if (FindFirstObjectByType<JefeHermanos>() != null) return; // ahora la oleada 1 acaba con su jefe; el aviso sale después
        Mostrar(tituloMinuto1, subtituloMinuto1);
    }

    // Para probarlo sin esperar al final: clic derecho en el componente → "Probar aviso" (en Play)
    [ContextMenu("Probar aviso")]
    private void Probar()
    {
        Mostrar(tituloMinuto1, subtituloMinuto1);
    }

    public void Mostrar(string textoTitulo, string textoSubtitulo)
    {
        StopAllCoroutines();
        StartCoroutine(Animar(textoTitulo, textoSubtitulo));
    }

    private IEnumerator Animar(string textoTitulo, string textoSubtitulo)
    {
        if (titulo != null) titulo.text = textoTitulo;
        if (subtitulo != null) subtitulo.text = textoSubtitulo;
        Vector2 posBase = bloque != null ? bloque.anchoredPosition : Vector2.zero;

        // Entrada: aparece y "rebota"
        for (float t = 0f; t < tiempoEntrada; t += Time.unscaledDeltaTime)
        {
            float p = t / tiempoEntrada;
            if (grupo != null) grupo.alpha = p;
            if (bloque != null)
            {
                float rebote = 1f + Mathf.Sin(p * Mathf.PI) * 0.15f;
                bloque.localScale = Vector3.one * Mathf.Lerp(0.6f, 1f, p) * rebote;
            }
            yield return null;
        }
        if (grupo != null) grupo.alpha = 1f;
        if (bloque != null) bloque.localScale = Vector3.one;

        yield return new WaitForSecondsRealtime(tiempoVisible);

        // Salida: se desvanece subiendo un poco
        for (float t = 0f; t < tiempoSalida; t += Time.unscaledDeltaTime)
        {
            float p = t / tiempoSalida;
            if (grupo != null) grupo.alpha = 1f - p;
            if (bloque != null) bloque.anchoredPosition = posBase + Vector2.up * 40f * p;
            yield return null;
        }
        if (grupo != null) grupo.alpha = 0f;
        if (bloque != null) bloque.anchoredPosition = posBase;
    }
}

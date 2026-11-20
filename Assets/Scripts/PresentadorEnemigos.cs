using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

// Presenta cada enemigo la primera vez que aparece:
// cámara lenta + todo oscuro salvo un círculo alrededor del enemigo + tarjeta con nombre y consejo.
// Se cierra sola o con clic / espacio.
public class PresentadorEnemigos : MonoBehaviour
{
    private static PresentadorEnemigos instancia;
    private static readonly HashSet<string> presentados = new HashSet<string>();

    public static bool Activo { get; private set; }

    [Header("Referencias (las asigna el menú SpaceDrift)")]
    [SerializeField] private CanvasGroup grupo;
    [SerializeField] private RectTransform oscuridad;
    [SerializeField] private RectTransform tarjeta;
    [SerializeField] private TMP_Text textoTitulo;
    [SerializeField] private TMP_Text textoCuerpo;
    [Tooltip("Radio del agujero de la imagen de oscuridad respecto a su tamaño (lo fija la textura).")]
    [SerializeField] private float fraccionAgujero = 0.035f;

    [Header("Ritmo")]
    [SerializeField] private float escalaTiempo = 0.1f;
    [SerializeField] private float duracion = 3.2f;       // segundos reales
    [SerializeField] private float minimoAntesDeSaltar = 0.6f;
    [SerializeField] private float fundido = 0.2f;

    private struct Peticion
    {
        public Transform objetivo;
        public string titulo;
        public string texto;
        public float radio;
    }

    private readonly Queue<Peticion> cola = new Queue<Peticion>();
    private bool ocupado;
    private RectTransform canvasRect;
    private Camera cam;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reiniciar()
    {
        presentados.Clear();
        instancia = null;
        Activo = false;
    }

    private void Awake()
    {
        instancia = this;
        Canvas canvas = GetComponentInParent<Canvas>();
        canvasRect = canvas != null ? (RectTransform)canvas.transform : (RectTransform)transform;
        cam = Camera.main;

        if (grupo != null)
        {
            grupo.alpha = 0f;
            grupo.blocksRaycasts = false;
            grupo.interactable = false;
        }
    }

    private void OnDestroy()
    {
        if (instancia == this) instancia = null;
        if (ocupado)
        {
            Time.timeScale = 1f;
            Activo = false;
        }
    }

    public static bool YaPresentado(string id)
    {
        return string.IsNullOrEmpty(id) || presentados.Contains(id);
    }

    public static void Presentar(string id, Transform objetivo, string titulo, string texto, float radio = 140f)
    {
        if (instancia == null || YaPresentado(id)) return;
        presentados.Add(id);

        instancia.cola.Enqueue(new Peticion { objetivo = objetivo, titulo = titulo, texto = texto, radio = radio });
        if (!instancia.ocupado) instancia.StartCoroutine(instancia.Procesar());
    }

    private IEnumerator Procesar()
    {
        ocupado = true;
        Activo = true;
        while (cola.Count > 0)
        {
            yield return Mostrar(cola.Dequeue());
        }
        ocupado = false;
        Activo = false;
    }

    private IEnumerator Mostrar(Peticion p)
    {
        if (textoTitulo != null) textoTitulo.text = p.titulo;
        if (textoCuerpo != null) textoCuerpo.text = p.texto;
        if (oscuridad != null)
        {
            float tam = p.radio / Mathf.Max(0.001f, fraccionAgujero);
            oscuridad.sizeDelta = new Vector2(tam, tam);
        }

        Vector3 posicion = p.objetivo != null ? p.objetivo.position : Vector3.zero;

        // Entrada + espera
        float t = 0f;
        while (true)
        {
            t += Time.unscaledDeltaTime;
            if (p.objetivo != null) posicion = p.objetivo.position;
            Colocar(posicion, p.radio);

            float k = Mathf.Clamp01(t / fundido);
            if (grupo != null) grupo.alpha = k;
            Time.timeScale = Mathf.Lerp(1f, escalaTiempo, k);

            bool saltar = (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) ||
                          (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame);
            if ((t > minimoAntesDeSaltar && saltar) || t >= duracion) break;
            yield return null;
        }

        // Salida
        for (float f = 0f; f < fundido; f += Time.unscaledDeltaTime)
        {
            float k = 1f - f / fundido;
            if (grupo != null) grupo.alpha = k;
            Time.timeScale = Mathf.Lerp(1f, escalaTiempo, k);
            if (p.objetivo != null) posicion = p.objetivo.position;
            Colocar(posicion, p.radio);
            yield return null;
        }

        if (grupo != null) grupo.alpha = 0f;
        Time.timeScale = 1f;
    }

    private void Colocar(Vector3 mundo, float radio)
    {
        if (cam == null) cam = Camera.main;
        if (cam == null || canvasRect == null) return;

        Vector3 pantalla = cam.WorldToScreenPoint(mundo);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, pantalla, null, out Vector2 local);

        if (oscuridad != null) oscuridad.anchoredPosition = local;

        if (tarjeta != null)
        {
            Vector2 tamCanvas = canvasRect.rect.size;
            Vector2 tamTarjeta = tarjeta.rect.size;
            float lado = local.x > 0f ? -1f : 1f; // la tarjeta va hacia el centro de la pantalla
            Vector2 pos = local + new Vector2(lado * (radio + 30f + tamTarjeta.x * 0.5f), 0f);
            pos.x = Mathf.Clamp(pos.x, -tamCanvas.x * 0.5f + tamTarjeta.x * 0.5f + 20f, tamCanvas.x * 0.5f - tamTarjeta.x * 0.5f - 20f);
            pos.y = Mathf.Clamp(pos.y, -tamCanvas.y * 0.5f + tamTarjeta.y * 0.5f + 20f, tamCanvas.y * 0.5f - tamTarjeta.y * 0.5f - 20f);
            tarjeta.anchoredPosition = pos;
        }
    }
}

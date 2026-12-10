using TMPro;
using UnityEngine;
using UnityEngine.UI;

// HUD de la habilidad (abajo a la izquierda) y del contador de chatarra.
// También tiñe un poco la pantalla mientras la habilidad está activa.
public class HUDHabilidad : MonoBehaviour
{
    [Header("Habilidad")]
    [SerializeField] private CanvasGroup grupoHabilidad;
    [SerializeField] private Image icono;
    [SerializeField] private TMP_Text nombre;
    [SerializeField] private RectTransform relleno;
    [SerializeField] private Image imagenRelleno;
    [SerializeField] private TMP_Text estado;
    [SerializeField] private RectTransform tecla;
    [Tooltip("Iconos en orden: Inmunidad, Furia, Cámara lenta.")]
    [SerializeField] private Sprite[] iconos;

    [Header("Chatarra")]
    [SerializeField] private TMP_Text textoChatarra;
    [SerializeField] private RectTransform iconoChatarra;

    [Header("Pantalla")]
    [SerializeField] private Image tinte;

    private static readonly Color[] Colores =
    {
        new Color(0.23f, 0.72f, 0.88f), new Color(0.88f, 0.29f, 0.23f), new Color(0.42f, 0.35f, 0.82f)
    };

    private float pop;

    private void OnEnable()
    {
        Economia.AlCambiar += AlCambiarChatarra;
        AlCambiarChatarra(Economia.Chatarra);
        pop = 0f;
    }

    private void OnDisable() { Economia.AlCambiar -= AlCambiarChatarra; }

    private void AlCambiarChatarra(int total)
    {
        if (textoChatarra != null) textoChatarra.text = total.ToString();
        pop = 1f;
    }

    private void LateUpdate()
    {
        float dt = Time.unscaledDeltaTime;
        pop = Mathf.MoveTowards(pop, 0f, 4f * dt);
        if (iconoChatarra != null) iconoChatarra.localScale = Vector3.one * (1f + 0.35f * pop);

        HabilidadNave h = HabilidadNave.Instancia;
        bool tiene = h != null && h.Tipo != TipoHabilidad.Ninguna;
        if (grupoHabilidad != null) grupoHabilidad.alpha = Mathf.MoveTowards(grupoHabilidad.alpha, tiene ? 1f : 0f, 4f * dt);
        if (!tiene) { Tinte(Color.clear, dt); return; }

        int i = (int)h.Tipo - 1;
        Color c = Colores[Mathf.Clamp(i, 0, 2)];
        if (icono != null && iconos != null && i < iconos.Length) icono.sprite = iconos[i];
        if (nombre != null) nombre.text = HabilidadNave.NombreDe(h.Tipo) + (h.Nivel >= 2 ? " II" : "");

        float valor = h.Activa ? h.Restante / Mathf.Max(0.01f, h.Duracion) : h.Carga;
        if (relleno != null) relleno.localScale = new Vector3(Mathf.Clamp01(valor), 1f, 1f);

        float latido = h.Lista ? 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f) : 0f;
        if (imagenRelleno != null) imagenRelleno.color = h.Lista ? Color.Lerp(c, Color.white, latido * 0.5f) : (h.Activa ? Color.white : c * 0.8f);
        if (tecla != null) tecla.localScale = Vector3.one * (1f + 0.18f * latido);
        if (estado != null)
            estado.text = h.Activa ? "¡ACTIVA!" : h.Lista ? "¡LISTA! Pulsa E" : "Cargando... " + Mathf.FloorToInt(h.Carga * 100f) + " %";

        // Tinte de pantalla mientras está activa
        Color t = Color.clear;
        if (h.Activa)
        {
            if (h.Tipo == TipoHabilidad.CamaraLenta) t = new Color(0.3f, 0.45f, 1f, 0.14f);
            else if (h.Tipo == TipoHabilidad.Furia) t = new Color(1f, 0.25f, 0.15f, 0.07f);
            else t = new Color(0.35f, 0.85f, 1f, 0.06f);
        }
        Tinte(t, dt);
    }

    private void Tinte(Color objetivo, float dt)
    {
        if (tinte == null) return;
        tinte.color = Color.Lerp(tinte.color, objetivo, 1f - Mathf.Exp(-10f * dt));
    }
}

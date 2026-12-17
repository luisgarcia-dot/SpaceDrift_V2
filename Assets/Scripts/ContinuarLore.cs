using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Escena del lore (ProyectoGuardado): al pulsar ESPACIO, ENTER o hacer clic, empieza la partida.
public class ContinuarLore : MonoBehaviour
{
    [SerializeField] private string escenaPartida = "EscenaOleada1";
    [Tooltip("Segundos antes de poder saltar (para que no se pase sin querer).")]
    [SerializeField] private float esperaMinima = 1f;

    private TextMeshProUGUI aviso;
    private float inicio;
    private bool cargando;

    private void Start()
    {
        // Si está el lore animado, él se encarga de todo
        if (LoreAnimado.Activo) { enabled = false; return; }
        inicio = Time.unscaledTime;
        Canvas canvas = FindAnyObjectByType<Canvas>();
        if (canvas == null) return;
        TMP_FontAsset fuente = null;
        foreach (TMP_Text t in FindObjectsByType<TMP_Text>(FindObjectsSortMode.None)) if (t.font != null) { fuente = t.font; break; }

        GameObject go = new GameObject("AvisoContinuar", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(canvas.transform, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0f); rt.anchorMax = new Vector2(0.5f, 0f); rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, 40f);
        rt.sizeDelta = new Vector2(1200f, 60f);
        aviso = go.GetComponent<TextMeshProUGUI>();
        if (fuente != null) aviso.font = fuente;
        aviso.text = "Pulsa ESPACIO para empezar";
        aviso.fontSize = 36f;
        aviso.alignment = TextAlignmentOptions.Center;
        aviso.color = new Color(0.95f, 0.76f, 0.19f);
        aviso.raycastTarget = false;
    }

    private void Update()
    {
        if (aviso != null) aviso.alpha = Time.unscaledTime - inicio < esperaMinima ? 0f : 0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 4f);
        if (cargando || Time.unscaledTime - inicio < esperaMinima) return;

        Keyboard k = Keyboard.current;
        Mouse m = Mouse.current;
        bool seguir = (k != null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame))
                   || (m != null && m.leftButton.wasPressedThisFrame);
        if (!seguir) return;
        cargando = true;
        SceneManager.LoadScene(escenaPartida);
    }
}

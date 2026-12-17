using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Botones del menú de inicio y de ajustes.
// Los métodos NO pueden ser "static": los botones de Unity solo llaman a métodos normales de un componente.
// Orden de las escenas: PantallaInicio → ProyectoGuardado (lore) → EscenaOleada1 (la partida), con fundido a negro.
public class MenuControl : MonoBehaviour
{
    private GameObject panelInstrucciones;

    // Botón JUGAR: primero el lore, luego la partida
    public void Jugar()
    {
        if (MenuVivo.Instancia != null) MenuVivo.Instancia.AbrirSelector(); // primero 1 o 2 jugadores
        else Fundido.CargarEscena("ProyectoGuardado");
    }

    // Nombre antiguo (por si algún botón lo usaba)
    public void CarregarEscena() { Jugar(); }

    public void EscenaAjustes()
    {
        Fundido.CargarEscena("EscenaAjustes");
    }

    public void VolverInicio()
    {
        Fundido.CargarEscena("PantallaInicio");
    }

    public void SortirAplicacio()
    {
        Application.Quit(); //Només funciona en una build. No per debug.
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    // Botón INSTRUCCIONES: abre (o cierra) un panel con los controles
    public void Instrucciones()
    {
        if (MenuVivo.Instancia != null) { MenuVivo.Instancia.AbrirInstrucciones(); return; }
        if (panelInstrucciones != null) { Destroy(panelInstrucciones); return; }
        Canvas canvas = FindAnyObjectByType<Canvas>();
        if (canvas == null) return;
        TMP_FontAsset fuente = null;
        foreach (TMP_Text t in FindObjectsByType<TMP_Text>(FindObjectsSortMode.None)) if (t.font != null) { fuente = t.font; break; }

        panelInstrucciones = new GameObject("PanelInstrucciones", typeof(RectTransform), typeof(Image), typeof(Button));
        panelInstrucciones.transform.SetParent(canvas.transform, false);
        RectTransform rt = panelInstrucciones.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
        panelInstrucciones.GetComponent<Image>().color = new Color(0.04f, 0.02f, 0.07f, 0.94f);
        panelInstrucciones.GetComponent<Button>().onClick.AddListener(Instrucciones); // clic en cualquier sitio = cerrar

        GameObject go = new GameObject("Texto", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(panelInstrucciones.transform, false);
        RectTransform rtt = go.GetComponent<RectTransform>();
        rtt.anchorMin = new Vector2(0.1f, 0.08f); rtt.anchorMax = new Vector2(0.9f, 0.92f); rtt.offsetMin = rtt.offsetMax = Vector2.zero;
        TextMeshProUGUI texto = go.GetComponent<TextMeshProUGUI>();
        if (fuente != null) texto.font = fuente;
        texto.enableAutoSizing = true; texto.fontSizeMin = 14f; texto.fontSizeMax = 40f;
        texto.alignment = TextAlignmentOptions.Center;
        texto.raycastTarget = false;
        texto.text =
            "<size=130%><color=#F2C230>INSTRUCCIONES</color></size>\n\n" +
            "Aguanta las oleadas de anomalías y vuelve a casa.\nEntre oleadas, el mercader te vende vidas y habilidades con la chatarra que recojas.\n\n" +
            "<color=#59BFFF>1 JUGADOR</color>\nWASD mover · Ratón apuntar · Clic disparar (mantener = disparo potente) · E habilidad\n\n" +
            "<color=#59BFFF>2 JUGADORES</color>\nNave 1: WASD mover · ESPACIO disparar · E habilidad\n" +
            "<color=#FF9E40>Nave 2: Flechas mover · Ratón apuntar · Clic disparar · Clic derecho habilidad</color>\n" +
            "Las vidas son compartidas: si una nave cae, la otra tiene 6 segundos para tocarla.\n\n" +
            "<size=80%>Haz clic para cerrar</size>";
    }
}

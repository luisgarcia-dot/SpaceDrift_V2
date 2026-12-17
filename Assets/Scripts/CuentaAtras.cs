using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Entrada a una oleada: la cámara se acerca desde lejos, aparece el nombre de la oleada
// y una cuenta atrás 3 · 2 · 1 · ¡YA!
public static class CuentaAtras
{
    public static IEnumerator Oleada(string titulo, string subtitulo)
    {
        Camera cam = Camera.main;
        float fovFinal = cam != null ? cam.fieldOfView : 60f;
        float ortoFinal = cam != null ? cam.orthographicSize : 5f;

        GameObject go = new GameObject("CuentaAtras", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        Canvas canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 60;
        CanvasScaler cs = go.GetComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920, 1080);
        cs.matchWidthOrHeight = 0.5f;

        TextMeshProUGUI tTitulo = UIVivo.Texto(go.transform, titulo, 110f, UIVivo.Ambar, new Vector2(0f, 120f), new Vector2(1600f, 140f));
        TextMeshProUGUI tSub = UIVivo.Texto(go.transform, subtitulo, 40f, Color.white, new Vector2(0f, 30f), new Vector2(1600f, 60f));
        TextMeshProUGUI tNumero = UIVivo.Texto(go.transform, "", 200f, Color.white, new Vector2(0f, -150f), new Vector2(800f, 260f));
        tTitulo.alpha = tSub.alpha = 0f;

        // 1) La cámara se acerca y aparece el título
        float dur = 1.4f;
        for (float t = 0f; t < dur; t += Time.unscaledDeltaTime)
        {
            float k = t / dur, e = 1f - Mathf.Pow(1f - k, 3f);
            if (cam != null)
            {
                if (cam.orthographic) cam.orthographicSize = Mathf.Lerp(ortoFinal * 1.7f, ortoFinal, e);
                else cam.fieldOfView = Mathf.Lerp(Mathf.Min(150f, fovFinal * 1.7f), fovFinal, e);
            }
            tTitulo.alpha = Mathf.Clamp01(k * 2f);
            tSub.alpha = Mathf.Clamp01(k * 2f - 0.6f);
            tTitulo.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.3f, 1f, e);
            yield return null;
        }
        if (cam != null) { cam.fieldOfView = fovFinal; cam.orthographicSize = ortoFinal; }

        // 2) 3 · 2 · 1 · ¡YA!
        string[] pasos = { "3", "2", "1", "¡YA!" };
        for (int i = 0; i < pasos.Length; i++)
        {
            tNumero.text = pasos[i];
            tNumero.color = i == pasos.Length - 1 ? new Color(0.45f, 1f, 0.55f) : Color.white;
            Fundido.Clic(i == pasos.Length - 1 ? 1.5f : 1f);
            float durPaso = i == pasos.Length - 1 ? 0.7f : 0.6f;
            for (float t = 0f; t < durPaso; t += Time.unscaledDeltaTime)
            {
                float k = t / durPaso;
                tNumero.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.6f, 1f, UIVivo.SalidaRebote(Mathf.Clamp01(k * 2.5f)));
                tNumero.alpha = 1f - Mathf.Clamp01((k - 0.6f) / 0.4f);
                if (i == pasos.Length - 1) { tTitulo.alpha = tSub.alpha = 1f - k; }
                yield return null;
            }
        }
        Object.Destroy(go);
    }
}

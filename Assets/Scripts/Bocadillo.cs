using TMPro;
using UnityEngine;

// Bocadillo de diálogo que flota encima de un personaje del juego (los Hermanos Trasto).
// Se crea por código: Bocadillo.Decir(personaje, "NOMBRE", color, "texto", segundos)
public class Bocadillo : MonoBehaviour
{
    private static TMP_FontAsset fuente;

    private Transform sigue;
    private Vector3 desplazamiento;
    private float fin, nacimiento;
    private TextMeshPro texto;
    private SpriteRenderer fondo, borde;

    public static Bocadillo Decir(Transform personaje, string nombre, Color color, string frase, float segundos, float altura = 1.6f)
    {
        if (personaje == null) return null;
        // Un personaje solo dice una cosa a la vez
        foreach (Bocadillo b in FindObjectsByType<Bocadillo>(FindObjectsSortMode.None))
            if (b.sigue == personaje) Destroy(b.gameObject);

        if (fuente == null)
            foreach (TMP_Text t in FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (t.font != null && t.font.name.Contains("Lilita")) { fuente = t.font; break; }

        GameObject go = new GameObject("Bocadillo");
        Bocadillo bo = go.AddComponent<Bocadillo>();
        bo.sigue = personaje;
        bo.desplazamiento = new Vector3(0f, altura, -1.5f);
        bo.nacimiento = Time.time;
        bo.fin = Time.time + segundos;

        GameObject t2 = new GameObject("Texto");
        t2.transform.SetParent(go.transform, false);
        bo.texto = t2.AddComponent<TextMeshPro>();
        if (fuente != null) bo.texto.font = fuente;
        bo.texto.text = "<color=#" + ColorUtility.ToHtmlStringRGB(color) + ">" + nombre + ":</color> " + frase;
        bo.texto.fontSize = 4.2f;
        bo.texto.color = new Color(0.08f, 0.04f, 0.12f);
        bo.texto.alignment = TextAlignmentOptions.Center;
        bo.texto.textWrappingMode = TextWrappingModes.Normal;
        bo.texto.rectTransform.sizeDelta = new Vector2(7f, 2f);
        bo.texto.sortingOrder = 92;

        Vector2 tam = bo.texto.GetPreferredValues(bo.texto.text, 7f, 2f);
        tam = new Vector2(Mathf.Min(tam.x, 7f) + 0.5f, tam.y + 0.3f);
        bo.borde = Pieza(go.transform, "Borde", new Color(0.08f, 0.04f, 0.12f, 1f), tam + new Vector2(0.12f, 0.12f), 90);
        bo.fondo = Pieza(go.transform, "Fondo", new Color(1f, 0.98f, 0.94f, 1f), tam, 91);
        return bo;
    }

    private static SpriteRenderer Pieza(Transform padre, string n, Color c, Vector2 tam, int orden)
    {
        GameObject go = new GameObject(n);
        go.transform.SetParent(padre, false);
        go.transform.localScale = new Vector3(tam.x, tam.y, 1f);
        go.transform.localPosition = new Vector3(0f, 0f, 0.02f * (92 - orden));
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = SpritesRuntime.Rectangulo(); sr.color = c; sr.sortingOrder = orden;
        return sr;
    }

    private void LateUpdate()
    {
        if (sigue == null || Time.time > fin) { Destroy(gameObject); return; }
        transform.position = sigue.position + desplazamiento;
        // Aparece con un pequeño "pop"
        float k = Mathf.Clamp01((Time.time - nacimiento) / 0.18f);
        float s = k < 1f ? Mathf.Lerp(0.4f, 1.1f, k) : Mathf.MoveTowards(transform.localScale.x, 1f, Time.deltaTime * 2f);
        transform.localScale = new Vector3(s, s, 1f);
    }
}

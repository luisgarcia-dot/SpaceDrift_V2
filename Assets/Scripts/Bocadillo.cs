using TMPro;
using UnityEngine;

// Bocadillo de diálogo que flota encima de un personaje del juego (los Hermanos Trasto).
// Se crea por código: Bocadillo.Decir(personaje, "NOMBRE", color, "texto", segundos)
//  - Texto pequeño, con el nombre en su propia línea y ancho máximo: no se corta ni se sale del bocadillo.
//  - Se queda siempre DENTRO de la pantalla: si el personaje está muy arriba, el bocadillo sale debajo.
//  - Si dos hermanos hablan a la vez, los bocadillos no se pisan.
public class Bocadillo : MonoBehaviour
{
    private const float AnchoMax = 4.6f;   // ancho máximo del texto (unidades del juego)
    private const float Margen = 0.25f;    // borde del bocadillo alrededor del texto
    private const float TamTexto = 2.6f;

    private static TMP_FontAsset fuente;

    private Transform sigue;
    private float altura, fin, nacimiento;
    private Vector2 tam;
    private TextMeshPro texto;
    private SpriteRenderer fondo, borde, pico;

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
        bo.altura = altura;
        bo.nacimiento = Time.time;
        bo.fin = Time.time + segundos + frase.Length * 0.02f; // más tiempo si hay más que leer

        GameObject t2 = new GameObject("Texto");
        t2.transform.SetParent(go.transform, false);
        bo.texto = t2.AddComponent<TextMeshPro>();
        if (fuente != null) bo.texto.font = fuente;
        bo.texto.text = "<size=80%><color=#" + ColorUtility.ToHtmlStringRGB(color) + ">" + nombre + "</color></size>\n" + frase;
        bo.texto.fontSize = TamTexto;
        bo.texto.color = new Color(0.08f, 0.04f, 0.12f);
        bo.texto.alignment = TextAlignmentOptions.Center;
        bo.texto.textWrappingMode = TextWrappingModes.Normal;
        bo.texto.overflowMode = TextOverflowModes.Overflow;
        bo.texto.lineSpacing = -8f;
        bo.texto.sortingOrder = 92;

        // Tamaño justo del texto (ancho máximo fijo, el alto que haga falta)
        Vector2 pref = bo.texto.GetPreferredValues(bo.texto.text, AnchoMax, 0f);
        Vector2 caja = new Vector2(Mathf.Min(pref.x, AnchoMax), pref.y);
        bo.texto.rectTransform.sizeDelta = caja + new Vector2(0.05f, 0.05f);
        bo.tam = caja + new Vector2(Margen * 2f, Margen * 2f);

        bo.borde = Pieza(go.transform, "Borde", new Color(0.08f, 0.04f, 0.12f, 1f), bo.tam + new Vector2(0.12f, 0.12f), 90);
        bo.fondo = Pieza(go.transform, "Fondo", new Color(1f, 0.98f, 0.94f, 1f), bo.tam, 91);
        bo.pico = Pieza(go.transform, "Pico", new Color(1f, 0.98f, 0.94f, 1f), new Vector2(0.32f, 0.32f), 91);
        bo.pico.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        bo.Colocar(true);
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
        Colocar(false);
        // Aparece con un pequeño "pop"
        float k = Mathf.Clamp01((Time.time - nacimiento) / 0.18f);
        float s = k < 1f ? Mathf.Lerp(0.4f, 1.08f, k) : Mathf.MoveTowards(transform.localScale.x, 1f, Time.deltaTime * 2f);
        transform.localScale = new Vector3(s, s, 1f);
    }

    // Encima del personaje (o debajo si no cabe), siempre dentro de la pantalla y sin pisar otros bocadillos
    private void Colocar(bool alNacer)
    {
        Vector3 p = sigue.position;
        float z = p.z - 1.5f;
        Oleada3Util.Limites(p.z, out float xMin, out float xMax, out float yMin, out float yMax);
        float mitadAlto = tam.y * 0.5f, mitadAncho = tam.x * 0.5f;

        bool debajo = p.y + altura + tam.y > yMax - 0.3f;
        float y = debajo ? p.y - altura - mitadAlto : p.y + altura + mitadAlto;

        // No pisar los bocadillos de los otros hermanos
        foreach (Bocadillo o in FindObjectsByType<Bocadillo>(FindObjectsSortMode.None))
        {
            if (o == this || o.sigue == null) continue;
            Vector3 op = o.transform.position;
            if (Mathf.Abs(op.x - p.x) < (mitadAncho + o.tam.x * 0.5f) && Mathf.Abs(op.y - y) < (mitadAlto + o.tam.y * 0.5f))
                y = debajo ? op.y - o.tam.y * 0.5f - mitadAlto - 0.1f : op.y + o.tam.y * 0.5f + mitadAlto + 0.1f;
        }

        float x = Mathf.Clamp(p.x, xMin + mitadAncho + 0.2f, xMax - mitadAncho - 0.2f);
        y = Mathf.Clamp(y, yMin + mitadAlto + 0.2f, yMax - mitadAlto - 0.2f);
        transform.position = new Vector3(x, y, z);

        // El pico apunta al personaje
        if (pico != null)
        {
            float px = Mathf.Clamp(p.x - x, -mitadAncho + 0.3f, mitadAncho - 0.3f);
            pico.transform.localPosition = new Vector3(px, debajo ? mitadAlto : -mitadAlto, 0.02f);
        }
    }
}

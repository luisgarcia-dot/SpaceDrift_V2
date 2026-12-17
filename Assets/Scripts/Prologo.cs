using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Prólogo de la intro: el texto del lore sobre negro, minimalista y misterioso.
//  - Polvo de estrellas que deriva muy despacio y una nebulosa morada que "respira" al fondo.
//  - Cada línea aparece sola: sube un poco, se va juntando (las letras empiezan separadas) y se enciende.
//  - Las estrofas se van flotando hacia arriba antes de la siguiente.
//  - *Centella* en azul; ~anomalías~ en morado, con un parpadeo de interferencia.
// El texto está en Assets/Resources/LoreTexto.txt (SpaceDrift → Modificar texto lore).
public static class Prologo
{
    private static readonly string[] PorDefecto =
    {
        "Durante la misión B.L.V.,\nla nave *Centella* queda a la deriva\ncuando sus reservas de combustible\nse agotan antes de poder regresar a la Tierra.",
        "Mientras la tripulación espera un rescate\nen la inmensidad del espacio,\nextrañas ~anomalías~ comienzan a rodear la nave.",
        "Ahora deberán resistir,\nsuperar lo desconocido\ny sobrevivir el tiempo suficiente\npara volver a casa.",
    };

    public static List<string[]> Estrofas()
    {
        List<string[]> estrofas = new List<string[]>();
        TextAsset archivo = Resources.Load<TextAsset>("LoreTexto");
        if (archivo != null)
        {
            List<string> actual = new List<string>();
            foreach (string bruta in (archivo.text + "\n\n").Split('\n'))
            {
                string linea = bruta.TrimEnd('\r');
                if (linea.TrimStart().StartsWith("#")) continue;
                if (linea.Trim().Length == 0)
                {
                    if (actual.Count > 0) { estrofas.Add(actual.ToArray()); actual.Clear(); }
                    continue;
                }
                actual.Add(linea.Trim());
            }
        }
        if (estrofas.Count == 0) foreach (string e in PorDefecto) estrofas.Add(e.Split('\n'));
        return estrofas;
    }

    // Colores: *palabra* azul, ~palabra~ morado
    private static string Formato(string linea)
    {
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        bool azul = false, morado = false;
        foreach (char c in linea)
        {
            if (c == '*') { sb.Append(azul ? "</color>" : "<color=#7FD0FF>"); azul = !azul; continue; }
            if (c == '~') { sb.Append(morado ? "</color>" : "<color=#C890FF>"); morado = !morado; continue; }
            sb.Append(c);
        }
        if (azul || morado) sb.Append("</color>");
        return sb.ToString();
    }

    private static bool Pulsa()
    {
        Keyboard k = Keyboard.current; Mouse m = Mouse.current;
        return (k != null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame)) || (m != null && m.leftButton.wasPressedThisFrame);
    }

    // 'saltar' se comprueba siempre: si devuelve true, el prólogo se acaba
    public static IEnumerator Reproducir(RectTransform padre, Vector2 mitad, System.Func<bool> saltar, AudioClip zumbido)
    {
        RectTransform capa = UIVivo.Rect("Prologo", padre);
        UIVivo.Llenar(capa);
        capa.SetAsLastSibling();
        CanvasGroup grupo = capa.gameObject.AddComponent<CanvasGroup>();
        Image negro = capa.gameObject.AddComponent<Image>();
        negro.color = Color.black;

        // Nebulosa morada muy tenue y polvo de estrellas
        Image nebulosa = UIVivo.Imagen("Nebulosa", capa, SpritesRuntime.CirculoSuave(), new Color(0.45f, 0.2f, 0.75f, 0f), new Vector2(mitad.x * 0.35f, -mitad.y * 0.25f), new Vector2(mitad.x * 2.2f, mitad.y * 2.2f));
        Image nebulosa2 = UIVivo.Imagen("Nebulosa2", capa, SpritesRuntime.CirculoSuave(), new Color(0.15f, 0.3f, 0.7f, 0f), new Vector2(-mitad.x * 0.5f, mitad.y * 0.3f), new Vector2(mitad.x * 1.6f, mitad.y * 1.6f));
        List<RectTransform> polvo = new List<RectTransform>();
        List<Image> polvoImg = new List<Image>();
        for (int i = 0; i < 70; i++)
        {
            Image e = UIVivo.Imagen("Polvo", capa, SpritesRuntime.CirculoSuave(), new Color(1f, 1f, 1f, 0f),
                new Vector2(Random.Range(-mitad.x, mitad.x), Random.Range(-mitad.y, mitad.y)), Vector2.one * Random.Range(3f, 8f));
            polvo.Add(e.rectTransform); polvoImg.Add(e);
        }
        // Línea fina que late debajo del texto (como un horizonte)
        Image linea = UIVivo.Imagen("Linea", capa, SpritesRuntime.Rectangulo(), new Color(0.6f, 0.7f, 1f, 0f), new Vector2(0f, -mitad.y * 0.62f), new Vector2(0f, 2f));

        RectTransform bloque = UIVivo.Rect("Texto", capa);
        bloque.sizeDelta = new Vector2(1600f, 700f);

        float inicio = Time.unscaledTime;
        bool fin = false;
        float ambiente = 0f;

        // Animación del fondo mientras dura el prólogo
        System.Action fondo = () =>
        {
            float t = Time.unscaledTime - inicio;
            ambiente = Mathf.MoveTowards(ambiente, 1f, Time.unscaledDeltaTime * 0.5f);
            nebulosa.color = new Color(0.45f, 0.2f, 0.75f, (0.10f + 0.05f * Mathf.Sin(t * 0.6f)) * ambiente);
            nebulosa.rectTransform.localScale = Vector3.one * (1f + 0.06f * Mathf.Sin(t * 0.35f));
            nebulosa2.color = new Color(0.15f, 0.3f, 0.7f, (0.07f + 0.03f * Mathf.Sin(t * 0.45f + 1f)) * ambiente);
            for (int i = 0; i < polvo.Count; i++)
            {
                Vector2 p = polvo[i].anchoredPosition;
                p += new Vector2(-6f - (i % 5) * 2f, 2f) * Time.unscaledDeltaTime;
                if (p.x < -mitad.x - 10f) p.x = mitad.x + 10f;
                if (p.y > mitad.y + 10f) p.y = -mitad.y - 10f;
                polvo[i].anchoredPosition = p;
                float a = (0.15f + 0.45f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(t * (0.8f + (i % 6) * 0.3f) + i), 3f)) * ambiente;
                polvoImg[i].color = new Color(1f, 1f, 1f, a);
            }
            float ancho = Mathf.Lerp(0f, 520f, ambiente);
            linea.rectTransform.sizeDelta = new Vector2(ancho * (0.85f + 0.15f * Mathf.Sin(t * 1.5f)), 2f);
            linea.color = new Color(0.6f, 0.7f, 1f, 0.35f * ambiente);
        };

        if (zumbido != null) Fundido.Sonar(zumbido, 1f, 0.35f);

        foreach (string[] estrofa in Estrofas())
        {
            if (fin || saltar()) { fin = true; break; }
            List<TextMeshProUGUI> lineas = new List<TextMeshProUGUI>();
            float alto = 62f;
            float y0 = (estrofa.Length - 1) * alto * 0.5f;
            for (int i = 0; i < estrofa.Length; i++)
            {
                TextMeshProUGUI t = UIVivo.Texto(bloque, Formato(estrofa[i]), 44f, new Color(0.92f, 0.94f, 1f), new Vector2(0f, y0 - i * alto), new Vector2(1600f, 60f));
                t.outlineWidth = 0f;
                t.alpha = 0f;
                lineas.Add(t);
            }

            // Cada línea: aparece subiendo, con las letras juntándose
            bool rapido = false;
            for (int i = 0; i < lineas.Count && !fin; i++)
            {
                TextMeshProUGUI t = lineas[i];
                Vector2 destino = t.rectTransform.anchoredPosition;
                float dur = rapido ? 0.25f : 1.3f;
                for (float k = 0f; k < 1f; k += Time.unscaledDeltaTime / dur)
                {
                    fondo();
                    if (saltar()) { fin = true; break; }
                    if (Pulsa()) rapido = true;
                    float e = 1f - Mathf.Pow(1f - Mathf.Clamp01(k), 3f);
                    t.alpha = e;
                    t.characterSpacing = Mathf.Lerp(18f, 0f, e);
                    t.rectTransform.anchoredPosition = destino + Vector2.down * 14f * (1f - e);
                    yield return null;
                }
                t.alpha = 1f; t.characterSpacing = 0f; t.rectTransform.anchoredPosition = destino;
                // pausa breve entre líneas (más corta si se ha pulsado)
                for (float w = 0f; w < (rapido ? 0.05f : 0.35f) && !fin; w += Time.unscaledDeltaTime) { fondo(); Parpadeo(lineas); yield return null; }
            }

            // Se queda un momento (con interferencias en las palabras moradas)
            float espera = rapido ? 0.6f : 2.2f + estrofa.Length * 0.25f;
            for (float w = 0f; w < espera && !fin; w += Time.unscaledDeltaTime)
            {
                fondo(); Parpadeo(lineas);
                if (saltar()) fin = true;
                if (Pulsa()) w = espera;
                yield return null;
            }

            // Se va flotando hacia arriba
            for (float k = 0f; k < 1f && !fin; k += Time.unscaledDeltaTime / 0.9f)
            {
                fondo();
                foreach (TextMeshProUGUI t in lineas) { t.alpha = 1f - k; t.rectTransform.anchoredPosition += Vector2.up * 18f * Time.unscaledDeltaTime; }
                yield return null;
            }
            foreach (TextMeshProUGUI t in lineas) Object.Destroy(t.gameObject);
            for (float w = 0f; w < 0.4f && !fin; w += Time.unscaledDeltaTime) { fondo(); yield return null; }
        }

        // Fundido hacia la cinemática
        for (float k = 0f; k < 1f; k += Time.unscaledDeltaTime / 1.2f)
        {
            fondo();
            grupo.alpha = 1f - k;
            yield return null;
        }
        Object.Destroy(capa.gameObject);
    }

    // Las palabras moradas tienen un parpadeo de "interferencia" de vez en cuando
    private static void Parpadeo(List<TextMeshProUGUI> lineas)
    {
        float t = Time.unscaledTime;
        bool fallo = Mathf.Sin(t * 13f) > 0.93f || Mathf.Sin(t * 7.3f + 1f) > 0.97f;
        foreach (TextMeshProUGUI l in lineas)
        {
            if (!l.text.Contains("#C890FF")) continue;
            l.characterSpacing = fallo ? Random.Range(-3f, 4f) : 0f;
            l.alpha = fallo ? 0.7f : 1f;
        }
    }
}

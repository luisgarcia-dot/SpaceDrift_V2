using UnityEngine;

// Sprites circulares generados por código (para zonas tóxicas, gotas de ácido, brillos...).
// Usan el material de sprites por defecto, que siempre está incluido en el juego compilado.
public static class SpritesRuntime
{
    private static Sprite suave, solido;

    public static Sprite CirculoSuave()
    {
        if (suave == null) suave = Crear(64, d => { float a = Mathf.Clamp01(1f - d); return a * a; });
        return suave;
    }

    public static Sprite CirculoSolido()
    {
        if (solido == null) solido = Crear(64, d => Mathf.Clamp01((1f - d) * 24f));
        return solido;
    }

    private static Sprite rect;

    // Rectángulo blanco de 1x1 unidades (para láseres, avisos...)
    public static Sprite Rectangulo()
    {
        if (rect == null)
        {
            Texture2D t = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            Color[] px = new Color[16];
            for (int i = 0; i < 16; i++) px[i] = Color.white;
            t.SetPixels(px); t.Apply();
            t.filterMode = FilterMode.Point;
            rect = Sprite.Create(t, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4);
        }
        return rect;
    }

    public static SpriteRenderer Hijo(Transform padre, string nombre, Sprite sprite, Color color, float tamanyo, int orden, float z = 0f)
    {
        GameObject go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        go.transform.localPosition = new Vector3(0f, 0f, z);
        go.transform.localScale = new Vector3(tamanyo, tamanyo, 1f);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = orden;
        return sr;
    }

    private static Sprite Crear(int n, System.Func<float, float> alfa)
    {
        Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        Vector2 c = new Vector2(n * 0.5f, n * 0.5f);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), c) / (n * 0.5f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alfa(d)));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n); // 1 unidad de diámetro
    }
}

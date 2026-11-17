using UnityEngine;

// Cambia el aspecto de las balas de la nave según el escenario.
// En el planeta tóxico: verde fosforito con un halo brillante alrededor.
// Cada proyectil nuevo se aplica el estilo activo al nacer (Proyectil.Start).
public static class EstiloDisparo
{
    private static bool activo;
    private static Color colorBala;
    private static Color colorHalo;
    private static float tamanyoHalo;
    private static Sprite spriteHalo;
    private static MaterialPropertyBlock bloque;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reiniciar() { activo = false; }

    public static void PonerToxico()
    {
        activo = true;
        colorBala = new Color(0.82f, 1f, 0.35f, 1f);  // verde fosforito muy claro
        colorHalo = new Color(0.6f, 1f, 0.1f, 0.85f);  // halo exterior intenso
        tamanyoHalo = 3.8f;
    }

    public static void Quitar() { activo = false; }

    public static void Aplicar(GameObject proyectil)
    {
        if (!activo || proyectil == null) return;

        // Color de la bala (sirve tanto para materiales Lit como Unlit)
        if (bloque == null) bloque = new MaterialPropertyBlock();
        foreach (MeshRenderer r in proyectil.GetComponentsInChildren<MeshRenderer>())
        {
            r.GetPropertyBlock(bloque);
            bloque.SetColor("_BaseColor", colorBala);
            bloque.SetColor("_Color", colorBala);
            r.SetPropertyBlock(bloque);
        }

        // Halo brillante: un sprite circular difuminado detrás de la bala
        GameObject halo = new GameObject("Halo");
        halo.transform.SetParent(proyectil.transform, false);
        halo.transform.localPosition = new Vector3(0f, 0f, 0.05f);
        halo.transform.localScale = new Vector3(tamanyoHalo, tamanyoHalo, 1f);
        SpriteRenderer sr = halo.AddComponent<SpriteRenderer>();
        sr.sprite = ObtenerSpriteHalo();
        sr.color = colorHalo;
        sr.sortingOrder = 5;

        // Núcleo casi blanco: hace que la bala parezca emitir luz
        GameObject nucleo = new GameObject("Nucleo");
        nucleo.transform.SetParent(proyectil.transform, false);
        nucleo.transform.localPosition = new Vector3(0f, 0f, -0.02f);
        nucleo.transform.localScale = new Vector3(1.5f, 1.5f, 1f);
        SpriteRenderer srNucleo = nucleo.AddComponent<SpriteRenderer>();
        srNucleo.sprite = ObtenerSpriteHalo();
        srNucleo.color = new Color(0.95f, 1f, 0.75f, 0.95f);
        srNucleo.sortingOrder = 6;
    }

    // Círculo con borde muy suave, generado una sola vez
    private static Sprite ObtenerSpriteHalo()
    {
        if (spriteHalo != null) return spriteHalo;

        const int n = 64;
        Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        Vector2 centro = new Vector2(n * 0.5f, n * 0.5f);
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), centro) / (n * 0.5f);
                float a = Mathf.Clamp01(1f - d);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
        }
        tex.Apply();
        spriteHalo = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
        return spriteHalo;
    }
}

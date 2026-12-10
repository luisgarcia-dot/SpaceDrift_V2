using UnityEngine;

// Utilidades compartidas por los enemigos y el jefe de la oleada 3.
public static class Oleada3Util
{
    // Las balas de la nodriza son naranjas: se leen bien sobre el fondo azul oscuro
    public static readonly Color Naranja = new Color(1f, 0.55f, 0.15f, 1f);
    public static readonly Color Rojo = new Color(1f, 0.22f, 0.25f, 1f);

    // Cambia el color de un objeto sin crear materiales nuevos (MaterialPropertyBlock)
    public static void Tintar(GameObject go, Color c)
    {
        if (go == null) return;
        MaterialPropertyBlock mpb = new MaterialPropertyBlock();
        foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
        {
            if (r is SpriteRenderer sr) { sr.color = c; continue; }
            r.GetPropertyBlock(mpb);
            mpb.SetColor("_BaseColor", c);
            mpb.SetColor("_Color", c);
            r.SetPropertyBlock(mpb);
        }
    }

    // Profundidad del plano de juego (donde está la nave). Todo lo que tenga que chocar con ella
    // (o con sus balas) tiene que estar a esta Z: las piezas del jefe están algo por delante para verse en 3D.
    private static VidaNave naveCache;
    public static float ZJuego
    {
        get
        {
            if (naveCache == null) naveCache = Nave();
            return naveCache != null ? naveCache.transform.position.z : 0f;
        }
    }

    public static Vector3 EnPlano(Vector3 p) { p.z = ZJuego; return p; }

    public static BalaEnemiga Bala(BalaEnemiga prefab, Vector3 pos, Vector2 dir, float velocidad)
    {
        if (prefab == null) return null;
        pos.z = ZJuego;
        BalaEnemiga b = Object.Instantiate(prefab, pos, Quaternion.identity);
        b.Colorear(Naranja);
        b.Iniciar(dir, velocidad);
        return b;
    }

    // La nave principal aunque esté desactivada (muerta)
    public static VidaNave Nave()
    {
        return VidaNave.Buscar();
    }

    // La nave más cercana a un punto (en 2 jugadores hay dos)
    public static VidaNave NaveCercana(Vector3 desde)
    {
        return VidaNave.MasCercana(desde);
    }

    public static Vector2 HaciaNave(Vector3 desde, Vector2 siNoHay)
    {
        VidaNave n = NaveCercana(desde);
        if (n == null || !n.isActiveAndEnabled) return siNoHay;
        Vector2 d = n.transform.position - desde;
        return d.sqrMagnitude > 0.001f ? d.normalized : siNoHay;
    }

    public static void Limites(float z, out float xMin, out float xMax, out float yMin, out float yMax)
    {
        xMin = -10f; xMax = 10f; yMin = -5f; yMax = 7f;
        Camera cam = Camera.main;
        if (cam == null) return;
        Plane p = new Plane(Vector3.forward, new Vector3(0f, 0f, z));
        Ray a = cam.ViewportPointToRay(new Vector3(0f, 0f, 0f));
        Ray b = cam.ViewportPointToRay(new Vector3(1f, 1f, 0f));
        if (p.Raycast(a, out float da)) { Vector3 v = a.GetPoint(da); xMin = v.x; yMin = v.y; }
        if (p.Raycast(b, out float db)) { Vector3 v = b.GetPoint(db); xMax = v.x; yMax = v.y; }
    }

    // Sprite suelto (no hijo de nadie), empieza desactivado
    public static SpriteRenderer Suelto(string nombre, Sprite sprite, Color color, int orden)
    {
        GameObject go = new GameObject(nombre);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite; sr.color = color; sr.sortingOrder = orden;
        go.SetActive(false);
        return sr;
    }

    public static void Onda(GameObject prefab, Vector3 pos, float radio)
    {
        if (prefab == null) return;
        GameObject o = Object.Instantiate(prefab, pos, Quaternion.identity);
        OndaExplosion e = o.GetComponent<OndaExplosion>();
        if (e != null) e.Configurar(radio);
    }

    public static void Alfa(SpriteRenderer sr, float a)
    {
        if (sr == null) return;
        Color c = sr.color; c.a = a; sr.color = c;
    }
}

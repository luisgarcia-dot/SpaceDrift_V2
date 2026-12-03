using UnityEngine;

// Destello blanco de un instante al recibir un golpe (se añade solo, desde Proyectil).
// Es la señal más clara de "le estoy dando": la usan casi todos los juegos de acción.
public class DestelloGolpe : MonoBehaviour
{
    private const float Duracion = 0.06f;

    private Renderer[] renderers;
    private MaterialPropertyBlock[] guardados;
    private Color[] coloresSprite;
    private float hasta;
    private bool activo;
    private static MaterialPropertyBlock blanco;

    public static void Aplicar(Component objetivo)
    {
        if (objetivo == null) return;
        DestelloGolpe d = objetivo.GetComponent<DestelloGolpe>();
        if (d == null) d = objetivo.gameObject.AddComponent<DestelloGolpe>();
        d.Golpe();
        AnimacionViva anim = objetivo.GetComponentInParent<AnimacionViva>();
        if (anim != null) anim.Golpe(); // y rebota como una goma
    }

    private void Golpe()
    {
        hasta = Time.unscaledTime + Duracion;
        if (activo) return;

        if (blanco == null)
        {
            blanco = new MaterialPropertyBlock();
            blanco.SetColor("_BaseColor", Color.white);
            blanco.SetColor("_Color", Color.white);
        }

        renderers = GetComponentsInChildren<Renderer>();
        guardados = new MaterialPropertyBlock[renderers.Length];
        coloresSprite = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r is SpriteRenderer sr)
            {
                coloresSprite[i] = sr.color;
                sr.color = new Color(1f, 1f, 1f, sr.color.a);
            }
            else
            {
                guardados[i] = new MaterialPropertyBlock();
                r.GetPropertyBlock(guardados[i]);
                r.SetPropertyBlock(blanco);
            }
        }
        activo = true;
    }

    private void LateUpdate()
    {
        if (!activo || Time.unscaledTime < hasta) return;
        Restaurar();
    }

    private void Restaurar()
    {
        activo = false;
        if (renderers == null) return;
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r == null) continue;
            if (r is SpriteRenderer sr) sr.color = new Color(coloresSprite[i].r, coloresSprite[i].g, coloresSprite[i].b, sr.color.a);
            else if (guardados[i] != null) r.SetPropertyBlock(guardados[i]);
        }
    }

    private void OnDisable()
    {
        if (activo) Restaurar();
    }
}

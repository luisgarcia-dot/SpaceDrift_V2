using UnityEngine;

// Célula de energía que lanza la Centella en la fase final del jefe.
// Al cogerla, tu PRÓXIMO disparo cargado es un súper disparo (el único que acaba con el núcleo).
// Las balas la atraviesan. Se crea por código: CelulaEnergia.Crear(...)
public class CelulaEnergia : MonoBehaviour
{
    public static int Activas { get; private set; }

    private float velocidad = 1.3f, yMin;
    private Vector3 centro;
    private SpriteRenderer halo, nucleo;

    public static CelulaEnergia Crear(Vector3 pos)
    {
        Oleada3Util.Limites(pos.z, out _, out _, out float y0, out _);
        GameObject go = new GameObject("CelulaEnergia");
        go.transform.position = pos;
        Rigidbody rb = go.AddComponent<Rigidbody>();
        rb.isKinematic = true; rb.useGravity = false;
        SphereCollider c = go.AddComponent<SphereCollider>();
        c.isTrigger = true; c.radius = 0.7f;
        go.AddComponent<IgnorarBalas>();
        CelulaEnergia ce = go.AddComponent<CelulaEnergia>();
        ce.yMin = y0;
        ce.centro = pos;
        ce.halo = SpritesRuntime.Hijo(go.transform, "Halo", SpritesRuntime.CirculoSuave(), new Color(0.4f, 0.9f, 1f, 0.6f), 3f, 40, 0.01f);
        ce.nucleo = SpritesRuntime.Hijo(go.transform, "Nucleo", SpritesRuntime.CirculoSolido(), new Color(0.9f, 1f, 1f, 1f), 0.7f, 41, 0f);
        return ce;
    }

    private void OnEnable() { Activas++; }
    private void OnDisable() { Activas--; }

    private void Update()
    {
        centro += Vector3.down * velocidad * Time.deltaTime;
        transform.position = centro + Vector3.right * Mathf.Sin(Time.time * 1.6f) * 1.2f;
        float k = 0.5f + 0.5f * Mathf.Sin(Time.time * 8f);
        if (halo != null) halo.transform.localScale = Vector3.one * (2.6f + 0.8f * k);
        if (nucleo != null) nucleo.transform.localScale = Vector3.one * (0.6f + 0.15f * k);
        if (transform.position.y < yMin - 1.5f) Destroy(gameObject);
    }

    private void OnTriggerEnter(Collider other)
    {
        VidaNave nave = other.GetComponentInParent<VidaNave>();
        if (nave == null) return;
        DisparoNave.SuperCarga = true;
        EventosJuego.SumarPuntos(100);
        Destroy(gameObject);
    }
}

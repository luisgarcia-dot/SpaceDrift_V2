using System.Collections;
using UnityEngine;

// Rayo tractor de la nodriza: una columna de luz que tira de la nave hacia ARRIBA.
// Primero avisa (dos líneas parpadean en sus bordes); luego se enciende.
// Si te quedas dentro demasiado rato, te absorbe: pierdes una vida y te escupe.
// Se escapa moviéndose hacia los lados. Se crea por código: RayoTractor.Crear(...)
public class RayoTractor : MonoBehaviour
{
    private static readonly Color ColorRayo = new Color(1f, 0.78f, 0.35f, 1f);

    private float ancho, alto, aviso, duracion, velocidadX, seguirNave;
    private float fuerza = 17f, tiempoParaAbsorber = 1.6f;
    private float xMin, xMax;
    private SpriteRenderer columna, nucleo, bordeIzq, bordeDer;
    private SpriteRenderer[] chispas;
    private BoxCollider caja;
    private float dentro, ultimoContacto = -10f;
    private bool encendido;

    public static RayoTractor Crear(float x, float anchoRayo, float avisoSeg, float duracionSeg, float z, float velX = 0f, float seguir = 0f)
    {
        Oleada3Util.Limites(z, out float x0, out float x1, out float y0, out float y1);
        GameObject go = new GameObject("RayoTractor");
        go.transform.position = new Vector3(x, (y0 + y1) * 0.5f, z + 0.2f);
        Rigidbody rb = go.AddComponent<Rigidbody>();
        rb.isKinematic = true; rb.useGravity = false;
        go.AddComponent<IgnorarBalas>();
        RayoTractor r = go.AddComponent<RayoTractor>();
        r.ancho = anchoRayo; r.alto = (y1 - y0) + 4f; r.aviso = avisoSeg; r.duracion = duracionSeg;
        r.velocidadX = velX; r.seguirNave = seguir; r.xMin = x0; r.xMax = x1;
        r.Construir();
        return r;
    }

    private void Construir()
    {
        Sprite rect = SpritesRuntime.Rectangulo();
        columna = SpritesRuntime.Hijo(transform, "Columna", rect, Transparente(), 1f, 25, 0f);
        columna.transform.localScale = new Vector3(ancho, alto, 1f);
        nucleo = SpritesRuntime.Hijo(transform, "Nucleo", rect, Transparente(), 1f, 26, -0.01f);
        nucleo.transform.localScale = new Vector3(ancho * 0.35f, alto, 1f);
        bordeIzq = SpritesRuntime.Hijo(transform, "BordeIzq", rect, Transparente(), 1f, 27, -0.02f);
        bordeIzq.transform.localPosition = new Vector3(-ancho * 0.5f, 0f, -0.02f);
        bordeIzq.transform.localScale = new Vector3(0.08f, alto, 1f);
        bordeDer = SpritesRuntime.Hijo(transform, "BordeDer", rect, Transparente(), 1f, 27, -0.02f);
        bordeDer.transform.localPosition = new Vector3(ancho * 0.5f, 0f, -0.02f);
        bordeDer.transform.localScale = new Vector3(0.08f, alto, 1f);

        chispas = new SpriteRenderer[12];
        for (int i = 0; i < chispas.Length; i++)
        {
            chispas[i] = SpritesRuntime.Hijo(transform, "Chispa", SpritesRuntime.CirculoSuave(), Transparente(), 0.35f, 28, -0.03f);
            chispas[i].transform.localPosition = new Vector3(Random.Range(-0.4f, 0.4f) * ancho, Random.Range(-0.5f, 0.5f) * alto, -0.03f);
        }

        caja = gameObject.AddComponent<BoxCollider>();
        caja.isTrigger = true;
        caja.size = new Vector3(ancho * 0.85f, alto, 2f);
        caja.enabled = false;
        StartCoroutine(Ciclo());
    }

    private IEnumerator Ciclo()
    {
        // Aviso: los bordes parpadean
        for (float t = 0f; t < aviso; t += Time.deltaTime)
        {
            float a = Mathf.FloorToInt(t / 0.1f) % 2 == 0 ? 0.9f : 0.25f;
            Oleada3Util.Alfa(bordeIzq, a);
            Oleada3Util.Alfa(bordeDer, a);
            Oleada3Util.Alfa(columna, 0.06f);
            Mover();
            yield return null;
        }

        // Encendido
        encendido = true;
        caja.enabled = true;
        for (float t = 0f; t < duracion; t += Time.deltaTime)
        {
            float entrada = Mathf.Clamp01(t / 0.2f) * Mathf.Clamp01((duracion - t) / 0.3f);
            Oleada3Util.Alfa(columna, (0.22f + 0.05f * Mathf.Sin(t * 18f)) * entrada);
            Oleada3Util.Alfa(nucleo, 0.3f * entrada);
            Oleada3Util.Alfa(bordeIzq, 0.8f * entrada);
            Oleada3Util.Alfa(bordeDer, 0.8f * entrada);
            foreach (SpriteRenderer c in chispas)
            {
                Vector3 p = c.transform.localPosition;
                p.y += 9f * Time.deltaTime;
                if (p.y > alto * 0.5f) p = new Vector3(Random.Range(-0.4f, 0.4f) * ancho, -alto * 0.5f, p.z);
                c.transform.localPosition = p;
                Oleada3Util.Alfa(c, 0.8f * entrada);
            }
            if (Time.time - ultimoContacto > 0.1f) dentro = Mathf.Max(0f, dentro - Time.deltaTime * 2f);
            Mover();
            yield return null;
        }
        Destroy(gameObject);
    }

    private void Mover()
    {
        Vector3 p = transform.position;
        p.x += velocidadX * Time.deltaTime;
        if (seguirNave > 0f)
        {
            VidaNave n = Oleada3Util.NaveCercana(transform.position);
            if (n != null && n.isActiveAndEnabled) p.x = Mathf.MoveTowards(p.x, n.transform.position.x, seguirNave * Time.deltaTime);
        }
        if (p.x < xMin + ancho * 0.5f) { p.x = xMin + ancho * 0.5f; velocidadX = Mathf.Abs(velocidadX); }
        if (p.x > xMax - ancho * 0.5f) { p.x = xMax - ancho * 0.5f; velocidadX = -Mathf.Abs(velocidadX); }
        transform.position = p;
    }

    private void OnTriggerStay(Collider other)
    {
        if (!encendido) return;
        VidaNave nave = other.GetComponentInParent<VidaNave>();
        if (nave == null) return;

        Rigidbody rb = nave.GetComponent<Rigidbody>();
        if (rb != null) rb.AddForce(Vector3.up * fuerza, ForceMode.Acceleration);

        ultimoContacto = Time.time;
        dentro += Time.fixedDeltaTime;
        if (dentro >= tiempoParaAbsorber)
        {
            dentro = 0f;
            nave.RecibirDanyo(1);
            if (rb != null) rb.linearVelocity = new Vector3(nave.transform.position.x < transform.position.x ? -9f : 9f, -6f, 0f);
        }
    }

    private static Color Transparente() { Color c = ColorRayo; c.a = 0f; return c; }
}

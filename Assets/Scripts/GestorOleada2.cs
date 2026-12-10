using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Guion de la OLEADA 2 · "El planeta tóxico"
//
//  PARTE A · "Algo se mueve ahí abajo" (≈30 s): pocos enemigos, de uno en uno, para aprender
//            la RADIACIÓN y la CORROSIÓN (manchas amarillas que llenan la barra).
//            1) grupo de burbujas por el centro · 2) una medusa sola · 3) dos medusas + alguna burbuja
//  ALERTA:   la pantalla tiembla y el jefe emerge desde el planeta.
//  PARTE B · JEFE "RADÓN, EL MUTANTE" con patrón fijo por fases (ver JefeRadon.cs).
public class GestorOleada2 : MonoBehaviour
{
    public event Action AlTerminar;

    [Header("Prefabs")]
    [SerializeField] private BurbujaMutante prefabBurbuja;
    [SerializeField] private MedusaRadiactiva prefabMedusa;
    [SerializeField] private JefeRadon prefabJefe;

    [Header("Referencias")]
    [SerializeField] private AvisoFase aviso;

    [SerializeField] private float margenFuera = 1.5f;

    private float zJuego;
    private float xMin = -10f, xMax = 10f, yMin = -5f, yMax = 7f;
    private readonly List<MedusaRadiactiva> medusas = new List<MedusaRadiactiva>();
    private RadiacionNave radiacion;
    private JefeRadon jefe;

    private void Start()
    {
        VidaNave nave = VidaNave.Buscar();
        zJuego = nave != null ? nave.transform.position.z : 0f;
        CalcularLimites();
    }

    public IEnumerator Oleada()
    {
        CalcularLimites(); // por si la cámara se ha alejado (modo 2 jugadores)
        radiacion = FindFirstObjectByType<RadiacionNave>();
        if (radiacion != null) { radiacion.Reiniciar(); radiacion.Activa = true; }
        if (aviso != null) aviso.Mostrar("OLEADA 2", "El planeta tóxico");
        yield return new WaitForSeconds(2f);

        VidaNave nave = VidaNave.Buscar();
        if (nave != null)
            PresentadorEnemigos.Presentar("radiacion", nave.transform, "RADIACIÓN",
                "Las manchas amarillas llenan tu barra, y el planeta también si te quedas QUIETO.\nMuévete para ventilar la nave. Si se llena, pierdes una vida.", 180f);

        // ---------- PARTE A ----------
        Debug.Log("Oleada 2 · Parte A");
        // 1) Grupo de burbujas por el centro, de una en una
        foreach (float x in new[] { 0f, -0.35f, 0.35f })
        {
            Burbuja(x, 2);
            yield return new WaitForSeconds(1.2f);
        }
        yield return EsperarMientras(() => Contar<BurbujaMutante>() > 0, 9f);

        // 2) Una medusa sola
        CrearMedusa(0f);
        yield return EsperarMientras(() => MedusasVivas() > 0, 10f);

        // 3) Dos medusas + alguna burbuja
        CrearMedusa(-0.5f);
        yield return new WaitForSeconds(1.5f);
        CrearMedusa(0.5f);
        for (int i = 0; i < 3; i++)
        {
            yield return new WaitForSeconds(3f);
            Burbuja(i % 2 == 0 ? -0.6f : 0.6f, 1);
        }
        yield return EsperarMientras(() => MedusasVivas() > 0 || Contar<BurbujaMutante>() > 0, 6f);
        foreach (MedusaRadiactiva m in medusas) if (m != null) m.Salir();
        yield return new WaitForSeconds(1.5f);

        // ---------- ALERTA ----------
        if (aviso != null) aviso.Mostrar("¡ALERTA DE RADIACIÓN!", "Algo enorme sale del planeta...");
        TemblorCamara temblor = FindFirstObjectByType<TemblorCamara>();
        if (temblor != null) temblor.Temblar(2.5f, 0.2f, true);
        yield return new WaitForSeconds(2.5f);

        // ---------- PARTE B · JEFE ----------
        Debug.Log("Oleada 2 · Jefe");
        if (prefabJefe != null)
        {
            jefe = Instantiate(prefabJefe, new Vector3(0f, yMin - 7f, zJuego), Quaternion.identity);
            jefe.Configurar(xMin, xMax, yMin, yMax, zJuego);
            jefe.AlCambiarFase += AlCambiarFaseJefe;
            yield return jefe.StartCoroutine(jefe.Entrar());
            Jugosidad.Cartel("¡A POR ÉL!", new Color(0.95f, 0.76f, 0.19f));
            yield return new WaitForSecondsRealtime(1.3f);
            PresentadorEnemigos.Presentar("radon", jefe.transform, "RADÓN, EL MUTANTE",
                "Cada ataque tiene su aviso y siempre van en el mismo orden.\n¡Apréndetelo! Cuando abra la boca, dispara al núcleo.", 260f);
            jefe.StartCoroutine(jefe.Combate());
            while (jefe != null && !jefe.Muerto) yield return null;
            Jugosidad.Cartel("¡K.O.!", new Color(1f, 0.3f, 0.25f), 230f, 1.4f);
            Jugosidad.Hitstop(1.1f, 0.25f); // el golpe final a cámara lenta
            while (jefe != null) yield return null; // espera a que termine su animación de muerte
        }

        if (radiacion != null) { radiacion.Activa = false; radiacion.Reiniciar(); }
        if (aviso != null) aviso.Mostrar("¡OLEADA 2 SUPERADA!", "Radón ha caído... la Centella sigue a salvo");
        Debug.Log("Oleada 2 completada");
        AlTerminar?.Invoke();
    }

    // Al cambiar de fase, el jefe llama a un par de burbujas (más presión)
    private void AlCambiarFaseJefe(int fase)
    {
        // Cambio de fase: destello, congelado y sacudida para que se note
        Jugosidad.Flash(new Color(1f, 1f, 1f, 0.5f), 0.3f);
        Jugosidad.Hitstop(0.15f);
        Jugosidad.Trauma(0.5f);
        Burbuja(-0.7f, fase >= 3 ? 2 : 1);
        Burbuja(0.7f, fase >= 3 ? 2 : 1);
    }

    // ---------------- CREACIÓN ----------------

    private void Burbuja(float xRelativo, int nivel)
    {
        if (prefabBurbuja == null) return;
        float x = Mathf.Lerp(xMin + 1.5f, xMax - 1.5f, (xRelativo + 1f) * 0.5f);
        BurbujaMutante b = Instantiate(prefabBurbuja, new Vector3(x, yMax + margenFuera, zJuego), Quaternion.identity);
        b.Configurar(nivel);
        b.Iniciar(Vector2.down);
    }

    private void CrearMedusa(float xRelativo)
    {
        if (prefabMedusa == null) return;
        float x = Mathf.Lerp(xMin + 2f, xMax - 2f, (xRelativo + 1f) * 0.5f);
        MedusaRadiactiva m = Instantiate(prefabMedusa, new Vector3(x, yMax + 2f, zJuego), Quaternion.identity);
        m.Configurar(new Vector3(x, yMax - 2f, zJuego), new Vector2(xMin + 2.5f, yMin + 1.5f), new Vector2(xMax - 2.5f, yMax - 1.5f));
        medusas.Add(m);
    }

    private int MedusasVivas()
    {
        medusas.RemoveAll(m => m == null);
        return medusas.Count;
    }

    private static int Contar<T>() where T : Component
    {
        return FindObjectsByType<T>(FindObjectsSortMode.None).Length;
    }

    private IEnumerator EsperarMientras(Func<bool> condicion, float maximo)
    {
        float limite = Time.time + maximo;
        while (condicion() && Time.time < limite) yield return null;
    }

    private void CalcularLimites()
    {
        Camera cam = Camera.main;
        if (cam == null) return;
        Vector3 a = PuntoEnPlano(cam, Vector2.zero), b = PuntoEnPlano(cam, Vector2.one);
        xMin = a.x; yMin = a.y; xMax = b.x; yMax = b.y;
    }

    private Vector3 PuntoEnPlano(Camera cam, Vector2 viewport)
    {
        Ray r = cam.ViewportPointToRay(new Vector3(viewport.x, viewport.y, 0f));
        Plane p = new Plane(Vector3.forward, new Vector3(0f, 0f, zJuego));
        return p.Raycast(r, out float d) ? r.GetPoint(d) : Vector3.zero;
    }
}

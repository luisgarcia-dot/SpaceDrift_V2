using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// JEFE DE LA OLEADA 1: LOS HERMANOS TRASTO
//
// Lore: Bruto, Chispa y Pipo son tres hermanos alienígenas gamberros, sobrinos de Trapo el chatarrero.
// Pipo pinchó el depósito de la Centella para venderle el combustible a su tío... y por eso la nave
// se ha quedado tirada. Ahora vienen a reírse de ella (y a llevarse lo que quede).
//
// Combate: atacan por turnos, SIEMPRE en el mismo orden (Pipo → Chispa → Bruto). Cada uno tiene su vida.
// Cuando uno cae, huye dando vueltas, los otros se enfadan (más rápidos y con más balas) y se pican entre ellos.
public class JefeHermanos : MonoBehaviour, IJefe
{
    public event Action<int> AlCambiarFase;

    [SerializeField] private HermanoAlien prefabBruto;
    [SerializeField] private HermanoAlien prefabChispa;
    [SerializeField] private HermanoAlien prefabPipo;

    public string Nombre => "LOS HERMANOS TRASTO";
    public bool Activo { get; private set; }
    public int Fase { get; private set; } = 1;

    public float Porcentaje
    {
        get
        {
            int total = 0, vida = 0;
            foreach (HermanoAlien h in todos) if (h != null) { total += h.VidaMaxima; vida += Mathf.Max(0, h.Vida); }
            return total > 0 ? vida / (float)total : 0f;
        }
    }

    private readonly List<HermanoAlien> todos = new List<HermanoAlien>();
    private HermanoAlien bruto, chispa, pipo;
    private int caidos;
    private float xMin, xMax, yMin, yMax, z;

    // Para todo (al saltar de parte con las F)
    public void Detener()
    {
        StopAllCoroutines();
        Activo = false;
        foreach (HermanoAlien h in todos) if (h != null) Destroy(h.gameObject);
        todos.Clear();
    }

    public IEnumerator Combate()
    {
        Detener();
        caidos = 0;
        Fase = 1;
        VidaNave nave = Oleada3Util.Nave();
        z = nave != null ? nave.transform.position.z : 0f;
        Oleada3Util.Limites(z, out xMin, out xMax, out yMin, out yMax);

        // ---------- ENTRADA ----------
        bruto = Crear(prefabBruto, new Vector3(0f, yMax - 2.3f, z));
        chispa = Crear(prefabChispa, new Vector3(Mathf.Lerp(xMin, xMax, 0.22f), yMax - 2.8f, z));
        pipo = Crear(prefabPipo, new Vector3(Mathf.Lerp(xMin, xMax, 0.78f), yMax - 3f, z));
        if (bruto == null || chispa == null || pipo == null) { Detener(); yield break; }

        StartCoroutine(pipo.Entrar(0.8f));
        yield return new WaitForSeconds(0.5f);
        pipo.Decir("¡Ji, ji! ¡Mirad quién se ha quedado sin gasolina!", 2.6f);
        StartCoroutine(chispa.Entrar(0.8f));
        yield return new WaitForSeconds(2.4f);
        chispa.Decir("Porque alguien le pinchó el depósito... ¿verdad, Pipo?", 2.6f);
        yield return new WaitForSeconds(2.4f);
        StartCoroutine(bruto.Entrar(1f));
        yield return new WaitForSeconds(0.9f);
        Jugosidad.Trauma(0.4f);
        bruto.Decir("¡SILENCIO! ¡Hermanos Trasto, en formación!", 2.4f);
        yield return new WaitForSeconds(2.2f);

        foreach (HermanoAlien h in todos) h.Vulnerable = true;
        Activo = true;
        AlCambiarFase?.Invoke(1);
        PresentadorEnemigos.Presentar("hermanos", bruto.transform, "LOS HERMANOS TRASTO",
            "Atacan por turnos y siempre en el mismo orden: Pipo, Chispa y Bruto.\nSi tumbas a uno, los otros se enfadan. ¡No te quedes quieto!", 320f);
        Jugosidad.Cartel("¡A POR ELLOS!", new Color(0.95f, 0.76f, 0.19f));
        yield return new WaitForSecondsRealtime(1.3f);

        // ---------- COMBATE ----------
        HermanoAlien[] orden = { pipo, chispa, bruto };
        int turno = 0;
        float siguientePulla = Time.time + 8f;
        while (Vivos() > 0)
        {
            HermanoAlien h = orden[turno % orden.Length];
            turno++;
            if (h == null || h.Fuera) continue;
            yield return h.Atacar();
            yield return new WaitForSeconds(Mathf.Lerp(1.1f, 0.55f, caidos / 2f));

            if (Time.time > siguientePulla) // se pican entre ellos de vez en cuando
            {
                siguientePulla = Time.time + UnityEngine.Random.Range(8f, 12f);
                Pulla();
            }
        }

        // Tiempo para la última huida y el cartel
        Activo = false;
        Jugosidad.Cartel("¡K.O.!", new Color(1f, 0.3f, 0.25f), 230f, 1.4f);
        Jugosidad.Hitstop(1.1f, 0.25f);
        yield return new WaitForSeconds(2.5f);
    }

    private HermanoAlien Crear(HermanoAlien prefab, Vector3 puesto)
    {
        if (prefab == null) return null;
        HermanoAlien h = Instantiate(prefab, puesto + Vector3.up * 8f, Quaternion.identity);
        h.Configurar(xMin, xMax, yMin, yMax, z);
        h.Puesto = puesto;
        h.AlCaer += AlCaer;
        todos.Add(h);
        return h;
    }

    private int Vivos()
    {
        int n = 0;
        foreach (HermanoAlien h in todos) if (h != null && !h.Fuera) n++;
        return n;
    }

    private HermanoAlien Vivo(HermanoAlien preferido, HermanoAlien otro)
    {
        if (preferido != null && !preferido.Fuera) return preferido;
        if (otro != null && !otro.Fuera) return otro;
        return null;
    }

    // ---------- CUANDO CAE UNO ----------

    private void AlCaer(HermanoAlien h)
    {
        caidos++;
        Fase = Mathf.Min(3, 1 + caidos);
        foreach (HermanoAlien x in todos) if (x != null && !x.Fuera) x.Furia = caidos;

        if (caidos >= 3)
        {
            h.Decir("¡Esto no acaba aquí! ¡TÍOOO TRAPOOO!", 2.5f);
            return;
        }

        // Destello y congelado del cambio de "fase"
        Jugosidad.Flash(new Color(1f, 1f, 1f, 0.45f), 0.3f);
        AlCambiarFase?.Invoke(Fase);

        HermanoAlien responde;
        switch (h.Hermano)
        {
            case HermanoAlien.Quien.Pipo:
                h.Decir("¡Buaaa! ¡Me chivo al tío Trapo!", 2f);
                responde = Vivo(bruto, chispa);
                StartCoroutine(Responder(responde, responde == bruto ? "¡NADIE toca a mi hermanito! ¡A POR ÉL!" : "¡Pipo! Esto lo vas a pagar..."));
                break;
            case HermanoAlien.Quien.Chispa:
                h.Decir("¡Noooo! ¡Mis gafas nuevas!", 2f);
                responde = Vivo(bruto, pipo);
                StartCoroutine(Responder(responde, responde == bruto ? "¡Chispa! ¡Ahora sí que me has enfadado!" : "Ji... ji... ya no tiene tanta gracia."));
                break;
            default:
                h.Decir("¡Retirada... estratégica!", 2f);
                responde = Vivo(chispa, pipo);
                StartCoroutine(Responder(responde, responde == chispa ? "¿¡Bruto!? ¡No nos dejes solos!" : "¡Bruto ha huido! ¡Sálvese quien pueda!"));
                break;
        }
    }

    private IEnumerator Responder(HermanoAlien quien, string frase)
    {
        yield return new WaitForSeconds(1.4f);
        if (quien != null && !quien.Fuera) quien.Decir(frase, 2.2f);
    }

    private void Pulla()
    {
        List<HermanoAlien> vivos = new List<HermanoAlien>();
        foreach (HermanoAlien h in todos) if (h != null && !h.Fuera) vivos.Add(h);
        if (vivos.Count == 0) return;
        HermanoAlien q = vivos[UnityEngine.Random.Range(0, vivos.Count)];
        string[] frases = q.Hermano == HermanoAlien.Quien.Pipo
            ? new[] { "¡Ji, ji! ¡Fallaste!", "¡Bruto, Chispa, mirad cómo esquiva!", "El tío Trapo nos paga el doble por tu chatarra." }
            : q.Hermano == HermanoAlien.Quien.Chispa
                ? new[] { "Soy el listo de la familia, que lo sepas.", "Bruto, apártate, que me tapas.", "Ni con gafas me verías venir." }
                : new[] { "¡Pipo, deja de reírte y apunta!", "¡Chispa, menos posturitas!", "¡Mamá nos va a castigar a todos!" };
        q.Decir(frases[UnityEngine.Random.Range(0, frases.Length)], 2.2f);
    }
}

using UnityEngine;

// Animación de Trapo, el chatarrero (por piezas, como un dibujo animado de recortes):
//  - Entra deslizándose con un rebote.
//  - Respira, mueve la cabeza y las antenas se balancean con retraso (siguen a la cabeza).
//  - Parpadea de vez en cuando y mueve la boca mientras habla.
//  - Da un salto de alegría cuando le compras algo y niega con la cabeza si no te llega.
// Todo con tiempo real: la tienda tiene el juego en pausa.
public class MercaderAnimado : MonoBehaviour
{
    [SerializeField] private RectTransform raiz;
    [SerializeField] private RectTransform cuerpo;
    [SerializeField] private RectTransform cabeza;
    [SerializeField] private RectTransform antenaIzq;
    [SerializeField] private RectTransform antenaDer;
    [SerializeField] private GameObject parpados;
    [SerializeField] private GameObject bocaAbierta;
    [SerializeField] private GameObject bocaCerrada;

    private Vector2 posRaiz, posCabeza;
    private float entrada = 1f, salto = 1f, negar = 1f;
    private float siguienteParpadeo, finParpadeo;
    private bool hablando;
    private float giroCabeza, velGiro; // muelle de la cabeza (las antenas lo siguen)

    private void Awake()
    {
        if (raiz == null) raiz = (RectTransform)transform;
        posRaiz = raiz.anchoredPosition;
        if (cabeza != null) posCabeza = cabeza.anchoredPosition;
    }

    public void Entrar() { entrada = 0f; }
    public void Hablar(bool si) { hablando = si; }
    public void Reaccionar(bool contento)
    {
        if (contento) salto = 0f; else negar = 0f;
    }

    private void Update()
    {
        float t = Time.unscaledTime;
        float dt = Time.unscaledDeltaTime;

        // Entrada desde la izquierda con rebote
        Vector2 pos = posRaiz;
        if (entrada < 1f)
        {
            entrada = Mathf.Min(1f, entrada + dt / 0.55f);
            pos.x = Mathf.LerpUnclamped(posRaiz.x - 900f, posRaiz.x, VueltaAtras(entrada));
        }

        // Salto de alegría: sube, y al caer se aplasta
        float sx = 1f, sy = 1f;
        if (salto < 1f)
        {
            salto = Mathf.Min(1f, salto + dt / 0.6f);
            float arco = Mathf.Sin(Mathf.Clamp01(salto / 0.7f) * Mathf.PI);
            pos.y += arco * 70f;
            if (salto > 0.7f) { float k = Mathf.Sin((salto - 0.7f) / 0.3f * Mathf.PI); sx = 1f + 0.08f * k; sy = 1f - 0.1f * k; }
            else { sx = 1f - 0.04f * arco; sy = 1f + 0.06f * arco; }
        }
        raiz.anchoredPosition = pos;

        // Respirar (solo el cuerpo, la cabeza se queda)
        float respira = Mathf.Sin(t * 2.2f);
        if (cuerpo != null) cuerpo.localScale = new Vector3(sx * (1f - 0.012f * respira), sy * (1f + 0.02f * respira), 1f);

        // Cabeza: balanceo suave, asiente al hablar, niega si no te llega la chatarra
        float objetivo = 3f * Mathf.Sin(t * 1.3f) + (hablando ? 4f * Mathf.Sin(t * 9f) : 0f);
        if (negar < 1f)
        {
            negar = Mathf.Min(1f, negar + dt / 0.6f);
            objetivo += 12f * Mathf.Sin(negar * Mathf.PI * 4f) * (1f - negar);
        }
        velGiro += ((objetivo - giroCabeza) * 120f - velGiro * 12f) * dt;
        giroCabeza += velGiro * dt;
        if (cabeza != null)
        {
            cabeza.localRotation = Quaternion.Euler(0f, 0f, giroCabeza);
            cabeza.anchoredPosition = posCabeza + new Vector2(0f, 6f * respira + (hablando ? 3f * Mathf.Abs(Mathf.Sin(t * 9f)) : 0f));
        }

        // Antenas: van con retraso respecto a la cabeza (follow-through) y vibran un poco
        float retraso = -velGiro * 0.08f;
        if (antenaIzq != null) antenaIzq.localRotation = Quaternion.Euler(0f, 0f, retraso + 6f * Mathf.Sin(t * 3.1f));
        if (antenaDer != null) antenaDer.localRotation = Quaternion.Euler(0f, 0f, retraso + 6f * Mathf.Sin(t * 3.1f + 1.3f));

        // Parpadeo
        if (t >= siguienteParpadeo)
        {
            finParpadeo = t + 0.12f;
            siguienteParpadeo = t + Random.Range(1.8f, 4f);
        }
        if (parpados != null) parpados.SetActive(t < finParpadeo);

        // Boca: se abre y se cierra al hablar; abierta mientras salta de alegría
        bool abierta = (hablando && Mathf.FloorToInt(t / 0.09f) % 2 == 0) || salto < 1f;
        if (bocaAbierta != null) bocaAbierta.SetActive(abierta);
        if (bocaCerrada != null) bocaCerrada.SetActive(!abierta);
    }

    // 0 → 1 pasándose un poco al final (entra con fuerza y se recoloca)
    private static float VueltaAtras(float x)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
    }
}

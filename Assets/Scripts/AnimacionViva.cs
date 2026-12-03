using UnityEngine;

// Hace que un enemigo parezca VIVO (dibujo animado): respira (se estira y se aplasta), se balancea,
// rebota como una goma al recibir un golpe y aparece con un "pop" elástico.
// Mete un objeto "Rebote" por encima de la parte visual y anima solo ese objeto,
// así no se pelea con los scripts que ya mueven o escalan la parte visual.
// Lo añade a los prefabs el menú SpaceDrift → Pulir animaciones de enemigos.
public class AnimacionViva : MonoBehaviour
{
    [Tooltip("La parte visual (la que se anima). No debe llevar colliders ni láseres.")]
    [SerializeField] private Transform objetivo;
    [SerializeField] private bool aparecerConPop = true;
    [Header("Reposo")]
    [Tooltip("Cuánto se estira/aplasta al respirar (0.05 = 5 %).")]
    [SerializeField] private float respirar = 0.06f;
    [SerializeField] private float velocidad = 2f;
    [Tooltip("Grados de balanceo a cada lado.")]
    [SerializeField] private float balanceo = 4f;
    [Header("Golpe")]
    [SerializeField] private float fuerzaGolpe = 0.3f;

    private Transform rebote;
    private float fase, golpe, velGolpe, pop = 1f;

    private void Start()
    {
        if (objetivo == null || objetivo == transform) { enabled = false; return; }
        rebote = new GameObject("Rebote").transform;
        rebote.SetParent(objetivo.parent, false);
        rebote.localPosition = objetivo.localPosition;
        objetivo.SetParent(rebote, true);
        fase = Random.value * 10f;
        if (aparecerConPop) pop = 0f;
    }

    // Lo llama DestelloGolpe cada vez que este enemigo recibe un disparo
    public void Golpe()
    {
        velGolpe = 14f;
    }

    private void LateUpdate()
    {
        if (rebote == null) return;
        float dt = Time.deltaTime;

        // Muelle amortiguado: el golpe aplasta y la forma rebota un par de veces antes de quedarse quieta
        velGolpe += (-320f * golpe - 16f * velGolpe) * dt;
        golpe += velGolpe * dt;

        float t = Time.time * velocidad + fase;
        float r = respirar * Mathf.Sin(t * Mathf.PI * 2f);
        float h = golpe * fuerzaGolpe;
        float sx = 1f + r + h;
        float sy = 1f - r - h * 0.8f;

        float p = 1f;
        if (pop < 1f)
        {
            pop = Mathf.Min(1f, pop + dt / 0.35f);
            p = ElasticoSalida(pop);
        }

        rebote.localScale = new Vector3(sx * p, sy * p, p);
        rebote.localRotation = Quaternion.Euler(0f, 0f, balanceo * Mathf.Sin(t * Mathf.PI));
    }

    // 0 → 1 pasándose un poco y volviendo (efecto "muelle")
    private static float ElasticoSalida(float x)
    {
        if (x <= 0f) return 0f;
        if (x >= 1f) return 1f;
        const float c = 2f * Mathf.PI / 3f;
        return Mathf.Pow(2f, -10f * x) * Mathf.Sin((x * 10f - 0.75f) * c) + 1f;
    }
}

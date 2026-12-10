using UnityEngine;

// Proyectil que avanza en línea recta por el plano XY.
// Necesita un Collider marcado como "Is Trigger" en el prefab.
[RequireComponent(typeof(Rigidbody))]
public class Proyectil : MonoBehaviour
{
    [SerializeField] private float tiempoVida = 2.5f;
    [SerializeField] private int danyo = 1;
    [Tooltip("Cuántos objetivos puede atravesar antes de desaparecer (0 = ninguno).")]
    [SerializeField] private int perforaciones = 0;

    private readonly System.Collections.Generic.HashSet<IDanyable> golpeados = new System.Collections.Generic.HashSet<IDanyable>();

    private Rigidbody rb;
    private Vector3 velocidad;
    private Transform propietario; // quien ha disparado: el proyectil lo ignora

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;   // se mueve por código, no por física
        rb.useGravity = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
    }

    private void Start()
    {
        EstiloDisparo.Aplicar(gameObject); // p. ej. verde fosforito en el planeta tóxico
        // Habilidad FURIA: balas rojas y algo más grandes
        if (HabilidadNave.MultiplicadorDanyo > 1f)
        {
            Oleada3Util.Tintar(gameObject, new Color(1f, 0.35f, 0.2f, 1f));
            transform.localScale *= 1.25f;
        }
    }

    // DisparoNave llama a este método justo después de crear el proyectil
    public void Iniciar(Vector2 direccion, float rapidez, Transform quienDispara)
    {
        velocidad = new Vector3(direccion.x, direccion.y, 0f) * rapidez;
        propietario = quienDispara;
        Destroy(gameObject, tiempoVida);
    }

    // Daño con la habilidad FURIA: p. ej. x1.5 → la mitad de las veces quita 1 más (de media, un 50 % más)
    private int DanyoFinal()
    {
        float d = danyo * HabilidadNave.MultiplicadorDanyo;
        int entero = Mathf.FloorToInt(d);
        return entero + (Random.value < d - entero ? 1 : 0);
    }

    private void FixedUpdate()
    {
        // En cámara lenta, tus balas van a velocidad normal
        rb.MovePosition(rb.position + velocidad * Time.fixedDeltaTime * HabilidadNave.CompensacionTiempo);
    }

    private void OnTriggerEnter(Collider other)
    {
        // No golpear a la propia nave (ni a sus hijos) ni a otros proyectiles
        if (propietario != null && other.transform.IsChildOf(propietario)) return;
        if (other.GetComponentInParent<VidaNave>() != null) return; // la otra nave (2 jugadores): sin fuego amigo
        if (other.GetComponentInParent<Proyectil>() != null) return;

        if (other.GetComponentInParent<PremioVida>() != null) return; // las balas atraviesan los premios
        if (other.GetComponent<IgnorarBalas>() != null) return;       // láseres, cometas, balas enemigas...

        IDanyable objetivo = other.GetComponentInParent<IDanyable>();
        if (objetivo != null)
        {
            if (golpeados.Contains(objetivo)) return; // ya le dio (un objeto puede tener varios colliders)

            // Modo 2 jugadores: contra una coraza la bala rebota (hace falta el rayo de unión)
            // y el escudo cruzado de los jefes solo cae con disparos de las dos naves desde lados opuestos
            Component comp = objetivo as Component;
            if (ModoJuego.DosJugadores && comp != null)
            {
                Coraza coraza = comp.GetComponent<Coraza>();
                if (coraza != null && coraza.Activa) { coraza.Rebote(transform.position); Destroy(gameObject); return; }
                EscudoCruzado escudo = comp.GetComponentInParent<EscudoCruzado>();
                if (escudo != null && escudo.Activo)
                {
                    VidaNave duenya = propietario != null ? propietario.GetComponent<VidaNave>() : null;
                    Color color = duenya != null && duenya.Secundaria ? GestorDosJugadores.Naranja : GestorDosJugadores.Azul;
                    escudo.Impacto(propietario, velocidad, transform.position, color);
                    Destroy(gameObject);
                    return;
                }
            }
            golpeados.Add(objetivo);
            if (golpeados.Count == 1) { EstadisticasPartida.Aciertos++; EventosJuego.Acierto(); }
            objetivo.RecibirDanyo(DanyoFinal());
            DestelloGolpe.Aplicar(objetivo as Component);            // el enemigo destella en blanco
            Jugosidad.Impacto(transform.position, new Color(1f, 0.92f, 0.6f)); // chispas

            if (perforaciones > 0)
            {
                perforaciones--;
                return; // el disparo cargado sigue su camino
            }
        }

        Destroy(gameObject);
    }
}

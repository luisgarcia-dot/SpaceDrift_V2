using UnityEngine;
using UnityEngine.InputSystem;

// Apuntar y disparar:
//  - Cada pulsación dispara una bala (mantener NO dispara en ráfaga). Máximo X disparos por segundo.
//  - Si MANTIENES, se carga un disparo potente; al SOLTAR con la carga completa, sale.
//  - Mientras cargas, la nave se mueve más lenta (hay que elegir: cargar o esquivar).
// Controles:
//  - 1 jugador: apunta con el ratón y dispara con el clic izquierdo.
//  - 2 jugadores, nave 1: dispara con ESPACIO hacia donde se ha movido por última vez (con algo de ayuda al apuntado).
//  - 2 jugadores, nave 2: se mueve con las flechas, apunta con el ratón y dispara con el clic izquierdo.
public class DisparoNave : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private Proyectil prefabProyectil;
    [SerializeField] private Proyectil prefabProyectilCargado;
    [Tooltip("Desde dónde salen los disparos. Si está vacío, desde el centro de la nave.")]
    [SerializeField] private Transform puntoDisparo;
    [Tooltip("Opcional: un hijo (cañón/torreta) que gira para mirar al ratón.")]
    [SerializeField] private Transform canon;
    [SerializeField] private Camera camara;

    [Header("Disparo normal")]
    [SerializeField] private float maxDisparosPorSegundo = 8f;
    [SerializeField] private float rapidezProyectil = 18f;
    [Tooltip("Distancia desde el centro de la nave a la que aparece el proyectil.")]
    [SerializeField] private float distanciaSalida = 0.8f;
    [SerializeField] private float anguloOffsetCanon = -90f;

    [Header("Disparo cargado")]
    [Tooltip("Tiempo pulsado antes de que empiece a cargar (para que un clic normal no cuente como carga).")]
    [SerializeField] private float retrasoCarga = 0.15f;
    [SerializeField] private float tiempoCarga = 0.8f;
    [SerializeField] private float rapidezCargado = 14f;
    [SerializeField] private float multiplicadorMovimientoCargando = 0.7f;
    [Tooltip("Pieza que crece y late mientras se carga (p. ej. la punta del cañón).")]
    [SerializeField] private Transform indicadorCarga;
    [SerializeField] private float escalaIndicadorMax = 2.2f;

    private Vector2 direccionApuntado = Vector2.up;
    private float siguienteDisparo;
    private float tiempoPulsado;
    private bool pulsando;
    private bool esperandoSoltar;
    private ShipMovement movimiento;
    private VidaNave vida;
    private Vector3 escalaIndicador = Vector3.one;

    public Vector2 DireccionApuntado => direccionApuntado;
    // Con la célula de energía (oleada 3): el próximo disparo cargado sale como súper disparo
    public static bool SuperCarga { get; set; }
    public float Carga { get; private set; }
    public bool CargaCompleta => Carga >= 1f;

    private bool EsNave2 => vida != null && vida.Secundaria;

    private void Awake()
    {
        if (camara == null) camara = Camera.main;
        movimiento = GetComponent<ShipMovement>();
        vida = GetComponent<VidaNave>();
        if (indicadorCarga != null) escalaIndicador = indicadorCarga.localScale;
    }

    private void OnDisable()
    {
        if (movimiento != null) movimiento.MultiplicadorVelocidad = 1f;
    }

    private void Update()
    {
        ActualizarApuntado();
        RotarCanon();

        // Entrada: ESPACIO para la nave 1 en modo 2 jugadores; el clic izquierdo en los demás casos
        bool mantiene, pulsaAhora;
        if (ModoJuego.DosJugadores && !EsNave2)
        {
            Keyboard k = Keyboard.current;
            if (k == null) return;
            mantiene = k.spaceKey.isPressed;
            pulsaAhora = k.spaceKey.wasPressedThisFrame;
        }
        else
        {
            Mouse raton = Mouse.current;
            if (raton == null) return;
            mantiene = raton.leftButton.isPressed;
            pulsaAhora = raton.leftButton.wasPressedThisFrame;
        }

        // Durante una presentación, la tienda, una pausa o con la nave caída no se dispara;
        // después hay que soltar antes de volver a disparar
        if (PresentadorEnemigos.Activo || TiendaMercader.Abierta || Time.timeScale <= 0f || (vida != null && vida.Derribada))
        {
            CancelarCarga();
            esperandoSoltar = true;
            ActualizarEfectosCarga();
            return;
        }
        if (esperandoSoltar)
        {
            if (mantiene) return;
            esperandoSoltar = false;
        }

        // Pulsar: disparo normal (con límite de cadencia)
        if (pulsaAhora)
        {
            if (!pulsando) { pulsando = true; tiempoPulsado = 0f; }
            if (Time.unscaledTime >= siguienteDisparo)
            {
                Disparar(prefabProyectil, rapidezProyectil);
                siguienteDisparo = Time.unscaledTime + 1f / maxDisparosPorSegundo;
            }
        }

        // Mantener: cargar
        if (pulsando && mantiene)
        {
            tiempoPulsado += Time.unscaledDeltaTime; // tiempo real: en cámara lenta cargas igual de rápido
            Carga = Mathf.Clamp01((tiempoPulsado - retrasoCarga) / tiempoCarga);
        }

        // Soltar: si estaba cargado del todo, disparo potente
        if (pulsando && !mantiene)
        {
            if (CargaCompleta && prefabProyectilCargado != null)
            {
                Proyectil p = Disparar(prefabProyectilCargado, rapidezCargado);
                if (SuperCarga && p != null)
                {
                    p.transform.localScale *= 3f;
                    p.gameObject.AddComponent<SuperDisparo>();
                    SuperCarga = false;
                }
            }
            CancelarCarga();
        }

        ActualizarEfectosCarga();
    }

    private void CancelarCarga()
    {
        pulsando = false;
        tiempoPulsado = 0f;
        Carga = 0f;
    }

    private void ActualizarEfectosCarga()
    {
        if (movimiento != null)
        {
            movimiento.MultiplicadorVelocidad = Carga > 0f ? multiplicadorMovimientoCargando : 1f;
        }

        if (indicadorCarga != null)
        {
            float latido = CargaCompleta ? 1f + 0.15f * Mathf.Sin(Time.time * 25f) : 1f;
            indicadorCarga.localScale = escalaIndicador * Mathf.Lerp(1f, escalaIndicadorMax, Carga) * latido;
        }
    }

    private void ActualizarApuntado()
    {
        // Nave 1 en modo 2 jugadores: la última dirección de WASD (la nave 2 apunta con el ratón, como en 1 jugador)
        if (ModoJuego.DosJugadores && !EsNave2)
        {
            Vector2 d = ModoJuego.DireccionWASD();
            if (d != Vector2.zero) direccionApuntado = d;
            return;
        }
        if (Mouse.current == null || camara == null) return;

        Ray rayo = camara.ScreenPointToRay(Mouse.current.position.ReadValue());
        Plane planoJuego = new Plane(Vector3.forward, transform.position);

        if (planoJuego.Raycast(rayo, out float distancia))
        {
            Vector2 dir = rayo.GetPoint(distancia) - transform.position;
            if (dir.sqrMagnitude > 0.01f) direccionApuntado = dir.normalized;
        }
    }

    private void RotarCanon()
    {
        if (canon == null) return;
        float angulo = Mathf.Atan2(direccionApuntado.y, direccionApuntado.x) * Mathf.Rad2Deg + anguloOffsetCanon;
        canon.rotation = Quaternion.Euler(0f, 0f, angulo);
    }

    private Proyectil Disparar(Proyectil prefab, float rapidez)
    {
        if (prefab == null)
        {
            Debug.LogWarning("DisparoNave: falta asignar un prefab de proyectil.");
            return null;
        }
        EstadisticasPartida.Disparos++;

        // 2 jugadores: la nave 1 (teclado) tiene algo de ayuda al apuntado
        Vector2 dir = direccionApuntado;
        if (ModoJuego.DosJugadores && !EsNave2) dir = AyudaApuntado(dir, 22f);
        Vector3 origen = puntoDisparo != null
            ? puntoDisparo.position
            : transform.position + (Vector3)(dir * distanciaSalida);

        float angulo = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
        Proyectil p = Instantiate(prefab, origen, Quaternion.Euler(0f, 0f, angulo));
        p.Iniciar(dir, rapidez, transform);
        Jugosidad.Fogonazo(origen, dir, prefab == prefabProyectilCargado);
        return p;
    }

    // Se desvía hacia el enemigo que esté dentro de un cono alrededor de 'dir'
    private Vector2 AyudaApuntado(Vector2 dir, float anguloMaximo)
    {
        float mejor = anguloMaximo;
        Vector2 resultado = dir;
        foreach (Collider c in Physics.OverlapSphere(transform.position, 16f, ~0, QueryTriggerInteraction.Collide))
        {
            if (!EsEnemigo(c)) continue;
            Vector2 hacia = c.bounds.center - transform.position;
            if (hacia.sqrMagnitude < 0.01f) continue;
            float a = Vector2.Angle(dir, hacia);
            if (a < mejor) { mejor = a; resultado = hacia.normalized; }
        }
        return resultado;
    }

    private bool EsEnemigo(Collider c)
    {
        if (c == null || !c.enabled || c.transform.IsChildOf(transform)) return false;
        if (c.GetComponentInParent<VidaNave>() != null || c.GetComponent<IgnorarBalas>() != null || c.GetComponentInParent<PremioVida>() != null) return false;
        return c.GetComponentInParent<IDanyable>() != null;
    }
}

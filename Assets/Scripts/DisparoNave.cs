using UnityEngine;
using UnityEngine.InputSystem;

// Apuntar con el ratón y disparar:
//  - Cada CLIC dispara una bala (mantener pulsado NO dispara en ráfaga). Máximo X disparos por segundo.
//  - Si MANTIENES el clic, se carga un disparo potente; al SOLTAR con la carga completa, sale.
//  - Mientras cargas, la nave se mueve más lenta (hay que elegir: cargar o esquivar).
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
    private Vector3 escalaIndicador = Vector3.one;

    public Vector2 DireccionApuntado => direccionApuntado;
    // Con la célula de energía (oleada 3): el próximo disparo cargado sale como súper disparo
    public static bool SuperCarga { get; set; }
    public float Carga { get; private set; }
    public bool CargaCompleta => Carga >= 1f;

    private void Awake()
    {
        if (camara == null) camara = Camera.main;
        movimiento = GetComponent<ShipMovement>();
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

        Mouse raton = Mouse.current;
        if (raton == null) return;

        // Durante una presentación de enemigo no se dispara; después hay que soltar el clic antes de volver a disparar
        if (PresentadorEnemigos.Activo || TiendaMercader.Abierta || Time.timeScale <= 0f)
        {
            CancelarCarga();
            esperandoSoltar = true;
            ActualizarEfectosCarga();
            return;
        }
        if (esperandoSoltar)
        {
            if (raton.leftButton.isPressed) return;
            esperandoSoltar = false;
        }

        // Clic: disparo normal (con límite de cadencia)
        if (raton.leftButton.wasPressedThisFrame)
        {
            pulsando = true;
            tiempoPulsado = 0f;
            if (Time.unscaledTime >= siguienteDisparo)
            {
                Disparar(prefabProyectil, rapidezProyectil);
                siguienteDisparo = Time.unscaledTime + 1f / maxDisparosPorSegundo;
            }
        }

        // Mantener: cargar
        if (pulsando && raton.leftButton.isPressed)
        {
            tiempoPulsado += Time.unscaledDeltaTime; // tiempo real: en cámara lenta cargas igual de rápido
            Carga = Mathf.Clamp01((tiempoPulsado - retrasoCarga) / tiempoCarga);
        }

        // Soltar: si estaba cargado del todo, disparo potente
        if (pulsando && raton.leftButton.wasReleasedThisFrame)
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

        Vector3 origen = puntoDisparo != null
            ? puntoDisparo.position
            : transform.position + (Vector3)(direccionApuntado * distanciaSalida);

        float angulo = Mathf.Atan2(direccionApuntado.y, direccionApuntado.x) * Mathf.Rad2Deg - 90f;
        Proyectil p = Instantiate(prefab, origen, Quaternion.Euler(0f, 0f, angulo));
        p.Iniciar(direccionApuntado, rapidez, transform);
        Jugosidad.Fogonazo(origen, direccionApuntado, prefab == prefabProyectilCargado);
        return p;
    }
}

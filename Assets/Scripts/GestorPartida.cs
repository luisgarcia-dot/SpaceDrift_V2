using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

// Dirige el orden de la partida dentro de la misma escena:
// Oleada 1 → Jefe: los Hermanos Trasto → Tienda → Transición → Oleada 2 → Tienda → Transición 2 → Oleada 3.
// Para probar sin jugar todo:
//  - En el inspector, "Empezar En" elige desde dónde arranca al darle a Play.
//  - En el editor: F1 oleada 1 · F2 transición · F3 oleada 2 · F4 transición 2 · F5 oleada 3
//                  F6 +100 de chatarra · F7 abrir la tienda · F8 jefe de la oleada 1 · F9 cambiar 1/2 jugadores.
public class GestorPartida : MonoBehaviour
{
    // Los valores nuevos van al final para no cambiar lo que ya está guardado en la escena
    public enum Parte { Oleada1, Transicion, Oleada2, Transicion2, Oleada3, JefeHermanos }

    public static GestorPartida Instancia { get; private set; }

    [SerializeField] private Parte empezarEn = Parte.Oleada1;
    [SerializeField] private GestorOleada oleada1;
    [SerializeField] private JefeHermanos jefeOleada1;
    [SerializeField] private TransicionAnomalia transicion;
    [SerializeField] private GestorOleada2 oleada2;
    [SerializeField] private TransicionTierra transicion2;
    [SerializeField] private GestorOleada3 oleada3;
    [SerializeField] private GestorDosJugadores dosJugadores;
    [SerializeField] private TiendaMercader tienda;
    [SerializeField] private AvisoFase aviso;
    [SerializeField] private GameObject ayudaDesarrollo;

    private PantallaDerrota derrota;
    private Parte parteCaida = Parte.Oleada1;
    private bool enJefe1;

    public Parte ParteActual { get; private set; }
    // true mientras se está luchando (oleadas y jefes); false en tiendas, transiciones y final
    public bool EnCombate { get; private set; }

    private void Awake()
    {
        Instancia = this;
    }

    private void Start()
    {
        bool desarrollo = Application.isEditor || Debug.isDebugBuild;
        if (ayudaDesarrollo != null) ayudaDesarrollo.SetActive(desarrollo);

        // Castigo por quedarse quieto: se añade solo a la nave
        VidaNave nave = VidaNave.Buscar();
        if (nave != null && nave.GetComponent<AntiCampeo>() == null) nave.gameObject.AddComponent<AntiCampeo>();
        // Fuego con física y nave más clara (diseño de Luis)
        if (nave != null && nave.GetComponent<AspectoNave>() == null) nave.gameObject.AddComponent<AspectoNave>();

        // Pantalla de derrota (se crea sola) y aviso cuando la nave se queda sin vidas
        derrota = gameObject.AddComponent<PantallaDerrota>();
        derrota.Preparar(this);
        if (nave != null) nave.AlMorir += AlMorirNave;

        // Desde el editor: SpaceDrift → Jugar desde → Oleada 1/2/3
        Parte inicio = empezarEn;
        if (Application.isEditor && PlayerPrefs.HasKey(ClaveJugarDesde))
        {
            inicio = (Parte)PlayerPrefs.GetInt(ClaveJugarDesde);
            PlayerPrefs.DeleteKey(ClaveJugarDesde);
        }
        Saltar(inicio);
    }

    public const string ClaveJugarDesde = "SpaceDrift_JugarDesde";

    private void Update()
    {
        if (!(Application.isEditor || Debug.isDebugBuild) || Keyboard.current == null) return;

        if (Keyboard.current.f1Key.wasPressedThisFrame) Saltar(Parte.Oleada1);
        if (Keyboard.current.f2Key.wasPressedThisFrame) Saltar(Parte.Transicion);
        if (Keyboard.current.f3Key.wasPressedThisFrame) Saltar(Parte.Oleada2);
        if (Keyboard.current.f4Key.wasPressedThisFrame) Saltar(Parte.Transicion2);
        if (Keyboard.current.f5Key.wasPressedThisFrame) Saltar(Parte.Oleada3);
        if (Keyboard.current.f6Key.wasPressedThisFrame) Economia.Sumar(100);                 // chatarra para probar la tienda
        if (Keyboard.current.f7Key.wasPressedThisFrame && tienda != null && !TiendaMercader.Abierta)
            StartCoroutine(tienda.Abrir(2));                                                       // abrir la tienda (con cambio de habilidad)
        if (Keyboard.current.f8Key.wasPressedThisFrame) Saltar(Parte.JefeHermanos);
        if (Keyboard.current.f9Key.wasPressedThisFrame)                                       // cambiar entre 1 y 2 jugadores
        {
            ModoJuego.DosJugadores = !ModoJuego.DosJugadores;
            if (dosJugadores != null) dosJugadores.AplicarModo();
            if (aviso != null) aviso.Mostrar(ModoJuego.DosJugadores ? "MODO 2 JUGADORES" : "MODO 1 JUGADOR", "F9 para cambiar");
        }
    }

    // Botón "Volver a jugar" de la pantalla final (mismo modo de juego: no vuelve a preguntar 1 o 2 jugadores)
    public void VolverAEmpezar()
    {
        ModoJuego.ElegidoEnMenu = true;
        Saltar(Parte.Oleada1);
    }

    // ---------------- DERROTA ----------------

    // La nave se ha quedado sin vidas. En la oleada 3 hay reintento propio (GestorOleada3).
    private void AlMorirNave()
    {
        if (ParteActual == Parte.Oleada3 && oleada3 != null) return;
        MostrarDerrota();
    }

    // También se usa desde el menú SpaceDrift → Probar → Pantalla de derrota
    public void MostrarDerrota()
    {
        if (derrota == null || PantallaDerrota.Visible) return;
        parteCaida = enJefe1 ? Parte.JefeHermanos : ParteActual == Parte.Oleada2 ? Parte.Oleada2 : Parte.Oleada1;
        string donde = enJefe1 ? "el combate contra los Hermanos Trasto" : parteCaida == Parte.Oleada2 ? "el planeta tóxico" : "la tormenta de anomalías";

        // Se para la oleada (que no sigan saliendo enemigos detrás de la pantalla)
        StopAllCoroutines();
        EnCombate = false;
        if (oleada1 != null) oleada1.StopAllCoroutines();
        if (jefeOleada1 != null) jefeOleada1.Detener();
        if (oleada2 != null) oleada2.StopAllCoroutines();
        derrota.Mostrar(donde);
    }

    // Botón "Reintentar" de la pantalla de derrota: vuelve a empezar la parte en la que se cayó
    public void Reintentar()
    {
        ModoJuego.ElegidoEnMenu = true;
        Saltar(parteCaida);
    }

    public void Saltar(Parte parte)
    {
        // El jefe de la oleada 1 va con el fondo y las reglas de la oleada 1
        Parte fondo = parte == Parte.JefeHermanos ? Parte.Oleada1 : parte;

        StopAllCoroutines();
        EnCombate = false;
        enJefe1 = false;
        if (derrota != null) derrota.Ocultar();
        AntiCampeo.Pausado = false;
        Time.timeScale = 1f;
        if (oleada1 != null) oleada1.StopAllCoroutines();
        if (jefeOleada1 != null) jefeOleada1.Detener();
        if (oleada2 != null) oleada2.StopAllCoroutines();
        if (oleada3 != null) { oleada3.Detener(); oleada3.RestaurarFondo(); }
        DisparoNave.SuperCarga = false;
        EstadisticasPartida.Reiniciar();
        if (tienda != null) tienda.Ocultar();
        if (HabilidadNave.Instancia != null)
        {
            HabilidadNave.Instancia.Cancelar();
            // Partida nueva: sin chatarra ni habilidad. (Al saltar a otras partes para probar, se conservan.)
            if (parte == Parte.Oleada1) { HabilidadNave.Instancia.Reiniciar(); Economia.Reiniciar(); }
        }

        // Si la nave estaba destruida, vuelve con las vidas iniciales
        VidaNave nave = VidaNave.Buscar();
        if (nave != null && (!nave.gameObject.activeSelf || (parte == Parte.Oleada1 && nave.Vidas != nave.VidasMaximas))) nave.Revivir(nave.VidasMaximas, nave.transform.position);
        RadiacionNave radiacion = FindFirstObjectByType<RadiacionNave>();
        if (radiacion != null) { radiacion.Activa = false; radiacion.Reiniciar(); }

        // Primero todo al estado inicial, luego se coloca el fondo que toca
        if (transicion != null) transicion.Reiniciar();
        if (transicion2 != null) transicion2.Reiniciar();
        if (fondo >= Parte.Oleada2 && transicion != null) transicion.PonerFondoFinal();
        if (fondo >= Parte.Oleada3 && transicion2 != null) transicion2.PonerFondoFinal();

        LimpiarPantalla();
        Time.timeScale = 1f;
        StartCoroutine(Partida(parte));
    }

    private IEnumerator Partida(Parte desde)
    {
        yield return null; // un fotograma: que el resto de scripts hayan hecho su Start (límites de pantalla, etc.)

        bool soloJefe1 = desde == Parte.JefeHermanos;
        if (soloJefe1) desde = Parte.Oleada1;

        // Partida nueva: elegir 1 o 2 jugadores. Al saltar a otra parte (F2...F8) se mantiene el modo.
        if (dosJugadores != null)
        {
            if (desde == Parte.Oleada1 && !soloJefe1) yield return dosJugadores.ElegirModo();
            else dosJugadores.AplicarModo();
        }

        // Entrada a la partida: la cámara se acerca y cuenta atrás
        if (desde == Parte.Oleada1 && !soloJefe1) yield return CuentaAtras.Oleada("OLEADA 1", "La tormenta de anomalías");

        if (desde <= Parte.Oleada1)
        {
            ParteActual = Parte.Oleada1;
            EnCombate = true;
            if (!soloJefe1 && oleada1 != null) yield return oleada1.StartCoroutine(oleada1.Minuto1());

            // Jefe: los Hermanos Trasto
            if (jefeOleada1 != null)
            {
                enJefe1 = true;
                yield return jefeOleada1.Combate();
                enJefe1 = false;
                if (aviso != null) aviso.Mostrar("¡OLEADA 1 SUPERADA!", "Los Hermanos Trasto huyen... ¡por ahora!");
            }
            EnCombate = false;

            // El mercader: aquí se compra la habilidad
            if (tienda != null) { yield return new WaitForSeconds(2.5f); yield return tienda.Abrir(1); }
        }

        if (desde <= Parte.Transicion && transicion != null)
        {
            ParteActual = Parte.Transicion;
            // Si venimos de la oleada 1, el aviso ya ha salido
            yield return transicion.StartCoroutine(transicion.Ejecutar(desde == Parte.Transicion));
        }

        if (desde <= Parte.Oleada2 && oleada2 != null)
        {
            ParteActual = Parte.Oleada2;
            EnCombate = true;
            yield return oleada2.StartCoroutine(oleada2.Oleada());
            EnCombate = false;
            // El mercader otra vez: aquí se puede cambiar de habilidad
            if (tienda != null) { yield return new WaitForSeconds(2.5f); yield return tienda.Abrir(2); }
        }

        if (desde <= Parte.Transicion2 && transicion2 != null)
        {
            ParteActual = Parte.Transicion2;
            // Si venimos de la oleada 2, el aviso de "superada" ya lo ha sacado GestorOleada2
            yield return transicion2.StartCoroutine(transicion2.Ejecutar(desde == Parte.Transicion2));
        }

        ParteActual = Parte.Oleada3;
        if (oleada3 != null)
        {
            EnCombate = true;
            // Si venimos de la transición, el aviso "OLEADA 3" ya ha salido
            yield return oleada3.StartCoroutine(oleada3.Oleada(desde == Parte.Oleada3));
            EnCombate = false;
        }
        else if (aviso != null)
        {
            aviso.Mostrar("OLEADA 3", "El último muro · en construcción");
        }
    }

    // Quita todo lo que haya en pantalla al saltar de una parte a otra
    private void LimpiarPantalla()
    {
        Destruir<Asteroide>();
        Destruir<VigiaLaser>();
        Destruir<Escupidor>();
        Destruir<MinaRisuena>();
        Destruir<Cometa>();
        Destruir<BalaEnemiga>();
        Destruir<PremioVida>();
        Destruir<AvisoEntrada>();
        Destruir<OndaExplosion>();
        Destruir<BurbujaMutante>();
        Destruir<GusanoAcido>();
        Destruir<MedusaRadiactiva>();
        Destruir<SerpienteMutante>();
        Destruir<SegmentoSerpiente>();
        Destruir<ZonaToxica>();
        Destruir<BalaAcida>();
        Destruir<JefeRadon>();
        Destruir<CazaDron>();
        Destruir<JaulaEspecimen>();
        Destruir<RayoTractor>();
        Destruir<MisilGuiado>();
        Destruir<CelulaEnergia>();
        Destruir<SuperDisparo>();
        Destruir<JefeRecolector>();
        Destruir<Chatarra>();
        Destruir<HermanoAlien>();
        Destruir<Petardo>();
        Destruir<Bocadillo>();
    }

    private static void Destruir<T>() where T : Component
    {
        foreach (T obj in FindObjectsByType<T>(FindObjectsSortMode.None)) Destroy(obj.gameObject);
    }
}

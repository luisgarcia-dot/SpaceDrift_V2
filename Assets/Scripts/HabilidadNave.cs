using System;
using UnityEngine;
using UnityEngine.InputSystem;

public enum TipoHabilidad { Ninguna, Inmunidad, Furia, CamaraLenta }

// La habilidad que lleva la nave (solo una). Se compra al mercader entre oleadas.
//  - Se CARGA acertando disparos y destruyendo enemigos (más cuanto más vale el enemigo).
//  - Con la barra llena, se usa con la tecla E.
//   INMUNIDAD    → no recibes daño durante unos segundos (burbuja azul).
//   FURIA        → tus disparos quitan un % más durante unos segundos (balas rojas).
//   CÁMARA LENTA → todo va a cámara lenta menos tú (tu nave y tus balas van a velocidad normal).
// Nivel 2 (mejora del mercader): dura más y es más fuerte.
[RequireComponent(typeof(VidaNave))]
public class HabilidadNave : MonoBehaviour
{
    public static HabilidadNave Instancia { get; private set; }

    // Los leen otros scripts mientras la habilidad está activa
    public static float MultiplicadorDanyo { get; private set; } = 1f;
    public static float CompensacionTiempo { get; private set; } = 1f;

    public event Action AlActivar;

    [Header("Recarga")]
    [SerializeField] private float cargaPorAcierto = 0.03f;
    [Tooltip("Carga al destruir algo = puntos / este valor (con mínimo y máximo).")]
    [SerializeField] private float puntosParaCargaCompleta = 500f;
    [SerializeField] private float cargaMinimaPorEnemigo = 0.04f;
    [SerializeField] private float cargaMaximaPorEnemigo = 0.25f;

    public TipoHabilidad Tipo { get; private set; } = TipoHabilidad.Ninguna;
    public int Nivel { get; private set; } = 1;
    public float Carga { get; private set; }
    public bool Activa { get; private set; }
    public float Restante { get; private set; }
    public float Duracion => DuracionDe(Tipo, Nivel);
    public bool Lista => Tipo != TipoHabilidad.Ninguna && !Activa && Carga >= 1f;

    private VidaNave vida;
    private float fixedOriginal;
    private SpriteRenderer burbuja;

    // ---------------- DATOS DE CADA HABILIDAD ----------------

    public static string NombreDe(TipoHabilidad t)
    {
        switch (t)
        {
            case TipoHabilidad.Inmunidad: return "INMUNIDAD";
            case TipoHabilidad.Furia: return "FURIA";
            case TipoHabilidad.CamaraLenta: return "CÁMARA LENTA";
            default: return "";
        }
    }

    public static float DuracionDe(TipoHabilidad t, int nivel)
    {
        switch (t)
        {
            case TipoHabilidad.Inmunidad: return nivel >= 2 ? 4.5f : 3f;
            case TipoHabilidad.Furia: return nivel >= 2 ? 7f : 5f;
            case TipoHabilidad.CamaraLenta: return nivel >= 2 ? 4.5f : 3f;
            default: return 0f;
        }
    }

    public static float FuriaDe(int nivel) { return nivel >= 2 ? 2f : 1.5f; }
    public static float EscalaLentaDe(int nivel) { return nivel >= 2 ? 0.3f : 0.4f; }

    public static string DescripcionDe(TipoHabilidad t, int nivel)
    {
        float d = DuracionDe(t, nivel);
        switch (t)
        {
            case TipoHabilidad.Inmunidad: return "Nada te hace daño durante " + d + " s.";
            case TipoHabilidad.Furia: return "Tus disparos quitan un " + Mathf.RoundToInt((FuriaDe(nivel) - 1f) * 100f) + " % más durante " + d + " s.";
            case TipoHabilidad.CamaraLenta: return "Todo va a cámara lenta menos tú durante " + d + " s.";
            default: return "";
        }
    }

    // ---------------- CICLO ----------------

    private void Awake()
    {
        Instancia = this;
        vida = GetComponent<VidaNave>();
        fixedOriginal = Time.fixedDeltaTime;
        burbuja = SpritesRuntime.Hijo(transform, "BurbujaInmunidad", SpritesRuntime.CirculoSuave(), new Color(0.35f, 0.85f, 1f, 0f), 2.8f, 60, -0.5f);
    }

    private void OnEnable()
    {
        EventosJuego.AlAcertar += AlAcertar;
        EventosJuego.AlDerrotarEnemigo += AlDerrotar;
        Asteroide.AlDestruirse += AlRomperAsteroide;
    }

    private void OnDisable()
    {
        EventosJuego.AlAcertar -= AlAcertar;
        EventosJuego.AlDerrotarEnemigo -= AlDerrotar;
        Asteroide.AlDestruirse -= AlRomperAsteroide;
        Cancelar(); // si la nave muere en plena habilidad, se acaba
    }

    private void Update()
    {
        bool interrumpido = PresentadorEnemigos.Activo || TiendaMercader.Abierta;

        if (!Activa)
        {
            // E (en 2 jugadores también el clic derecho de la nave 2)
            if (Lista && !interrumpido && Time.timeScale > 0f && ModoJuego.HabilidadPulsada())
                Activar();
            return;
        }

        if (!interrumpido) Restante -= Time.unscaledDeltaTime;

        switch (Tipo)
        {
            case TipoHabilidad.Inmunidad:
                vida.Inmune = true;
                float aviso = Restante < 0.8f ? (Mathf.FloorToInt(Restante / 0.08f) % 2 == 0 ? 1f : 0.3f) : 1f; // parpadea al acabarse
                Oleada3Util.Alfa(burbuja, (0.45f + 0.1f * Mathf.Sin(Time.unscaledTime * 10f)) * aviso);
                break;

            case TipoHabilidad.Furia:
                MultiplicadorDanyo = FuriaDe(Nivel);
                break;

            case TipoHabilidad.CamaraLenta:
                if (interrumpido || Time.timeScale <= 0f) { CompensacionTiempo = 1f; Time.fixedDeltaTime = fixedOriginal; }
                else
                {
                    float escala = EscalaLentaDe(Nivel);
                    Time.timeScale = escala;
                    Time.fixedDeltaTime = fixedOriginal * escala;
                    CompensacionTiempo = 1f / escala;
                }
                break;
        }

        if (Restante <= 0f) Cancelar();
    }

    private void Activar()
    {
        Activa = true;
        Carga = 0f;
        Restante = Duracion;
        AlActivar?.Invoke();
    }

    // Termina la habilidad activa y deja todo normal
    public void Cancelar()
    {
        bool eraLenta = Activa && Tipo == TipoHabilidad.CamaraLenta;
        Activa = false;
        Restante = 0f;
        if (vida != null) vida.Inmune = false;
        Oleada3Util.Alfa(burbuja, 0f);
        MultiplicadorDanyo = 1f;
        CompensacionTiempo = 1f;
        if (fixedOriginal > 0f) Time.fixedDeltaTime = fixedOriginal;
        if (eraLenta && Time.timeScale > 0f && !PresentadorEnemigos.Activo && !TiendaMercader.Abierta) Time.timeScale = 1f;
    }

    // ---------------- TIENDA ----------------

    public void Equipar(TipoHabilidad nueva)
    {
        Cancelar();
        Tipo = nueva;
        Nivel = 1;
        Carga = 0.5f; // empieza a medias para poder probarla pronto
    }

    public void Mejorar()
    {
        if (Tipo != TipoHabilidad.Ninguna) Nivel = 2;
    }

    public void Reiniciar()
    {
        Cancelar();
        Tipo = TipoHabilidad.Ninguna;
        Nivel = 1;
        Carga = 0f;
    }

    // ---------------- RECARGA ----------------

    private void Cargar(float cantidad)
    {
        if (Tipo == TipoHabilidad.Ninguna || Activa) return;
        Carga = Mathf.Clamp01(Carga + cantidad);
    }

    private void AlAcertar() { Cargar(cargaPorAcierto); }

    private void AlDerrotar(Vector3 pos, int puntos)
    {
        Cargar(Mathf.Clamp(puntos / puntosParaCargaCompleta, cargaMinimaPorEnemigo, cargaMaximaPorEnemigo));
    }

    private void AlRomperAsteroide(Asteroide a)
    {
        if (a != null) AlDerrotar(a.transform.position, a.Puntos);
    }

    private void OnDestroy()
    {
        if (Instancia == this) Instancia = null;
    }
}

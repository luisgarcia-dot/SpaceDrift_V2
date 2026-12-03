using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Tienda de TRAPO, EL CHATARRERO. Sale entre oleadas con el juego en pausa.
//  - Tienda 1 (tras la oleada 1): compras tu habilidad (solo una).
//  - Tienda 2 (tras la oleada 2): puedes CAMBIARLA por otra (vuelve a nivel 1).
//  - En las dos: vidas y mejorar tu habilidad a nivel 2.
public class TiendaMercader : MonoBehaviour
{
    public static bool Abierta { get; private set; }

    [Header("Interfaz")]
    [SerializeField] private CanvasGroup grupo;
    [SerializeField] private RectTransform retrato;
    [SerializeField] private MercaderAnimado animado;
    [SerializeField] private TMP_Text bocadillo;
    [SerializeField] private TMP_Text textoChatarra;
    [SerializeField] private Button botonContinuar;
    [SerializeField] private TarjetaTienda[] tarjetas;

    [Header("Precios (chatarra)")]
    [SerializeField] private int precioHabilidad = 100;
    [SerializeField] private int precioVida = 50;
    [SerializeField] private int precioMejora = 150;

    [Header("Colores")]
    [SerializeField] private Color colorPrecio = new Color(0.95f, 0.76f, 0.19f);
    [SerializeField] private Color colorCaro = new Color(1f, 0.35f, 0.35f);
    [SerializeField] private Color colorEquipada = new Color(0.25f, 0.55f, 0.35f, 1f);

    private int numero;
    private bool cerrar;
    private Coroutine rutinaHablar;
    private Vector2 posRetrato;
    private VidaNave nave;

    private HabilidadNave Hab => HabilidadNave.Instancia;

    private void Awake()
    {
        if (retrato != null) posRetrato = retrato.anchoredPosition;
        foreach (TarjetaTienda t in tarjetas)
        {
            TarjetaTienda tarjeta = t;
            if (tarjeta != null && tarjeta.boton != null) tarjeta.boton.onClick.AddListener(() => Comprar(tarjeta.producto));
        }
        if (botonContinuar != null) botonContinuar.onClick.AddListener(() => cerrar = true);
        Ocultar();
    }

    // Abre la tienda y espera hasta que el jugador pulse CONTINUAR
    public IEnumerator Abrir(int numeroTienda)
    {
        numero = numeroTienda;
        nave = Oleada3Util.Nave();
        cerrar = false;
        Abierta = true;
        Time.timeScale = 0f;
        if (grupo != null) { grupo.interactable = true; grupo.blocksRaycasts = true; }
        Refrescar();
        if (animado != null) animado.Entrar();
        Decir(numero <= 1
            ? "¿Has zurrado a mis sobrinos, los Trasto? Bah, se lo merecían. Soy Trapo: dame chatarra y te doy un truco... pero solo UNO."
            : "¡Sigues vivo! Si tu truco no te convence, te lo cambio. Por un precio, claro.");

        for (float t = 0f; t < 0.3f; t += Time.unscaledDeltaTime)
        {
            if (grupo != null) grupo.alpha = t / 0.3f;
            yield return null;
        }
        if (grupo != null) grupo.alpha = 1f;

        while (!cerrar)
        {
            if (retrato != null && animado == null) // sin animación por piezas: solo se balancea
                retrato.anchoredPosition = posRetrato + new Vector2(0f, Mathf.Sin(Time.unscaledTime * 2f) * 8f);
            yield return null;
        }

        for (float t = 0f; t < 0.25f; t += Time.unscaledDeltaTime)
        {
            if (grupo != null) grupo.alpha = 1f - t / 0.25f;
            yield return null;
        }
        Ocultar();
        Time.timeScale = 1f;

        if (Hab != null && Hab.Tipo != TipoHabilidad.Ninguna && nave != null)
            PresentadorEnemigos.Presentar("habilidad", nave.transform, "TU HABILIDAD: " + HabilidadNave.NombreDe(Hab.Tipo),
                "Se carga acertando disparos y destruyendo enemigos.\nCon la barra llena (abajo a la izquierda), pulsa E.", 150f);
    }

    // Cierra sin animación (al saltar de parte con las F)
    public void Ocultar()
    {
        if (rutinaHablar != null) { StopCoroutine(rutinaHablar); rutinaHablar = null; }
        if (animado != null) animado.Hablar(false);
        Abierta = false;
        if (grupo == null) return;
        grupo.alpha = 0f;
        grupo.interactable = false;
        grupo.blocksRaycasts = false;
    }

    // ---------------- COMPRAS ----------------

    private void Comprar(TarjetaTienda.Producto p)
    {
        if (Hab == null) return;
        switch (p)
        {
            case TarjetaTienda.Producto.Inmunidad: ComprarHabilidad(TipoHabilidad.Inmunidad); break;
            case TarjetaTienda.Producto.Furia: ComprarHabilidad(TipoHabilidad.Furia); break;
            case TarjetaTienda.Producto.CamaraLenta: ComprarHabilidad(TipoHabilidad.CamaraLenta); break;

            case TarjetaTienda.Producto.Vida:
                if (nave == null) break;
                if (Economia.Chatarra < precioVida) { SinDinero(); break; }
                if (!nave.Curar(1)) { Decir("¡No te caben más corazones, glotón!"); Reaccion(false); break; }
                Economia.Gastar(precioVida);
                Reaccion(true);
                Decir("Un corazón de segunda mano. Late casi como nuevo.");
                break;

            case TarjetaTienda.Producto.Mejora:
                if (Hab.Tipo == TipoHabilidad.Ninguna) { Decir("Primero cómprame una habilidad, listillo."); break; }
                if (Hab.Nivel >= 2) { Decir("Esa ya está al máximo. ¡No hay más tuercas que apretar!"); break; }
                if (!Economia.Gastar(precioMejora)) { SinDinero(); break; }
                Hab.Mejorar();
                Reaccion(true);
                Decir("¡Tachán! " + HabilidadNave.NombreDe(Hab.Tipo) + " nivel 2. Dura más y pega más fuerte.");
                break;
        }
        Refrescar();
    }

    private void ComprarHabilidad(TipoHabilidad t)
    {
        if (Hab.Tipo == t) { Decir("Esa ya es tuya."); return; }
        if (Hab.Tipo != TipoHabilidad.Ninguna && numero <= 1) { Decir("Una por cliente. Si quieres cambiarla, vuelve la próxima vez."); return; }
        if (!Economia.Gastar(precioHabilidad)) { SinDinero(); return; }
        bool cambio = Hab.Tipo != TipoHabilidad.Ninguna;
        Hab.Equipar(t);
        Reaccion(true);
        Decir(cambio ? "Cambio hecho. La vieja me la quedo... para piezas." : "¡Buena elección! Cárgala a base de tiros y pulsa E.");
    }

    private void SinDinero() { Decir("Sin chatarra no hay trato, piloto."); Reaccion(false); }

    private void Reaccion(bool contento) { if (animado != null) animado.Reaccionar(contento); }

    // ---------------- INTERFAZ ----------------

    private void Refrescar()
    {
        if (textoChatarra != null) textoChatarra.text = Economia.Chatarra.ToString();
        if (Hab == null) return;

        foreach (TarjetaTienda t in tarjetas)
        {
            if (t == null) continue;
            int precio = 0;
            string boton = "COMPRAR";
            bool activo = true, equipada = false;

            switch (t.producto)
            {
                case TarjetaTienda.Producto.Inmunidad:
                case TarjetaTienda.Producto.Furia:
                case TarjetaTienda.Producto.CamaraLenta:
                    TipoHabilidad tipo = Tipo(t.producto);
                    int nivelMostrado = Hab.Tipo == tipo ? Hab.Nivel : 1;
                    Poner(t.titulo, HabilidadNave.NombreDe(tipo) + (Hab.Tipo == tipo && Hab.Nivel >= 2 ? " II" : ""));
                    Poner(t.descripcion, HabilidadNave.DescripcionDe(tipo, nivelMostrado));
                    precio = precioHabilidad;
                    if (Hab.Tipo == tipo) { boton = "EQUIPADA"; activo = false; equipada = true; }
                    else if (Hab.Tipo != TipoHabilidad.Ninguna) { boton = numero <= 1 ? "SOLO UNA" : "CAMBIAR"; activo = numero > 1; }
                    break;

                case TarjetaTienda.Producto.Vida:
                    Poner(t.titulo, "CORAZÓN");
                    Poner(t.descripcion, "Una vida más para el camino.");
                    precio = precioVida;
                    break;

                case TarjetaTienda.Producto.Mejora:
                    precio = precioMejora;
                    if (Hab.Tipo == TipoHabilidad.Ninguna)
                    {
                        Poner(t.titulo, "MEJORA");
                        Poner(t.descripcion, "Sube tu habilidad a nivel 2. (Compra antes una.)");
                        activo = false;
                    }
                    else if (Hab.Nivel >= 2)
                    {
                        Poner(t.titulo, "MEJORA");
                        Poner(t.descripcion, HabilidadNave.NombreDe(Hab.Tipo) + " ya está al máximo.");
                        boton = "AL MÁXIMO"; activo = false; equipada = true;
                    }
                    else
                    {
                        Poner(t.titulo, HabilidadNave.NombreDe(Hab.Tipo) + " II");
                        Poner(t.descripcion, HabilidadNave.DescripcionDe(Hab.Tipo, 2));
                    }
                    break;
            }

            if (t.precio != null)
            {
                t.precio.text = equipada ? "-" : precio.ToString();
                t.precio.color = Economia.Chatarra >= precio ? colorPrecio : colorCaro;
            }
            if (t.textoBoton != null) t.textoBoton.text = boton;
            if (t.boton != null)
            {
                t.boton.interactable = activo;
                Image img = t.boton.GetComponent<Image>();
                if (img != null) img.color = equipada ? colorEquipada : (activo ? colorPrecio : new Color(0.35f, 0.3f, 0.4f, 1f));
            }
        }
    }

    private static TipoHabilidad Tipo(TarjetaTienda.Producto p)
    {
        switch (p)
        {
            case TarjetaTienda.Producto.Inmunidad: return TipoHabilidad.Inmunidad;
            case TarjetaTienda.Producto.Furia: return TipoHabilidad.Furia;
            case TarjetaTienda.Producto.CamaraLenta: return TipoHabilidad.CamaraLenta;
            default: return TipoHabilidad.Ninguna;
        }
    }

    private static void Poner(TMP_Text t, string s) { if (t != null) t.text = s; }

    private void Decir(string frase)
    {
        if (bocadillo == null) return;
        if (rutinaHablar != null) StopCoroutine(rutinaHablar);
        rutinaHablar = StartCoroutine(Hablar(frase));
    }

    private IEnumerator Hablar(string frase)
    {
        if (animado != null) animado.Hablar(true);
        bocadillo.text = frase;
        bocadillo.maxVisibleCharacters = 0;
        bocadillo.ForceMeshUpdate();
        int total = bocadillo.textInfo.characterCount;
        for (int i = 1; i <= total; i++)
        {
            bocadillo.maxVisibleCharacters = i;
            yield return new WaitForSecondsRealtime(0.022f);
        }
        if (animado != null) animado.Hablar(false);
        rutinaHablar = null;
    }
}

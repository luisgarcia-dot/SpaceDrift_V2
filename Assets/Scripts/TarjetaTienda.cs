using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Una tarjeta de producto de la tienda (la rellena TiendaMercader).
public class TarjetaTienda : MonoBehaviour
{
    public enum Producto { Inmunidad, Furia, CamaraLenta, Vida, Mejora }

    public Producto producto;
    public Image fondo;
    public Image icono;
    public TMP_Text titulo;
    public TMP_Text descripcion;
    public TMP_Text precio;
    public Button boton;
    public TMP_Text textoBoton;
}

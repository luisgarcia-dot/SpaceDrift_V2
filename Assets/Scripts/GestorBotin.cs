using UnityEngine;

// Escucha cuándo muere un enemigo (o se rompe un asteroide) y suelta chatarra en ese sitio.
// Cuantos más puntos vale el enemigo, más piezas suelta; los jefes sueltan un montón.
public class GestorBotin : MonoBehaviour
{
    [SerializeField] private Sprite spriteChatarra;
    [SerializeField] private float tamanyo = 0.45f;
    [SerializeField] private float puntosPorPieza = 25f;
    [SerializeField] private int piezasMaximas = 5;
    [SerializeField] private int piezasJefe = 20;
    [SerializeField] private int valorPiezaJefe = 3;
    [Tooltip("Para no llenar la pantalla: a partir de aquí no suelta más.")]
    [SerializeField] private int limiteEnPantalla = 80;

    private bool presentada;

    private void OnEnable()
    {
        EventosJuego.AlDerrotarEnemigo += AlDerrotar;
        Asteroide.AlDestruirse += AlRomperAsteroide;
    }

    private void OnDisable()
    {
        EventosJuego.AlDerrotarEnemigo -= AlDerrotar;
        Asteroide.AlDestruirse -= AlRomperAsteroide;
    }

    private void AlRomperAsteroide(Asteroide a)
    {
        if (a != null) AlDerrotar(a.transform.position, a.Puntos);
    }

    private void AlDerrotar(Vector3 pos, int puntos)
    {
        bool jefe = puntos >= 1000;
        int piezas = jefe ? piezasJefe : Mathf.Clamp(Mathf.RoundToInt(puntos / puntosPorPieza), 1, piezasMaximas);
        int valor = jefe ? valorPiezaJefe : 1;
        pos = Oleada3Util.EnPlano(pos);

        for (int i = 0; i < piezas && Chatarra.Activas < limiteEnPantalla; i++)
        {
            Chatarra c = Chatarra.Crear(spriteChatarra, pos, valor, jefe ? tamanyo * 1.4f : tamanyo);
            if (!presentada)
            {
                presentada = true;
                PresentadorEnemigos.Presentar("chatarra", c.transform, "CHATARRA",
                    "Los enemigos sueltan piezas: acércate y se irán hacia ti.\nEl mercader las acepta como pago entre oleadas.", 110f);
            }
        }
    }
}

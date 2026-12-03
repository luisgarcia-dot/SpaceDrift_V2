using UnityEngine;

// Datos de la partida para la pantalla de resultados: tiempo, disparos, aciertos y puntos.
public static class EstadisticasPartida
{
    public static int Disparos { get; set; }
    public static int Aciertos { get; set; }
    public static int Puntos { get; private set; }
    public static float Inicio { get; private set; }

    private static bool escuchando;

    public static float Tiempo => Time.time - Inicio;
    public static float Precision => Disparos > 0 ? Mathf.Clamp01(Aciertos / (float)Disparos) : 0f;

    public static void Reiniciar()
    {
        if (!escuchando)
        {
            EventosJuego.AlGanarPuntos += p => Puntos += p;
            escuchando = true;
        }
        Disparos = 0;
        Aciertos = 0;
        Puntos = 0;
        Inicio = Time.time;
    }
}

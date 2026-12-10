using System;

// Chatarra que lleva el jugador (la moneda de la tienda del mercader).
public static class Economia
{
    public static event Action<int> AlCambiar; // total actual

    public static int Chatarra { get; private set; }

    public static void Sumar(int cantidad)
    {
        if (cantidad <= 0) return;
        Chatarra += cantidad;
        AlCambiar?.Invoke(Chatarra);
    }

    // Devuelve false (y no gasta nada) si no hay suficiente
    public static bool Gastar(int cantidad)
    {
        if (cantidad > Chatarra) return false;
        Chatarra -= cantidad;
        AlCambiar?.Invoke(Chatarra);
        return true;
    }

    public static void Reiniciar()
    {
        Chatarra = 0;
        AlCambiar?.Invoke(Chatarra);
    }
}

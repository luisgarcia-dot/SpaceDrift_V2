using System;
using UnityEngine;

// Eventos globales del juego (puntuación, enemigos derrotados, aciertos...)
public static class EventosJuego
{
    public static event Action<int> AlGanarPuntos;
    // Un enemigo ha muerto en 'posicion' y valía 'puntos' (para soltar chatarra y cargar la habilidad)
    public static event Action<Vector3, int> AlDerrotarEnemigo;
    // Un disparo de la nave ha dado a algo
    public static event Action AlAcertar;

    public static void SumarPuntos(int puntos)
    {
        AlGanarPuntos?.Invoke(puntos);
    }

    // Para enemigos derrotados: además de los puntos, avisa de dónde ha muerto
    public static void SumarPuntos(int puntos, Vector3 posicion)
    {
        AlGanarPuntos?.Invoke(puntos);
        AlDerrotarEnemigo?.Invoke(posicion, puntos);
    }

    public static void Acierto()
    {
        AlAcertar?.Invoke();
    }
}

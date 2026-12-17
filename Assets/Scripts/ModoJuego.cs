using System;
using UnityEngine;
using UnityEngine.InputSystem;

// Modo de juego: 1 jugador o 2 jugadores (dos naves) en el mismo ordenador.
//  - 1 jugador: WASD mueve, el ratón apunta y dispara, E activa la habilidad.
//  - 2 jugadores:
//      NAVE 1 (azul):    WASD mueve, ESPACIO dispara hacia donde mira (mantener = disparo potente), E habilidad.
//      NAVE 2 (naranja): FLECHAS mueve, el RATÓN apunta, CLIC IZQUIERDO dispara (mantener = disparo potente),
//                        CLIC DERECHO habilidad.
// Se guarda entre partidas (PlayerPrefs).
public static class ModoJuego
{
    public static event Action AlCambiar;

    // El modo ya se ha elegido en el menú de inicio: la partida no vuelve a preguntar
    public static bool ElegidoEnMenu;

    private const string Clave = "SpaceDrift_DosJugadores";
    private static bool cargado, dos;

    public static bool DosJugadores
    {
        get
        {
            if (!cargado) { dos = PlayerPrefs.GetInt(Clave, 0) == 1; cargado = true; }
            return dos;
        }
        set
        {
            cargado = true;
            if (dos == value) return;
            dos = value;
            PlayerPrefs.SetInt(Clave, value ? 1 : 0);
            AlCambiar?.Invoke();
        }
    }

    // Dirección de WASD (cero si no se pulsa nada)
    public static Vector2 DireccionWASD()
    {
        Keyboard k = Keyboard.current;
        if (k == null) return Vector2.zero;
        Vector2 d = Vector2.zero;
        if (k.wKey.isPressed) d.y += 1f;
        if (k.sKey.isPressed) d.y -= 1f;
        if (k.aKey.isPressed) d.x -= 1f;
        if (k.dKey.isPressed) d.x += 1f;
        return d.sqrMagnitude > 0f ? d.normalized : Vector2.zero;
    }

    // Dirección de las flechas (nave 2)
    public static Vector2 DireccionFlechas()
    {
        Keyboard k = Keyboard.current;
        if (k == null) return Vector2.zero;
        Vector2 d = Vector2.zero;
        if (k.upArrowKey.isPressed) d.y += 1f;
        if (k.downArrowKey.isPressed) d.y -= 1f;
        if (k.leftArrowKey.isPressed) d.x -= 1f;
        if (k.rightArrowKey.isPressed) d.x += 1f;
        return d.sqrMagnitude > 0f ? d.normalized : Vector2.zero;
    }

    // Habilidad: E (en 2 jugadores también el clic derecho de la nave 2)
    public static bool HabilidadPulsada()
    {
        Keyboard k = Keyboard.current;
        if (k != null && k.eKey.wasPressedThisFrame) return true;
        return DosJugadores && Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame;
    }
}

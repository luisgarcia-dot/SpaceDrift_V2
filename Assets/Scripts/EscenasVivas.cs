using UnityEngine;
using UnityEngine.SceneManagement;

// Añade solo, al cargar cada escena, lo que la "da vida" (sin tener que tocar las escenas a mano):
//  - PantallaInicio   → MenuVivo   (animaciones, fondo con movimiento, selector 1/2 jugadores, instrucciones)
//  - EscenaAjustes    → AjustesVivo (los sliders de volumen y la pantalla completa funcionan)
//  - ProyectoGuardado → LoreAnimado (el lore contado frase a frase)
public static class EscenasVivas
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Iniciar()
    {
        SceneManager.sceneLoaded -= AlCargar;
        SceneManager.sceneLoaded += AlCargar;
    }

    private static void AlCargar(Scene escena, LoadSceneMode modo)
    {
        AjustesJuego.Aplicar();
        switch (escena.name)
        {
            case "PantallaInicio": new GameObject("MenuVivo").AddComponent<MenuVivo>(); break;
            case "EscenaAjustes": new GameObject("AjustesVivo").AddComponent<AjustesVivo>(); break;
            case "ProyectoGuardado": new GameObject("LoreAnimado").AddComponent<LoreAnimado>(); break;
        }
    }
}

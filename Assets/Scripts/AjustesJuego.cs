using UnityEngine;

// Ajustes que se guardan entre partidas: volumen de la música, volumen de los sonidos y pantalla completa.
//  - El volumen de los sonidos es el general (AudioListener).
//  - La música: cualquier AudioSource cuyo objeto se llame "Musica..." usa este volumen.
public static class AjustesJuego
{
    private const string ClaveMusica = "SpaceDrift_Musica";
    private const string ClaveSonido = "SpaceDrift_Sonido";
    private const string ClavePantalla = "SpaceDrift_PantallaCompleta";

    public static float Musica
    {
        get => PlayerPrefs.GetFloat(ClaveMusica, 1f);
        set { PlayerPrefs.SetFloat(ClaveMusica, Mathf.Clamp01(value)); Aplicar(); }
    }

    public static float Sonido
    {
        get => PlayerPrefs.GetFloat(ClaveSonido, 1f);
        set { PlayerPrefs.SetFloat(ClaveSonido, Mathf.Clamp01(value)); Aplicar(); }
    }

    public static bool PantallaCompleta
    {
        get => PlayerPrefs.GetInt(ClavePantalla, Screen.fullScreen ? 1 : 0) == 1;
        set { PlayerPrefs.SetInt(ClavePantalla, value ? 1 : 0); Screen.fullScreen = value; }
    }

    public static void Aplicar()
    {
        AudioListener.volume = Sonido;
        foreach (AudioSource a in Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
            if (a.gameObject.name.StartsWith("Musica")) a.volume = Musica;
    }
}

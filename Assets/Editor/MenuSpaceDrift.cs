using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Menú SpaceDrift (arriba en Unity), limpio y con lo que se usa a diario:
//  - Jugar desde: el menú de inicio (todo el recorrido: menú → lore → partida) o directamente la oleada 1, 2 o 3.
//  - Modificar texto lore: el texto del prólogo (Assets/Resources/LoreTexto.txt).
//  - Modificar diálogos del lore: el guion de la cinemática (Assets/Resources/Lore.txt).
//  - Abrir escena: menú de inicio, lore, partida y ajustes.
//  - Montar / reparar todo: Build Settings, botones del menú y de ajustes, lore y modo 2 jugadores.
//  - Probar: enseñar la pantalla de derrota o la final sin tener que jugar hasta ahí (con el juego en marcha).
//  - Borrar datos guardados: modo de juego, volúmenes, lore visto...
// Las animaciones del menú, el lore animado, los ajustes y la cuenta atrás se añaden solas al darle a Play
// (EscenasVivas): no hace falta montarlas.
public static class MenuSpaceDrift
{
    private const string Menu = "Assets/Scenes/PantallaInicio.unity";
    private const string Lore = "Assets/Scenes/ProyectoGuardado.unity";
    private const string Partida = "Assets/Scenes/EscenaOleada1.unity";
    private const string Ajustes = "Assets/Scenes/EscenaAjustes.unity";

    // ----- Jugar -----

    [MenuItem("SpaceDrift/Jugar desde/Menú de inicio", false, 0)]
    public static void JugarDesdeInicio()
    {
        if (EditorApplication.isPlaying) { EditorApplication.isPlaying = false; return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene(Menu, OpenSceneMode.Single);
        EditorApplication.isPlaying = true;
    }

    [MenuItem("SpaceDrift/Jugar desde/Oleada 1", false, 1)] public static void JugarOleada1() { JugarPartida(GestorPartida.Parte.Oleada1); }
    [MenuItem("SpaceDrift/Jugar desde/Oleada 2", false, 2)] public static void JugarOleada2() { JugarPartida(GestorPartida.Parte.Oleada2); }
    [MenuItem("SpaceDrift/Jugar desde/Oleada 3", false, 3)] public static void JugarOleada3() { JugarPartida(GestorPartida.Parte.Oleada3); }

    // Abre la partida y empieza directamente en esa oleada (sin pasar por el menú ni el lore)
    public static void JugarPartida(GestorPartida.Parte desde)
    {
        if (EditorApplication.isPlaying) { EditorApplication.isPlaying = false; return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        PlayerPrefs.SetInt(GestorPartida.ClaveJugarDesde, (int)desde);
        PlayerPrefs.Save();
        EditorSceneManager.OpenScene(Partida, OpenSceneMode.Single);
        EditorApplication.isPlaying = true;
    }

    [MenuItem("SpaceDrift/Jugar desde/Lore (intro)", false, 4)]
    public static void JugarLore()
    {
        if (EditorApplication.isPlaying) { EditorApplication.isPlaying = false; return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene(Lore, OpenSceneMode.Single);
        EditorApplication.isPlaying = true;
    }

    // ----- Lore -----

    private const string ArchivoLore = "Assets/Resources/Lore.txt";

    private const string ArchivoTextoLore = "Assets/Resources/LoreTexto.txt";

    // Abre el texto del prólogo (el que aparece línea a línea sobre negro al empezar la intro)
    [MenuItem("SpaceDrift/Modificar texto lore", false, 30)]
    public static void ModificarTextoLore()
    {
        TextAsset texto = AssetDatabase.LoadAssetAtPath<TextAsset>(ArchivoTextoLore);
        if (texto == null) { EditorUtility.DisplayDialog("SpaceDrift", "No se encuentra " + ArchivoTextoLore + ".", "Vale"); return; }
        Selection.activeObject = texto;
        EditorGUIUtility.PingObject(texto);
        AssetDatabase.OpenAsset(texto);
        EditorUtility.DisplayDialog("SpaceDrift · Texto del lore",
            "Se ha abierto LoreTexto.txt (el prólogo de la intro).\n\n" +
            "· Cada línea del archivo es una línea en pantalla.\n· Una línea en blanco separa las estrofas.\n" +
            "· *Centella* sale en azul y ~anomalías~ en morado.\n\n" +
            "Guarda y prueba con SpaceDrift → Jugar desde → Lore (intro).", "Vale");
    }

    // Abre el guion de la intro para cambiar frases, quién las dice y lo que pasa en pantalla
    [MenuItem("SpaceDrift/Modificar diálogos del lore", false, 31)]
    public static void ModificarLore()
    {
        TextAsset lore = AssetDatabase.LoadAssetAtPath<TextAsset>(ArchivoLore);
        if (lore == null)
        {
            EditorUtility.DisplayDialog("SpaceDrift", "No se encuentra " + ArchivoLore + ".", "Vale");
            return;
        }
        Selection.activeObject = lore;
        EditorGUIUtility.PingObject(lore);
        AssetDatabase.OpenAsset(lore);
        EditorUtility.DisplayDialog("SpaceDrift · Lore",
            "Se ha abierto Lore.txt.\n\nCada línea es una frase:  QUIEN | texto | efectos | pausa\n" +
            "(arriba del archivo tienes la lista de personajes y efectos).\n\n" +
            "Guarda el archivo y prueba con SpaceDrift → Jugar desde → Lore (intro).", "Vale");
    }

    // ----- Abrir escenas -----

    [MenuItem("SpaceDrift/Abrir escena/Menú de inicio", false, 20)] public static void AbrirMenu() { Abrir(Menu); }
    [MenuItem("SpaceDrift/Abrir escena/Lore", false, 21)] public static void AbrirLore() { Abrir(Lore); }
    [MenuItem("SpaceDrift/Abrir escena/Partida (oleadas)", false, 22)] public static void AbrirPartida() { Abrir(Partida); }
    [MenuItem("SpaceDrift/Abrir escena/Ajustes", false, 23)] public static void AbrirAjustes() { Abrir(Ajustes); }

    private static void Abrir(string ruta)
    {
        if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ruta, OpenSceneMode.Single);
    }

    // ----- Montar / reparar -----

    [MenuItem("SpaceDrift/Montar o reparar todo", false, 40)]
    public static void MontarTodo()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("SpaceDrift", "Para de jugar antes de montar.", "Vale"); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        string antes = SceneManager.GetActiveScene().path;
        List<string> hecho = new List<string>();

        // 1) Build Settings: menú, lore, partida y ajustes (el resto se queda, desactivado)
        List<EditorBuildSettingsScene> lista = new List<EditorBuildSettingsScene>
        {
            new EditorBuildSettingsScene(Menu, true), new EditorBuildSettingsScene(Lore, true),
            new EditorBuildSettingsScene(Partida, true), new EditorBuildSettingsScene(Ajustes, true),
        };
        foreach (EditorBuildSettingsScene e in EditorBuildSettings.scenes)
            if (e.path != Menu && e.path != Lore && e.path != Partida && e.path != Ajustes) lista.Add(new EditorBuildSettingsScene(e.path, false));
        EditorBuildSettings.scenes = lista.ToArray();
        hecho.Add("Build Settings (menú → lore → partida → ajustes)");

        // Nave de Luis en la intro y el menú de inicio
        EnlazarRecursos.Enlazar(true);
        hecho.Add("Nave de Luis en la intro y el menú");

        // 2) Botones del menú y de ajustes
        hecho.Add("Menú de inicio: " + ConectarBotones(Menu) + " botones");
        hecho.Add("Ajustes: " + ConectarBotones(Ajustes) + " botones");

        // 3) Lore
        Scene lore = EditorSceneManager.OpenScene(Lore, OpenSceneMode.Single);
        if (Object.FindAnyObjectByType<ContinuarLore>() == null) new GameObject("ContinuarLore").AddComponent<ContinuarLore>();
        EditorSceneManager.SaveScene(lore);
        hecho.Add("Lore");

        // 4) Partida: modo 2 jugadores conectado al GestorPartida
        Scene partida = EditorSceneManager.OpenScene(Partida, OpenSceneMode.Single);
        GestorPartida gp = Object.FindAnyObjectByType<GestorPartida>();
        if (gp != null)
        {
            GestorDosJugadores dos = Object.FindAnyObjectByType<GestorDosJugadores>();
            if (dos == null) dos = new GameObject("GestorDosJugadores").AddComponent<GestorDosJugadores>();
            SerializedObject so = new SerializedObject(gp);
            SerializedProperty p = so.FindProperty("dosJugadores");
            if (p != null) { p.objectReferenceValue = dos; so.ApplyModifiedPropertiesWithoutUndo(); }
            EditorSceneManager.MarkSceneDirty(partida);
            EditorSceneManager.SaveScene(partida);
            hecho.Add("Partida: modo 2 jugadores");
        }
        else hecho.Add("Partida: ¡no se ha encontrado el GestorPartida!");

        if (!string.IsNullOrEmpty(antes)) EditorSceneManager.OpenScene(antes, OpenSceneMode.Single);
        string resumen = string.Join("\n· ", hecho);
        Debug.Log("SpaceDrift: montado\n· " + resumen);
        EditorUtility.DisplayDialog("SpaceDrift", "Todo montado:\n\n· " + resumen + "\n\nUsa SpaceDrift → Jugar desde → Menú de inicio para probarlo.", "Vale");
    }

    private static int ConectarBotones(string ruta)
    {
        Scene escena = EditorSceneManager.OpenScene(ruta, OpenSceneMode.Single);
        MenuControl mc = Object.FindAnyObjectByType<MenuControl>();
        if (mc == null) mc = new GameObject("MenuControl").AddComponent<MenuControl>();
        int n = 0;
        foreach (Button b in Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            TMP_Text t = b.GetComponentInChildren<TMP_Text>(true);
            string texto = t != null ? t.text.Trim().ToLowerInvariant() : "";
            UnityAction accion = null;
            if (texto.Contains("jugar")) accion = mc.Jugar;
            else if (texto.Contains("ajustes")) accion = mc.EscenaAjustes;
            else if (texto.Contains("instrucciones")) accion = mc.Instrucciones;
            else if (texto.Contains("salir")) accion = mc.SortirAplicacio;
            else if (texto.Contains("atras") || texto.Contains("atrás") || texto.Contains("volver")) accion = mc.VolverInicio;
            if (accion == null) continue;
            while (b.onClick.GetPersistentEventCount() > 0) UnityEventTools.RemovePersistentListener(b.onClick, 0);
            UnityEventTools.AddPersistentListener(b.onClick, accion);
            EditorUtility.SetDirty(b);
            n++;
        }
        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        return n;
    }

    // ----- Pantalla de derrota, pantalla final y vuelta al menú -----

    // La pantalla de derrota y el botón MENÚ PRINCIPAL se crean solos al jugar;
    // esto comprueba (y arregla si hace falta) lo que necesitan para funcionar.
    [MenuItem("SpaceDrift/Montar derrota, pantalla final y vuelta al menú", false, 41)]
    public static void MontarFinalYDerrota()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("SpaceDrift", "Para de jugar antes de montar.", "Vale"); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        string antes = SceneManager.GetActiveScene().path;
        List<string> hecho = new List<string>();

        // 1) El menú de inicio tiene que estar en Build Settings para poder volver a él
        List<EditorBuildSettingsScene> lista = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        bool hayMenu = false;
        foreach (EditorBuildSettingsScene e in lista) if (e.path == Menu) { hayMenu = true; e.enabled = true; }
        if (!hayMenu) lista.Insert(0, new EditorBuildSettingsScene(Menu, true));
        EditorBuildSettings.scenes = lista.ToArray();
        hecho.Add("Menú de inicio en Build Settings ✔");

        // 2) En la partida: GestorPartida (crea la pantalla de derrota) y PantallaFinal con su botón
        Scene partida = EditorSceneManager.OpenScene(Partida, OpenSceneMode.Single);
        GestorPartida gp = Object.FindAnyObjectByType<GestorPartida>();
        hecho.Add(gp != null ? "Pantalla de derrota: la crea el GestorPartida al jugar ✔" : "¡FALTA el GestorPartida en la partida!");

        PantallaFinal pf = Object.FindAnyObjectByType<PantallaFinal>(FindObjectsInactive.Include);
        if (pf == null) hecho.Add("¡FALTA la PantallaFinal en la partida!");
        else
        {
            SerializedObject so = new SerializedObject(pf);
            SerializedProperty boton = so.FindProperty("botonRepetir");
            SerializedProperty gestor = so.FindProperty("partida");
            if (gestor != null && gestor.objectReferenceValue == null && gp != null) { gestor.objectReferenceValue = gp; so.ApplyModifiedPropertiesWithoutUndo(); EditorSceneManager.MarkSceneDirty(partida); }
            if (boton != null && boton.objectReferenceValue == null)
            {
                Button b = pf.GetComponentInChildren<Button>(true);
                if (b != null) { boton.objectReferenceValue = b; so.ApplyModifiedPropertiesWithoutUndo(); EditorSceneManager.MarkSceneDirty(partida); }
            }
            bool ok = boton != null && boton.objectReferenceValue != null;
            hecho.Add(ok ? "Pantalla final: VOLVER A JUGAR + MENÚ PRINCIPAL ✔" : "¡La pantalla final no tiene botón 'Volver a jugar'!");
        }
        EditorSceneManager.SaveScene(partida);

        if (!string.IsNullOrEmpty(antes)) EditorSceneManager.OpenScene(antes, OpenSceneMode.Single);
        string resumen = string.Join("\n· ", hecho);
        Debug.Log("SpaceDrift: derrota y final\n· " + resumen);
        EditorUtility.DisplayDialog("SpaceDrift", "· " + resumen + "\n\nPara verlas: SpaceDrift → Jugar desde → Oleada 1 y luego SpaceDrift → Probar.", "Vale");
    }

    // ----- Probar pantallas (con el juego en marcha) -----

    [MenuItem("SpaceDrift/Probar/Pantalla de derrota", false, 50)]
    public static void ProbarDerrota()
    {
        if (GestorPartida.Instancia != null) GestorPartida.Instancia.MostrarDerrota();
    }

    [MenuItem("SpaceDrift/Probar/Pantalla final (victoria)", false, 51)]
    public static void ProbarFinal()
    {
        PantallaFinal p = Object.FindAnyObjectByType<PantallaFinal>();
        if (p != null) p.Mostrar(VidaNave.Buscar());
        else Debug.LogWarning("SpaceDrift: no hay PantallaFinal en la escena.");
    }

    [MenuItem("SpaceDrift/Probar/Pantalla de derrota", true)]
    [MenuItem("SpaceDrift/Probar/Pantalla final (victoria)", true)]
    private static bool SoloJugando() { return EditorApplication.isPlaying; }

    // ----- Datos guardados -----

    [MenuItem("SpaceDrift/Borrar datos guardados", false, 60)]
    public static void BorrarDatos()
    {
        if (!EditorUtility.DisplayDialog("SpaceDrift", "¿Borrar los datos guardados del juego?\n(modo 1/2 jugadores, volúmenes, pantalla completa y si ya has visto el lore)", "Borrar", "Cancelar")) return;
        foreach (string clave in new[] { "SpaceDrift_DosJugadores", "SpaceDrift_Musica", "SpaceDrift_Sonido", "SpaceDrift_PantallaCompleta", "SpaceDrift_LoreVisto" })
            PlayerPrefs.DeleteKey(clave);
        PlayerPrefs.Save();
        Debug.Log("SpaceDrift: datos guardados borrados.");
    }
}

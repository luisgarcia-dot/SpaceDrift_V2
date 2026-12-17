using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Menú SpaceDrift → Montar nave de Biel (nave 2)
// El Dron Interceptor de Biel pasa a ser la NAVE 2 del modo 2 jugadores:
//  - Crea el prefab "Nave2_Biel" con su modelo girado para la cámara del juego (morro hacia arriba, parte de arriba mirando a cámara).
//  - Le pone materiales con el mismo estilo cel shading que la nave de Luis, con los colores de Biel
//    (azul marino y negro) algo más claros para que se vean sobre el fondo, y el contorno naranja del jugador 2.
//  - Lo conecta al GestorDosJugadores: al jugar a dos, la nave 2 lleva el dron (con las mismas colisiones y el fuego).
public static class MontarNaveBiel
{
    private const string Modelo = "Assets/Modelos 3D/DroneInterceptor.glb";
    private const string RutaPrefab = "Assets/Prefab/Nave2_Biel.prefab";
    private const string MatCuerpo = "Assets/Materiales/Dron_Biel_Cuerpo.mat";
    private const string MatDetalle = "Assets/Materiales/Dron_Biel_Detalle.mat";
    private const string Partida = "Assets/Scenes/EscenaOleada1.unity";

    // Si el dron sale con el morro hacia abajo, cambia esto a true y vuelve a montar
    private const bool InvertirMorro = false;

    [MenuItem("SpaceDrift/Montar nave de Biel (nave 2)", false, 43)]
    public static void Montar()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("SpaceDrift", "Para de jugar antes de montar.", "Vale"); return; }
        GameObject modelo = AssetDatabase.LoadAssetAtPath<GameObject>(Modelo);
        if (modelo == null) { EditorUtility.DisplayDialog("SpaceDrift", "No se encuentra " + Modelo + ".\nHaz Pull de lo que ha subido Biel.", "Vale"); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        string antes = SceneManager.GetActiveScene().path;

        // 1) Prefab con el modelo bien girado
        GameObject raiz = new GameObject("Nave2_Biel");
        GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(modelo, raiz.transform);
        inst.name = "DroneInterceptor";
        inst.transform.localPosition = Vector3.zero;
        inst.transform.localRotation = Quaternion.identity;
        inst.transform.localScale = Vector3.one;

        List<Renderer> rs = inst.GetComponentsInChildren<Renderer>(true).ToList();
        Bounds b = BoundsEn(inst.transform, rs);
        // El ala va de lado a lado (el eje más simétrico); el otro eje horizontal es el largo de la nave.
        bool largoEnX = Mathf.Abs(b.center.x) / Mathf.Max(0.01f, b.extents.x) >= Mathf.Abs(b.center.z) / Mathf.Max(0.01f, b.extents.z);
        // El morro: hacia el lado donde está la pieza de detalle (cabina/cañón)
        Vector3 cDet = b.center;
        MeshFilter mf = inst.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(m => m.sharedMesh != null && m.sharedMesh.subMeshCount > 1);
        if (mf != null)
        {
            Mesh malla = mf.sharedMesh;
            int menor = Enumerable.Range(0, malla.subMeshCount).OrderBy(i => malla.GetSubMesh(i).bounds.size.sqrMagnitude).First();
            cDet = inst.transform.InverseTransformPoint(mf.transform.TransformPoint(malla.GetSubMesh(menor).bounds.center));
        }
        else if (rs.Count > 1)
        {
            Renderer detalle = rs.OrderBy(r => r.bounds.size.sqrMagnitude).First();
            cDet = inst.transform.InverseTransformPoint(detalle.bounds.center);
        }
        float lado = largoEnX ? Mathf.Sign(cDet.x - b.center.x) : Mathf.Sign(cDet.z - b.center.z);
        if (lado == 0f) lado = 1f;
        if (InvertirMorro) lado = -lado;
        Vector3 morro = (largoEnX ? Vector3.right : Vector3.forward) * lado;
        // Girar: morro → arriba (+Y del juego), parte de arriba (+Y del modelo) → hacia la cámara (-Z)
        Quaternion giro = Quaternion.LookRotation(Vector3.up, Vector3.back) * Quaternion.Inverse(Quaternion.LookRotation(morro, Vector3.up));
        inst.transform.localRotation = giro;

        // Centrado en el origen y tamaño 1 (el juego lo ajusta al tamaño de la nave 1)
        b = BoundsEn(raiz.transform, rs);
        float tam = Mathf.Max(b.size.x, b.size.y);
        if (tam > 0.0001f) inst.transform.localScale = Vector3.one / tam;
        b = BoundsEn(raiz.transform, rs);
        inst.transform.localPosition -= b.center;

        // 2) Materiales con el estilo del juego y los colores de Biel
        Shader toon = Shader.Find("Custom/ToonOutline");
        Material cuerpo = CrearMaterial(MatCuerpo, toon, new Color(0.26f, 0.24f, 0.72f), new Color(0.12f, 0.1f, 0.38f));
        Material det = CrearMaterial(MatDetalle, toon, new Color(0.24f, 0.24f, 0.3f), new Color(0.1f, 0.1f, 0.14f));
        foreach (Renderer r in rs)
        {
            Material[] mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                string n = mats[i] != null ? mats[i].name : "";
                mats[i] = n.Contains(".001") ? det : cuerpo; // "Material" = cuerpo azul, "Material.001" = detalles negros
            }
            r.sharedMaterials = mats;
        }

        PrefabUtility.SaveAsPrefabAsset(raiz, RutaPrefab);
        Object.DestroyImmediate(raiz);
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RutaPrefab);

        // 3) Conectarlo a la nave 2
        Scene escena = EditorSceneManager.OpenScene(Partida, OpenSceneMode.Single);
        GestorDosJugadores g = Object.FindAnyObjectByType<GestorDosJugadores>();
        string resultado;
        if (g != null)
        {
            SerializedObject so = new SerializedObject(g);
            SerializedProperty p = so.FindProperty("prefabNave2");
            if (p != null) { p.objectReferenceValue = prefab; so.ApplyModifiedPropertiesWithoutUndo(); }
            EditorSceneManager.MarkSceneDirty(escena);
            EditorSceneManager.SaveScene(escena);
            resultado = "Dron Interceptor de Biel conectado como NAVE 2 ✔";
        }
        else resultado = "¡No hay GestorDosJugadores en la partida! Usa antes SpaceDrift → Montar o reparar todo.";

        if (!string.IsNullOrEmpty(antes)) EditorSceneManager.OpenScene(antes, OpenSceneMode.Single);
        AssetDatabase.SaveAssets();
        Debug.Log("SpaceDrift: " + resultado);
        EditorUtility.DisplayDialog("SpaceDrift · Nave de Biel", "· Prefab Nave2_Biel creado ✔\n· Materiales cel shading con sus colores ✔\n· " + resultado +
            "\n\nPruébalo con SpaceDrift → Jugar desde → Oleada 1 y elige 2 jugadores (o F9 en la partida).", "Vale");
    }

    private static Material CrearMaterial(string ruta, Shader shader, Color color, Color sombra)
    {
        Material m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        bool nuevo = m == null;
        if (nuevo) m = new Material(shader != null ? shader : Shader.Find("Universal Render Pipeline/Lit"));
        else if (shader != null) m.shader = shader;
        if (m.HasProperty("_Color")) m.SetColor("_Color", color);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
        if (m.HasProperty("_ShadowColor")) m.SetColor("_ShadowColor", sombra);
        if (m.HasProperty("_OutlineColor")) m.SetColor("_OutlineColor", new Color(1f, 0.6f, 0.2f)); // contorno naranja = jugador 2
        if (m.HasProperty("_OutlineWidth")) m.SetFloat("_OutlineWidth", 0.02f);
        if (nuevo) AssetDatabase.CreateAsset(m, ruta); else EditorUtility.SetDirty(m);
        return m;
    }

    private static Bounds BoundsEn(Transform espacio, IEnumerable<Renderer> renderers)
    {
        bool hay = false;
        Bounds total = new Bounds();
        foreach (Renderer r in renderers)
        {
            if (r == null) continue;
            Bounds w = r.bounds;
            Vector3 c = w.center, e = w.extents;
            for (int i = 0; i < 8; i++)
            {
                Vector3 p = espacio.InverseTransformPoint(c + new Vector3((i & 1) == 0 ? -e.x : e.x, (i & 2) == 0 ? -e.y : e.y, (i & 4) == 0 ? -e.z : e.z));
                if (!hay) { total = new Bounds(p, Vector3.zero); hay = true; } else total.Encapsulate(p);
            }
        }
        return hay ? total : new Bounds(Vector3.zero, Vector3.one);
    }
}

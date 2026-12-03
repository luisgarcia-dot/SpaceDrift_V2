using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Menú SpaceDrift → Montar jefe de la oleada 1 (Hermanos Trasto)
// Crea las tres navecillas (Bruto, Chispa y Pipo) con formas provisionales, el objeto JefeHermanos
// de la escena y lo conecta al GestorPartida (F8 para probarlo directamente).
public static class CreadorJefeHermanos
{
    private const string Carpeta = "Assets/Prefab/Oleada1";
    private const string CarpetaMateriales = "Assets/Materiales";
    private const string RutaBala = "Assets/Prefab/Enemigos/Bala_Enemiga.prefab";

    private enum Rasgo { Cejas, Gafas, Helice }

    [MenuItem("SpaceDrift/Montar jefe de la oleada 1 (Hermanos Trasto)")]
    public static void Montar()
    {
        GestorPartida partida = Object.FindFirstObjectByType<GestorPartida>();
        if (partida == null) { EditorUtility.DisplayDialog("Hermanos Trasto", "Falta el GestorPartida en la escena.", "Vale"); return; }
        if (!AssetDatabase.IsValidFolder(Carpeta)) AssetDatabase.CreateFolder("Assets/Prefab", "Oleada1");
        if (!AssetDatabase.IsValidFolder(CarpetaMateriales)) AssetDatabase.CreateFolder("Assets", "Materiales");

        GameObject balaGO = AssetDatabase.LoadAssetAtPath<GameObject>(RutaBala);
        BalaEnemiga bala = balaGO != null ? balaGO.GetComponent<BalaEnemiga>() : null;

        HermanoAlien bruto = CrearHermano("Hermano_Bruto", HermanoAlien.Quien.Bruto, 34, 1.45f, "#d9483a", Rasgo.Cejas, bala);
        HermanoAlien chispa = CrearHermano("Hermano_Chispa", HermanoAlien.Quien.Chispa, 24, 1.05f, "#f2c230", Rasgo.Gafas, bala);
        HermanoAlien pipo = CrearHermano("Hermano_Pipo", HermanoAlien.Quien.Pipo, 16, 0.75f, "#8a5ad0", Rasgo.Helice, bala);
        AssetDatabase.SaveAssets();

        GameObject viejo = GameObject.Find("JefeHermanos");
        if (viejo != null) Undo.DestroyObjectImmediate(viejo);
        GameObject go = new GameObject("JefeHermanos");
        Undo.RegisterCreatedObjectUndo(go, "Crear JefeHermanos");
        JefeHermanos jefe = go.AddComponent<JefeHermanos>();
        Asignar(jefe, "prefabBruto", bruto);
        Asignar(jefe, "prefabChispa", chispa);
        Asignar(jefe, "prefabPipo", pipo);
        Asignar(partida, "jefeOleada1", jefe);

        // Atajos en la ayuda
        GameObject ui = GameObject.Find("TransicionUI");
        Transform ayuda = ui != null ? ui.transform.Find("AyudaDesarrollo") : null;
        if (ayuda != null)
        {
            TextMeshProUGUI t = ayuda.GetComponent<TextMeshProUGUI>();
            Undo.RecordObject(t, "Actualizar ayuda");
            t.text = "F1 oleada 1 · F8 jefe 1 · F2 transición · F3 oleada 2 · F4 transición 2 · F5 oleada 3\nF6 +100 chatarra · F7 tienda";
        }

        EditorSceneManager.MarkSceneDirty(go.scene);
        Selection.activeGameObject = go;
        Debug.Log("SpaceDrift: Hermanos Trasto montados. Usa también 'Pulir animaciones de enemigos' para darles contorno y animación. F8 en Play para probarlos.");
    }

    private static HermanoAlien CrearHermano(string nombre, HermanoAlien.Quien quien, int vida, float escala, string colorNave, Rasgo rasgo, BalaEnemiga bala)
    {
        Material nave = Lit("O1_" + quien + "_Nave", Hex(colorNave), 0.6f);
        Material oscuro = Lit("O1_NaveOscura", Hex("#3b3352"), 0.5f);
        Material cristal = Lit("O1_Cupula", Hex("#bfe8ff"), 0.9f);
        Material piel = Lit("O1_PielAlien", Hex("#c890e0"), 0.4f);
        Material blanco = Unlit("O3_Blanco", Hex("#ffffff"));
        Material pupila = Unlit("Pupila", Hex("#140a1f"));
        Material luz = Unlit("O1_Luz", Hex("#ffe08a"));
        Material negro = Unlit("O1_Negro", Hex("#1a1020"));

        GameObject raiz = new GameObject(nombre);
        raiz.transform.localScale = Vector3.one * escala;
        Rigidbody rb = raiz.AddComponent<Rigidbody>();
        rb.isKinematic = true; rb.useGravity = false;
        SphereCollider col = raiz.AddComponent<SphereCollider>();
        col.isTrigger = true; col.radius = 1.05f; col.center = new Vector3(0f, 0.15f, 0f);
        raiz.AddComponent<DanoContacto>();

        GameObject v = new GameObject("Visual");
        v.transform.SetParent(raiz.transform, false);
        Primitiva(PrimitiveType.Sphere, "Platillo", v.transform, Vector3.zero, new Vector3(2.2f, 0.55f, 2.2f), nave);
        Primitiva(PrimitiveType.Sphere, "Panza", v.transform, new Vector3(0f, -0.18f, 0f), new Vector3(1.2f, 0.35f, 1.2f), oscuro);
        for (int i = 0; i < 6; i++)
        {
            float x = Mathf.Lerp(-0.85f, 0.85f, i / 5f);
            float zz = -0.55f * Mathf.Sqrt(Mathf.Max(0f, 1f - (x / 1.1f) * (x / 1.1f))) - 0.2f;
            Primitiva(PrimitiveType.Sphere, "Luz" + (i + 1), v.transform, new Vector3(x, -0.04f, zz), Vector3.one * 0.13f, luz);
        }
        Primitiva(PrimitiveType.Sphere, "Cupula", v.transform, new Vector3(0f, 0.3f, 0.05f), new Vector3(1.15f, 0.95f, 1.15f), cristal);
        Primitiva(PrimitiveType.Sphere, "Cabeza", v.transform, new Vector3(0f, 0.38f, -0.2f), Vector3.one * 0.62f, piel);
        foreach (float s in new[] { -1f, 1f })
        {
            Primitiva(PrimitiveType.Sphere, "Ojo", v.transform, new Vector3(0.13f * s, 0.45f, -0.46f), new Vector3(0.2f, 0.24f, 0.1f), blanco);
            Primitiva(PrimitiveType.Sphere, "Pupila", v.transform, new Vector3(0.14f * s, 0.44f, -0.52f), new Vector3(0.09f, 0.12f, 0.05f), pupila);
            Primitiva(PrimitiveType.Cylinder, "Antena", v.transform, new Vector3(0.15f * s, 0.78f, -0.18f), new Vector3(0.035f, 0.14f, 0.035f), piel);
            Primitiva(PrimitiveType.Sphere, "Bolita", v.transform, new Vector3(0.15f * s, 0.94f, -0.18f), Vector3.one * 0.09f, nave);
        }
        Primitiva(PrimitiveType.Sphere, "Boca", v.transform, new Vector3(0f, 0.27f, -0.47f), new Vector3(0.2f, 0.06f, 0.05f), negro);

        // El rasgo de cada hermano
        if (rasgo == Rasgo.Cejas) // Bruto: cejas de enfadado
        {
            foreach (float s in new[] { -1f, 1f })
            {
                GameObject c = Primitiva(PrimitiveType.Cube, "Ceja", v.transform, new Vector3(0.13f * s, 0.6f, -0.5f), new Vector3(0.24f, 0.06f, 0.05f), negro);
                c.transform.localRotation = Quaternion.Euler(0f, 0f, -22f * s);
            }
        }
        else if (rasgo == Rasgo.Gafas) // Chispa: gafas de sol de chulito
        {
            Primitiva(PrimitiveType.Cube, "Gafas", v.transform, new Vector3(0f, 0.46f, -0.53f), new Vector3(0.52f, 0.13f, 0.05f), negro);
            Primitiva(PrimitiveType.Cube, "Brillo", v.transform, new Vector3(-0.15f, 0.48f, -0.56f), new Vector3(0.08f, 0.03f, 0.02f), blanco);
        }
        else // Pipo: gorra de hélice y un diente
        {
            Primitiva(PrimitiveType.Cylinder, "Gorra", v.transform, new Vector3(0f, 0.68f, -0.2f), new Vector3(0.4f, 0.05f, 0.4f), nave);
            Primitiva(PrimitiveType.Cube, "Helice", v.transform, new Vector3(0f, 0.76f, -0.2f), new Vector3(0.55f, 0.03f, 0.08f), luz);
            Primitiva(PrimitiveType.Cube, "Diente", v.transform, new Vector3(0.03f, 0.235f, -0.5f), new Vector3(0.05f, 0.05f, 0.03f), blanco);
        }

        HermanoAlien h = raiz.AddComponent<HermanoAlien>();
        SerializedObject so = new SerializedObject(h);
        so.FindProperty("quien").enumValueIndex = (int)quien;
        so.FindProperty("vidaMaxima").intValue = vida;
        so.FindProperty("visual").objectReferenceValue = v.transform;
        so.FindProperty("prefabBala").objectReferenceValue = bala;
        so.ApplyModifiedPropertiesWithoutUndo();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(raiz, Carpeta + "/" + nombre + ".prefab");
        Object.DestroyImmediate(raiz);
        return prefab.GetComponent<HermanoAlien>();
    }

    // ---------- utilidades ----------

    private static GameObject Primitiva(PrimitiveType tipo, string nombre, Transform padre, Vector3 pos, Vector3 escala, Material mat)
    {
        GameObject g = GameObject.CreatePrimitive(tipo);
        g.name = nombre;
        Object.DestroyImmediate(g.GetComponent<Collider>());
        g.GetComponent<MeshRenderer>().sharedMaterial = mat;
        g.transform.SetParent(padre, false);
        g.transform.localPosition = pos;
        g.transform.localScale = escala;
        return g;
    }

    private static void Asignar(Object obj, string campo, Object valor)
    {
        SerializedObject so = new SerializedObject(obj);
        SerializedProperty p = so.FindProperty(campo);
        if (p == null) { Debug.LogError("SpaceDrift: no existe '" + campo + "' en " + obj.GetType().Name); return; }
        p.objectReferenceValue = valor;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static Color Hex(string hex) { ColorUtility.TryParseHtmlString(hex, out Color c); return c; }

    private static Material Lit(string nombre, Color color, float suavidad)
    {
        string ruta = CarpetaMateriales + "/" + nombre + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m != null) return m;
        Shader s = Shader.Find("Universal Render Pipeline/Lit");
        if (s == null) s = Shader.Find("Standard");
        m = new Material(s);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
        if (m.HasProperty("_Color")) m.SetColor("_Color", color);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", suavidad);
        AssetDatabase.CreateAsset(m, ruta);
        return m;
    }

    private static Material Unlit(string nombre, Color color)
    {
        string ruta = CarpetaMateriales + "/" + nombre + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m != null) return m;
        Shader s = Shader.Find("Universal Render Pipeline/Unlit");
        if (s == null) s = Shader.Find("Unlit/Color");
        m = new Material(s);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
        if (m.HasProperty("_Color")) m.SetColor("_Color", color);
        AssetDatabase.CreateAsset(m, ruta);
        return m;
    }
}

using UnityEditor;
using UnityEngine;

// Menú "SpaceDrift" en la barra superior de Unity.
// Genera los prefabs de los asteroides con un modelo provisional (roca deformada)
// que luego se sustituye por el modelo de Blender.
public static class CreadorPrefabsAsteroides
{
    private const string CarpetaPrefabs = "Assets/Prefab/Asteroides";
    private const string CarpetaMateriales = "Assets/Materiales";
    private const string RutaMaterial = CarpetaMateriales + "/Asteroide.mat";
    private const string RutaMalla = CarpetaPrefabs + "/MallaAsteroideProvisional.asset";
    private const string RutaProyectil = "Assets/Prefab/Proyectil.prefab";

    private struct Config
    {
        public string nombre;
        public TamanyoAsteroide tamanyo;
        public float escala;
        public int vida;
        public float velocidad;
        public int puntos;
        public int trozos;
        public float apertura;
        public float giroMin;
        public float giroMax;
    }

    // Menú retirado (oleada 1 ya montada). Se puede seguir llamando desde código.

    // [MenuItem("SpaceDrift/Crear prefabs de asteroides")]
    public static void CrearPrefabs()
    {
        if (AssetDatabase.IsValidFolder(CarpetaPrefabs) &&
            !EditorUtility.DisplayDialog("Crear prefabs de asteroides",
                "Ya existen prefabs en " + CarpetaPrefabs + ". Se van a sobrescribir (si les habéis puesto ya el modelo de Blender, se perderá). ¿Continuar?",
                "Sobrescribir", "Cancelar"))
        {
            return;
        }

        CrearCarpeta("Assets", "Prefab");
        CrearCarpeta("Assets/Prefab", "Asteroides");
        CrearCarpeta("Assets", "Materiales");

        Material material = ObtenerMaterial();
        Mesh malla = CrearMallaRocosa();

        Asteroide pequeno = Crear(new Config
        {
            nombre = "Asteroide_Pequeno", tamanyo = TamanyoAsteroide.Pequeno, escala = 0.6f,
            vida = 1, velocidad = 4.5f, puntos = 10, trozos = 0, apertura = 0f, giroMin = 90f, giroMax = 220f
        }, null, material, malla);

        Asteroide mediano = Crear(new Config
        {
            nombre = "Asteroide_Mediano", tamanyo = TamanyoAsteroide.Mediano, escala = 1.0f,
            vida = 2, velocidad = 3f, puntos = 20, trozos = 2, apertura = 70f, giroMin = 60f, giroMax = 150f
        }, pequeno, material, malla);

        Asteroide grande = Crear(new Config
        {
            nombre = "Asteroide_Grande", tamanyo = TamanyoAsteroide.Grande, escala = 1.6f,
            vida = 3, velocidad = 2f, puntos = 30, trozos = 2, apertura = 70f, giroMin = 30f, giroMax = 100f
        }, mediano, material, malla);

        Crear(new Config
        {
            nombre = "Asteroide_Gigante", tamanyo = TamanyoAsteroide.Gigante, escala = 2.8f,
            vida = 6, velocidad = 1.2f, puntos = 100, trozos = 4, apertura = 140f, giroMin = 15f, giroMax = 50f
        }, mediano, material, malla);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Selection.activeObject = grande.gameObject;
        EditorGUIUtility.PingObject(grande.gameObject);
        Debug.Log("SpaceDrift: prefabs de asteroides creados en " + CarpetaPrefabs);
    }

    // Menú retirado (oleada 1 ya montada). Se puede seguir llamando desde código.

    // [MenuItem("SpaceDrift/Preparar nave de la escena")]
    public static void PrepararNave()
    {
        GameObject nave = Selection.activeGameObject != null ? Selection.activeGameObject : GameObject.Find("Nave");
        if (nave == null)
        {
            EditorUtility.DisplayDialog("Preparar nave", "No encuentro la nave. Selecciónala en la jerarquía y vuelve a probar.", "Vale");
            return;
        }

        if (nave.GetComponent<VidaNave>() == null)
        {
            Undo.AddComponent<VidaNave>(nave);
        }

        DisparoNave disparo = nave.GetComponent<DisparoNave>();
        if (disparo == null) disparo = Undo.AddComponent<DisparoNave>(nave);

        SerializedObject so = new SerializedObject(disparo);
        SerializedProperty prop = so.FindProperty("prefabProyectil");
        if (prop.objectReferenceValue == null)
        {
            GameObject proyectil = AssetDatabase.LoadAssetAtPath<GameObject>(RutaProyectil);
            if (proyectil != null) prop.objectReferenceValue = proyectil.GetComponent<Proyectil>();
            so.ApplyModifiedProperties();
        }

        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(nave.scene);
        Debug.Log("SpaceDrift: nave preparada (VidaNave + DisparoNave). Guarda la escena.");
    }

    private static Asteroide Crear(Config c, Asteroide trozo, Material material, Mesh malla)
    {
        GameObject raiz = new GameObject(c.nombre);

        Rigidbody rb = raiz.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

        SphereCollider col = raiz.AddComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = 0.45f * c.escala; // un poco más pequeño que el dibujo: más justo para el jugador

        GameObject visual = new GameObject("Visual");
        visual.transform.SetParent(raiz.transform, false);
        visual.transform.localScale = Vector3.one * c.escala;
        visual.AddComponent<MeshFilter>().sharedMesh = malla;
        visual.AddComponent<MeshRenderer>().sharedMaterial = material;

        Asteroide asteroide = raiz.AddComponent<Asteroide>();
        SerializedObject so = new SerializedObject(asteroide);
        so.FindProperty("tamanyo").enumValueIndex = (int)c.tamanyo;
        so.FindProperty("vidaMaxima").intValue = c.vida;
        so.FindProperty("puntos").intValue = c.puntos;
        so.FindProperty("velocidad").floatValue = c.velocidad;
        so.FindProperty("velocidadGiroMin").floatValue = c.giroMin;
        so.FindProperty("velocidadGiroMax").floatValue = c.giroMax;
        so.FindProperty("prefabTrozo").objectReferenceValue = trozo;
        so.FindProperty("numeroTrozos").intValue = trozo != null ? c.trozos : 0;
        so.FindProperty("aperturaTrozos").floatValue = c.apertura;
        so.FindProperty("separacionTrozos").floatValue = 0.3f * c.escala;
        so.FindProperty("visual").objectReferenceValue = visual.transform;
        so.ApplyModifiedPropertiesWithoutUndo();

        string ruta = CarpetaPrefabs + "/" + c.nombre + ".prefab";
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(raiz, ruta);
        Object.DestroyImmediate(raiz);

        return prefab.GetComponent<Asteroide>();
    }

    private static Material ObtenerMaterial()
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(RutaMaterial);
        if (mat != null) return mat;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");

        mat = new Material(shader);
        Color color = new Color(0.54f, 0.49f, 0.39f); // gris-ocre de la paleta
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.1f);

        AssetDatabase.CreateAsset(mat, RutaMaterial);
        return mat;
    }

    // Esfera deformada con ruido para que parezca una roca (provisional hasta tener el modelo de Blender)
    private static Mesh CrearMallaRocosa()
    {
        GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Mesh baseMesh = temp.GetComponent<MeshFilter>().sharedMesh;
        Mesh malla = Object.Instantiate(baseMesh);
        Object.DestroyImmediate(temp);

        Vector3[] vertices = malla.vertices;
        for (int i = 0; i < vertices.Length; i++)
        {
            Vector3 dir = vertices[i].normalized;
            float ruido = Mathf.PerlinNoise(dir.x * 1.7f + 10f, dir.y * 1.7f + 5f) * 0.5f
                        + Mathf.PerlinNoise(dir.y * 2.3f + 3f, dir.z * 2.3f + 7f) * 0.35f
                        + Mathf.PerlinNoise(dir.z * 3.1f + 1f, dir.x * 3.1f + 9f) * 0.15f;
            float factor = 0.78f + ruido * 0.45f;
            vertices[i] = dir * 0.5f * factor;
        }
        malla.vertices = vertices;
        malla.RecalculateNormals();
        malla.RecalculateBounds();
        malla.name = "MallaAsteroideProvisional";

        if (AssetDatabase.LoadAssetAtPath<Mesh>(RutaMalla) != null) AssetDatabase.DeleteAsset(RutaMalla);
        AssetDatabase.CreateAsset(malla, RutaMalla);
        return malla;
    }

    private static void CrearCarpeta(string padre, string nombre)
    {
        if (!AssetDatabase.IsValidFolder(padre + "/" + nombre))
        {
            AssetDatabase.CreateFolder(padre, nombre);
        }
    }
}

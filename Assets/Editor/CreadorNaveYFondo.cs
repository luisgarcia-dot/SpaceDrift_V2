using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Menú SpaceDrift → Nave y fondo de prueba
// - Nave provisional muy visible: blanca con acentos cian, contorno oscuro y un aro cian detrás.
// - Fondo oscuro y poco contrastado (nebulosa + estrellas tenues) que se desplaza despacio.
public static class CreadorNaveYFondo
{
    private const string CarpetaMateriales = "Assets/Materiales";
    private const string CarpetaFondo = "Assets/Imagenes/Fondo";
    private const string RutaTexturaFondo = CarpetaFondo + "/FondoEspacio.png";

    // Menú retirado (oleada 1 ya montada). Se puede seguir llamando desde código.

    // [MenuItem("SpaceDrift/Nave y fondo de prueba")]
    public static void Crear()
    {
        if (!AssetDatabase.IsValidFolder(CarpetaMateriales)) AssetDatabase.CreateFolder("Assets", "Materiales");
        CrearNave();
        CrearFondo();
        Debug.Log("SpaceDrift: nave y fondo de prueba creados. Guarda la escena.");
    }

    // ===================== NAVE =====================

    private static void CrearNave()
    {
        VidaNave vida = Object.FindFirstObjectByType<VidaNave>();
        GameObject nave = vida != null ? vida.gameObject : GameObject.Find("Nave");
        if (nave == null)
        {
            Debug.LogWarning("SpaceDrift: no encuentro la nave en la escena.");
            return;
        }

        Undo.RegisterFullObjectHierarchyUndo(nave, "Nave de prueba");

        // Si ya se había creado antes, se rehace
        foreach (string nombre in new[] { "VisualPrueba", "AroPrueba", "CanonPrueba" })
        {
            Transform viejo = nave.transform.Find(nombre);
            if (viejo != null) Undo.DestroyObjectImmediate(viejo.gameObject);
        }

        // La nave tenía escala no uniforme (un cubo estirado): se pasa esa forma al collider y la escala vuelve a 1
        Vector3 escala = nave.transform.localScale;
        if (escala != Vector3.one)
        {
            BoxCollider bc = nave.GetComponent<BoxCollider>();
            if (bc != null)
            {
                Undo.RecordObject(bc, "Ajustar collider");
                bc.size = Vector3.Scale(bc.size, escala);
                bc.center = Vector3.Scale(bc.center, escala);
            }
            Undo.RecordObject(nave.transform, "Escala nave");
            nave.transform.localScale = Vector3.one;
        }

        // Quitar el cubo gris (si no, el parpadeo de invulnerabilidad lo volvería a mostrar)
        MeshRenderer mr = nave.GetComponent<MeshRenderer>();
        if (mr != null) Undo.DestroyObjectImmediate(mr);
        MeshFilter mf = nave.GetComponent<MeshFilter>();
        if (mf != null) Undo.DestroyObjectImmediate(mf);

        Material blanco = MaterialUnlit("Nave_Cuerpo", Hex("#fffaf0"));
        Material cian = MaterialUnlit("Nave_Acento", Hex("#29f0ff"));
        Material cabina = MaterialUnlit("Nave_Cabina", Hex("#7ff8ff"));
        Material oscuro = MaterialUnlit("Nave_Contorno", Hex("#0b0820"));
        Material llama = MaterialUnlit("Nave_Llama", Hex("#ffd166"));

        // Aro detrás de la nave (no gira): la hace reconocible sobre cualquier fondo
        GameObject aro = new GameObject("AroPrueba");
        aro.transform.SetParent(nave.transform, false);
        Disco("AroExterior", aro.transform, 1.7f, 0.4f, cian);
        Disco("AroInterior", aro.transform, 1.5f, 0.35f, oscuro);

        // Cuerpo (apunta hacia +Y, como espera el script de movimiento)
        GameObject visual = new GameObject("VisualPrueba");
        visual.transform.SetParent(nave.transform, false);
        Pieza(PrimitiveType.Capsule, "Contorno", visual.transform, new Vector3(0f, 0.05f, 0.12f), new Vector3(0.52f, 0.58f, 0.52f), Vector3.zero, oscuro);
        Pieza(PrimitiveType.Capsule, "Cuerpo", visual.transform, new Vector3(0f, 0.05f, 0f), new Vector3(0.42f, 0.5f, 0.42f), Vector3.zero, blanco);
        Pieza(PrimitiveType.Cylinder, "Franja", visual.transform, new Vector3(0f, -0.12f, 0f), new Vector3(0.44f, 0.04f, 0.44f), Vector3.zero, cian);
        Pieza(PrimitiveType.Sphere, "Cabina", visual.transform, new Vector3(0f, 0.2f, -0.18f), new Vector3(0.22f, 0.3f, 0.12f), Vector3.zero, cabina);
        Pieza(PrimitiveType.Cube, "AletaI", visual.transform, new Vector3(-0.27f, -0.32f, 0.02f), new Vector3(0.42f, 0.14f, 0.08f), new Vector3(0f, 0f, 35f), cian);
        Pieza(PrimitiveType.Cube, "AletaD", visual.transform, new Vector3(0.27f, -0.32f, 0.02f), new Vector3(0.42f, 0.14f, 0.08f), new Vector3(0f, 0f, -35f), cian);
        GameObject fuego = Pieza(PrimitiveType.Sphere, "Llama", visual.transform, new Vector3(0f, -0.62f, 0.03f), new Vector3(0.2f, 0.38f, 0.2f), Vector3.zero, llama);
        fuego.AddComponent<LlamaMotor>();

        // Cañón que gira hacia el ratón
        GameObject canon = new GameObject("CanonPrueba");
        canon.transform.SetParent(nave.transform, false);
        canon.transform.localPosition = new Vector3(0f, 0f, -0.3f);
        Pieza(PrimitiveType.Cylinder, "Tubo", canon.transform, new Vector3(0f, 0.42f, 0f), new Vector3(0.09f, 0.2f, 0.09f), Vector3.zero, blanco);
        Pieza(PrimitiveType.Sphere, "Punta", canon.transform, new Vector3(0f, 0.62f, 0f), Vector3.one * 0.12f, Vector3.zero, cian);

        // Conectar con los scripts existentes
        ShipMovement movimiento = nave.GetComponent<ShipMovement>();
        if (movimiento != null)
        {
            SerializedObject so = new SerializedObject(movimiento);
            SerializedProperty p = so.FindProperty("visualNave");
            if (p != null) { p.objectReferenceValue = visual.transform; so.ApplyModifiedProperties(); }
        }
        DisparoNave disparo = nave.GetComponent<DisparoNave>();
        if (disparo != null)
        {
            SerializedObject so = new SerializedObject(disparo);
            SerializedProperty p = so.FindProperty("canon");
            if (p != null) { p.objectReferenceValue = canon.transform; so.ApplyModifiedProperties(); }
        }

        EditorSceneManager.MarkSceneDirty(nave.scene);
    }

    private static GameObject Pieza(PrimitiveType tipo, string nombre, Transform padre, Vector3 pos, Vector3 escala, Vector3 rotacion, Material mat)
    {
        GameObject g = GameObject.CreatePrimitive(tipo);
        g.name = nombre;
        Object.DestroyImmediate(g.GetComponent<Collider>());
        g.GetComponent<MeshRenderer>().sharedMaterial = mat;
        g.transform.SetParent(padre, false);
        g.transform.localPosition = pos;
        g.transform.localRotation = Quaternion.Euler(rotacion);
        g.transform.localScale = escala;
        return g;
    }

    private static void Disco(string nombre, Transform padre, float diametro, float z, Material mat)
    {
        Pieza(PrimitiveType.Cylinder, nombre, padre, new Vector3(0f, 0f, z), new Vector3(diametro, 0.005f, diametro), new Vector3(90f, 0f, 0f), mat);
    }

    // ===================== FONDO =====================

    private static void CrearFondo()
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            Debug.LogWarning("SpaceDrift: no hay Main Camera para colocar el fondo.");
            return;
        }

        Texture2D textura = ObtenerTexturaFondo();

        Material mat = MaterialUnlit("Fondo_Espacio", Color.white);
        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", textura);
        else mat.mainTexture = textura;

        GameObject viejo = GameObject.Find("FondoEspacio");
        if (viejo != null) Undo.DestroyObjectImmediate(viejo);

        GameObject fondo = GameObject.CreatePrimitive(PrimitiveType.Quad);
        fondo.name = "FondoEspacio";
        Object.DestroyImmediate(fondo.GetComponent<Collider>());
        Undo.RegisterCreatedObjectUndo(fondo, "Crear fondo");

        // Detrás de todo, tapando toda la vista de la cámara con margen
        float distancia = 30f;
        float alto, ancho;
        if (cam.orthographic)
        {
            alto = cam.orthographicSize * 2f;
        }
        else
        {
            alto = 2f * distancia * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        }
        ancho = alto * Mathf.Max(cam.aspect, 16f / 9f);
        alto *= 1.2f;
        ancho *= 1.2f;

        fondo.transform.position = cam.transform.position + cam.transform.forward * distancia;
        fondo.transform.rotation = cam.transform.rotation;
        fondo.transform.localScale = new Vector3(ancho, alto, 1f);

        if (mat.HasProperty("_BaseMap")) mat.SetTextureScale("_BaseMap", new Vector2(ancho / alto, 1f));
        fondo.GetComponent<MeshRenderer>().sharedMaterial = mat;
        fondo.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        fondo.GetComponent<MeshRenderer>().receiveShadows = false;
        fondo.AddComponent<FondoDesplazamiento>();

        EditorSceneManager.MarkSceneDirty(fondo.scene);
    }

    // Textura que se repite en vertical sin cortes (para poder desplazarla sin fin)
    private static Texture2D ObtenerTexturaFondo()
    {
        Texture2D existente = AssetDatabase.LoadAssetAtPath<Texture2D>(RutaTexturaFondo);
        if (existente != null) return existente;

        if (!AssetDatabase.IsValidFolder(CarpetaFondo)) AssetDatabase.CreateFolder("Assets/Imagenes", "Fondo");

        const int n = 1024;
        Color baseColor = Hex("#120e26");
        Color nebulosaA = Hex("#2a1f4f");
        Color nebulosaB = Hex("#173544");
        Color[] px = new Color[n * n];

        for (int y = 0; y < n; y++)
        {
            float theta = 2f * Mathf.PI * y / n; // periodicidad vertical
            float cy = Mathf.Cos(theta), sy = Mathf.Sin(theta);
            for (int x = 0; x < n; x++)
            {
                float u = x * 3f / n;
                float r1 = Mathf.PerlinNoise(u + cy * 1.3f + 10f, sy * 1.3f + 10f);
                float r2 = Mathf.PerlinNoise(u * 2f + cy * 2.6f + 50f, sy * 2.6f + 50f);
                float r3 = Mathf.PerlinNoise(u * 5f + cy * 5f + 90f, sy * 5f + 90f);
                float m1 = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 0.8f, r1 * 0.8f + r3 * 0.2f));
                float m2 = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 0.85f, r2 * 0.85f + r3 * 0.15f));
                Color c = Color.Lerp(baseColor, nebulosaA, m1 * 0.75f);
                c = Color.Lerp(c, nebulosaB, m2 * 0.5f);
                px[y * n + x] = c;
            }
        }

        // Estrellas tenues (para no competir con los enemigos)
        System.Random rnd = new System.Random(7);
        for (int i = 0; i < 700; i++)
        {
            int sx = rnd.Next(n), sy = rnd.Next(n);
            float brillo = 0.12f + Mathf.Pow((float)rnd.NextDouble(), 3f) * 0.55f;
            float radio = brillo > 0.5f ? 1.6f : 0.9f;
            Color tono = rnd.NextDouble() < 0.2 ? Hex("#bfe9ff") : (rnd.NextDouble() < 0.2 ? Hex("#ffe3b0") : Color.white);

            for (int dy = -2; dy <= 2; dy++)
            {
                for (int dx = -2; dx <= 2; dx++)
                {
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - d / (radio + 0.4f)) * brillo;
                    if (a <= 0f) continue;
                    int ix = (sx + dx + n) % n, iy = (sy + dy + n) % n;
                    int idx = iy * n + ix;
                    px[idx] = Color.Lerp(px[idx], tono, a);
                }
            }
        }

        Texture2D tex = new Texture2D(n, n, TextureFormat.RGB24, false);
        tex.SetPixels(px);
        tex.Apply();
        File.WriteAllBytes(RutaTexturaFondo, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(RutaTexturaFondo);
        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(RutaTexturaFondo);
        importer.wrapMode = TextureWrapMode.Repeat;
        importer.mipmapEnabled = true;
        importer.SaveAndReimport();

        return AssetDatabase.LoadAssetAtPath<Texture2D>(RutaTexturaFondo);
    }

    // ===================== UTILIDADES =====================

    private static Material MaterialUnlit(string nombre, Color color)
    {
        string ruta = CarpetaMateriales + "/" + nombre + ".mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (mat != null) return mat;

        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null) shader = Shader.Find("Unlit/Texture");
        mat = new Material(shader);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);

        AssetDatabase.CreateAsset(mat, ruta);
        return mat;
    }

    private static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString(hex, out Color c);
        return c;
    }
}

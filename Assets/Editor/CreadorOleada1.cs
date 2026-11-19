using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Menú SpaceDrift → Montar oleada 1 (minuto 1)
// Crea TODOS los prefabs del minuto 1 con formas provisionales (luego se sustituyen por los modelos de Blender)
// y coloca el GestorOleada en la escena con todo asignado. Se puede volver a ejecutar: sobrescribe los prefabs.
public static class CreadorOleada1
{
    private const string CarpetaAsteroides = "Assets/Prefab/Asteroides";
    private const string CarpetaEnemigos = "Assets/Prefab/Enemigos";
    private const string CarpetaEfectos = "Assets/Prefab/Efectos";
    private const string CarpetaMateriales = "Assets/Materiales";
    private const string RutaCorazon = "Assets/Imagenes/UI/IconoVida.png";

    // Menú retirado (oleada 1 ya montada). Se puede seguir llamando desde código.

    // [MenuItem("SpaceDrift/Montar oleada 1 (minuto 1)")]
    public static void Montar()
    {
        Mesh malla = AssetDatabase.LoadAssetAtPath<Mesh>(CarpetaAsteroides + "/MallaAsteroideProvisional.asset");
        Asteroide pequeno = CargarAsteroide("Asteroide_Pequeno");
        Asteroide mediano = CargarAsteroide("Asteroide_Mediano");
        Asteroide grande = CargarAsteroide("Asteroide_Grande");

        if (malla == null || pequeno == null || mediano == null || grande == null)
        {
            EditorUtility.DisplayDialog("Montar oleada 1",
                "Faltan los asteroides básicos. Usa primero SpaceDrift → Crear prefabs de asteroides.", "Vale");
            return;
        }

        CrearCarpeta("Assets/Prefab", "Enemigos");
        CrearCarpeta("Assets/Prefab", "Efectos");
        CrearCarpeta("Assets", "Materiales");

        // Materiales (paleta apagada de la pantalla de inicio)
        Material matExplosivo = MaterialLit("Asteroide_Explosivo", Hex("#b8452f"), Hex("#ff6a1a") * 0.9f, 0.2f);
        Material matCristal = MaterialLit("Asteroide_Cristal", Hex("#7fd3c8"), Hex("#4de6cc") * 0.6f, 0.85f);
        Material matVigia = MaterialLit("Enemigo_Vigia", Hex("#8f3a72"), Color.black, 0.3f);
        Material matEscupidor = MaterialLit("Enemigo_Escupidor", Hex("#7fae6a"), Color.black, 0.5f);
        Material matMina = MaterialLit("Enemigo_Mina", Hex("#e8d23a"), Hex("#e8a03a") * 0.3f, 0.3f);
        Material matOjo = MaterialUnlit("Ojo", Hex("#fffaf0"));
        Material matPupila = MaterialUnlit("Pupila", Hex("#140a1f"));
        Material matIris = MaterialUnlit("Iris", Hex("#f2c230"));
        Material matLaserAviso = MaterialUnlit("Laser_Aviso", Hex("#ff3b3b"));
        Material matLaserRayo = MaterialUnlit("Laser_Rayo", Hex("#ffb3c1"));
        Material matCometa = MaterialUnlit("Cometa", Hex("#d8f3ff"));
        Material matCometaAviso = MaterialUnlit("Cometa_Aviso", Hex("#fff3b0"));
        Material matBala = MaterialUnlit("Bala_Enemiga", Hex("#ff5fa2"));
        Material matAviso = MaterialUnlit("Aviso", Hex("#f2c230"));
        Material matOnda = MaterialUnlit("OndaExplosion", Hex("#ff8c33"));
        Material matPremio = MaterialUnlit("PremioVida", Hex("#c4605a"));

        // Efectos y piezas comunes
        GameObject onda = CrearOnda(matOnda);
        AvisoEntrada aviso = CrearAviso(matAviso);
        PremioVida premio = CrearPremio(matPremio);
        BalaEnemiga bala = CrearBala(matBala);

        // Asteroides especiales
        Asteroide explosivo = CrearAsteroideEspecial("Asteroide_Explosivo", malla, matExplosivo, Vector3.one * 1.2f,
            2, 2.2f, 50, typeof(AsteroideExplosivo), "prefabOnda", onda);
        Asteroide cristal = CrearAsteroideEspecial("Asteroide_Cristal", malla, matCristal, new Vector3(1.1f, 1.7f, 1.1f),
            6, 1.2f, 150, typeof(AsteroideCristal), "prefabPremio", premio);

        // Enemigos
        VigiaLaser vigia = CrearVigia(matVigia, matOjo, matIris, matPupila, matLaserAviso, matLaserRayo);
        Escupidor escupidor = CrearEscupidor(matEscupidor, matOjo, matPupila, bala);
        MinaRisuena mina = CrearMina(matMina, matPupila, bala, onda);
        Cometa cometa = CrearCometa(matCometa, matCometaAviso);

        CreadorPresentaciones.AnyadirPresentables();
        AssetDatabase.SaveAssets();

        // GestorOleada en la escena
        GameObject gestorGO = GameObject.Find("GestorOleada");
        if (gestorGO == null)
        {
            gestorGO = new GameObject("GestorOleada");
            Undo.RegisterCreatedObjectUndo(gestorGO, "Crear GestorOleada");
        }
        GestorOleada gestor = gestorGO.GetComponent<GestorOleada>();
        if (gestor == null) gestor = Undo.AddComponent<GestorOleada>(gestorGO);

        SerializedObject so = new SerializedObject(gestor);
        so.FindProperty("pequeno").objectReferenceValue = pequeno;
        so.FindProperty("mediano").objectReferenceValue = mediano;
        so.FindProperty("grande").objectReferenceValue = grande;
        so.FindProperty("explosivo").objectReferenceValue = explosivo;
        so.FindProperty("cristal").objectReferenceValue = cristal;
        so.FindProperty("prefabVigia").objectReferenceValue = vigia;
        so.FindProperty("prefabEscupidor").objectReferenceValue = escupidor;
        so.FindProperty("prefabMina").objectReferenceValue = mina;
        so.FindProperty("prefabCometa").objectReferenceValue = cometa;
        so.FindProperty("prefabAviso").objectReferenceValue = aviso;
        so.ApplyModifiedProperties();

        GameObject prueba = GameObject.Find("GeneradorAsteroidesPrueba");
        if (prueba != null)
        {
            Undo.RecordObject(prueba, "Desactivar generador de prueba");
            prueba.SetActive(false);
        }

        EditorSceneManager.MarkSceneDirty(gestorGO.scene);
        Selection.activeGameObject = gestorGO;
        Debug.Log("SpaceDrift: oleada 1 (minuto 1) montada con enemigos. Guarda la escena y dale a Play.");
    }

    // ===================== ENEMIGOS =====================

    private static VigiaLaser CrearVigia(Material cuerpo, Material ojo, Material iris, Material pupila, Material avisoMat, Material rayoMat)
    {
        GameObject raiz = Raiz("Enemigo_Vigia", 0.75f);

        GameObject visual = new GameObject("Visual");
        visual.transform.SetParent(raiz.transform, false);
        Primitiva(PrimitiveType.Sphere, "Cuerpo", visual.transform, Vector3.zero, Vector3.one * 1.6f, cuerpo);
        Primitiva(PrimitiveType.Sphere, "Ojo", visual.transform, new Vector3(0f, 0.05f, -0.45f), Vector3.one * 1.05f, ojo);
        Primitiva(PrimitiveType.Sphere, "Iris", visual.transform, new Vector3(0f, 0.05f, -0.9f), new Vector3(0.45f, 0.6f, 0.2f), iris);
        Primitiva(PrimitiveType.Sphere, "Pupila", visual.transform, new Vector3(0f, 0.05f, -1.0f), new Vector3(0.12f, 0.45f, 0.1f), pupila);
        // "antenas" para que parezca alien
        Primitiva(PrimitiveType.Capsule, "Antena1", visual.transform, new Vector3(-0.4f, 0.9f, 0f), new Vector3(0.12f, 0.35f, 0.12f), cuerpo)
            .transform.localRotation = Quaternion.Euler(0f, 0f, 25f);
        Primitiva(PrimitiveType.Capsule, "Antena2", visual.transform, new Vector3(0.4f, 0.9f, 0f), new Vector3(0.12f, 0.35f, 0.12f), cuerpo)
            .transform.localRotation = Quaternion.Euler(0f, 0f, -25f);

        GameObject pivote = new GameObject("PivoteLaser");
        pivote.transform.SetParent(raiz.transform, false);

        GameObject avisoGO = Primitiva(PrimitiveType.Cube, "Aviso", pivote.transform, new Vector3(20f, 0f, 0f), new Vector3(40f, 0.06f, 0.06f), avisoMat);
        GameObject rayo = Primitiva(PrimitiveType.Cube, "Rayo", pivote.transform, new Vector3(20f, 0f, 0f), new Vector3(40f, 0.6f, 0.3f), rayoMat, true);
        rayo.GetComponent<Collider>().isTrigger = true;
        rayo.AddComponent<DanoContacto>();
        rayo.AddComponent<IgnorarBalas>();

        raiz.AddComponent<DanoContacto>();
        VigiaLaser v = raiz.AddComponent<VigiaLaser>();
        Asignar(v, "pivoteLaser", pivote.transform);
        Asignar(v, "aviso", avisoGO);
        Asignar(v, "rayo", rayo);
        Asignar(v, "visual", visual.transform);

        return Guardar<VigiaLaser>(raiz, CarpetaEnemigos + "/Enemigo_Vigia.prefab");
    }

    private static Escupidor CrearEscupidor(Material cuerpo, Material ojo, Material pupila, BalaEnemiga bala)
    {
        GameObject raiz = Raiz("Enemigo_Escupidor", 0.7f);

        GameObject visual = new GameObject("Visual");
        visual.transform.SetParent(raiz.transform, false);
        Primitiva(PrimitiveType.Sphere, "Cuerpo", visual.transform, Vector3.zero, new Vector3(1.7f, 1.15f, 1.1f), cuerpo);
        Vector3[] ojos = { new Vector3(-0.45f, 0.55f, -0.3f), new Vector3(0f, 0.72f, -0.3f), new Vector3(0.45f, 0.55f, -0.3f) };
        float[] tamanyos = { 0.38f, 0.5f, 0.3f }; // ojos desiguales
        for (int i = 0; i < ojos.Length; i++)
        {
            Primitiva(PrimitiveType.Sphere, "Ojo" + (i + 1), visual.transform, ojos[i], Vector3.one * tamanyos[i], ojo);
            Primitiva(PrimitiveType.Sphere, "Pupila" + (i + 1), visual.transform, ojos[i] + new Vector3(0f, -0.03f, -tamanyos[i] * 0.45f),
                new Vector3(0.06f, tamanyos[i] * 0.6f, 0.05f), pupila);
        }
        Primitiva(PrimitiveType.Sphere, "BocaVisual", visual.transform, new Vector3(0f, -0.35f, -0.45f), new Vector3(0.6f, 0.2f, 0.1f), pupila);

        GameObject boca = new GameObject("Boca");
        boca.transform.SetParent(raiz.transform, false);
        boca.transform.localPosition = new Vector3(0f, -0.6f, 0f);

        raiz.AddComponent<DanoContacto>();
        Escupidor e = raiz.AddComponent<Escupidor>();
        Asignar(e, "prefabBala", bala);
        Asignar(e, "boca", boca.transform);
        Asignar(e, "visual", visual.transform);

        return Guardar<Escupidor>(raiz, CarpetaEnemigos + "/Enemigo_Escupidor.prefab");
    }

    private static MinaRisuena CrearMina(Material cuerpo, Material pupila, BalaEnemiga bala, GameObject onda)
    {
        GameObject raiz = Raiz("Enemigo_Mina", 0.5f);

        GameObject visual = new GameObject("Visual");
        visual.transform.SetParent(raiz.transform, false);
        Primitiva(PrimitiveType.Sphere, "Cuerpo", visual.transform, Vector3.zero, Vector3.one * 0.9f, cuerpo);
        for (int i = 0; i < 6; i++) // pinchos
        {
            float a = i * 60f;
            Vector3 dir = Quaternion.Euler(0f, 0f, a) * Vector3.up;
            GameObject pincho = Primitiva(PrimitiveType.Cylinder, "Pincho" + (i + 1), visual.transform, dir * 0.5f, new Vector3(0.12f, 0.18f, 0.12f), cuerpo);
            pincho.transform.localRotation = Quaternion.Euler(0f, 0f, a);
        }
        // cara sonriente
        Primitiva(PrimitiveType.Sphere, "OjoI", visual.transform, new Vector3(-0.15f, 0.1f, -0.42f), new Vector3(0.08f, 0.14f, 0.05f), pupila);
        Primitiva(PrimitiveType.Sphere, "OjoD", visual.transform, new Vector3(0.15f, 0.1f, -0.42f), new Vector3(0.08f, 0.14f, 0.05f), pupila);
        Primitiva(PrimitiveType.Sphere, "Sonrisa", visual.transform, new Vector3(0f, -0.15f, -0.42f), new Vector3(0.3f, 0.08f, 0.05f), pupila);

        raiz.AddComponent<DanoContacto>();
        MinaRisuena m = raiz.AddComponent<MinaRisuena>();
        Asignar(m, "prefabBala", bala);
        Asignar(m, "prefabOnda", onda);
        Asignar(m, "visual", visual.transform);

        return Guardar<MinaRisuena>(raiz, CarpetaEnemigos + "/Enemigo_Mina.prefab");
    }

    private static Cometa CrearCometa(Material cabezaMat, Material avisoMat)
    {
        GameObject raiz = Raiz("Obstaculo_Cometa", 0f);

        GameObject cabeza = new GameObject("Cabeza");
        cabeza.transform.SetParent(raiz.transform, false);
        SphereCollider col = cabeza.AddComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = 0.4f;
        cabeza.AddComponent<DanoContacto>();
        cabeza.AddComponent<IgnorarBalas>();
        Primitiva(PrimitiveType.Sphere, "Nucleo", cabeza.transform, Vector3.zero, Vector3.one * 0.8f, cabezaMat);
        Primitiva(PrimitiveType.Sphere, "Estela", cabeza.transform, new Vector3(-1.1f, 0f, 0f), new Vector3(2.2f, 0.45f, 0.45f), avisoMat);

        GameObject linea = Primitiva(PrimitiveType.Cube, "LineaAviso", raiz.transform, Vector3.zero, Vector3.one, avisoMat);

        Cometa c = raiz.AddComponent<Cometa>();
        Asignar(c, "cabeza", cabeza.transform);
        Asignar(c, "lineaAviso", linea.transform);

        return Guardar<Cometa>(raiz, CarpetaEnemigos + "/Obstaculo_Cometa.prefab");
    }

    private static BalaEnemiga CrearBala(Material mat)
    {
        GameObject raiz = Raiz("Bala_Enemiga", 0.2f);
        Primitiva(PrimitiveType.Sphere, "Visual", raiz.transform, Vector3.zero, Vector3.one * 0.35f, mat);
        raiz.AddComponent<IgnorarBalas>();
        raiz.AddComponent<BalaEnemiga>();
        return Guardar<BalaEnemiga>(raiz, CarpetaEnemigos + "/Bala_Enemiga.prefab");
    }

    // ===================== ASTEROIDES ESPECIALES Y EFECTOS =====================

    private static Asteroide CrearAsteroideEspecial(string nombre, Mesh malla, Material mat, Vector3 escalaVisual,
        int vida, float velocidad, int puntos, System.Type componenteExtra, string campoExtra, Object valorExtra)
    {
        GameObject raiz = Raiz(nombre, 0.45f * Mathf.Max(escalaVisual.x, escalaVisual.y));

        GameObject visual = new GameObject("Visual");
        visual.transform.SetParent(raiz.transform, false);
        visual.transform.localScale = escalaVisual;
        visual.AddComponent<MeshFilter>().sharedMesh = malla;
        visual.AddComponent<MeshRenderer>().sharedMaterial = mat;

        Asteroide ast = raiz.AddComponent<Asteroide>();
        SerializedObject so = new SerializedObject(ast);
        so.FindProperty("tamanyo").enumValueIndex = (int)TamanyoAsteroide.Mediano;
        so.FindProperty("vidaMaxima").intValue = vida;
        so.FindProperty("puntos").intValue = puntos;
        so.FindProperty("velocidad").floatValue = velocidad;
        so.FindProperty("velocidadGiroMin").floatValue = 30f;
        so.FindProperty("velocidadGiroMax").floatValue = 90f;
        so.FindProperty("prefabTrozo").objectReferenceValue = null;
        so.FindProperty("numeroTrozos").intValue = 0;
        so.FindProperty("visual").objectReferenceValue = visual.transform;
        so.ApplyModifiedPropertiesWithoutUndo();

        Component extra = raiz.AddComponent(componenteExtra);
        Asignar(extra, campoExtra, valorExtra);

        return Guardar<Asteroide>(raiz, CarpetaAsteroides + "/" + nombre + ".prefab");
    }

    private static PremioVida CrearPremio(Material mat)
    {
        GameObject raiz = Raiz("Premio_Vida", 0.6f);

        GameObject visual;
        Sprite corazon = AssetDatabase.LoadAssetAtPath<Sprite>(RutaCorazon);
        if (corazon != null)
        {
            visual = new GameObject("Visual");
            SpriteRenderer sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = corazon;
            sr.color = Hex("#c4605a");
            visual.transform.SetParent(raiz.transform, false);
        }
        else
        {
            visual = Primitiva(PrimitiveType.Sphere, "Visual", raiz.transform, Vector3.zero, Vector3.one * 0.8f, mat);
        }

        PremioVida premio = raiz.AddComponent<PremioVida>();
        Asignar(premio, "visual", visual.transform);
        return Guardar<PremioVida>(raiz, CarpetaEfectos + "/Premio_Vida.prefab");
    }

    private static AvisoEntrada CrearAviso(Material mat)
    {
        GameObject raiz = new GameObject("Aviso_Entrada");
        GameObject disco = Primitiva(PrimitiveType.Cylinder, "Visual", raiz.transform, Vector3.zero, new Vector3(0.5f, 0.03f, 0.5f), mat);
        disco.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); // de cara a la cámara
        raiz.AddComponent<AvisoEntrada>();
        return Guardar<AvisoEntrada>(raiz, CarpetaEfectos + "/Aviso_Entrada.prefab");
    }

    private static GameObject CrearOnda(Material mat)
    {
        GameObject onda = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        onda.name = "Onda_Explosion";
        Object.DestroyImmediate(onda.GetComponent<Collider>());
        onda.GetComponent<MeshRenderer>().sharedMaterial = mat;
        onda.AddComponent<OndaExplosion>();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(onda, CarpetaEfectos + "/Onda_Explosion.prefab");
        Object.DestroyImmediate(onda);
        return prefab;
    }

    // ===================== UTILIDADES =====================

    private static GameObject Raiz(string nombre, float radioCollider)
    {
        GameObject raiz = new GameObject(nombre);
        Rigidbody rb = raiz.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

        if (radioCollider > 0f)
        {
            SphereCollider col = raiz.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = radioCollider;
        }
        return raiz;
    }

    private static GameObject Primitiva(PrimitiveType tipo, string nombre, Transform padre, Vector3 posicion, Vector3 escala, Material mat, bool conCollider = false)
    {
        GameObject g = GameObject.CreatePrimitive(tipo);
        g.name = nombre;
        if (!conCollider) Object.DestroyImmediate(g.GetComponent<Collider>());
        g.GetComponent<MeshRenderer>().sharedMaterial = mat;
        g.transform.SetParent(padre, false);
        g.transform.localPosition = posicion;
        g.transform.localScale = escala;
        return g;
    }

    private static T Guardar<T>(GameObject raiz, string ruta) where T : Component
    {
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(raiz, ruta);
        Object.DestroyImmediate(raiz);
        return prefab.GetComponent<T>();
    }

    private static void Asignar(Object objeto, string campo, Object valor)
    {
        SerializedObject so = new SerializedObject(objeto);
        SerializedProperty prop = so.FindProperty(campo);
        if (prop == null)
        {
            Debug.LogError("SpaceDrift: no existe el campo '" + campo + "' en " + objeto.GetType().Name);
            return;
        }
        prop.objectReferenceValue = valor;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static Asteroide CargarAsteroide(string nombre)
    {
        GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>(CarpetaAsteroides + "/" + nombre + ".prefab");
        return go != null ? go.GetComponent<Asteroide>() : null;
    }

    private static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString(hex, out Color c);
        return c;
    }

    private static Material MaterialLit(string nombre, Color color, Color emision, float suavidad)
    {
        string ruta = CarpetaMateriales + "/" + nombre + ".mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (mat != null) return mat;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        mat = new Material(shader);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", suavidad);
        if (emision.maxColorComponent > 0.01f)
        {
            mat.EnableKeyword("_EMISSION");
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", emision);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }

        AssetDatabase.CreateAsset(mat, ruta);
        return mat;
    }

    private static Material MaterialUnlit(string nombre, Color color)
    {
        string ruta = CarpetaMateriales + "/" + nombre + ".mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (mat != null) return mat;

        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null) shader = Shader.Find("Unlit/Color");
        mat = new Material(shader);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);

        AssetDatabase.CreateAsset(mat, ruta);
        return mat;
    }

    private static void CrearCarpeta(string padre, string nombre)
    {
        if (!AssetDatabase.IsValidFolder(padre + "/" + nombre)) AssetDatabase.CreateFolder(padre, nombre);
    }
}

using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Menú SpaceDrift → Montar diseños Luis
// Pone en el juego los modelos 3D de Luis (hechos en Blender) en lugar de las figuras provisionales:
//  - NAVE: Nave_Juego (+ su fuego de partículas) en la nave del jugador (y en la nave 2, que es una copia).
//  - ASTEROIDES: el Meteorito en todos los tamaños (el explosivo y el de cristal mantienen su color).
//  - HERMANOS TRASTO: el Alien (con sus partículas) de piloto en cada platillo.
//  - JEFE RADÓN (oleada 2): el Alien_Jefe con su material ácido y sus animaciones; su mano de ataque, con "Acido mano".
//  - PREMIO DE VIDA: la Estrella.
// Los modelos se ajustan solos al tamaño de lo que sustituyen; las colisiones y la jugabilidad no cambian.
// Lo provisional que se sustituye se borra.
public static class MontarDisenosLuis
{
    private const string Partida = "Assets/Scenes/EscenaOleada1.unity";

    private const string PrefabNave = "Assets/Prefab/Nave_Juego+particulas.prefab";
    private const string PrefabMeteorito = "Assets/Prefab/Meteorit.prefab";
    private const string PrefabAlien = "Assets/Prefab/Alien+particulas.prefab";
    private const string PrefabJefe = "Assets/Prefab/Alien_Jefe.prefab";
    private const string PrefabEstrella = "Assets/Prefab/Estrella.prefab";
    private const string ModeloMeteorito = "Assets/Modelos 3D/Meteorito.glb";
    private const string MaterialMano = "Assets/Shaders/Acido mano.mat";
    private const string ControladorJefe = "Assets/ManoMovimiento.controller";
    private const string MallaProvisional = "Assets/Prefab/Asteroides/MallaAsteroideProvisional.asset";

    private const string Contenedor = "DisenoLuis";

    // Orientación de cada modelo para la cámara del juego (mira hacia +Z, el juego está en el plano XY).
    // La nave de Luis tiene el morro hacia -Z y la cabina hacia +Y: se gira para que el morro apunte arriba
    // y la cabina mire a la cámara. Si algún modelo sale girado, se cambia aquí y se vuelve a montar.
    private static readonly Vector3 GiroNave = new Vector3(90f, 180f, 0f);
    private static readonly Vector3 GiroAlien = Vector3.zero;
    private static readonly Vector3 GiroJefe = Vector3.zero;
    private static readonly Vector3 GiroEstrella = Vector3.zero;

    [MenuItem("SpaceDrift/Montar diseños Luis", false, 42)]
    public static void Montar()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("SpaceDrift", "Para de jugar antes de montar.", "Vale"); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        string antes = SceneManager.GetActiveScene().path;
        List<string> hecho = new List<string>();

        try
        {
            hecho.Add(MontarNave());
            hecho.AddRange(MontarAsteroides());
            hecho.AddRange(MontarHermanos());
            hecho.Add(MontarJefe());
            hecho.Add(MontarEstrella());
            hecho.Add(BorrarProvisional());
        }
        catch (System.Exception e)
        {
            Debug.LogException(e);
            hecho.Add("¡ERROR! " + e.Message + " (mira la consola)");
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        if (!string.IsNullOrEmpty(antes)) EditorSceneManager.OpenScene(antes, OpenSceneMode.Single);

        string resumen = string.Join("\n· ", hecho.Where(h => !string.IsNullOrEmpty(h)));
        Debug.Log("SpaceDrift: diseños de Luis\n· " + resumen);
        EditorUtility.DisplayDialog("SpaceDrift · Diseños de Luis", "· " + resumen + "\n\nPruébalo con SpaceDrift → Jugar desde → Oleada 1.", "Vale");
    }

    // ======================= NAVE =======================

    private static string MontarNave()
    {
        GameObject prefab = Cargar<GameObject>(PrefabNave);
        if (prefab == null) return "Nave: falta " + PrefabNave;

        Scene escena = EditorSceneManager.OpenScene(Partida, OpenSceneMode.Single);
        VidaNave nave = Object.FindObjectsByType<VidaNave>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault();
        if (nave == null) return "Nave: no hay nave en la partida";
        Transform raiz = nave.transform;
        if (raiz.Find(Contenedor) != null) return "Nave: ya estaba montada ✔";

        Transform viejo = raiz.Find("VisualPrueba");
        List<Renderer> rViejos = viejo != null
            ? viejo.GetComponentsInChildren<Renderer>(true).Where(r => r.gameObject.name != "Llama").ToList()
            : new List<Renderer>();
        Bounds objetivo = rViejos.Count > 0 ? BoundsEn(raiz, rViejos) : new Bounds(Vector3.zero, new Vector3(1f, 1.3f, 0.5f));

        Transform cont = CrearContenedor(raiz, viejo);
        Poner(prefab, cont, GiroNave, objetivo, 1.15f, raiz);

        // La nave gira su parte visual según hacia dónde se mueve: ahora es el diseño de Luis
        Asignar(nave.GetComponent<ShipMovement>(), "visualNave", cont);
        DisparoNave disparo = nave.GetComponent<DisparoNave>();
        Asignar(disparo, "canon", null);
        Asignar(disparo, "indicadorCarga", null);

        // Fuera lo provisional: la nave de piezas, el cañón y el aro de pruebas
        foreach (string n in new[] { "VisualPrueba", "CanonPrueba", "AroPrueba" })
        {
            Transform t = raiz.Find(n);
            if (t != null) Object.DestroyImmediate(t.gameObject);
        }

        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        return "Nave del jugador: Nave_Juego con su fuego ✔";
    }

    // ======================= ASTEROIDES =======================

    private static IEnumerable<string> MontarAsteroides()
    {
        GameObject prefab = Cargar<GameObject>(PrefabMeteorito);
        Mesh malla = AssetDatabase.LoadAllAssetsAtPath(ModeloMeteorito).OfType<Mesh>().FirstOrDefault();
        if (prefab == null || malla == null) { yield return "Asteroides: falta el Meteorito de Luis"; yield break; }

        int normales = 0, especiales = 0;
        foreach (string ruta in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefab/Asteroides" }).Select(AssetDatabase.GUIDToAssetPath))
        {
            GameObject raizGO = PrefabUtility.LoadPrefabContents(ruta);
            try
            {
                Transform raiz = raizGO.transform;
                Asteroide ast = raizGO.GetComponent<Asteroide>();
                Transform viejo = raiz.Find("Visual");
                if (ast == null || viejo == null || raiz.Find(Contenedor) != null) continue;
                bool especial = raizGO.GetComponent<AsteroideExplosivo>() != null || raizGO.GetComponent<AsteroideCristal>() != null;

                if (especial)
                {
                    // El explosivo y el de cristal se reconocen por su color: forma del Meteorito, color propio
                    MeshFilter mf = viejo.GetComponent<MeshFilter>();
                    if (mf != null && mf.sharedMesh != null && mf.sharedMesh != malla)
                    {
                        Vector3 antes = mf.sharedMesh.bounds.size, ahora = malla.bounds.size;
                        mf.sharedMesh = malla;
                        viejo.localScale = Vector3.Scale(viejo.localScale, new Vector3(antes.x / ahora.x, antes.y / ahora.y, antes.z / ahora.z));
                        especiales++;
                    }
                }
                else
                {
                    Bounds objetivo = BoundsEn(raiz, viejo.GetComponentsInChildren<Renderer>(true));
                    Transform cont = CrearContenedor(raiz, viejo);
                    Poner(prefab, cont, Vector3.zero, objetivo, 1f, raiz);
                    Asignar(ast, "visual", cont);
                    Object.DestroyImmediate(viejo.gameObject);
                    normales++;
                }
                PrefabUtility.SaveAsPrefabAsset(raizGO, ruta);
            }
            finally { PrefabUtility.UnloadPrefabContents(raizGO); }
        }
        yield return "Asteroides: Meteorito en " + normales + " tamaños" + (especiales > 0 ? " y forma de meteorito en " + especiales + " especiales" : "") + " ✔";
    }

    // ======================= HERMANOS TRASTO =======================

    private static readonly HashSet<string> PiezasPiloto = new HashSet<string> { "Cabeza", "Ojo", "Pupila", "Antena", "Bolita", "Boca", "Ceja" };

    private static IEnumerable<string> MontarHermanos()
    {
        GameObject prefab = Cargar<GameObject>(PrefabAlien);
        if (prefab == null) { yield return "Hermanos: falta " + PrefabAlien; yield break; }
        int n = 0;
        foreach (string ruta in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefab/Oleada1" }).Select(AssetDatabase.GUIDToAssetPath))
        {
            GameObject raizGO = PrefabUtility.LoadPrefabContents(ruta);
            try
            {
                Transform visual = raizGO.transform.Find("Visual");
                if (raizGO.GetComponent<HermanoAlien>() == null || visual == null || visual.Find(Contenedor) != null) continue;

                // El piloto provisional (cabeza, ojos, antenas...) se sustituye por el Alien de Luis; el platillo se queda
                List<Transform> piloto = new List<Transform>();
                foreach (Transform hijo in visual) if (PiezasPiloto.Contains(hijo.name)) piloto.Add(hijo);
                if (piloto.Count == 0) continue;
                Bounds objetivo = BoundsEn(visual, piloto.SelectMany(p => p.GetComponentsInChildren<Renderer>(true)));

                Transform cont = new GameObject(Contenedor).transform;
                cont.SetParent(visual, false);
                Poner(prefab, cont, GiroAlien, objetivo, 1.5f, raizGO.transform);
                foreach (Transform p in piloto) Object.DestroyImmediate(p.gameObject);

                PrefabUtility.SaveAsPrefabAsset(raizGO, ruta);
                n++;
            }
            finally { PrefabUtility.UnloadPrefabContents(raizGO); }
        }
        yield return n > 0 ? "Hermanos Trasto: el Alien de piloto en " + n + " platillos ✔" : "Hermanos Trasto: ya estaban montados ✔";
    }

    // ======================= JEFE RADÓN =======================

    private static readonly HashSet<string> PiezasConservar = new HashSet<string> { "Cabeza", "OjoIzq", "OjoDer", "Boca", "Nucleo" };

    private static string MontarJefe()
    {
        GameObject prefab = Cargar<GameObject>(PrefabJefe);
        if (prefab == null) return "Jefe Radón: falta " + PrefabJefe + " (¿está fusionada la rama T21 de Luis?)";
        string ruta = "Assets/Prefab/Oleada2/Jefe_Radon.prefab";
        if (Cargar<GameObject>(ruta) == null) return "Jefe Radón: no se encuentra su prefab";

        GameObject raizGO = PrefabUtility.LoadPrefabContents(ruta);
        try
        {
            JefeRadon jefe = raizGO.GetComponent<JefeRadon>();
            Transform visual = raizGO.transform.Find("Visual");
            if (jefe == null || visual == null) return "Jefe Radón: estructura inesperada";

            // Si ya estaba montado se vuelve a montar (Luis puede haber actualizado su jefe)
            Transform viejoCont = visual.Find(Contenedor);
            List<Renderer> viejos = visual.GetComponentsInChildren<Renderer>(true)
                .Where(r => r.gameObject.name != "Nucleo" && (viejoCont == null || !r.transform.IsChildOf(viejoCont))).ToList();
            Bounds objetivo = viejos.Count > 0 ? BoundsEn(visual, viejos) : BoundsColisiones(visual, raizGO);
            if (viejoCont != null) Object.DestroyImmediate(viejoCont.gameObject);

            // Materiales de Luis más tranquilos: su gelatina ácida se movía tanto que parecía un fallo
            Material cabezaM = CopiaAcido("Assets/Shaders/Jefe acido.mat", "Assets/Materiales/Radon_Cabeza.mat", 1f, 0.015f, 0.9f);
            Material cuerpoM = CopiaAcido("Assets/Shaders/Jefe acido.mat", "Assets/Materiales/Radon_Cuerpo.mat", 0.75f, 0.02f, 0.95f);
            Material anilloM = CopiaAcido("Assets/Shaders/Jefe acido.mat", "Assets/Materiales/Radon_Anillo.mat", 0.4f, 0f, 1f);
            Material manoM = CopiaAcido(MaterialMano, "Assets/Materiales/Radon_Mano.mat", 1f, 0.015f, 0.9f);

            // 1) La cabeza: el Alien_Jefe de Luis
            Transform cont = new GameObject(Contenedor).transform;
            cont.SetParent(visual, false);
            GameObject modelo = Poner(prefab, cont, GiroJefe, objetivo, 1.05f, raizGO.transform);
            if (cabezaM != null)
                foreach (Renderer r in modelo.GetComponentsInChildren<Renderer>(true))
                {
                    if (r is ParticleSystemRenderer) continue;
                    Material[] mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++)
                        mats[i] = mats[i] != null && mats[i].name.ToLowerInvariant().Contains("mano") && manoM != null ? manoM : cabezaM;
                    r.sharedMaterials = mats;
                }

            // Sus animaciones (si el prefab de Luis no trae su propio Animator)
            RuntimeAnimatorController ctrl = Cargar<RuntimeAnimatorController>(ControladorJefe);
            Animator an = modelo.GetComponentInChildren<Animator>(true);
            if (an == null && ctrl != null) { an = modelo.AddComponent<Animator>(); an.runtimeAnimatorController = ctrl; }
            if (an != null && an.runtimeAnimatorController != null && modelo.GetComponent<AnimacionesJefe>() == null && an.gameObject == modelo)
                modelo.AddComponent<AnimacionesJefe>();

            // 2) El cuerpo de gusano: segmentos que salen de debajo de la cabeza y se hunden en el planeta
            Bounds cab = BoundsEn(cont, Solidos(modelo));
            float ancho = Mathf.Max(cab.size.x, cab.size.y);
            Transform cuerpo = new GameObject("CuerpoGusano").transform;
            cuerpo.SetParent(cont, false);
            cuerpo.localPosition = new Vector3(cab.center.x, cab.min.y + ancho * 0.15f, cab.center.z + ancho * 0.1f);
            Mesh esfera = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
            const int n = 9;
            Transform[] segs = new Transform[n];
            for (int i = 0; i < n; i++)
            {
                float tam = ancho * Mathf.Lerp(0.62f, 0.3f, i / (n - 1f));
                GameObject seg = new GameObject("Segmento" + (i + 1));
                seg.transform.SetParent(cuerpo, false);
                seg.transform.localScale = new Vector3(tam, tam * 0.8f, tam);
                seg.AddComponent<MeshFilter>().sharedMesh = esfera;
                seg.AddComponent<MeshRenderer>().sharedMaterial = cuerpoM;
                // Anillo oscuro entre segmentos: le da aspecto de gusano
                GameObject anillo = new GameObject("Anillo");
                anillo.transform.SetParent(seg.transform, false);
                anillo.transform.localPosition = new Vector3(0f, 0.42f, 0f);
                anillo.transform.localScale = new Vector3(1.08f, 0.22f, 1.08f);
                anillo.AddComponent<MeshFilter>().sharedMesh = esfera;
                anillo.AddComponent<MeshRenderer>().sharedMaterial = anilloM;
                segs[i] = seg.transform;
            }
            cuerpo.gameObject.AddComponent<CuerpoGusano>().Configurar(segs, ancho * 0.42f);

            // Fuera las piezas provisionales; las que usa el script (cabeza, ojos, boca, núcleo) se quedan sin malla
            foreach (Renderer r in viejos.ToList())
            {
                if (r == null) continue;
                GameObject go = r.gameObject;
                if (PiezasConservar.Contains(go.name))
                {
                    Object.DestroyImmediate(r);
                    MeshFilter mf = go.GetComponent<MeshFilter>();
                    if (mf != null) Object.DestroyImmediate(mf);
                }
                else if (go.transform.childCount == 0 || go.GetComponentsInChildren<Transform>(true).All(t => !PiezasConservar.Contains(t.name)))
                    Object.DestroyImmediate(go);
            }

            // La mano que golpea (la que hace daño): con el material ácido de Luis
            Transform mano = raizGO.transform.Find("Mano");
            if (mano != null && manoM != null)
                foreach (Renderer r in mano.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = manoM;

            PrefabUtility.SaveAsPrefabAsset(raizGO, ruta);
            return "Jefe Radón: gusano gigante con la cabeza de Luis (Alien_Jefe) y su material ácido ✔";
        }
        finally { PrefabUtility.UnloadPrefabContents(raizGO); }
    }

    // Copia de un material ácido de Luis con la gelatina más suave y menos transparencia (se veía "glitcheado")
    private static Material CopiaAcido(string origen, string destino, float brillo, float gelatina, float opacidad)
    {
        Material o = Cargar<Material>(origen);
        if (o == null) return null;
        Material m = Cargar<Material>(destino);
        if (m == null) { m = new Material(o); AssetDatabase.CreateAsset(m, destino); }
        else { m.shader = o.shader; m.CopyPropertiesFromMaterial(o); }
        if (m.HasProperty("_Color")) { Color c = o.GetColor("_Color"); m.SetColor("_Color", new Color(c.r * brillo, c.g * brillo, c.b * brillo, c.a)); }
        if (m.HasProperty("_JellyAmplitude")) m.SetFloat("_JellyAmplitude", gelatina);
        if (m.HasProperty("_JellySpeed")) m.SetFloat("_JellySpeed", Mathf.Min(m.GetFloat("_JellySpeed"), 3f));
        if (m.HasProperty("_GreenAlpha")) m.SetFloat("_GreenAlpha", opacidad);
        if (m.HasProperty("_OutlineWidth")) m.SetFloat("_OutlineWidth", 0.012f);
        EditorUtility.SetDirty(m);
        return m;
    }

    // ======================= PREMIO DE VIDA =======================

    private static string MontarEstrella()
    {
        GameObject prefab = Cargar<GameObject>(PrefabEstrella);
        string ruta = "Assets/Prefab/Efectos/Premio_Vida.prefab";
        if (prefab == null || Cargar<GameObject>(ruta) == null) return "Premio de vida: falta la Estrella o el premio";

        GameObject raizGO = PrefabUtility.LoadPrefabContents(ruta);
        try
        {
            PremioVida premio = raizGO.GetComponent<PremioVida>();
            Transform viejo = raizGO.transform.Find("Visual");
            if (premio == null || viejo == null || raizGO.transform.Find(Contenedor) != null) return "Premio de vida: ya estaba montado ✔";
            Bounds objetivo = BoundsEn(raizGO.transform, viejo.GetComponentsInChildren<Renderer>(true));
            Transform cont = CrearContenedor(raizGO.transform, viejo);
            Poner(prefab, cont, GiroEstrella, objetivo, 1.1f, raizGO.transform);
            Asignar(premio, "visual", cont);
            Object.DestroyImmediate(viejo.gameObject);
            PrefabUtility.SaveAsPrefabAsset(raizGO, ruta);
            return "Premio de vida: la Estrella ✔";
        }
        finally { PrefabUtility.UnloadPrefabContents(raizGO); }
    }

    // ======================= LIMPIEZA =======================

    private static string BorrarProvisional()
    {
        if (Cargar<Object>(MallaProvisional) == null) return "";
        string guid = AssetDatabase.AssetPathToGUID(MallaProvisional);
        foreach (string ruta in AssetDatabase.FindAssets("t:Prefab").Select(AssetDatabase.GUIDToAssetPath))
            if (AssetDatabase.GetDependencies(ruta, false).Contains(MallaProvisional)) return "Malla provisional de asteroides: aún se usa en " + ruta + " (no se borra)";
        AssetDatabase.DeleteAsset(MallaProvisional);
        return "Borrada la malla provisional de los asteroides ✔";
    }

    // ======================= AYUDAS =======================

    private static T Cargar<T>(string ruta) where T : Object => AssetDatabase.LoadAssetAtPath<T>(ruta);

    // Contenedor en el mismo sitio que la pieza que sustituye (para que los scripts lo muevan igual)
    private static Transform CrearContenedor(Transform padre, Transform viejo)
    {
        Transform cont = new GameObject(Contenedor).transform;
        cont.SetParent(padre, false);
        if (viejo != null)
        {
            cont.localPosition = viejo.localPosition;
            cont.localRotation = Quaternion.identity;
            cont.SetSiblingIndex(viejo.GetSiblingIndex());
        }
        return cont;
    }

    // Pone el prefab de Luis dentro del contenedor, girado, y lo ajusta al tamaño y al centro de 'objetivo'
    // ('objetivo' está en el espacio de 'espacio'). Quita colisiones y físicas propias del modelo:
    // las del juego (las del objeto raíz) son las que cuentan.
    private static GameObject Poner(GameObject prefab, Transform cont, Vector3 giro, Bounds objetivo, float ajuste, Transform espacio)
    {
        GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, cont);
        inst.name = "Modelo_" + prefab.name;
        Transform t = inst.transform;
        t.localPosition = Vector3.zero;
        t.localRotation = Quaternion.Euler(giro);
        t.localScale = Vector3.one;

        foreach (Collider c in inst.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
        foreach (Rigidbody rb in inst.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(rb);
        foreach (ParticleSystem ps in inst.GetComponentsInChildren<ParticleSystem>(true))
        {
            ParticleSystem.MainModule main = ps.main;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy; // las partículas crecen y encogen con el modelo
        }

        List<Renderer> rs = Solidos(inst);
        if (rs.Count == 0) return inst;
        Bounds b = BoundsEn(espacio, rs);
        float tamObjetivo = Mathf.Max(objetivo.size.x, objetivo.size.y);
        float tamModelo = Mathf.Max(b.size.x, b.size.y);
        if (tamModelo > 0.0001f && tamObjetivo > 0.0001f) t.localScale = Vector3.one * (tamObjetivo / tamModelo * ajuste);

        // Centrar en el plano XY
        b = BoundsEn(espacio, rs);
        Vector3 desfase = objetivo.center - b.center;
        desfase.z = 0f;
        t.position += espacio.TransformVector(desfase);
        return inst;
    }

    // Tamaño a partir de las colisiones del objeto raíz (esferas y cajas), sin depender de la física
    private static Bounds BoundsColisiones(Transform espacio, GameObject raiz)
    {
        bool hay = false;
        Bounds total = new Bounds();
        System.Action<Vector3> meter = p =>
        {
            Vector3 l = espacio.InverseTransformPoint(p);
            if (!hay) { total = new Bounds(l, Vector3.zero); hay = true; } else total.Encapsulate(l);
        };
        foreach (SphereCollider s in raiz.GetComponents<SphereCollider>())
        {
            Vector3 c = s.transform.TransformPoint(s.center);
            float r = s.radius * Mathf.Max(s.transform.lossyScale.x, s.transform.lossyScale.y);
            meter(c + new Vector3(-r, -r, 0f)); meter(c + new Vector3(r, r, 0f));
        }
        foreach (BoxCollider b in raiz.GetComponents<BoxCollider>())
        {
            meter(b.transform.TransformPoint(b.center - b.size * 0.5f)); meter(b.transform.TransformPoint(b.center + b.size * 0.5f));
        }
        return hay ? total : new Bounds(Vector3.zero, new Vector3(6f, 6f, 3f));
    }

    private static List<Renderer> Solidos(GameObject go) =>
        go.GetComponentsInChildren<Renderer>(true).Where(r => !(r is ParticleSystemRenderer) && !(r is TrailRenderer) && !(r is LineRenderer)).ToList();

    // Caja que envuelve unos renderers, en el espacio local de 'espacio'
    private static Bounds BoundsEn(Transform espacio, IEnumerable<Renderer> renderers)
    {
        bool hay = false;
        Bounds total = new Bounds();
        foreach (Renderer r in renderers)
        {
            if (r == null) continue;
            Bounds w = r.bounds;
            if (w.size == Vector3.zero) continue;
            Vector3 c = w.center, e = w.extents;
            for (int i = 0; i < 8; i++)
            {
                Vector3 p = espacio.InverseTransformPoint(c + new Vector3((i & 1) == 0 ? -e.x : e.x, (i & 2) == 0 ? -e.y : e.y, (i & 4) == 0 ? -e.z : e.z));
                if (!hay) { total = new Bounds(p, Vector3.zero); hay = true; } else total.Encapsulate(p);
            }
        }
        return hay ? total : new Bounds(Vector3.zero, Vector3.one);
    }

    private static void Asignar(Object obj, string campo, Object valor)
    {
        if (obj == null) return;
        SerializedObject so = new SerializedObject(obj);
        SerializedProperty p = so.FindProperty(campo);
        if (p == null) { Debug.LogWarning("SpaceDrift: no existe '" + campo + "' en " + obj.GetType().Name); return; }
        p.objectReferenceValue = valor;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}

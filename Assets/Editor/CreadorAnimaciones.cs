using UnityEditor;
using UnityEngine;

// Menú SpaceDrift → Pulir animaciones de enemigos
// Añade AnimacionViva a los prefabs de enemigos, obstáculos y premios, con ajustes para cada uno,
// y un CONTORNO negro grueso a cada pieza (estilo dibujo animado, técnica del "casco invertido":
// una copia un poco más grande de la pieza, negra y vista por dentro).
// Se puede ejecutar las veces que haga falta (sustituye la anterior).
public static class CreadorAnimaciones
{
    private struct Ajuste
    {
        public string ruta; public bool pop; public float respirar, velocidad, balanceo, golpe;
        public Ajuste(string r, bool p, float resp, float vel, float bal, float gol) { ruta = r; pop = p; respirar = resp; velocidad = vel; balanceo = bal; golpe = gol; }
    }

    private static readonly Ajuste[] Ajustes =
    {
        new Ajuste("Assets/Prefab/Enemigos/Enemigo_Escupidor.prefab", true, 0.07f, 1.8f, 4f, 0.3f),
        new Ajuste("Assets/Prefab/Enemigos/Enemigo_Mina.prefab", true, 0.06f, 2.6f, 0f, 0.3f),
        new Ajuste("Assets/Prefab/Enemigos/Enemigo_Vigia.prefab", true, 0.04f, 1.5f, 0f, 0.25f),
        new Ajuste("Assets/Prefab/Oleada2/Enemigo_Burbuja.prefab", true, 0f, 1f, 0f, 0.35f),
        new Ajuste("Assets/Prefab/Oleada2/Enemigo_Medusa.prefab", true, 0.08f, 1.2f, 6f, 0.3f),
        new Ajuste("Assets/Prefab/Oleada2/Jefe_Radon.prefab", false, 0.025f, 0.7f, 1.5f, 0.06f),
        new Ajuste("Assets/Prefab/Oleada3/Enemigo_Caza.prefab", false, 0.03f, 3f, 3f, 0.3f),
        new Ajuste("Assets/Prefab/Oleada1/Hermano_Bruto.prefab", false, 0.035f, 1.2f, 3f, 0.2f),
        new Ajuste("Assets/Prefab/Oleada1/Hermano_Chispa.prefab", false, 0.04f, 1.8f, 5f, 0.25f),
        new Ajuste("Assets/Prefab/Oleada1/Hermano_Pipo.prefab", false, 0.05f, 2.6f, 8f, 0.3f),
        new Ajuste("Assets/Prefab/Oleada3/Jaula_Especimen.prefab", false, 0.03f, 1f, 0f, 0.25f),
        new Ajuste("Assets/Prefab/Efectos/Premio_Vida.prefab", true, 0.08f, 1.6f, 0f, 0f),
        new Ajuste("Assets/Prefab/Asteroides/Asteroide_Pequeno.prefab", false, 0f, 1f, 0f, 0.25f),
        new Ajuste("Assets/Prefab/Asteroides/Asteroide_Mediano.prefab", false, 0f, 1f, 0f, 0.22f),
        new Ajuste("Assets/Prefab/Asteroides/Asteroide_Grande.prefab", false, 0f, 1f, 0f, 0.18f),
        new Ajuste("Assets/Prefab/Asteroides/Asteroide_Gigante.prefab", false, 0f, 1f, 0f, 0.12f),
        new Ajuste("Assets/Prefab/Asteroides/Asteroide_Explosivo.prefab", false, 0.05f, 3f, 0f, 0.22f),
        new Ajuste("Assets/Prefab/Asteroides/Asteroide_Cristal.prefab", false, 0f, 1f, 0f, 0.22f),
    };

    private const float GrosorContorno = 0.045f;
    private const string NombreContorno = "__Contorno";
    private static readonly string[] SoloContorno = { "Assets/Prefab/Oleada3/Jefe_Recolector.prefab" };
    private static Material materialContorno;

    [MenuItem("SpaceDrift/Pulir animaciones de enemigos")]
    public static void Pulir()
    {
        int hechos = 0;
        materialContorno = CrearMaterialContorno();
        foreach (string ruta in SoloContorno)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(ruta) == null) continue;
            GameObject r = PrefabUtility.LoadPrefabContents(ruta);
            Contornos(r);
            PrefabUtility.SaveAsPrefabAsset(r, ruta);
            PrefabUtility.UnloadPrefabContents(r);
        }
        foreach (Ajuste a in Ajustes)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(a.ruta) == null) { Debug.LogWarning("SpaceDrift: no encuentro " + a.ruta); continue; }
            GameObject raiz = PrefabUtility.LoadPrefabContents(a.ruta);
            foreach (AnimacionViva vieja in raiz.GetComponents<AnimacionViva>()) Object.DestroyImmediate(vieja);
            Contornos(raiz);

            Transform visual = BuscarVisual(raiz.transform);
            if (visual == null)
            {
                Debug.LogWarning("SpaceDrift: " + a.ruta + " no tiene una parte visual separada; lo salto.");
                PrefabUtility.UnloadPrefabContents(raiz);
                continue;
            }

            AnimacionViva av = raiz.AddComponent<AnimacionViva>();
            SerializedObject so = new SerializedObject(av);
            so.FindProperty("objetivo").objectReferenceValue = visual;
            so.FindProperty("aparecerConPop").boolValue = a.pop;
            so.FindProperty("respirar").floatValue = a.respirar;
            so.FindProperty("velocidad").floatValue = a.velocidad;
            so.FindProperty("balanceo").floatValue = a.balanceo;
            so.FindProperty("fuerzaGolpe").floatValue = a.golpe;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(raiz, a.ruta);
            PrefabUtility.UnloadPrefabContents(raiz);
            Debug.Log("SpaceDrift: animación en " + System.IO.Path.GetFileNameWithoutExtension(a.ruta) + " (anima '" + visual.name + "')");
            hechos++;
        }
        AssetDatabase.SaveAssets();
        EditorUtility.DisplayDialog("Animaciones", "Animación añadida a " + hechos + " prefabs. Mira la consola para el detalle.", "Vale");
    }

    // ---------- Contornos ----------

    private static Material CrearMaterialContorno()
    {
        const string ruta = "Assets/Materiales/Contorno.mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m == null)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Unlit");
            if (s == null) s = Shader.Find("Unlit/Color");
            m = new Material(s);
            if (!AssetDatabase.IsValidFolder("Assets/Materiales")) AssetDatabase.CreateFolder("Assets", "Materiales");
            AssetDatabase.CreateAsset(m, ruta);
        }
        Color tinta = new Color(0.08f, 0.04f, 0.12f, 1f);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", tinta);
        if (m.HasProperty("_Color")) m.SetColor("_Color", tinta);
        if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 1f); // dibuja solo las caras de DENTRO → se ve como un borde
        EditorUtility.SetDirty(m);
        return m;
    }

    private static void Contornos(GameObject raiz)
    {
        // Quita los de una pasada anterior
        foreach (Transform t in raiz.GetComponentsInChildren<Transform>(true))
            if (t != null && t.name == NombreContorno) Object.DestroyImmediate(t.gameObject);

        foreach (MeshFilter mf in raiz.GetComponentsInChildren<MeshFilter>(true))
        {
            MeshRenderer mr = mf.GetComponent<MeshRenderer>();
            if (mr == null || mf.sharedMesh == null) continue;
            Vector3 tam = Vector3.Scale(mf.sharedMesh.bounds.size, Abs(mf.transform.lossyScale));
            GameObject c = new GameObject(NombreContorno);
            c.transform.SetParent(mf.transform, false);
            c.transform.localScale = new Vector3(Factor(tam.x), Factor(tam.y), Factor(tam.z));
            c.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
            MeshRenderer r = c.AddComponent<MeshRenderer>();
            r.sharedMaterial = materialContorno;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }
    }

    private static float Factor(float tamMundo) { return Mathf.Min(1.6f, 1f + 2f * GrosorContorno / Mathf.Max(tamMundo, 0.01f)); }
    private static Vector3 Abs(Vector3 v) { return new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z)); }

    // La parte visual: un hijo llamado "Visual" o, si no, el primer hijo con dibujos y sin colliders ni láseres
    private static Transform BuscarVisual(Transform raiz)
    {
        Transform v = raiz.Find("Visual");
        if (v != null) return v;
        foreach (Transform hijo in raiz)
        {
            string n = hijo.name.ToLower();
            if (n.Contains("laser") || n.Contains("láser") || n.Contains("aviso") || n.Contains("rayo") || n.Contains("mano") || n.Contains("boca")) continue;
            if (hijo.GetComponentInChildren<Collider>(true) != null) continue;
            if (hijo.GetComponentInChildren<Renderer>(true) == null) continue;
            return hijo;
        }
        return null;
    }
}

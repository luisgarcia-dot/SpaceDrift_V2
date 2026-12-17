using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Menú SpaceDrift → Añadir Boros (vigía láser)
// Boros, el modelo de Biel, pasa a ser el VIGÍA LÁSER (el alien de un ojo que dispara el láser desde los lados):
//  - Sustituye al vigía provisional (cuerpo, ojo, iris, pupila y antenas) dentro del prefab Enemigo_Vigia.
//  - Se gira solo para que su ojo (la esfera) mire a la cámara, y se ajusta al tamaño del vigía.
//  - Materiales con el cel shading del juego, con la textura y los colores de Biel (los brazos algo más claros
//    para que se vean sobre el fondo oscuro).
// La vida, el láser, las colisiones y los ataques no cambian.
public static class MontarBoros
{
    private const string Modelo = "Assets/Modelos 3D/Boros.glb";
    private const string RutaVigia = "Assets/Prefab/Enemigos/Enemigo_Vigia.prefab";
    private const string MatBase = "Assets/Materiales/Boros_Base.mat";
    private const string MatBrazos = "Assets/Materiales/Boros_Brazos.mat";
    private const string Contenedor = "DisenoBiel";

    private static readonly HashSet<string> Provisional = new HashSet<string> { "Cuerpo", "Ojo", "Iris", "Pupila", "Antena1", "Antena2" };

    [MenuItem("SpaceDrift/Añadir Boros (vigía láser)", false, 44)]
    public static void Montar()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("SpaceDrift", "Para de jugar antes de montar.", "Vale"); return; }
        GameObject modelo = AssetDatabase.LoadAssetAtPath<GameObject>(Modelo);
        if (modelo == null) { EditorUtility.DisplayDialog("SpaceDrift", "No se encuentra " + Modelo + ".\nHaz Pull de lo que ha subido Biel.", "Vale"); return; }
        if (AssetDatabase.LoadAssetAtPath<GameObject>(RutaVigia) == null) { EditorUtility.DisplayDialog("SpaceDrift", "No se encuentra el prefab del vigía.", "Vale"); return; }

        GameObject raiz = PrefabUtility.LoadPrefabContents(RutaVigia);
        string resultado;
        try
        {
            Transform visual = raiz.transform.Find("Visual");
            if (visual == null) { resultado = "El vigía no tiene objeto 'Visual'."; }
            else
            {
                // Si ya estaba montado, se vuelve a montar desde cero
                Transform viejoBoros = visual.Find(Contenedor);
                Bounds objetivo;
                List<Renderer> provisionales = visual.GetComponentsInChildren<Renderer>(true).Where(r => Provisional.Contains(r.gameObject.name)).ToList();
                if (provisionales.Count > 0) objetivo = BoundsEn(visual, provisionales);
                else objetivo = new Bounds(Vector3.zero, Vector3.one * 1.7f);
                if (viejoBoros != null) Object.DestroyImmediate(viejoBoros.gameObject);

                Transform cont = new GameObject(Contenedor).transform;
                cont.SetParent(visual, false);
                GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(modelo, cont);
                inst.name = "Boros";
                Transform t = inst.transform;
                t.localPosition = Vector3.zero; t.localRotation = Quaternion.identity; t.localScale = Vector3.one;
                foreach (Collider c in inst.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);

                // Girar para que el ojo (la esfera) mire a la cámara (-Z)
                List<Renderer> rs = inst.GetComponentsInChildren<Renderer>(true).ToList();
                Bounds todo = BoundsEn(cont, rs);
                Renderer ojo = rs.FirstOrDefault(r => r.gameObject.name.ToLowerInvariant().Contains("esfera"));
                if (ojo != null)
                {
                    Vector3 hacia = cont.InverseTransformPoint(ojo.bounds.center) - todo.center;
                    hacia.y = 0f;
                    if (hacia.sqrMagnitude > 0.0001f) t.localRotation = Quaternion.FromToRotation(hacia.normalized, Vector3.back);
                }

                // Tamaño: un poco más grande que el vigía provisional (es más detallado), centrado
                Bounds b = BoundsEn(cont, rs);
                float tamObj = Mathf.Max(objetivo.size.x, objetivo.size.y), tamMod = Mathf.Max(b.size.x, b.size.y);
                if (tamMod > 0.0001f) t.localScale = Vector3.one * (tamObj / tamMod * 1.3f);
                b = BoundsEn(cont, rs);
                Vector3 desfase = objetivo.center - b.center; desfase.z = 0f;
                t.localPosition += desfase;

                // Materiales: cel shading del juego con la textura y los colores de Biel
                Shader toon = Shader.Find("Custom/ToonOutline");
                Material baseM = null, brazos = null;
                foreach (Renderer r in rs)
                {
                    Material[] mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        Material original = mats[i];
                        bool esBrazo = original != null && original.name.ToLowerInvariant().Contains("brazo");
                        if (esBrazo)
                        {
                            if (brazos == null) brazos = CrearMaterial(MatBrazos, toon, original, 2.6f);
                            mats[i] = brazos;
                        }
                        else
                        {
                            if (baseM == null) baseM = CrearMaterial(MatBase, toon, original, 1.15f);
                            mats[i] = baseM;
                        }
                    }
                    r.sharedMaterials = mats;
                }

                // Fuera el vigía provisional
                foreach (Transform hijo in visual.Cast<Transform>().ToList())
                    if (Provisional.Contains(hijo.name)) Object.DestroyImmediate(hijo.gameObject);

                PrefabUtility.SaveAsPrefabAsset(raiz, RutaVigia);
                resultado = "Boros es ahora el vigía láser ✔";
            }
        }
        finally { PrefabUtility.UnloadPrefabContents(raiz); }

        AssetDatabase.SaveAssets();
        Debug.Log("SpaceDrift: " + resultado);
        EditorUtility.DisplayDialog("SpaceDrift · Boros", resultado +
            "\n\nEl vigía sale en la oleada 1, en los lados de la pantalla.\nPruébalo con SpaceDrift → Jugar desde → Oleada 1.", "Vale");
    }

    // Material ToonOutline con la textura y el color del material original de Biel ('aclarar' multiplica el color)
    private static Material CrearMaterial(string ruta, Shader shader, Material original, float aclarar)
    {
        Material m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        bool nuevo = m == null;
        if (nuevo) m = new Material(shader != null ? shader : Shader.Find("Universal Render Pipeline/Lit"));
        else if (shader != null) m.shader = shader;

        Color color = Color.white;
        Texture tex = null;
        if (original != null)
        {
            foreach (string p in new[] { "baseColorFactor", "_BaseColor", "_Color" })
                if (original.HasProperty(p)) { color = original.GetColor(p); break; }
            foreach (string p in new[] { "baseColorTexture", "_BaseMap", "_MainTex" })
                if (original.HasProperty(p) && original.GetTexture(p) != null) { tex = original.GetTexture(p); break; }
        }
        Color c = new Color(Mathf.Clamp01(color.r * aclarar), Mathf.Clamp01(color.g * aclarar), Mathf.Clamp01(color.b * aclarar), 1f);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (tex != null && m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
        if (m.HasProperty("_ShadowColor")) m.SetColor("_ShadowColor", new Color(0.45f, 0.4f, 0.5f, 1f));
        if (m.HasProperty("_OutlineColor")) m.SetColor("_OutlineColor", new Color(0.08f, 0.04f, 0.12f, 1f));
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

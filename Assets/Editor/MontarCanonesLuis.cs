using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// SpaceDrift → Montar cañones Luis (jefe final)
// Cambia las 4 torretas del Recolector (oleada 3) por el Cañón de Luis:
//  - La base del cañón va colgada boca abajo del casco del jefe.
//  - El tubo (la "Montura" de Luis) va dentro de la pieza "canon" de la torreta, así sigue apuntando a la nave.
//  - La punta (de donde salen las balas y el láser) se coloca en la boca del tubo de Luis.
//  - Se esconden las piezas viejas (Base, Anillo, Tubo) y se ajusta la colisión.
// Se puede ejecutar varias veces: quita el montaje anterior antes de volver a montar.
public static class MontarCanonesLuis
{
    private const string Jefe = "Assets/Prefab/Oleada3/Jefe_Recolector.prefab";
    private const string Canon = "Assets/Prefab/Cañon.prefab";
    private const string NombreBase = "DisenoLuis_Base";
    private const string NombreTubo = "DisenoLuis_Tubo";

    private const float AnchoBase = 1.35f;   // ancho de la base en el juego (la vieja medía 1.5)
    private const float TopeBase = 0.35f;    // la parte de arriba de la base queda metida en el casco

    [MenuItem("SpaceDrift/Montar cañones Luis (jefe final)", false, 45)]
    public static void Montar()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("SpaceDrift", "Para de jugar antes de montar.", "Vale"); return; }
        string r = Aplicar();
        EditorUtility.DisplayDialog("SpaceDrift · Cañones de Luis", r + "\n\nPruébalo con SpaceDrift → Jugar desde → Oleada 3.", "Vale");
    }

    public static string Aplicar()
    {
        GameObject canonPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Canon);
        if (canonPrefab == null) return "Cañones: falta " + Canon + " (haz Pull de la rama de Luis)";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(Jefe) == null) return "Cañones: no se encuentra " + Jefe;

        GameObject raiz = PrefabUtility.LoadPrefabContents(Jefe);
        int n = 0;
        try
        {
            foreach (TorretaRecolector t in raiz.GetComponentsInChildren<TorretaRecolector>(true))
                if (MontarTorreta(t, canonPrefab)) n++;
            PrefabUtility.SaveAsPrefabAsset(raiz, Jefe);
        }
        catch (System.Exception e)
        {
            Debug.LogException(e);
            return "Cañones: ¡ERROR! " + e.Message + " (mira la consola)";
        }
        finally { PrefabUtility.UnloadPrefabContents(raiz); }
        return "Jefe final: cañón de Luis en " + n + " torretas ✔";
    }

    private static bool MontarTorreta(TorretaRecolector t, GameObject canonPrefab)
    {
        SerializedObject so = new SerializedObject(t);
        Transform visual = so.FindProperty("visual").objectReferenceValue as Transform;
        Transform canon = so.FindProperty("canon").objectReferenceValue as Transform;
        Transform punta = so.FindProperty("punta").objectReferenceValue as Transform;
        if (visual == null || canon == null) { Debug.LogWarning("Torreta sin visual/cañón: " + t.name); return false; }

        // 1. Quitar montaje anterior y esconder las piezas viejas
        foreach (Transform viejo in visual.GetComponentsInChildren<Transform>(true).Where(x => x.name == NombreBase || x.name == NombreTubo).ToList())
            if (viejo != null) Object.DestroyImmediate(viejo.gameObject);
        foreach (string nombre in new[] { "Base", "Anillo" }) { Transform x = visual.Find(nombre); if (x != null) x.gameObject.SetActive(false); }
        Transform tuboViejo = canon.Find("Tubo"); if (tuboViejo != null) tuboViejo.gameObject.SetActive(false);
        canon.localRotation = Quaternion.identity;

        // 2. Cañón de Luis boca abajo, colgando del casco
        GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(canonPrefab, visual);
        PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        inst.name = NombreBase;
        foreach (Collider c in inst.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
        foreach (Rigidbody rb in inst.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(rb);
        Transform it = inst.transform;
        it.localPosition = Vector3.zero;
        it.localRotation = Quaternion.Euler(0f, 0f, 180f);
        it.localScale = Vector3.one;

        Transform tubo = it.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == "Montura");
        if (tubo == null || tubo.GetComponent<MeshFilter>() == null) { Debug.LogWarning("El cañón de Luis no tiene 'Montura'"); Object.DestroyImmediate(inst); return false; }
        List<Renderer> base_ = it.GetComponentsInChildren<Renderer>(true).Where(r => !r.transform.IsChildOf(tubo)).ToList();

        // Tamaño: la base mide AnchoBase de ancho
        float ancho = Bounds(base_).size.x;
        if (ancho > 0.001f) it.localScale = Vector3.one * (AnchoBase / ancho);

        // Posición: base centrada en la torreta y con su parte de arriba en TopeBase
        Bounds b = Bounds(base_);
        Vector3 objetivo = visual.TransformPoint(new Vector3(0f, TopeBase, 0f));
        it.position += new Vector3(objetivo.x - b.center.x, objetivo.y - b.max.y, 0f);

        // 3. Boca del tubo: el extremo de la malla más alejado del eje de giro
        Bounds m = tubo.GetComponent<MeshFilter>().sharedMesh.bounds;
        Vector3 bocaLocal = Vector3.zero; float lejos = -1f;
        for (int eje = 0; eje < 3; eje++)
            foreach (float v in new[] { m.min[eje], m.max[eje] })
                if (Mathf.Abs(v) > lejos) { lejos = Mathf.Abs(v); bocaLocal = Vector3.zero; bocaLocal[eje] = v; }
        Vector3 giroW = tubo.position;
        Vector3 bocaW = tubo.TransformPoint(bocaLocal);

        // 4. La pieza que apunta ("canon") pasa a estar en el eje de giro del tubo de Luis
        canon.position = giroW;
        tubo.SetParent(canon, true);
        tubo.name = NombreTubo;

        // Girar el tubo para que, en reposo, apunte hacia abajo (la torreta lo gira hacia la nave)
        Vector3 dir = canon.InverseTransformDirection(bocaW - giroW);
        Quaternion giro = Quaternion.FromToRotation(dir.normalized, Vector3.down);
        tubo.localPosition = giro * tubo.localPosition;
        tubo.localRotation = giro * tubo.localRotation;

        // 5. Punta en la boca del tubo
        if (punta != null)
        {
            punta.localPosition = Vector3.down * canon.InverseTransformVector(bocaW - giroW).magnitude;
            punta.localRotation = Quaternion.identity;
            Transform luz = punta.Find("Luz");
            if (luz != null) luz.localScale = Vector3.one * 0.26f;
        }

        // 6. Colisión: cubre la base y la bola del cañón
        SphereCollider col = t.GetComponent<SphereCollider>();
        if (col != null)
        {
            Vector3 centro = t.transform.InverseTransformPoint((objetivo + giroW) * 0.5f);
            col.center = new Vector3(0f, centro.y, 0f);
            col.radius = Mathf.Max(0.8f, Mathf.Abs(objetivo.y - giroW.y) * 0.5f + 0.35f);
        }
        EditorUtility.SetDirty(t);
        return true;
    }

    private static Bounds Bounds(List<Renderer> rs)
    {
        Bounds total = new Bounds(); bool hay = false;
        foreach (Renderer r in rs)
        {
            if (r == null || r.bounds.size == Vector3.zero) continue;
            if (!hay) { total = r.bounds; hay = true; } else total.Encapsulate(r.bounds);
        }
        return total;
    }
}

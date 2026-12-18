using UnityEngine;

// Limpia lo que usa una "vista 3D" dentro de la interfaz (el modelo, su cámara y la textura) cuando se borra.
public class Vista3D : MonoBehaviour
{
    private GameObject estudio;
    private RenderTexture textura;

    public void Preparar(GameObject estudioModelo, RenderTexture rt)
    {
        estudio = estudioModelo;
        textura = rt;
    }

    private void OnDisable() { if (estudio != null) estudio.SetActive(false); }
    private void OnEnable() { if (estudio != null) estudio.SetActive(true); }

    private void OnDestroy()
    {
        if (estudio != null) Destroy(estudio);
        if (textura != null) { textura.Release(); Destroy(textura); }
    }
}

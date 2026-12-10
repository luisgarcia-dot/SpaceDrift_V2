using System.Collections;
using UnityEngine;

// Pequeños efectos reutilizables
public static class EfectosVisuales
{
    // "Rebote" cartoon al recibir un disparo
    public static IEnumerator Golpe(Transform objetivo, Vector3 escalaOriginal, float escala, float duracion)
    {
        float mitad = duracion * 0.5f;
        Vector3 grande = escalaOriginal * escala;

        for (float t = 0f; t < mitad; t += Time.deltaTime)
        {
            if (objetivo == null) yield break;
            objetivo.localScale = Vector3.Lerp(escalaOriginal, grande, t / mitad);
            yield return null;
        }
        for (float t = 0f; t < mitad; t += Time.deltaTime)
        {
            if (objetivo == null) yield break;
            objetivo.localScale = Vector3.Lerp(grande, escalaOriginal, t / mitad);
            yield return null;
        }
        if (objetivo != null) objetivo.localScale = escalaOriginal;
    }
}

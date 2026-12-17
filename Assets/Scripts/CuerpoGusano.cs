using UnityEngine;

// Cuerpo de gusano gigante del jefe Radón: una cadena de segmentos que sale de su cabeza (el modelo de Luis)
// y se hunde hacia el fondo, ondulando como una serpiente. Solo es visual: no tiene colisiones.
public class CuerpoGusano : MonoBehaviour
{
    [SerializeField] private Transform[] segmentos;
    [SerializeField] private float separacion = 1.1f;   // distancia entre segmentos
    [SerializeField] private float onda = 1.6f;         // cuánto se mueve de lado a lado
    [SerializeField] private float velocidad = 1.8f;
    [SerializeField] private float hundirse = 0.55f;    // cuánto se va hacia el fondo cada segmento

    private Vector3[] escalas;

    public void Configurar(Transform[] segs, float sep)
    {
        segmentos = segs;
        separacion = sep;
    }

    private void Awake()
    {
        if (segmentos == null) return;
        escalas = new Vector3[segmentos.Length];
        for (int i = 0; i < segmentos.Length; i++) if (segmentos[i] != null) escalas[i] = segmentos[i].localScale;
    }

    private void LateUpdate()
    {
        if (segmentos == null || escalas == null) return;
        float t = Time.time * velocidad;
        int n = segmentos.Length;
        Vector3 anterior = Vector3.zero;
        for (int i = 0; i < n; i++)
        {
            Transform s = segmentos[i];
            if (s == null) continue;
            float k = (i + 1f) / n;
            // Cada segmento baja, se mete hacia el fondo y ondula (más cuanto más lejos de la cabeza)
            Vector3 p = new Vector3(Mathf.Sin(t - i * 0.55f) * onda * k, -(i + 1) * separacion * 0.8f, (i + 1) * separacion * hundirse);
            s.localPosition = p;
            // Respira un poco, como si estuviera vivo
            s.localScale = escalas[i] * (1f + 0.06f * Mathf.Sin(t * 1.7f - i * 0.8f));
            Vector3 dir = p - anterior;
            if (dir.sqrMagnitude > 0.0001f) s.localRotation = Quaternion.LookRotation(Vector3.forward, dir.normalized);
            anterior = p;
        }
    }
}

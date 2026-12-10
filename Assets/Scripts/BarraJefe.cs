using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Barra de vida del jefe (arriba, centrada), con marcas en los cambios de fase.
// Amarilla → naranja → roja según la fase, y destello blanco al recibir daño.
// Sirve para cualquier jefe que implemente IJefe (Radón y El Recolector).
public class BarraJefe : MonoBehaviour
{
    [SerializeField] private CanvasGroup grupo;
    [SerializeField] private RectTransform relleno;
    [SerializeField] private Image imagenRelleno;
    [SerializeField] private RectTransform caja;
    [SerializeField] private TMP_Text nombre;

    private static readonly Color[] ColoresFase =
    {
        new Color(0.95f, 0.76f, 0.19f), new Color(1f, 0.55f, 0.15f), new Color(1f, 0.25f, 0.2f)
    };

    private MonoBehaviour jefeMB; // para comprobar si se ha destruido (las interfaces no saben)
    private IJefe jefe;
    private float siguienteBusqueda, ultimoPorcentaje = 1f, destello, sacudida;
    private Vector2 posCaja;

    private void Awake()
    {
        if (grupo != null) grupo.alpha = 0f;
        if (caja != null) posCaja = caja.anchoredPosition;
    }

    private void Sacudir(int fase) { sacudida = 1f; }

    private void LateUpdate()
    {
        // Busca un jefe ACTIVO (el de los Hermanos está siempre en la escena, aunque no esté luchando)
        if ((jefeMB == null || !jefe.Activo) && Time.unscaledTime >= siguienteBusqueda)
        {
            siguienteBusqueda = Time.unscaledTime + 0.5f;
            MonoBehaviour encontrado = null;
            MonoBehaviour[] candidatos = { FindFirstObjectByType<JefeRecolector>(), FindFirstObjectByType<JefeRadon>(), FindFirstObjectByType<JefeHermanos>() };
            foreach (MonoBehaviour candidato in candidatos)
                if (candidato != null && ((IJefe)candidato).Activo) { encontrado = candidato; break; }
            if (encontrado != null && encontrado != jefeMB)
            {
                if (jefe != null && jefeMB != null) jefe.AlCambiarFase -= Sacudir;
                jefeMB = encontrado;
                jefe = (IJefe)encontrado;
                jefe.AlCambiarFase += Sacudir;
                ultimoPorcentaje = jefe.Porcentaje;
                if (nombre != null && !string.IsNullOrEmpty(jefe.Nombre)) nombre.text = jefe.Nombre;
            }
        }

        bool visible = jefeMB != null && jefe.Activo;
        if (grupo != null) grupo.alpha = Mathf.MoveTowards(grupo.alpha, visible ? 1f : 0f, 3f * Time.unscaledDeltaTime);
        if (jefeMB == null) return;

        float pct = jefe.Porcentaje;
        if (pct < ultimoPorcentaje - 0.0001f) destello = 1f;
        ultimoPorcentaje = pct;
        if (relleno != null) relleno.localScale = new Vector3(pct, 1f, 1f);

        destello = Mathf.MoveTowards(destello, 0f, 8f * Time.unscaledDeltaTime);
        Color c = ColoresFase[Mathf.Clamp(jefe.Fase - 1, 0, 2)];
        if (imagenRelleno != null) imagenRelleno.color = Color.Lerp(c, Color.white, destello * 0.7f);
        if (nombre != null) nombre.color = c;

        sacudida = Mathf.MoveTowards(sacudida, 0f, 1.5f * Time.unscaledDeltaTime);
        if (caja != null) caja.anchoredPosition = posCaja + Random.insideUnitCircle * 6f * sacudida;
    }
}

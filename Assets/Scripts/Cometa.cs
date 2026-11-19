using System.Collections;
using UnityEngine;

// Cometa indestructible: primero aparece una línea de aviso que cruza la pantalla
// y después pasa el cometa a toda velocidad por ella.
[RequireComponent(typeof(Rigidbody))]
public class Cometa : MonoBehaviour
{
    [SerializeField] private Transform cabeza;
    [SerializeField] private Transform lineaAviso;
    [SerializeField] private float grosorLinea = 0.08f;
    [SerializeField] private float intervaloParpadeo = 0.07f;

    private void Awake()
    {
        Rigidbody rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

        if (cabeza != null) cabeza.gameObject.SetActive(false);
        if (lineaAviso != null) lineaAviso.gameObject.SetActive(false);
    }

    public void Lanzar(Vector3 inicio, Vector3 fin, float tiempoAviso, float velocidad)
    {
        StartCoroutine(Secuencia(inicio, fin, tiempoAviso, velocidad));
    }

    private IEnumerator Secuencia(Vector3 inicio, Vector3 fin, float tiempoAviso, float velocidad)
    {
        Vector3 recorrido = fin - inicio;
        float largo = recorrido.magnitude;
        float angulo = Mathf.Atan2(recorrido.y, recorrido.x) * Mathf.Rad2Deg;

        if (lineaAviso != null)
        {
            lineaAviso.position = (inicio + fin) * 0.5f;
            lineaAviso.rotation = Quaternion.Euler(0f, 0f, angulo);
            lineaAviso.localScale = new Vector3(largo, grosorLinea, grosorLinea);

            for (float t = 0f; t < tiempoAviso; t += Time.deltaTime)
            {
                lineaAviso.gameObject.SetActive(Mathf.FloorToInt(t / intervaloParpadeo) % 2 == 0);
                yield return null;
            }
            lineaAviso.gameObject.SetActive(false);
        }

        if (cabeza != null)
        {
            cabeza.gameObject.SetActive(true);
            cabeza.rotation = Quaternion.Euler(0f, 0f, angulo);
            float duracion = largo / Mathf.Max(0.1f, velocidad);
            for (float t = 0f; t < duracion; t += Time.deltaTime)
            {
                cabeza.position = Vector3.Lerp(inicio, fin, t / duracion);
                yield return null;
            }
        }

        Destroy(gameObject);
    }
}

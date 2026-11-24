using UnityEngine;

// Sacudida de cámara por "trauma" (técnica de Squirrel Eiserloh, GDC 2016):
//  - Cada impacto SUMA trauma (0..1), que se va apagando solo.
//  - La sacudida es trauma² → los golpes pequeños apenas se notan y los grandes sí.
//  - Se mueve con ruido Perlin (suave y orgánico), no con saltos aleatorios.
// Temblar(duracion, fuerza, aumentando) sigue funcionando igual para los temblores largos (transiciones, jefes).
public class TemblorCamara : MonoBehaviour
{
    public static TemblorCamara Instancia { get; private set; }

    [SerializeField] private float desplazamientoMaximo = 0.6f;
    [SerializeField] private float giroMaximo = 1.5f;
    [SerializeField] private float frecuencia = 22f;
    [SerializeField] private float apagadoPorSegundo = 1.6f;

    private Vector3 posicionBase;
    private Quaternion rotacionBase;
    private float trauma;
    private float inicio, fin, intensidad;
    private bool creciente;
    private float semilla;

    private void Awake()
    {
        Instancia = this;
        posicionBase = transform.localPosition;
        rotacionBase = transform.localRotation;
        semilla = Random.value * 100f;
    }

    public void Trauma(float cantidad)
    {
        trauma = Mathf.Clamp01(trauma + cantidad);
    }

    public void Temblar(float duracion, float fuerza, bool aumentando = false)
    {
        inicio = Time.time;
        fin = Time.time + duracion;
        intensidad = fuerza;
        creciente = aumentando;
    }

    public void Parar()
    {
        fin = 0f;
        trauma = 0f;
        transform.localPosition = posicionBase;
        transform.localRotation = rotacionBase;
    }

    private void LateUpdate()
    {
        trauma = Mathf.Max(0f, trauma - apagadoPorSegundo * Time.unscaledDeltaTime);

        // Temblor largo (en unidades): se suma a lo que dé el trauma
        float largo = 0f;
        if (Time.time < fin)
        {
            float p = Mathf.InverseLerp(inicio, fin, Time.time);
            largo = intensidad * (creciente ? p : 1f - p);
        }

        float cantidad = trauma * trauma * desplazamientoMaximo + largo;
        if (cantidad <= 0.0001f)
        {
            transform.localPosition = posicionBase;
            transform.localRotation = rotacionBase;
            return;
        }

        float t = Time.unscaledTime * frecuencia;
        float x = Mathf.PerlinNoise(semilla, t) * 2f - 1f;
        float y = Mathf.PerlinNoise(semilla + 10f, t) * 2f - 1f;
        float g = Mathf.PerlinNoise(semilla + 20f, t) * 2f - 1f;
        transform.localPosition = posicionBase + new Vector3(x, y, 0f) * cantidad;
        transform.localRotation = rotacionBase * Quaternion.Euler(0f, 0f, g * giroMaximo * Mathf.Clamp01(cantidad / desplazamientoMaximo));
    }
}

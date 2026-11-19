using UnityEngine;

// Generador SOLO PARA PROBAR: lanza asteroides desde los laterales, al azar.
// Más adelante lo sustituirá el GestorOleada con el guion de cada minuto.
public class GeneradorAsteroidesPrueba : MonoBehaviour
{
    [SerializeField] private Asteroide prefabAsteroide;

    [Header("Frecuencia")]
    [SerializeField] private float intervaloMin = 0.8f;
    [SerializeField] private float intervaloMax = 1.6f;
    [SerializeField] private float esperaInicial = 1.5f;

    [Header("Posición de salida")]
    [Tooltip("X a la que aparecen (fuera de la pantalla). Se usa +X para la derecha y -X para la izquierda.")]
    [SerializeField] private float xSalida = 13f;
    [SerializeField] private float yMin = -4f;
    [SerializeField] private float yMax = 6f;

    [Header("Movimiento")]
    [Tooltip("Desviación máxima respecto a la horizontal, en grados.")]
    [SerializeField] private float anguloMax = 15f;
    [SerializeField] private float multiplicadorVelocidadMin = 0.8f;
    [SerializeField] private float multiplicadorVelocidadMax = 1.2f;

    [Header("Tamaño")]
    [SerializeField] private Vector3 escala = new Vector3(2f, 2f, 1f);

    private float siguiente;
    private float zJuego;

    private void Start()
    {
        // Los asteroides aparecen a la misma profundidad que la nave
        VidaNave nave = FindFirstObjectByType<VidaNave>();
        zJuego = nave != null ? nave.transform.position.z : transform.position.z;

        siguiente = Time.time + esperaInicial;
    }

    private void Update()
    {
        if (prefabAsteroide == null || Time.time < siguiente) return;

        Lanzar();
        siguiente = Time.time + Random.Range(intervaloMin, intervaloMax);
    }

    private void Lanzar()
    {
        bool desdeIzquierda = Random.value < 0.5f;
        float x = desdeIzquierda ? -xSalida : xSalida;
        float y = Random.Range(yMin, yMax);

        Vector2 direccion = desdeIzquierda ? Vector2.right : Vector2.left;
        direccion = Quaternion.Euler(0f, 0f, Random.Range(-anguloMax, anguloMax)) * direccion;

        Asteroide a = Instantiate(prefabAsteroide, new Vector3(x, y, zJuego), Quaternion.identity);
        a.transform.localScale = escala;
        a.Iniciar(direccion, Random.Range(multiplicadorVelocidadMin, multiplicadorVelocidadMax));
    }
}

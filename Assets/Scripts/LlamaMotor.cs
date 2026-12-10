using UnityEngine;

// Hace que la llama del motor tiemble (efecto cartoon).
public class LlamaMotor : MonoBehaviour
{
    [SerializeField] private float intensidad = 0.25f;
    [SerializeField] private float velocidad = 18f;

    private Vector3 escalaOriginal;

    private void Awake()
    {
        escalaOriginal = transform.localScale;
    }

    private void Update()
    {
        float ruido = Mathf.PerlinNoise(Time.time * velocidad, 0.37f);
        float factor = 1f + (ruido - 0.5f) * 2f * intensidad;
        transform.localScale = new Vector3(escalaOriginal.x, escalaOriginal.y * factor, escalaOriginal.z);
    }
}

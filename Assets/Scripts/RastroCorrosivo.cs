using UnityEngine;

// Va dejando manchas de baba corrosiva por donde pasa (mientras esté activo).
public class RastroCorrosivo : MonoBehaviour
{
    [SerializeField] private bool activo = true;
    [SerializeField] private float distanciaEntreManchas = 0.9f;
    [SerializeField] private float radio = 0.55f;
    [SerializeField] private float duracion = 3f;
    [SerializeField] private float tasaRadiacion = 0.45f;

    private Vector3 ultima;

    public bool Activo { get => activo; set { activo = value; ultima = transform.position; } }

    private void Start() { ultima = transform.position; }

    private void Update()
    {
        if (!activo) return;
        if ((transform.position - ultima).sqrMagnitude >= distanciaEntreManchas * distanciaEntreManchas)
        {
            ZonaToxica.Crear(transform.position, radio, duracion, tasaRadiacion);
            ultima = transform.position;
        }
    }
}

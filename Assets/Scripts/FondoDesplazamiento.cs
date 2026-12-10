using UnityEngine;

// Desplaza la textura del fondo poco a poco: da sensación de ir a la deriva por el espacio.
public class FondoDesplazamiento : MonoBehaviour
{
    [SerializeField] private Vector2 velocidad = new Vector2(0f, 0.008f);

    private Material material;
    private Vector2 desplazamiento;

    private void Awake()
    {
        material = GetComponent<Renderer>().material;
    }

    private void Update()
    {
        desplazamiento += velocidad * Time.deltaTime;
        desplazamiento.x = Mathf.Repeat(desplazamiento.x, 1f);
        desplazamiento.y = Mathf.Repeat(desplazamiento.y, 1f);

        if (material.HasProperty("_BaseMap")) material.SetTextureOffset("_BaseMap", desplazamiento);
        else material.mainTextureOffset = desplazamiento;
    }
}

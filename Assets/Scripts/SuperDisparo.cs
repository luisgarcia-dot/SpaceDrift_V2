using UnityEngine;

// Se añade al disparo cargado cuando llevas la célula de energía: lo hace enorme y brillante.
// Es lo único que puede dar el golpe final al núcleo del Recolector.
public class SuperDisparo : MonoBehaviour
{
    public static int Activos { get; private set; }

    private SpriteRenderer halo;

    private void OnEnable() { Activos++; }
    private void OnDisable() { Activos--; }

    private void Start()
    {
        halo = SpritesRuntime.Hijo(transform, "HaloSuper", SpritesRuntime.CirculoSuave(), new Color(0.4f, 0.9f, 1f, 0.8f), 2.5f, 45, 0.05f);
    }

    private void Update()
    {
        if (halo != null) halo.transform.localScale = Vector3.one * (2.2f + 0.5f * Mathf.Sin(Time.time * 30f));
    }

    private void OnTriggerEnter(Collider other)
    {
        ParteJefe parte = other.GetComponent<ParteJefe>();
        if (parte != null && parte.EsNucleo && parte.Jefe != null) parte.Jefe.GolpeFinal();
    }
}

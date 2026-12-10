using UnityEngine;

// Bala de los enemigos: va en línea recta y quita una vida a la nave.
// Aspecto pensado para leerse siempre (como en los shmups profesionales): contorno oscuro,
// color vivo, núcleo blanco y un halo que late; se dibuja por encima de explosiones y enemigos,
// y se estira un poco en la dirección en la que va.
[RequireComponent(typeof(Rigidbody))]
public class BalaEnemiga : MonoBehaviour
{
    [SerializeField] private float tiempoVida = 6f;
    [SerializeField] private int danyo = 1;
    [Tooltip("Diámetro de la bala en pantalla (unidades del mundo).")]
    [SerializeField] private float diametro = 0.5f;

    private Rigidbody rb;
    private Vector3 velocidad;
    private Transform forma;
    private SpriteRenderer halo, cuerpo;
    private Color color = new Color(1f, 0.35f, 0.6f, 1f);
    private float fase;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

        // El color del material original pasa a ser el color de la bala; la malla se oculta
        foreach (MeshRenderer mr in GetComponentsInChildren<MeshRenderer>())
        {
            if (mr.sharedMaterial != null) color = mr.sharedMaterial.color;
            mr.enabled = false;
        }
        color.a = 1f;

        float escala = Mathf.Max(0.0001f, transform.lossyScale.x);
        forma = new GameObject("Forma").transform;
        forma.SetParent(transform, false);
        forma.localScale = Vector3.one * (diametro / escala);
        halo = Pieza("Halo", SpritesRuntime.CirculoSuave(), new Color(color.r, color.g, color.b, 0.45f), 2.1f, 70);
        Pieza("Contorno", SpritesRuntime.CirculoSolido(), new Color(0.08f, 0.04f, 0.12f, 1f), 1.25f, 71);
        cuerpo = Pieza("Cuerpo", SpritesRuntime.CirculoSolido(), color, 1f, 72);
        Pieza("Nucleo", SpritesRuntime.CirculoSolido(), new Color(1f, 1f, 0.95f, 1f), 0.45f, 73);
        fase = Random.value * 6f;
    }

    private SpriteRenderer Pieza(string nombre, Sprite s, Color c, float tam, int orden)
    {
        GameObject go = new GameObject(nombre);
        go.transform.SetParent(forma, false);
        go.transform.localScale = Vector3.one * tam;
        go.transform.localPosition = new Vector3(0f, 0f, -0.01f * (orden - 70));
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = s; sr.color = c; sr.sortingOrder = orden;
        return sr;
    }

    // Cambia el color de la bala (lo usa la oleada 3 para las balas naranjas de la nodriza)
    public void Colorear(Color nuevo)
    {
        color = nuevo; color.a = 1f;
        if (cuerpo != null) cuerpo.color = color;
        if (halo != null) halo.color = new Color(color.r, color.g, color.b, 0.45f);
    }

    public void Iniciar(Vector2 direccion, float rapidez)
    {
        velocidad = new Vector3(direccion.x, direccion.y, 0f).normalized * rapidez;
        if (forma != null && velocidad.sqrMagnitude > 0.0001f)
        {
            forma.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(velocidad.y, velocidad.x) * Mathf.Rad2Deg);
            float s = forma.localScale.y;
            forma.localScale = new Vector3(s * 1.18f, s * 0.88f, s); // un poco estirada en la dirección del movimiento
        }
        Destroy(gameObject, tiempoVida);
    }

    private void Update()
    {
        if (halo != null) halo.transform.localScale = Vector3.one * (2.1f + 0.25f * Mathf.Sin(Time.time * 14f + fase));
    }

    private void FixedUpdate()
    {
        rb.MovePosition(rb.position + velocidad * Time.fixedDeltaTime);
    }

    private void OnTriggerEnter(Collider other)
    {
        VidaNave nave = other.GetComponentInParent<VidaNave>();
        if (nave != null)
        {
            nave.RecibirDanyo(danyo);
            Estallido.Chispas(transform.position, color, 6, 0.8f);
            Destroy(gameObject);
        }
    }
}

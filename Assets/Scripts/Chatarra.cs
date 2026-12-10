using UnityEngine;

// Pieza de chatarra que sueltan los enemigos. Sale disparada, cae despacio y, si la nave
// se acerca, vuela hacia ella (imán). Desaparece a los pocos segundos (parpadea antes).
// Se crea por código desde GestorBotin.
public class Chatarra : MonoBehaviour
{
    public static int Activas { get; private set; }

    private const float RadioIman = 3.2f, RadioRecoger = 0.55f, Duracion = 9f, Parpadeo = 2f;

    private int valor = 1;
    private Vector3 velocidad;
    private float nacimiento, giro, velocidadIman;
    private SpriteRenderer sr;
    private Transform nave;

    public static Chatarra Crear(Sprite sprite, Vector3 pos, int valor, float tamanyo)
    {
        GameObject go = new GameObject("Chatarra");
        go.transform.position = pos;
        go.transform.localScale = Vector3.one * tamanyo;
        Chatarra c = go.AddComponent<Chatarra>();
        c.valor = valor;
        c.sr = go.AddComponent<SpriteRenderer>();
        c.sr.sprite = sprite != null ? sprite : SpritesRuntime.CirculoSolido();
        if (sprite == null) c.sr.color = new Color(0.9f, 0.72f, 0.3f);
        c.sr.sortingOrder = 35;
        c.velocidad = (Vector3)(Random.insideUnitCircle.normalized * Random.Range(2f, 4.5f));
        c.giro = Random.Range(-360f, 360f);
        return c;
    }

    private void OnEnable() { Activas++; }
    private void OnDisable() { Activas--; }

    private void Start()
    {
        nacimiento = Time.time;
        VidaNave n = Oleada3Util.Nave();
        if (n != null) nave = n.transform;
    }

    private void Update()
    {
        float edad = Time.time - nacimiento;
        VidaNave cercana = VidaNave.MasCercana(transform.position); // la recoge cualquiera de las dos naves
        nave = cercana != null ? cercana.transform : null;
        transform.Rotate(0f, 0f, giro * Time.deltaTime);

        bool naveActiva = nave != null && nave.gameObject.activeInHierarchy;
        float distancia = naveActiva ? Vector2.Distance(nave.position, transform.position) : 999f;

        if (distancia < RadioRecoger)
        {
            Economia.Sumar(valor);
            Destroy(gameObject);
            return;
        }

        if (distancia < RadioIman)
        {
            // Imán: cada vez más rápido hacia la nave
            velocidadIman = Mathf.Min(velocidadIman + 30f * Time.deltaTime, 16f);
            Vector3 destino = new Vector3(nave.position.x, nave.position.y, transform.position.z);
            transform.position = Vector3.MoveTowards(transform.position, destino, velocidadIman * Time.deltaTime);
            if (sr != null) sr.enabled = true;
            return;
        }

        // Suelta: frena el impulso inicial y cae despacio
        velocidadIman = 0f;
        velocidad = Vector3.Lerp(velocidad, Vector3.down * 0.8f, 2.5f * Time.deltaTime);
        transform.position += velocidad * Time.deltaTime;

        if (edad > Duracion - Parpadeo && sr != null) sr.enabled = Mathf.FloorToInt(edad / 0.1f) % 2 == 0;
        if (edad > Duracion || transform.position.y < -14f) Destroy(gameObject);
    }
}

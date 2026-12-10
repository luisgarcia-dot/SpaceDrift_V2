using System.Collections;
using UnityEngine;

// Alien babosa de tres ojos que escupe bolas: ráfagas apuntadas o abanicos.
// Antes de disparar se "hincha" un momento (aviso).
[RequireComponent(typeof(Rigidbody))]
public class Escupidor : MonoBehaviour, IDanyable
{
    [SerializeField] private int vidaMaxima = 5;
    [SerializeField] private int puntos = 80;

    [Header("Disparo")]
    [SerializeField] private BalaEnemiga prefabBala;
    [SerializeField] private Transform boca;
    [SerializeField] private float tiempoCarga = 0.35f;
    [SerializeField] private float escalaCarga = 1.25f;

    [Header("Visual")]
    [SerializeField] private Transform visual;
    [SerializeField] private float escalaGolpe = 1.15f;

    private int vida;
    private bool inactivo;
    private VidaNave nave => VidaNave.MasCercana(transform.position); // en 2 jugadores, la más cercana
    private Vector3 escalaVisual;
    private Coroutine rutinaMover, rutinaAtaque, rutinaGolpe;

    private void Awake()
    {
        Rigidbody rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

        vida = vidaMaxima;
        if (visual != null) escalaVisual = visual.localScale;
    }

    private void Start()
    {
        
    }

    public void MoverA(Vector3 destino, float tiempo)
    {
        if (inactivo) return;
        if (rutinaMover != null) StopCoroutine(rutinaMover);
        rutinaMover = StartCoroutine(Mover(destino, tiempo));
    }

    private IEnumerator Mover(Vector3 destino, float tiempo)
    {
        Vector3 origen = transform.position;
        for (float t = 0f; t < tiempo; t += Time.deltaTime)
        {
            transform.position = Vector3.Lerp(origen, destino, Mathf.SmoothStep(0f, 1f, t / tiempo));
            yield return null;
        }
        transform.position = destino;
        rutinaMover = null;
    }

    // Varias bolas seguidas hacia donde está la nave
    public void Rafaga(int balas, float intervalo, float velocidad)
    {
        if (inactivo) return;
        if (rutinaAtaque != null) StopCoroutine(rutinaAtaque);
        rutinaAtaque = StartCoroutine(RafagaCo(balas, intervalo, velocidad));
    }

    private IEnumerator RafagaCo(int balas, float intervalo, float velocidad)
    {
        yield return Cargar();
        Vector2 dir = DireccionANave(); // apunta una vez: la ráfaga es una línea recta que se puede esquivar
        for (int i = 0; i < balas; i++)
        {
            Disparar(dir, velocidad);
            yield return new WaitForSeconds(intervalo);
        }
        rutinaAtaque = null;
    }

    // Varias bolas a la vez en abanico, centrado en la nave
    public void Abanico(int balas, float apertura, float velocidad)
    {
        if (inactivo) return;
        if (rutinaAtaque != null) StopCoroutine(rutinaAtaque);
        rutinaAtaque = StartCoroutine(AbanicoCo(balas, apertura, velocidad));
    }

    private IEnumerator AbanicoCo(int balas, float apertura, float velocidad)
    {
        yield return Cargar();
        Vector2 baseDir = DireccionANave();
        for (int i = 0; i < balas; i++)
        {
            float t = balas == 1 ? 0.5f : i / (float)(balas - 1);
            float angulo = Mathf.Lerp(-apertura * 0.5f, apertura * 0.5f, t);
            Disparar(Quaternion.Euler(0f, 0f, angulo) * baseDir, velocidad);
        }
        rutinaAtaque = null;
    }

    private IEnumerator Cargar()
    {
        if (visual == null)
        {
            yield return new WaitForSeconds(tiempoCarga);
            yield break;
        }
        for (float t = 0f; t < tiempoCarga; t += Time.deltaTime)
        {
            visual.localScale = escalaVisual * Mathf.Lerp(1f, escalaCarga, t / tiempoCarga);
            yield return null;
        }
        visual.localScale = escalaVisual;
    }

    private Vector3 Origen()
    {
        return boca != null ? boca.position : transform.position;
    }

    private Vector2 DireccionANave()
    {
        if (nave != null && nave.isActiveAndEnabled)
        {
            Vector2 d = nave.transform.position - Origen();
            if (d.sqrMagnitude > 0.01f) return d.normalized;
        }
        return Vector2.down;
    }

    private void Disparar(Vector2 direccion, float velocidad)
    {
        if (prefabBala == null) return;
        BalaEnemiga bala = Instantiate(prefabBala, Origen(), Quaternion.identity);
        bala.Iniciar(direccion, velocidad);
    }

    public void Salir(Vector3 destino, float tiempo)
    {
        if (inactivo) return;
        inactivo = true;
        StopAllCoroutines();
        if (visual != null) visual.localScale = escalaVisual;
        StartCoroutine(SalirYDestruir(destino, tiempo));
    }

    private IEnumerator SalirYDestruir(Vector3 destino, float tiempo)
    {
        yield return Mover(destino, tiempo);
        Destroy(gameObject);
    }

    public void RecibirDanyo(int cantidad)
    {
        if (inactivo) return;

        vida -= cantidad;
        if (vida <= 0)
        {
            inactivo = true;
            StopAllCoroutines();
            EventosJuego.SumarPuntos(puntos, transform.position);
            Destroy(gameObject);
            return;
        }

        if (visual != null && rutinaAtaque == null)
        {
            if (rutinaGolpe != null) StopCoroutine(rutinaGolpe);
            rutinaGolpe = StartCoroutine(EfectosVisuales.Golpe(visual, escalaVisual, escalaGolpe, 0.12f));
        }
    }
}

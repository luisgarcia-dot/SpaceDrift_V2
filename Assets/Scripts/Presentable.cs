using System.Collections;
using UnityEngine;

// Pónselo a un enemigo/obstáculo: la PRIMERA vez que aparece en la partida,
// el PresentadorEnemigos ralentiza el tiempo, lo ilumina y explica qué hace.
public class Presentable : MonoBehaviour
{
    [Tooltip("Identificador del tipo. Todos los que compartan id se presentan una sola vez.")]
    [SerializeField] private string id;
    [SerializeField] private string titulo;
    [TextArea(2, 4)]
    [SerializeField] private string texto;
    [Tooltip("Segundos de espera antes de presentarlo (para que le dé tiempo a entrar en pantalla).")]
    [SerializeField] private float retraso = 1f;
    [Tooltip("Qué se ilumina. Si está vacío, este mismo objeto.")]
    [SerializeField] private Transform objetivo;
    [Tooltip("Radio del círculo de luz, en píxeles (a 1920x1080).")]
    [SerializeField] private float radioFoco = 140f;

    private IEnumerator Start()
    {
        if (PresentadorEnemigos.YaPresentado(id)) yield break;

        yield return new WaitForSeconds(retraso);

        PresentadorEnemigos.Presentar(id, objetivo != null ? objetivo : transform, titulo, texto, radioFoco);
    }
}

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Un botón que "se nota": crece al pasar el ratón (o al elegirlo con el teclado), se hunde al pulsar,
// se le ilumina el borde y suena.
public class BotonVivo : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler,
    ISelectHandler, IDeselectHandler, ISubmitHandler, IPointerClickHandler
{
    private Vector3 escalaBase = Vector3.one;
    private float actual = 1f;
    private bool encima, pulsado, seleccionado;
    private Outline borde;
    private Selectable selectable;

    private void Awake()
    {
        escalaBase = transform.localScale;
        selectable = GetComponent<Selectable>();
        borde = gameObject.AddComponent<Outline>();
        borde.effectColor = new Color(1f, 1f, 1f, 0f);
        borde.effectDistance = new Vector2(5f, -5f);
    }

    public void PonerEscalaBase(Vector3 escala) { escalaBase = escala; transform.localScale = escala; actual = 1f; }

    private bool Activo => selectable == null || selectable.IsInteractable();

    private void Update()
    {
        bool resaltado = Activo && (encima || seleccionado);
        float objetivo = pulsado && Activo ? 0.93f : resaltado ? 1.08f : 1f;
        actual = Mathf.Lerp(actual, objetivo, 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime));
        float latido = resaltado ? 1f + 0.015f * Mathf.Sin(Time.unscaledTime * 6f) : 1f;
        transform.localScale = escalaBase * actual * latido;
        Color c = borde.effectColor;
        c.a = Mathf.MoveTowards(c.a, resaltado ? 0.9f : 0f, Time.unscaledDeltaTime * 6f);
        borde.effectColor = c;
    }

    public void OnPointerEnter(PointerEventData e)
    {
        encima = true;
        if (Activo) Fundido.Roce(1f);
    }
    public void OnPointerExit(PointerEventData e) { encima = false; pulsado = false; }
    public void OnPointerDown(PointerEventData e) { pulsado = true; }
    public void OnPointerUp(PointerEventData e) { pulsado = false; }
    public void OnSelect(BaseEventData e) { if (!seleccionado && Activo) Fundido.Roce(1.1f); seleccionado = true; }
    public void OnDeselect(BaseEventData e) { seleccionado = false; }
    public void OnPointerClick(PointerEventData e) { if (Activo) Fundido.Clic(1f); }
    public void OnSubmit(BaseEventData e) { if (Activo) { Fundido.Clic(1f); actual = 0.9f; } }

    private void OnDisable() { encima = pulsado = seleccionado = false; }
}

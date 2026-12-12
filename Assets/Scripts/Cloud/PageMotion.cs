using UnityEngine;
using UnityEngine.EventSystems;

public sealed class PageMotion : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
    IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler
{
    private bool _over, _pressed, _focused;
    private float _age;
    public bool IsPanel { get; set; }
    public bool IsLogo { get; set; }

    public void OnPointerEnter(PointerEventData e) => _over = true;
    public void OnPointerExit(PointerEventData e) => _over = _pressed = false;
    public void OnPointerDown(PointerEventData e) => _pressed = true;
    public void OnPointerUp(PointerEventData e) => _pressed = false;
    public void OnSelect(BaseEventData e) => _focused = true;
    public void OnDeselect(BaseEventData e) => _focused = false;

    private void Update()
    {
        _age += Time.unscaledDeltaTime;
        if (IsLogo)
        {
            transform.localRotation = Quaternion.Euler(0, 0, 1.5f * Mathf.Sin(_age * 1.75f));
            transform.localPosition = new Vector3(-402, 20 + 10 * Mathf.Sin(2.3f * _age), 0);
        }
        else if (IsPanel)
        {
            float t = Mathf.Clamp01(1f - _age / 0.24f);
            transform.localScale = Vector3.one * (1 - 0.14f * t * t * Mathf.Cos(5 * _age / 0.24f));
        }
        else
        {
            float target = _pressed ? 0.966f : _over || _focused ? 1.045f : 1;
            transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one * target,
                1 - Mathf.Exp(-21 * Time.unscaledDeltaTime));
        }
    }
}

using System;
using UnityEngine;
using UnityEngine.EventSystems;

public sealed class HoldToExit : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    [SerializeField] private RectTransform _fill;
    private Action _completed;
    private float _progress;
    private bool _held;

    public void Configure(RectTransform fill, Action completed)
    {
        _fill = fill;
        _completed = completed;
        ResetHold();
    }

    internal void Bind(Action completed) => Configure(_fill, completed);

    public void OnPointerDown(PointerEventData data) => _held = data.button == PointerEventData.InputButton.Left;
    public void OnPointerUp(PointerEventData data) => ResetHold();
    public void OnPointerExit(PointerEventData data) => ResetHold();
    private void OnDisable() => ResetHold();

    private void ResetHold()
    {
        _held = false;
        _progress = 0;
        if (_fill) _fill.localScale = new Vector3(0, 1, 1);
    }

    private void Update()
    {
        if (!_held) return;
        _progress += Time.unscaledDeltaTime * 0.5f;
        _fill.localScale = new Vector3(Mathf.Clamp01(_progress), 1, 1);
        if (_progress < 1) return;
        ResetHold();
        _completed();
    }
}

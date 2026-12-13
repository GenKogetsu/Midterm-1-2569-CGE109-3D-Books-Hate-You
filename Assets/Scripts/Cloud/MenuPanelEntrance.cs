using UnityEngine;

[DisallowMultipleComponent]
internal sealed class MenuPanelEntrance : MonoBehaviour
{
    private RectTransform _panel;
    private Vector2 _restPosition;
    private Vector2 _offset;
    private float _elapsed;
    private const float Duration = 0.32f;

    internal static void Play(RectTransform panel, Vector2 offset)
    {
        if (!panel || !panel.gameObject.activeInHierarchy) return;
        var entrance = panel.GetComponent<MenuPanelEntrance>();
        if (!entrance) entrance = panel.gameObject.AddComponent<MenuPanelEntrance>();
        entrance.Begin(panel, offset);
    }

    private void Begin(RectTransform panel, Vector2 offset)
    {
        if (!_panel || !enabled) _restPosition = panel.anchoredPosition;
        _panel = panel;
        _offset = offset;
        _elapsed = 0;
        _panel.anchoredPosition = _restPosition + _offset;
        enabled = true;
    }

    private void Update()
    {
        if (!_panel) return;
        _elapsed += Time.unscaledDeltaTime;
        float remaining = 1f - Mathf.Clamp01(_elapsed / Duration);
        _panel.anchoredPosition = _restPosition + _offset * (remaining * remaining * remaining);
        if (remaining == 0f) enabled = false;
    }

    private void OnDisable()
    {
        if (_panel) _panel.anchoredPosition = _restPosition;
    }
}

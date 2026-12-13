using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
public sealed class AdaptivePanelScale : MonoBehaviour
{
    private const float ReferenceHeight = 1080f;
    private const float MaximumScale = 10f / 9f;
    private const float SafeMargin = 24f;

    [SerializeField] private Vector2 _decorationPadding = new(80f, 76f);
    [SerializeField] private bool _verticalOnly;

    private RectTransform _panel;
    private Canvas _canvas;
    private Vector3 _authoredScale;
    private float _motionScale = 1f;

    private void Awake()
    {
        _panel = (RectTransform)transform;
        _canvas = GetComponentInParent<Canvas>()?.rootCanvas;
        _authoredScale = _panel.localScale;
    }

    internal void SetMotionScale(float scale) => _motionScale = scale;

    private void LateUpdate()
    {
        float scale = 1f;
        if (_canvas && _canvas.transform is RectTransform viewport)
        {
            var pixels = _canvas.pixelRect;
            if (pixels.height * 16f > pixels.width * 9f)
            {
                float desired = Mathf.Clamp(viewport.rect.height / ReferenceHeight, 1f, MaximumScale);
                if (_verticalOnly)
                {
                    var stretched = _authoredScale;
                    stretched.y *= desired;
                    if (_panel.localScale != stretched) _panel.localScale = stretched;
                    return;
                }
                var center = (Vector2)viewport.InverseTransformPoint(_panel.TransformPoint(_panel.rect.center));
                center -= viewport.rect.center;
                Vector2 baseSize = Vector2.Scale(_panel.rect.size + _decorationPadding,
                    new Vector2(Mathf.Abs(_authoredScale.x), Mathf.Abs(_authoredScale.y)));
                Vector2 room = viewport.rect.size - 2f * new Vector2(Mathf.Abs(center.x) + SafeMargin,
                    Mathf.Abs(center.y) + SafeMargin);
                if (baseSize.x > 0f && baseSize.y > 0f)
                    scale = Mathf.Max(1f, Mathf.Min(desired, Mathf.Min(room.x / baseSize.x, room.y / baseSize.y)));
            }
        }

        Vector3 target = _authoredScale * (scale * _motionScale);
        if (_panel.localScale != target) _panel.localScale = target;
    }
}

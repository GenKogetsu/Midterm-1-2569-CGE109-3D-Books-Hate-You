using TMPro;
using UnityEngine;

public sealed class PlayerUidView : MonoBehaviour
{
    [SerializeField] private bool _showPlayerUid = true;
    [SerializeField] private Canvas _canvas;
    [SerializeField] private TMP_Text _label;

    private void Awake() => _canvas.enabled = false;

    internal void Show(string uid)
    {
        bool visible = _showPlayerUid && !string.IsNullOrEmpty(uid);
        if (visible && _label.text != uid) _label.text = uid;
        if (_canvas.enabled != visible) _canvas.enabled = visible;
    }
}

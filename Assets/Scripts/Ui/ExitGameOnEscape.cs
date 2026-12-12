using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(LoadPublisher))]
public sealed class ExitGameOnEscape : MonoBehaviour
{
    private LoadPublisher publisher;

    private void Awake()
    {
        if (CloudGame.WindowsMenu)
        {
            if (TryGetComponent<TMPro.TMP_Text>(out var hint)) hint.text = "ESC   Pause";
            enabled = false;
            return;
        }

        publisher = GetComponent<LoadPublisher>();
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            publisher.PublishOutGameEvent();
    }
}

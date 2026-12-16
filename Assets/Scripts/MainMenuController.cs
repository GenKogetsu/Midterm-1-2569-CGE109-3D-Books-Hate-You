#region Imports
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using Kogetsu.Library.Core;
using Kogetsu.Library.DesignPatternCore;
#endregion
#region MainMenuController

public sealed class MainMenuController : MonoBehaviour
{
    [SerializeField] private string targetSceneName = "LibraryRoom";
    [SerializeField] private TMP_Text _anyKeyPrompt;
    private static MainMenuController activeMenuInstance;
    private static bool sceneTransitionStarted;
    private bool isStarting;
    private bool _hasSave;
    private Coroutine _promptRoutine;

    private void Awake()
    {
        if (CloudGame.WindowsMenu)
        {
            CloudGame.Open();
            enabled = false;
            GetComponent<Canvas>().enabled = false;
            return;
        }

        if (activeMenuInstance != null &&
            activeMenuInstance.gameObject.scene == gameObject.scene)
            return;

        activeMenuInstance = this;
        sceneTransitionStarted = false;
        _hasSave = PlayerStageProgress.HasSave;
        if (!_anyKeyPrompt)
            _anyKeyPrompt = transform.Find("Any Key To Start")?.GetComponent<TMP_Text>();
    }

    private void OnEnable()
    {
        if (_anyKeyPrompt && !_hasSave) _promptRoutine = StartCoroutine(PulsePrompt());
    }

    private void OnDisable()
    {
        if (_promptRoutine != null) StopCoroutine(_promptRoutine);
        _promptRoutine = null;
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.isPressed)
        {
            if (Keyboard.current.escapeKey.wasPressedThisFrame && !isStarting &&
                !sceneTransitionStarted && EventBus.Instance)
                EventBus.Instance.Publish(new OutGameEvent());
            return;
        }

        // Once progress exists, let the EventSystem handle the selected button.
        if (_hasSave) return;

#if UNITY_ANDROID || UNITY_IOS
        bool anyTouch = Touchscreen.current != null &&
                        Touchscreen.current.primaryTouch.press.wasPressedThisFrame;
#else
        const bool anyTouch = false;
#endif
        bool anyKeyboardKey = Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame;
        bool anyMouseButton = Mouse.current != null &&
                              (Mouse.current.leftButton.wasPressedThisFrame ||
                               Mouse.current.rightButton.wasPressedThisFrame ||
                               Mouse.current.middleButton.wasPressedThisFrame ||
                               Mouse.current.forwardButton.wasPressedThisFrame ||
                               Mouse.current.backButton.wasPressedThisFrame);
        bool anyGamepadButton = Gamepad.current != null && Gamepad.current.wasUpdatedThisFrame &&
                                (Gamepad.current.buttonSouth.wasPressedThisFrame ||
                                 Gamepad.current.buttonNorth.wasPressedThisFrame ||
                                 Gamepad.current.buttonEast.wasPressedThisFrame ||
                                 Gamepad.current.buttonWest.wasPressedThisFrame ||
                                 Gamepad.current.startButton.wasPressedThisFrame);

        if (!anyTouch && !anyKeyboardKey && !anyMouseButton && !anyGamepadButton)
            return;

        StartGame();
    }

    public void StartGame() => StartStage(Mathf.Max(0, PlayerStageProgress.LastUnlockedIndex));

    public void StartStage(int index)
    {
        if (CloudGame.WindowsMenu) return;
        if (!PlayerStageProgress.IsUnlocked(index) || isStarting || sceneTransitionStarted ||
            (BasicSceneEffectController.Instance && BasicSceneEffectController.Instance.IsTransitioning)) return;
        if (BasicSceneEffectController.Instance == null)
        {
            Debug.LogError("BasicSceneEffectController is missing from the Main Menu scene.");
            return;
        }

        string sceneName = index == 0 ? targetSceneName : PlayerStageProgress.GetSceneName(index);
        bool accepted = BasicSceneEffectController.Instance.TryLoadSceneWithEvent(
            sceneName, ResetForNewGame);
        if (!accepted) return;
        isStarting = true;
        sceneTransitionStarted = true;
        if (_promptRoutine != null) StopCoroutine(_promptRoutine);
        if (_anyKeyPrompt && _anyKeyPrompt.isActiveAndEnabled)
            _promptRoutine = StartCoroutine(FadePrompt(0f, 0.5f));
    }

    private IEnumerator PulsePrompt()
    {
        while (true)
        {
            yield return FadePrompt(0f, 2f);
            yield return FadePrompt(1f, 2f);
        }
    }

    private IEnumerator FadePrompt(float target, float duration)
    {
        float start = _anyKeyPrompt.alpha;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            // Faster at both ends and slower around the middle.
            t += 0.65f / (2f * Mathf.PI) * Mathf.Sin(2f * Mathf.PI * t);
            _anyKeyPrompt.alpha = Mathf.Lerp(start, target, t);
            yield return null;
        }
        _anyKeyPrompt.alpha = target;
    }

    private static void ResetForNewGame()
    {
        PlayerRunSession.ResetForNewGame();
        PlayerStageProgress.TrackStageEntry();
        if (TimeManager.Instance) TimeManager.Instance.ResetSession();
    }
}
#endregion

using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class MainMenuView : MonoBehaviour
{
    [SerializeField] internal GameObject SignIn, Account, SigningIn, ConfirmNew;
    [SerializeField] internal Button Google, GitHub, Continue, NewGame, Leaderboard, Logout;
    [SerializeField] internal Button CancelLogin, StartOver, CancelStartOver, RetryUpload;
    [SerializeField] internal HoldToExit[] ExitButtons;
    [SerializeField] internal TMP_Text Profile, ContinueLabel, NoSave, SigningInMessage;
    [SerializeField] internal string ContinueFormat = "CONTINUE     /     {0}";
    [SerializeField] internal string ProfileFormat = "{0}    /    {1} of 5 achievements";
    [SerializeField] internal string RestoreMessage = "Restoring your account...";

    [Header("Menu Intro")]
    [SerializeField] private GameObject _intro;
    [SerializeField] private CanvasGroup _introLogo;
    [SerializeField] private GameObject _pressAnyKey;
    [SerializeField] private RectTransform[] _menuPanels;
    [SerializeField, Min(0.1f)] private float _revealSeconds = 1.4f;
    [SerializeField, Min(0f)] private float _slideFromBelow = 720f;

    private GameObject[] _pages;
    private CanvasGroup[] _pageGroups;
    private Vector2[] _panelPositions;
    private int _pageIndex;
    private bool _pressed;
    private float _revealTime;
    internal bool IntroComplete { get; private set; }
    internal event Action IntroCompleted;

    private void Awake()
    {
        _pages = new[] { SignIn, Account, SigningIn, ConfirmNew };
        _pageGroups = new CanvasGroup[_pages.Length];
        _panelPositions = new Vector2[_pages.Length];
        for (int i = 0; i < _pages.Length; i++)
        {
            _pageGroups[i] = _pages[i].GetComponent<CanvasGroup>();
            if (_menuPanels != null && i < _menuPanels.Length && _menuPanels[i])
                _panelPositions[i] = _menuPanels[i].anchoredPosition;
        }
        IntroComplete = !_intro;
        if (CloudGame.WindowsMenu) CloudGame.Open();
        else gameObject.SetActive(false);
    }

    internal void Show(GameObject page)
    {
        bool changingPage = !page.activeInHierarchy;
        _pageIndex = Array.IndexOf(_pages, page);
        if (_pageIndex < 0) return;
        gameObject.SetActive(true);
        if (_intro) _intro.SetActive(!IntroComplete);
        ApplyReveal(IntroComplete ? 1f : _revealTime / _revealSeconds);
        if (IntroComplete && changingPage && _menuPanels != null && _pageIndex < _menuPanels.Length)
            MenuPanelEntrance.Play(_menuPanels[_pageIndex], Vector2.right * 96f);
    }

    private void Update()
    {
        if (IntroComplete) return;
        if (!_pressed)
        {
            if (!WasPressed()) return;
            _pressed = true;
            _pressAnyKey.SetActive(false);
        }

        _revealTime += Time.unscaledDeltaTime;
        float progress = Mathf.Clamp01(_revealTime / _revealSeconds);
        ApplyReveal(progress);
        if (progress >= 1f)
        {
            IntroComplete = true;
            _intro.SetActive(false);
            IntroCompleted?.Invoke();
        }
    }

    private void ApplyReveal(float progress)
    {
        float slide = 1f - Mathf.Pow(1f - progress, 3f);
        if (_introLogo) _introLogo.alpha = 1f - Mathf.SmoothStep(0f, 1f, progress);
        for (int i = 0; i < _pages.Length; i++)
        {
            bool selected = i == _pageIndex && (_pressed || IntroComplete);
            _pages[i].SetActive(selected);
            if (_menuPanels != null && i < _menuPanels.Length && _menuPanels[i])
                _menuPanels[i].anchoredPosition = _panelPositions[i] + Vector2.down * ((1f - slide) * _slideFromBelow);
            var group = _pageGroups[i];
            if (!group) continue;
            group.alpha = Mathf.SmoothStep(0f, 1f, progress);
            group.interactable = group.blocksRaycasts = progress >= 1f;
        }
    }

    private static bool WasPressed()
    {
        if (Keyboard.current?.anyKey.wasPressedThisFrame == true ||
            Mouse.current?.leftButton.wasPressedThisFrame == true ||
            Touchscreen.current?.primaryTouch.press.wasPressedThisFrame == true) return true;

        var gamepad = Gamepad.current;
        if (gamepad == null) return false;
        foreach (var control in gamepad.allControls)
            if (control is UnityEngine.InputSystem.Controls.ButtonControl button && button.wasPressedThisFrame)
                return true;
        return false;
    }
}

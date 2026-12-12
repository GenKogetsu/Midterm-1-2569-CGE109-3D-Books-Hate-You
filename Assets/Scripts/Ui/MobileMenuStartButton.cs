#region Imports
using TMPro;
using UnityEngine;
#endregion
#region MobileMenuStartButton

public sealed class MobileMenuStartButton : MonoBehaviour
{
    [SerializeField] private GameObject _buttonRoot;
    [SerializeField] private UnityEngine.UI.Button _button;
    [SerializeField] private MainMenuController _controller;
    [SerializeField] private TMP_Text _desktopPrompt;
    [SerializeField] private UnityEngine.UI.Button[] _stageButtons;
    private bool _hasSave;

    public void Configure(GameObject buttonRoot, UnityEngine.UI.Button button,
        MainMenuController controller, TMP_Text desktopPrompt, UnityEngine.UI.Button[] stageButtons)
    {
        _buttonRoot = buttonRoot;
        _button = button;
        _controller = controller;
        _desktopPrompt = desktopPrompt;
        _stageButtons = stageButtons;
    }

    private void Awake()
    {
        if (CloudGame.WindowsMenu)
        {
            if (_buttonRoot) _buttonRoot.SetActive(false);
            enabled = false;
            return;
        }

        int lastStage = PlayerStageProgress.LastUnlockedIndex;
        _hasSave = lastStage >= 0;
        if (_button)
        {
            _button.onClick.AddListener(_controller.StartGame);
            if (_hasSave)
                _button.GetComponentInChildren<TMP_Text>(true).text =
                    $"CONTINUE   /   {PlayerStageProgress.GetLabel(lastStage)}";
        }

        for (int i = 0; i < _stageButtons.Length; i++)
        {
            UnityEngine.UI.Button button = _stageButtons[i];
            button.gameObject.SetActive(_hasSave);
            if (!_hasSave) continue;

            int index = i;
            button.interactable = PlayerStageProgress.IsUnlocked(index);
            if (button.interactable)
                button.onClick.AddListener(() => _controller.StartStage(index));
            else
                button.GetComponentInChildren<TMP_Text>(true).text =
                    $"{PlayerStageProgress.GetLabel(index)}\n<size=65%>LOCKED</size>";
        }
    }

    private void OnEnable() => Refresh();

    private void Start()
    {
        if (_hasSave && _button) _button.Select();
    }

    private void Update() => Refresh();

    private void Refresh()
    {
        bool showButtons = _hasSave || MobileControlsOverlay.IsMobileUiEnabled;
        if (_buttonRoot && _buttonRoot.activeSelf != showButtons)
            _buttonRoot.SetActive(showButtons);
        if (_desktopPrompt && _desktopPrompt.gameObject.activeSelf == showButtons)
            _desktopPrompt.gameObject.SetActive(!showButtons);
    }
}
#endregion

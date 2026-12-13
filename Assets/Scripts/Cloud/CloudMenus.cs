#region Imports
using System;
using Kogetsu.Library.Core;
using Newtonsoft.Json.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using Button = UnityEngine.UI.Button;
using Image = UnityEngine.UI.Image;
using Scaler = UnityEngine.UI.CanvasScaler;
#endregion

// The Windows menu shares one runtime canvas across the three gameplay scenes.
public sealed class CloudMenus : MonoBehaviour
{
    private static readonly Color Paper = new Color32(255, 239, 201, 255);
    private static readonly Color Ink = new Color32(73, 37, 39, 255);
    private static readonly Color Muted = new Color32(114, 72, 60, 255);
    private static readonly Color Gold = new Color32(255, 193, 75, 255);
    private static readonly Color Row = new Color32(246, 216, 165, 255);
    private static readonly Color Red = new Color32(168, 45, 29, 255);
    private static readonly Color Cover = new Color32(141, 66, 50, 255);
    private static readonly Color Shade = new Color32(32, 14, 31, 145);
    private static TMP_FontAsset _display;
    private static TMP_FontAsset _button;

    private CloudGame _game;
    private RectTransform _canvas, _page, _panel;
    private TMP_Text _notice;
    private TMP_Text _menuNotice;
    private float _expires;
    private bool _home;
    private Sprite _logo;
    private MainMenuView _mainMenu;
    private LeaderboardView _leaderboard;
    private PauseMenuView _pause;
    private GalleryView _gallery;
    private string _browserMessage;

    internal void Initialize(CloudGame game)
    {
        _game = game;
        _display = Resources.Load<TMP_FontAsset>("Fonts & Materials/Bangers SDF");
        _button = Resources.Load<TMP_FontAsset>("Fonts & Materials/Oswald Bold SDF");
        _canvas = Rect("BooksCloudCanvas", transform, 0, 0, 0, 0);
        var canvas = _canvas.gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 90;
        var scaler = canvas.gameObject.AddComponent<Scaler>();
        scaler.uiScaleMode = Scaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = Scaler.ScreenMatchMode.Expand;
        canvas.gameObject.AddComponent<UnityEngine.UI.GraphicRaycaster>();
    }

    private static RectTransform Rect(string name, Transform parent, float x, float y, float w, float h)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(w, h);
        return rect;
    }

    private static Image Box(Transform parent, string name, float x, float y, float w, float h, Color color)
    {
        var image = Rect(name, parent, x, y, w, h).gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static Image Round(Transform parent, string name, float x, float y, float w, float h, Color tint, float radius)
    {
        var image = Box(parent, name, x, y, w, h, tint);
        image.sprite = LibraryArt.Rounded;
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = 31f / radius;
        return image;
    }

    private static void Mark(Transform parent, string symbol, float x, float y, Color tint, float scale = 1)
    {
        var icon = Rect(symbol + "Mark", parent, x, y, 48, 48).gameObject.AddComponent<LibraryArt>();
        icon.transform.localScale = Vector3.one * scale;
        icon.Draw(symbol, tint);
    }

    private static TMP_Text Text(Transform parent, string value, float x, float y, float w, float h,
        int size, Color color, bool bold = false, bool left = false)
    {
        var label = Rect("Label", parent, x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
        label.raycastTarget = false;
        label.richText = false;
        label.fontSize = size;
        label.color = color;
        label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        label.alignment = left ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.Midline;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Ellipsis;
        label.text = value;
        return label;
    }

    private Button Choice(string title, float y, Action action, bool primary = false,
        float x = 0, float w = 480, bool cancel = false)
    {
        var frame = Round(_panel, title + "Border", x, y - 3, w + 8, 74, Ink, 22);
        frame.gameObject.AddComponent<PageMotion>();
        Round(frame.transform, "Edge", 0, 0, w - 2, 64, primary ? Cover : Muted, 19);
        var bg = Round(frame.transform, title, 0, 4, w - 2, 58, Color.white, 18);
        bg.raycastTarget = true;
        var button = bg.gameObject.AddComponent<Button>();
        button.targetGraphic = bg;
        var colors = button.colors;
        colors.normalColor = primary ? Gold : new Color32(255, 248, 220, 255);
        colors.highlightedColor = primary ? new Color32(255, 222, 107, 255) : new Color32(255, 216, 139, 255);
        colors.selectedColor = colors.highlightedColor;
        colors.pressedColor = new Color32(233, 165, 101, 255);
        colors.fadeDuration = 0.1f;
        button.colors = colors;
        var tint = title.Contains("EXIT") || title == "LOG OUT" ? Red : Ink;
        Mark(bg.transform, title, -w / 2 + 38, 0, tint, 0.9f);
        var label = Text(bg.transform, title, 18, 0, w - 84, 56, 27, tint);
        if (_button) label.font = _button;
        label.characterSpacing = 2;
        if (w > 300)
        {
            Box(bg.transform, "Hatch", w/2-20, 12, 3, 12, Muted).transform.localRotation = Quaternion.Euler(0,0,33);
            Box(bg.transform, "Hatch", w/2-27, 14, 3, 9, Muted).transform.localRotation = Quaternion.Euler(0,0,33);
        }
        if (action != null) button.onClick.AddListener(() => { if (cancel || !_game.Busy) action(); });
        return button;
    }

    private void Exit(float y)
    {
        var btn = Choice("HOLD TO EXIT     /     2 SEC", y, null);
        var line = Box(btn.transform, "HoldProgress", -216, -28, 432, 8, Red).rectTransform;
        line.pivot = new Vector2(0, 0.5f);
        line.anchoredPosition = new Vector2(-216, -28);
        btn.gameObject.AddComponent<HoldToExit>().Configure(line, () =>
        {
            if (!_game.Busy) _game.RequestExit(true);
        });
    }

    public void Hide()
    {
        if (_gallery) _gallery.Hide();
        if (_pause) _pause.gameObject.SetActive(false);
        if (_leaderboard) _leaderboard.gameObject.SetActive(false);
        if (_mainMenu) _mainMenu.gameObject.SetActive(false);
        if (_page)
        {
            _page.gameObject.SetActive(false);
            Destroy(_page.gameObject);
        }
        _home = false;
        _page = Rect("Page", _canvas, 0, 0, 1920, 1080);
        _panel = _page;
        if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
        Notify(null);
    }

    private void Panel(string heading, string sub, float h, bool front = false, float w = 608)
    {
        Hide();
        var shade = Box(_page, "Shade", 0, 0, 9000, 5000, new Color(0.105f, 0.049f, 0.129f, front ? 0.63f : 0.77f));
        shade.raycastTarget = true;
        if (front)
        {
            if (!_logo)
            {
                var logo = GameObject.Find("Logo Image");
                if (logo && logo.TryGetComponent<Image>(out var image)) _logo = image.sprite;
            }
            if (_logo)
            {
                Mark(_page, "DISC", -389, -2, Shade, 1.01f);
                Mark(_page, "DISC", -402, 20, Ink, 1.01f);
                Mark(_page, "DISC", -402, 20, Gold, 0.98f);
                Mark(_page, "DISC", -402, 20, Paper, 0.95f);
                Mark(_page, "STAMP", -402, 20, Cover);
                var art = Box(_page, "LibraryLogo", -402, 20, 584, 526, Color.white);
                art.sprite = _logo;
                art.preserveAspect = true;
                art.gameObject.AddComponent<PageMotion>().IsLogo = true;
                Mark(_page, "STAR", -633, 126, Cover, 1.65f);
                Mark(_page, "STAR", -184, 174, Cover, 1.32f);
                Mark(_page, "STAR", -158, 108, Red, 0.78f);
                Mark(_page, "STAR", -775, 323, Gold, 1.54f);
                Mark(_page, "STAR", -817, 218, Paper);
            }
            else Text(_page, "BOOKS HATE YOU", -380, 30, 940, 124, 81, Gold, true);
        }
        _panel = Rect("LibraryBook", _page, front ? 476 : 0, 0, w, h);
        _panel.gameObject.AddComponent<AdaptivePanelScale>();
        _panel.gameObject.AddComponent<PageMotion>().IsPanel = true;
        Round(_panel, "Shadow", 5, -31, w+76, h+70, Shade, 46);
        Round(_panel, "Binding", -6, -9, w+78, h+60, Ink, 42);
        Round(_panel, "Cover", -6, -7, w+62, h+42, Cover, 36);
        for (int i = 0; i < 3; i++)
        {
            float y = -h/2 + 80 + (h - 160) / 2 * i;
            Round(_panel, "SpineBand", -w/2-23, y, 36, 16, Gold, 5);
        }
        Round(_panel, "PageEdge", 4, -11, w+10, h+10, Ink, 26);
        Round(_panel, "Pages", 4, -9, w+2, h+3, new Color32(208,154,96,255), 24);
        Round(_panel, "Sheet", 1, -4, w+2, h+3, Paper, 23);
        Round(_panel, "Page", 0, 0, w, h, Paper, 22);
        Box(_panel, "Margin", -w/2+26, 0, 3, h-26, new Color32(223,155,116,170));
        Box(_panel, "Margin", -w/2+34, 0, 2, h-26, new Color32(223,155,116,140));
        Mark(_panel, "RIBBON", w/2-63, h/2-49, Red, 1.16f);
        Mark(_panel, "STAR", w/2-63, h/2-21, Paper, 0.81f);
        var title = Text(_panel, heading, 0, h/2-76, w-128, 104, heading.Length > 11 ? 62 : 71, Ink);
        if (_display) title.font = _display;
        title.characterSpacing = 3;
        Text(_panel, sub, 0, h / 2 - 144, w - 98, 42, 22, Muted);
        Box(_panel, "Rule", 0, h/2-181, w-125, 2, new Color32(166,100,69,120));
        Mark(_panel, "STAR", 0, h/2-181, Cover, 0.63f);
        MenuPanelEntrance.Play(_panel, Vector2.down * 88f);
    }

    public void HomeIfVisible() { if (_home) Home(); }

    public void Home() => ShowMainMenu();

    private void ConfirmNew()
    {
        if (!_game.CanLoad) _game.NewGame();
        else if (_mainMenu) _mainMenu.Show(_mainMenu.ConfirmNew);
    }

public void WaitForLogin(bool browser)
    {
        if (BindMainMenu())
        {
            Hide();
            _mainMenu.SigningInMessage.text = browser ? _browserMessage : _mainMenu.RestoreMessage;
            _mainMenu.CancelLogin.gameObject.SetActive(browser);
            _mainMenu.Show(_mainMenu.SigningIn);
            return;
        }
        Panel("SIGNING IN", browser ? "Finish signing in using your browser." : "Restoring your account...", 360, true);
        if (browser) Choice("CANCEL", -64, _game.CancelLogin, cancel: true);
    }

    public void ShowPauseButton()
    {
        Hide();
        Choice("PAUSE", 472, _game.Pause, false, 818, 214);
    }

    private bool BindMainMenu()
    {
        if (_mainMenu) return true;
        _mainMenu = FindAnyObjectByType<MainMenuView>(FindObjectsInactive.Include);
        if (!_mainMenu) return false;
        _leaderboard = FindAnyObjectByType<LeaderboardView>(FindObjectsInactive.Include);
        _gallery = FindAnyObjectByType<GalleryView>(FindObjectsInactive.Include);
        if (_gallery) _gallery.Bind(OpenGallery, Home, _game.ReplayEnding);
        _mainMenu.IntroCompleted += () =>
        {
            if (_home && _gallery) _gallery.ShowEntry(true, _game.EndingUnlocked);
        };
        _browserMessage = _mainMenu.SigningInMessage.text;
        Bind(_mainMenu.Google, () => _game.Login("google"));
        Bind(_mainMenu.GitHub, () => _game.Login("github"));
        Bind(_mainMenu.Continue, _game.LoadSave);
        Bind(_mainMenu.NewGame, ConfirmNew);
        Bind(_mainMenu.Leaderboard, () => _game.Leaderboard());
        Bind(_mainMenu.Logout, _game.Logout);
        Bind(_mainMenu.StartOver, _game.NewGame);
        Bind(_mainMenu.CancelStartOver, Home);
        Bind(_mainMenu.RetryUpload, _game.RetryFinish);
        _mainMenu.CancelLogin.onClick.AddListener(_game.CancelLogin);
        foreach (var button in _mainMenu.ExitButtons)
            button.Bind(() => { if (!_game.Busy) _game.RequestExit(true); });
        return true;

        void Bind(Button button, Action action) =>
            button.onClick.AddListener(() => { if (!_game.Busy) action(); });
    }

    private bool ShowMainMenu()
    {
        if (!BindMainMenu()) return false;
        Hide();
        if (_game.SignedIn)
        {
            _mainMenu.Profile.text = string.Format(_mainMenu.ProfileFormat, _game.UserName, _game.UnlockedCount);
            bool canContinue = _game.CanLoad && !_game.PendingFinish;
            _mainMenu.Continue.transform.parent.gameObject.SetActive(canContinue);
            _mainMenu.ContinueLabel.text = string.Format(_mainMenu.ContinueFormat, _game.SavedStage);
            _mainMenu.RetryUpload.transform.parent.gameObject.SetActive(_game.PendingFinish);
            _mainMenu.NoSave.gameObject.SetActive(!canContinue && !_game.PendingFinish);
        }
        _mainMenu.Show(_game.SignedIn ? _mainMenu.Account : _mainMenu.SignIn);
        if (_gallery) _gallery.ShowEntry(_mainMenu.IntroComplete, _game.EndingUnlocked);
        _home = true;
        if (!_game.Configured) Notify("Setup needed: Assets/Resources/BooksCloud.json", true);
        return true;
    }

    private void OpenGallery()
    {
        if (!_gallery || _game.Busy) return;
        Hide();
        _gallery.OpenMenu(_game.EndingUnlocked);
    }

    public void PauseMenu()
    {
        Hide();
        if (!_pause) _pause = FindAnyObjectByType<PauseMenuView>(FindObjectsInactive.Include);
        if (_pause) _pause.Show(_game);
        else Notify("Pause menu view is missing.");
    }

    public void Death()
    {
        Hide();
    }

    public void ConfirmExit(bool quit)
    {
        Panel("SAVE PROGRESS?", "You have unsaved progress.", 520);
        string destination = quit ? "EXIT" : "RETURN";
        Choice("SAVE AND " + destination, 16, () => _game.Leave(quit, true), true);
        Choice(destination + " WITHOUT SAVING", -68, () => _game.Leave(quit, false));
        Choice("CANCEL", -152, PauseMenu);
    }

    public void ConfirmOfflineQuit()
    {
        Panel("STATS NOT SENT", "Pending statistics will be lost if you exit.", 444);
        Choice("EXIT ANYWAY", -26, () => _game.Depart(true));
        Choice("CANCEL", -110, () => { if (CloudGame.Paused) PauseMenu(); else Home(); });
    }

    public void Board(System.Collections.Generic.IEnumerable<JToken> players, bool desc, int offset,
        int pageSize, bool hasMore, string uid)
    {
        if (!_leaderboard) _leaderboard = FindAnyObjectByType<LeaderboardView>(FindObjectsInactive.Include);
        if (!_leaderboard)
        {
            Notify("Leaderboard view is missing.");
            return;
        }

        if (!_leaderboard.gameObject.activeSelf) Hide();
        _leaderboard.Bind(_game, () => { if (CloudGame.Paused) PauseMenu(); else Home(); });
        _leaderboard.Show(players, desc, offset, pageSize, hasMore, uid);
    }

    public void Notify(string message, bool stay = false)
    {
        if (_notice) _notice.transform.parent.gameObject.SetActive(false);
        if (string.IsNullOrEmpty(message)) return;
        var stamina = FindAnyObjectByType<StaminaBarUI>();
        var status = stamina ? stamina.transform.Find("CloudStatus") : null;
        if (status)
        {
            _notice = status.GetComponentInChildren<TMP_Text>(true);
        }
        else
        {
            if (!_menuNotice)
                _menuNotice = Instantiate(Resources.Load<GameObject>("CloudStatus"), _canvas)
                    .GetComponentInChildren<TMP_Text>(true);
            _notice = _menuNotice;
            _notice.transform.parent.SetAsLastSibling();
        }
        if (_notice.outlineWidth == 0)
        {
            _notice.outlineColor = (Color32)Ink;
            _notice.outlineWidth = 0.32f;
        }
        _notice.transform.parent.gameObject.SetActive(true);
        _notice.text = message;
        var icon = _notice.transform.parent.GetComponentInChildren<LibraryArt>(true);
        icon.gameObject.SetActive(message == "Saving..." || message == "Game saved");
        icon.rectTransform.anchoredPosition = new Vector2(-_notice.preferredWidth / 2 - 26, 0);
        _expires = stay ? float.PositiveInfinity : Time.unscaledTime + 5;
    }

    private void Update()
    {
        if (_notice && Time.unscaledTime > _expires && _notice.gameObject.activeInHierarchy) Notify(null);
    }
}

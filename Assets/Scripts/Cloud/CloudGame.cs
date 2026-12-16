#region Imports
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kogetsu.Library.Core;
using Kogetsu.Library.DesignPatternCore;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
#endregion

// Survives Kogetsu transitions. Gameplay may continue while the serialized writes run.
public sealed class CloudGame : Singleton<CloudGame>
{
    #region Session
    public static bool WindowsMenu => Application.platform == RuntimePlatform.WindowsPlayer ||
        (Application.platform == RuntimePlatform.WindowsEditor && !MobileControlsOverlay.IsMobileUiEnabled);
    public static bool Paused { get; private set; }
    internal static bool ReplayingEnding { get; private set; }
    internal bool EndingUnlocked => !string.IsNullOrEmpty(PlayerId) &&
        (Finished || (bool?)_save?["has_completed_game"] == true ||
         PlayerPrefs.GetInt("BooksHateYou.Ending." + PlayerId) == 1);

#if UNITY_EDITOR
    [Header("Debug")]
    [SerializeField] private bool _debugLog = true;
#endif

    private BooksApi _api;
    private CloudMenus _ui;
    private PlayerUidView _playerUidView;
    private JObject _save;
    private const int LeaderboardPageSize = 8;
    private const int LeaderboardLimit = 100;
    private JArray _leaderboardPlayers;
    private readonly HashSet<string> _achievements = new();
    private readonly Queue<IEnumerator> _queue = new();
    private bool _busy, _saveOnEntry, _restoreOnEntry, _startAtSceneEntry, _dead, _pendingFinish, _dirtyStats;
    private int _level, _unlocked;
    private double _seconds;
    private double _retryAt;
    private int _retryDelay = 5;
    private float _oldScale;
    private PlayerMovementController _player;
    private string _unconfirmedEvent;
    private string Run => (string)_save?["run_id"];
    private bool Finished => (bool?)_save?["finished"] == true;
    private bool Playing => _level > 0 && Run != null && !Finished && !_pendingFinish;
    private static bool Transitioning => BasicSceneEffectController.Instance.IsTransitioning;
    internal bool Busy => _busy || Transitioning;
    internal bool SignedIn => _save != null;
    internal bool CanLoad => Run != null && !Finished;
    internal string UserName => (string)_save?["user_name"];
    internal string PlayerId => (string)_save?["player_id"];
    internal string RunCode => (string)_save?["run_code"];
    internal string Stage => _level > 0 ? PlayerStageProgress.GetLabel(_level - 1) : "";
    internal string SavedStage => CanLoad ? PlayerStageProgress.GetLabel((int)_save["current_level_id"] - 1) : "";
    internal bool PendingFinish => _pendingFinish;
    internal int UnlockedCount => _achievements.Count;
    internal bool Configured => _api.Configured;
    internal int Deaths => PlayerRunSession.DeathCount;
    internal string Duration => Clock((long)_seconds);

    internal static string Clock(long seconds)
    {
        long days = seconds / 86400;
        long hours = seconds / 3600 % 24;
        long minutes = seconds / 60 % 60;

        string duration = $"{minutes}M";
        if (hours > 0)
            duration = $"{hours}H {duration}";
        if (days > 0)
            duration = $"{days}D {duration}";
        return duration;
    }

    public static void Open()
    {
        if (!FindAnyObjectByType<CloudGame>())
            new GameObject("CloudGame").AddComponent<CloudGame>();
    }

    protected override void Awake()
    {
        base.Awake();
        Paused = false;
        ReplayingEnding = false;
        _api = new BooksApi(JObject.Parse(Resources.Load<TextAsset>("BooksCloud").text));
#if UNITY_EDITOR
        _api.IsLocalDebugEnabled = () => _debugLog;
#endif
        _ui = gameObject.AddComponent<CloudMenus>();
        _ui.Initialize(this);
        _playerUidView = FindAnyObjectByType<PlayerUidView>();
        SceneManager.sceneLoaded += OnLoaded;
        PlayerRunSession.DeathCountChanged += OnDeath;
        PlayerRunSession.AchievementUnlocked += OnUnlock;
    }

    private void Start()
    {
        _ui.Home();
        if (_api.Remembered) Login(null);
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnLoaded;
        PlayerRunSession.DeathCountChanged -= OnDeath;
        PlayerRunSession.AchievementUnlocked -= OnUnlock;
        _api?.Cancel();
        if (Paused) Time.timeScale = _oldScale;
        Paused = false;
    }

    private void LateUpdate()
    {
        if (_playerUidView) _playerUidView.Show(PlayerId);
    }

    private void Update()
    {
        if (ReplayingEnding) return;
        if (_retryAt > 0 && Time.realtimeSinceStartupAsDouble >= _retryAt &&
            !_busy && CanLoad && !Transitioning && Application.internetReachability != NetworkReachability.NotReachable)
        {
            _retryAt = 0;
            Enqueue(Write(_pendingFinish ? "finish" : "sync", null));
        }
        if (!Playing || _dead || Transitioning) return;
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (!Paused) Pause();
            else if (!_busy) Resume();
        }
        if (!Paused) _seconds += Time.unscaledDeltaTime;
    }

    private void Enqueue(IEnumerator job)
    {
        _queue.Enqueue(job);
        if (!_busy) StartCoroutine(Process());
    }

    private IEnumerator Process()
    {
        _busy = true;
        try
        {
            while (_queue.Count > 0) yield return _queue.Dequeue();
        }
        finally { _busy = false; }
    }
    #endregion

    #region Menu and account
    public void Login(string provider) => Enqueue(SignIn(provider));
    public void CancelLogin() => _api.Cancel();
    public void Logout() => Enqueue(SignOut());
    public void NewGame() => Enqueue(BeginRun());
    public void LoadSave() => Enqueue(ContinueRun());
    public void Save() => Enqueue(Write("save", Snapshot()));
    public void Leaderboard() => Enqueue(LoadBoard());
    public void RetryFinish() => Enqueue(Write("finish", null));

    private IEnumerator SignIn(string provider)
    {
        _ui.WaitForLogin(provider != null);
        yield return _api.Login(provider);
        if (_api.Error == null) AcceptProfile(_api.Result);
        _ui.Home();
        _ui.Notify(_api.Error);
    }

    private IEnumerator SignOut()
    {
        _ui.Notify("Signing out...");
        yield return _api.Logout();
        _save = null;
        _leaderboardPlayers = null;
        _retryAt = 0;
        _seconds = _unlocked = 0;
        _achievements.Clear();
        _unconfirmedEvent = null;
        _pendingFinish = _dirtyStats = false;
        PlayerRunSession.ResetForNewGame();
        _ui.Home();
        _ui.Notify(_api.Error);
    }

    private IEnumerator LoadBoard()
    {
        _ui.Notify("Loading results...");
        yield return _api.Request("/leaderboard/current");
        if (_api.Error != null)
        {
            _ui.Notify(_api.Error);
            yield break;
        }

        _leaderboardPlayers = _api.Result?["players"] as JArray;
        _ui.Notify(_leaderboardPlayers == null ? "Unexpected leaderboard response." : null);
        ShowLeaderboardPage(false, 0);
    }

    internal void ShowLeaderboardPage(bool descending, int offset, string uid = "")
    {
        if (_leaderboardPlayers == null) return;

        var sorted = descending
            ? _leaderboardPlayers.OrderByDescending(player => (int)player["death_count"])
            : _leaderboardPlayers.OrderBy(player => (int)player["death_count"]);
        uid = uid.Trim();
        var ranked = sorted.ThenBy(player => (long)player["play_time"])
            .ThenBy(player => (string)player["player_id"], StringComparer.Ordinal);
        var entries = (uid.Length == 0
            ? ranked.Take(LeaderboardLimit)
            : ranked.Where(player => string.Equals((string)player["player_id"], uid,
                StringComparison.OrdinalIgnoreCase))).ToArray();
        var page = entries.Skip(offset).Take(LeaderboardPageSize);

        _ui.Board(page, descending, offset, LeaderboardPageSize,
            offset + LeaderboardPageSize < entries.Length, uid);
    }

    private void AcceptProfile(JObject data)
    {
        _save = data;
        if (Finished || (bool?)data["has_completed_game"] == true) RememberEnding();
        _retryAt = 0;
        _unconfirmedEvent = null;
        _dirtyStats = _pendingFinish = false;
        _seconds = (long)data["play_time"];
        _unlocked = (int?)data["level_unlock_count"] ?? 0;
        _achievements.Clear();
        foreach (string id in data["achievements"]) _achievements.Add(id);
        PlayerRunSession.RestoreRun((int)data["death_count"], _achievements);
    }

    private IEnumerator BeginRun()
    {
        _ui.Notify("Starting a new game...");
        var body = new JObject
        {
            ["run_id"] = Guid.NewGuid().ToString(), ["previous_run_id"] = Run,
            ["revision"] = (long?)_save["revision"] ?? 0
        };
        yield return _api.Request("/new-game", body);
        if (_api.Error != null) { _ui.Notify(_api.Error); yield break; }
        AcceptProfile(_api.Result);
        TimeManager.Instance.ResetSession();
        BeginTransition(1, false);
    }

    private IEnumerator ContinueRun()
    {
        _ui.Notify("Loading save...");
        yield return _api.Request("/save");
        if (_api.Error != null) { _ui.Notify(_api.Error); yield break; }
        JObject data = _api.Result;
        bool syncPending = _dirtyStats && (string)data["run_id"] == Run;
        if (syncPending && Deaths > (int)data["death_count"])
            data["is_alive"] = false;
        if ((string)data["run_id"] == Run && !(bool)data["finished"])
        {
            // A load may rewind position but never pending deaths, time or achievements.
            data["death_count"] = Math.Max(Deaths, (int)data["death_count"]);
            data["play_time"] = Math.Max((long)_seconds, (long)data["play_time"]);
            data["achievements"] = JArray.FromObject(_achievements.Union(data["achievements"].Values<string>()).ToArray());
        }
        AcceptProfile(data);
        if (!CanLoad)
        {
            _ui.Notify("No active save. Start a new game from the main menu.");
            yield break;
        }
        bool hasPosition = HasSavedPosition(data);
        BeginTransition((int)data["current_level_id"], hasPosition, !hasPosition);
        if (syncPending) Enqueue(Write("sync", null));
    }
    #endregion

    #region Scene and warp
    private static bool HasSavedPosition(JObject data) =>
        (bool?)data?["has_position"] == true &&
        data["position_x"]?.Type != JTokenType.Null && data["position_x"] != null &&
        data["position_y"]?.Type != JTokenType.Null && data["position_y"] != null &&
        data["position_z"]?.Type != JTokenType.Null && data["position_z"] != null &&
        data["rotation_y"]?.Type != JTokenType.Null && data["rotation_y"] != null;

    private void BeginTransition(int level, bool restore, bool startAtSceneEntry = false)
    {
        if (Paused) Resume();
        if (!BasicSceneEffectController.Instance.TryLoadSceneWithEvent(
            PlayerStageProgress.GetSceneName(level - 1), () =>
            {
                _restoreOnEntry = restore;
                _startAtSceneEntry = startAtSceneEntry;
                _saveOnEntry = !restore;
                _ui.Hide();
            }))
            _ui.Notify("Could not load the scene.");
    }

    public static void RequestStageSave()
    {
        var game = FindAnyObjectByType<CloudGame>();
        if (game && game.Playing) game._saveOnEntry = true;
    }

    public static void PrepareSceneWarp(PlayerSceneWarpState warp, Transform player)
    {
        if (!warp) return;
        var game = FindAnyObjectByType<CloudGame>();
        if (!game) return;
        if (game._startAtSceneEntry)
        {
            warp.ClearPendingTransform();
            game._startAtSceneEntry = false;
            return;
        }
        if (!WindowsMenu) return;
        if (!game._restoreOnEntry || !HasSavedPosition(game._save) ||
            (bool?)game._save["is_alive"] == false) return;
        JObject data = game._save;
        if (PlayerStageProgress.IndexOf(player.gameObject.scene.name) + 1 != (int)data["current_level_id"]) return;
        var p = new Vector3((float)data["position_x"], (float)data["position_y"], (float)data["position_z"]);
        warp.SetPendingTransform(PlayerTransformSnapshot.FromSave(p, (float)data["rotation_y"], player.localScale));
        game._restoreOnEntry = false;
    }

    private void OnLoaded(Scene scene, LoadSceneMode mode)
    {
        _playerUidView = scene.GetRootGameObjects()
            .Select(root => root.GetComponent<PlayerUidView>()).FirstOrDefault(view => view);
        if (mode != LoadSceneMode.Single) return;
        _level = PlayerStageProgress.IndexOf(scene.name) + 1;
        _dead = _restoreOnEntry = _startAtSceneEntry = false;
        bool autoSave = _saveOnEntry;
        _saveOnEntry = false;
        _ui.Hide();
        _player = null;
        if (scene.name == "MainMenu")
        {
            bool returningFromReplay = ReplayingEnding;
            ReplayingEnding = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            _ui.Home();
            if (returningFromReplay) return;
            if (_pendingFinish) RetryFinish();
            else if (_dirtyStats && CanLoad) Enqueue(Write("sync", null));
        }
        else if (Playing)
        {
            var movement = FindAnyObjectByType<PlayerMovementController>();
            if (!movement) return;
            _player = movement;
            _unlocked = Mathf.Max(_unlocked, _level);
            _ui.ShowPauseButton();
            // Door and New Game only. PlayerMovementController.Awake has already applied its warp.
            if (autoSave) Save();
        }
    }

    private JObject Snapshot()
    {
        if (!Playing || !_player || _dead) return null;
        Vector3 p = _player.transform.position;
        return new JObject
        {
            ["current_level_id"] = _level, ["level_unlock_count"] = _unlocked,
            ["position_x"] = p.x, ["position_y"] = p.y, ["position_z"] = p.z,
            ["rotation_y"] = _player.FacingYaw
        };
    }

    private bool NeedsSave()
    {
        if (!Playing || _dead || !_player) return false;
        if (!(bool)_save["has_position"] || _level != (int)_save["current_level_id"]) return true;
        Vector3 saved = new((float)_save["position_x"], (float)_save["position_y"], (float)_save["position_z"]);
        return (_player.transform.position - saved).sqrMagnitude > 0.01f ||
            Mathf.Abs(Mathf.DeltaAngle(_player.FacingYaw, (float)_save["rotation_y"])) > 0.5f ||
            _dirtyStats;
    }
    #endregion

    #region Statistics and saving
    private void OnDeath(int count)
    {
        if (!Playing || count <= 0 || count <= (int)_save["death_count"] || _dead) return;
        _dead = true;
        _ui.Death();
        Enqueue(Write("death", null));
    }

    private void OnUnlock(string id)
    {
        if (ReplayingEnding) return;
        if (!CanLoad) return;
        _achievements.Add(id);
        _dirtyStats = true;
        if (id == PlayerRunSession.WinAchievementId && !_pendingFinish)
        {
            RememberEnding();
            _pendingFinish = true;
            _ui.Hide();
            RetryFinish();
        }
    }

    private void RememberEnding()
    {
        if (string.IsNullOrEmpty(PlayerId)) return;
        PlayerPrefs.SetInt("BooksHateYou.Ending." + PlayerId, 1);
        PlayerPrefs.Save();
    }

    internal void ReplayEnding()
    {
        if (!EndingUnlocked || Busy || Transitioning || ReplayingEnding) return;
        if (!BasicSceneEffectController.Instance.TryLoadSceneWithEvent("EndGameCutScene", () =>
        {
            ReplayingEnding = true;
            _ui.Hide();
        })) _ui.Notify("Could not open the ending.");
    }

    internal static void FinishEndingReplay()
    {
        if (ReplayingEnding)
            BasicSceneEffectController.Instance.TryLoadSceneWithEvent("MainMenu");
    }

    private IEnumerator Write(string kind, JObject position, Action<bool> done = null)
    {
        if (!CanLoad || (kind == "save" && position == null))
        {
            done?.Invoke(false);
            yield break;
        }
        bool save = position != null;
        bool showSave = save || kind == "death";
        if (showSave) _ui.Notify("Saving...");
        // If the response was lost after commit, recover the revision before another write.
        if (_unconfirmedEvent != null)
        {
            yield return _api.Request("/save");
            if (_api.Error != null)
            {
                WriteFailed(save);
                done?.Invoke(false);
                yield break;
            }
            if (_api.Error == null && (string)_api.Result["run_id"] == Run &&
                (string)_api.Result["last_event_id"] == _unconfirmedEvent)
            {
                _save = _api.Result;
                _unconfirmedEvent = null;
                if (Finished)
                {
                    _retryAt = 0;
                    _pendingFinish = _dirtyStats = false;
                    _ui.HomeIfVisible();
                    done?.Invoke(true);
                    yield break;
                }
            }
        }
        var body = position ?? new JObject { ["kind"] = kind };
        string eventId = Guid.NewGuid().ToString();
        body["run_id"] = Run;
        body["event_id"] = eventId;
        body["revision"] = _save["revision"];
        body["play_time"] = (long)_seconds;
        body["death_count"] = Deaths;
        body["achievements"] = JArray.FromObject(_achievements);
        _unconfirmedEvent = eventId;
        yield return _api.Request(save ? "/save" : "/event", body);
        if (_api.Error != null)
        {
            WriteFailed(save);
            done?.Invoke(false);
            yield break;
        }
        _unconfirmedEvent = null;
        _retryAt = 0;
        _retryDelay = 5;
        _save = _api.Result;
        _dirtyStats = Deaths != (int)_save["death_count"] || _achievements.Count > _save["achievements"].Count();
        if (Finished)
        {
            _pendingFinish = false;
            _ui.HomeIfVisible();
        }
        _ui.Notify(showSave ? "Game saved" : Finished ? "Result uploaded" : null);
        done?.Invoke(true);
    }

    private void WriteFailed(bool save)
    {
        // Retry only counters and unlocks. A failed position save is never queued for replay.
        _dirtyStats = true;
        if (_api.Status == 0 || _api.Status >= 500 || _api.Status == 429)
        {
            _retryAt = Time.realtimeSinceStartupAsDouble + _retryDelay;
            _retryDelay = Math.Min(90, _retryDelay * 2);
        }
        _ui.Notify((save ? "Save failed. " : "Stats pending. ") + _api.Error);
    }
    #endregion

    #region Pause and exit
    public void Pause()
    {
        if (!Playing || Paused || Transitioning || _dead) return;
        _oldScale = Time.timeScale;
        Paused = true;
        GameManager.Instance.SetGameState(GameState.Pause);
        Time.timeScale = 0;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        _ui.PauseMenu();
    }

    public void Resume()
    {
        if (!Paused) return;
        Paused = false;
        Time.timeScale = _oldScale;
        GameManager.Instance.SetGameState(GameState.Normal);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        _ui.ShowPauseButton();
    }

    public void RequestExit(bool quit)
    {
        if (NeedsSave()) _ui.ConfirmExit(quit);
        else Leave(quit, false);
    }

    public void Leave(bool quit, bool save)
    {
        if (save) Enqueue(Write("save", Snapshot(), ok => { if (ok) Depart(quit); }));
        else if (CanLoad)
            Enqueue(Write(_pendingFinish ? "finish" : "exit", null, ok =>
            {
                if (!ok && quit) _ui.ConfirmOfflineQuit();
                else Depart(quit);
            }));
        else Depart(quit);
    }

    public void Depart(bool quit)
    {
        if (Paused) Resume();
        _ui.Hide();
        if (quit) EventBus.Instance.Publish(new OutGameEvent());
        else BasicSceneEffectController.Instance.TryLoadSceneWithEvent("MainMenu");
    }
    #endregion
}

#region Imports
using System.Collections;
using UnityEngine;
using Kogetsu.Library.DesignPatternCore;
#endregion
#region PlayerHpController

[RequireComponent(typeof(PlayerStatus))]
public class PlayerHpController : LivingHpController
{
    #region Fields and configuration
    [SerializeField] private PlayerStatus _playerStatus;
    private bool _gameoverPending;

    #endregion
    #region Unity lifecycle
    private void Reset()
    {
        TryGetComponent(out _playerStatus);
    }

    public override bool IsDead => _playerStatus.GetIsDead();

    private void Awake()
    {
        if (!_playerStatus)
            _playerStatus = GetComponent<PlayerStatus>();

    }

    #endregion
    #region Public API
    public override void TakeDamage(float damage)
    {
        if (_playerStatus.GetIsDead()) return;

        _playerStatus.SetCurrentHp(_playerStatus.GetCurrentHp() - damage);

        if (_playerStatus.GetIsDead())
        {
            PlayDeathSound();
            BeginGameover();
        }
    }

    public override void Kill()
    {
        if (_playerStatus.GetIsDead()) return;

        _playerStatus.SetCurrentHp(0f);
        PlayDeathSound();
        BeginGameover();
    }

    public void KillPlayer() => Kill();

    #endregion
    #region Internal helpers
    private void BeginGameover()
    {
        if (_gameoverPending) return;
        _gameoverPending = true;
        StartCoroutine(CaptureThenPublishGameover());
    }

    private IEnumerator CaptureThenPublishGameover()
    {
        Texture2D frame = null;
        try
        {
            if (CloudGame.WindowsMenu)
            {
                yield return new WaitForEndOfFrame();
                if (!IsDead) yield break;
                try { frame = ScreenCapture.CaptureScreenshotAsTexture(); }
                catch (UnityException ex) { Debug.LogWarning($"Could not capture death photo: {ex.Message}", this); }
            }

            int before = PlayerRunSession.DeathCount;
            PublishGameover();
            if (frame && PlayerRunSession.DeathCount == before + 1)
                DeathPhotoArchive.Save(frame, gameObject.scene.name);
        }
        finally
        {
            if (frame) Destroy(frame);
            _gameoverPending = false;
        }
    }

    private void PublishGameover()
    {
        PlayerRunSession.RecordDeath();
        PlayerRunSession.ResetRun();

        if (!EventBus.Instance) return;

        EventBus.Instance.Publish(new GameoverEvent());
    }
    #endregion
}
#endregion

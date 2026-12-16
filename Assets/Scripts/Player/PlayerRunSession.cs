#region Imports
using System.Collections.Generic;
using System;
using UnityEngine;
#endregion
#region PlayerRunSession

public static class PlayerRunSession
{
    #region Fields and configuration
    public const string WinAchievementId = "win_game";
    public const string BookKillAchievementId = "kill_librarian_with_book";
    public const string AllKeysAchievementId = "collect_all_keys";
    public const string ClearAllFloorEnemiesAchievementId = "clear_all_floor_enemies";
    public const string WinWithoutDyingAchievementId = "win_without_dying";

    private static readonly HashSet<string> CollectedPickupIds = new();
    private static readonly HashSet<string> DefeatedFloorEnemyIds = new();
    private static int _deathCount;
    private static int _collectedKeyCount;
    private static int _librariansKilledWithBooks;
    private static bool _hasWon;
    private static bool _hasCollectedAllKeys;
    private static bool _hasClearedAllFloorEnemies;
    private static bool _hasWonWithoutDying;
    private static bool _linkedLibrarianDead;

    public static int DeathCount => _deathCount;
    public static event Action<int> DeathCountChanged;
    public static event Action<string> AchievementUnlocked;
    public static event Action<EnemyHpController> FloorEnemyDefeated;
    public static event Action<EnemyHpController> LinkedLibrarianDefeated;
    public static bool HasWon => _hasWon;
    public static bool HasKilledLibrarianWithBook => _librariansKilledWithBooks > 0;
    public static bool HasCollectedAllKeys => _hasCollectedAllKeys;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    #endregion
    #region Internal helpers
    private static void ResetForNewPlaySession()
    {
        CollectedPickupIds.Clear();
        DefeatedFloorEnemyIds.Clear();
        _deathCount = 0;
        DeathCountChanged = null;
        _collectedKeyCount = 0;
        _librariansKilledWithBooks = 0;
        _hasWon = false;
        _hasCollectedAllKeys = false;
        _hasClearedAllFloorEnemies = false;
        _hasWonWithoutDying = false;
        _linkedLibrarianDead = false;
        AchievementUnlocked = null;
        FloorEnemyDefeated = null;
        LinkedLibrarianDefeated = null;
    }

    #endregion
    #region Public API
    public static void RecordWin()
    {
        if (_hasWon)
            return;

        _hasWon = true;
        AchievementUnlocked?.Invoke(WinAchievementId);

        if (_deathCount == 0 && !_hasWonWithoutDying)
        {
            _hasWonWithoutDying = true;
            AchievementUnlocked?.Invoke(WinWithoutDyingAchievementId);
        }
    }

    public static void RecordLibrarianKilledWithBook()
    {
        if (_librariansKilledWithBooks > 0)
            return;

        _librariansKilledWithBooks = 1;
        AchievementUnlocked?.Invoke(BookKillAchievementId);
    }

    public static void RecordKeyCollected(int amount)
    {
        if (amount <= 0)
            return;

        _collectedKeyCount = Mathf.Min(5, _collectedKeyCount + amount);
        if (_collectedKeyCount >= 5 && !_hasCollectedAllKeys)
        {
            _hasCollectedAllKeys = true;
            AchievementUnlocked?.Invoke(AllKeysAchievementId);
        }
    }

    public static void RecordDeath()
    {
        _deathCount++;
        DeathCountChanged?.Invoke(_deathCount);
    }

    public static void NotifyFloorEnemyDefeated(EnemyHpController enemy)
    {
        if (!enemy)
            return;

        if (IsLinkedLibrarian(enemy) && !_linkedLibrarianDead)
        {
            _linkedLibrarianDead = true;
            LinkedLibrarianDefeated?.Invoke(enemy);
        }

        FloorEnemyDefeated?.Invoke(enemy);
    }

    public static bool ShouldLinkedLibrarianBeDead(EnemyHpController enemy) =>
        _linkedLibrarianDead && IsLinkedLibrarian(enemy);

    public static bool IsLinkedLibrarian(EnemyHpController enemy)
    {
        if (!enemy || !enemy.GetComponent<LibrarianMovementController>())
            return false;

        string sceneName = enemy.gameObject.scene.name;
        return sceneName == "LibraryRoom" || sceneName == "Stair";
    }

    public static void RecordFloorEnemyDefeated(string enemyId, int totalFloorEnemies)
    {
        if (string.IsNullOrEmpty(enemyId) || !DefeatedFloorEnemyIds.Add(enemyId))
            return;

        if (!_hasClearedAllFloorEnemies && DefeatedFloorEnemyIds.Count >= Mathf.Max(1, totalFloorEnemies))
        {
            _hasClearedAllFloorEnemies = true;
            AchievementUnlocked?.Invoke(ClearAllFloorEnemiesAchievementId);
        }
    }

    public static bool IsPickupCollected(string pickupId)
    {
        return !string.IsNullOrEmpty(pickupId) && CollectedPickupIds.Contains(pickupId);
    }

    public static void MarkPickupCollected(string pickupId)
    {
        if (!string.IsNullOrEmpty(pickupId))
            CollectedPickupIds.Add(pickupId);
    }

    public static void ResetRun()
    {
        CollectedPickupIds.Clear();
        _collectedKeyCount = 0;
        _linkedLibrarianDead = false;

        foreach (PlayerSceneWarpState warp in Resources.FindObjectsOfTypeAll<PlayerSceneWarpState>())
        {
            if (warp)
                warp.ClearPendingTransform();
        }

        foreach (PlayerInventoryData inventory in Resources.FindObjectsOfTypeAll<PlayerInventoryData>())
        {
            if (inventory)
                inventory.ClearRuntimeItems();
        }
    }

    public static void ResetForNewGame()
    {
        ResetRun();
        DefeatedFloorEnemyIds.Clear();
        _deathCount = 0;
        _librariansKilledWithBooks = 0;
        _hasWon = false;
        _hasCollectedAllKeys = false;
        _hasClearedAllFloorEnemies = false;
        _hasWonWithoutDying = false;
        DeathCountChanged?.Invoke(0);
    }

    public static void RestoreRun(int deaths, ISet<string> achievements)
    {
        ResetRun();
        DefeatedFloorEnemyIds.Clear();
        _deathCount = deaths;
        _librariansKilledWithBooks = achievements.Contains(BookKillAchievementId) ? 1 : 0;
        _hasWon = achievements.Contains(WinAchievementId);
        _hasCollectedAllKeys = achievements.Contains(AllKeysAchievementId);
        _hasClearedAllFloorEnemies = achievements.Contains(ClearAllFloorEnemiesAchievementId);
        _hasWonWithoutDying = achievements.Contains(WinWithoutDyingAchievementId);
        DeathCountChanged?.Invoke(_deathCount);
    }
    #endregion
}
#endregion

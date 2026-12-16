#region Imports
using System;
using UnityEngine;
using UnityEngine.SceneManagement;
#endregion
#region PlayerStageProgress

public static class PlayerStageProgress
{
    private const string SAVE_KEY = "BooksHateYou.LastUnlockedScene";

    // The route is linear. Saving the furthest scene also identifies every unlocked stage.
    private static readonly string[] Scenes = { "LibraryRoom", "Stair", "LibraryMaze" };
    private static readonly string[] Labels = { "LIBRARY ROOM", "STAIRS", "LIBRARY MAZE" };

    public static int StageCount => Scenes.Length;
    public static int IndexOf(string sceneName) => Array.IndexOf(Scenes, sceneName);
    public static int LastUnlockedIndex => Array.IndexOf(Scenes, PlayerPrefs.GetString(SAVE_KEY));
    public static bool HasSave => LastUnlockedIndex >= 0;
    public static string GetLabel(int index) => Labels[index];
    public static string GetSceneName(int index) => Scenes[index];

    public static bool IsUnlocked(int index) =>
        index >= 0 && index <= Mathf.Max(0, LastUnlockedIndex);

    // Arm only accepted menu and teleporter loads. Opening a scene in the Editor
    // or restarting after death must never advance the save.
    public static void TrackStageEntry()
    {
        if (CloudGame.WindowsMenu)
        {
            CloudGame.RequestStageSave();
            return;
        }

        SceneManager.sceneLoaded -= OnStageLoaded;
        SceneManager.sceneLoaded += OnStageLoaded;
    }

    private static void OnStageLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single)
            return;

        SceneManager.sceneLoaded -= OnStageLoaded;
        int index = Array.IndexOf(Scenes, scene.name);
        if (index != LastUnlockedIndex + 1)
            return;

        PlayerPrefs.SetString(SAVE_KEY, scene.name);
        PlayerPrefs.Save();
    }
}
#endregion

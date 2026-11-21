using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Owns scene transitions and the one-shot menu return intent, never scene objects.</summary>
public static class GameSceneNavigation
{
    public const string MainScenePath = "Assets/Scenes/latest.unity";
    public const string BattleGroundScenePath = "Assets/Scenes/battleground.unity";

    private static AsyncOperation loading;
    private static bool returnToMainMenu;

    public static bool IsLoading => loading != null;
    public static bool IsBattleGroundScene => SceneManager.GetActiveScene().path == BattleGroundScenePath;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetForPlay()
    {
        loading = null;
        returnToMainMenu = false;
    }

    public static bool TryOpenBattleGround()
    {
        if (IsLoading || !GameProgressStore.IsBattleGroundUnlocked) return false;
        return TryLoad(BattleGroundScenePath, false);
    }

    public static bool TryReturnToMainMenu() => !IsLoading && TryLoad(MainScenePath, true);

    public static bool ConsumeMainMenuReturn()
    {
        bool requested = returnToMainMenu;
        returnToMainMenu = false;
        return requested;
    }

    private static bool TryLoad(string path, bool showMenu)
    {
        if (!Application.CanStreamedLevelBeLoaded(path))
        {
            Debug.LogError("Scene is not available in Build Settings: " + path);
            return false;
        }

        GameModeData previous = GameModeManager.GetGameModeData();
        returnToMainMenu = showMenu;
        // A populated default also prevents the legacy GameModeManager.Awake
        // from promoting another scene object to DontDestroyOnLoad on return.
        if (showMenu) GameModeManager.SetGameModeData(new GameModeData());
        else GameModeManager.SetGameModeData(new GameModeData(GameModeData.GameMode.BattleGroundMode));
        try
        {
            loading = SceneManager.LoadSceneAsync(path, LoadSceneMode.Single);
            if (loading == null) throw new InvalidOperationException("Scene load did not start: " + path);
            loading.completed += CompleteLoad;
            return true;
        }
        catch (Exception exception)
        {
            loading = null;
            returnToMainMenu = false;
            GameModeManager.SetGameModeData(previous);
            Debug.LogException(exception);
            return false;
        }
    }

    private static void CompleteLoad(AsyncOperation operation)
    {
        operation.completed -= CompleteLoad;
        if (ReferenceEquals(loading, operation)) loading = null;
    }
}

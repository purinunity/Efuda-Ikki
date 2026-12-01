using System.Collections;
using UnityEngine;

/// <summary>Starts one fresh run using the composition authored in the dedicated scene.</summary>
[DisallowMultipleComponent]
public sealed class BattleGroundSceneEntry : MonoBehaviour
{
    [SerializeField] private GameManager gameManager;

    private IEnumerator Start()
    {
        // Let the scene's initial activation and Start callbacks settle before
        // starting a session, including direct Editor launches of this scene.
        yield return null;
        while (GameSceneNavigation.IsLoading) yield return null;
        if (!GameSceneNavigation.IsBattleGroundScene)
        {
            Debug.LogError("BattleGroundSceneEntry belongs in the Battle Ground scene.", this);
            yield break;
        }
        if (!GameProgressStore.IsBattleGroundUnlocked)
        {
            GameSceneNavigation.TryReturnToMainMenu();
            yield break;
        }
        if (gameManager == null)
        {
            Debug.LogError("BattleGroundSceneEntry: assign the scene's GameManager.", this);
            yield break;
        }

        var mode = new GameModeData(GameModeData.GameMode.BattleGroundMode);
        GameModeManager.SetGameModeData(mode);
        gameManager.StartGameWithMode(mode);
    }
}

using UnityEngine;
using UnityEngine.SceneManagement;

// Loads the environment scenes on top of the scene this object lives in (SpaceExploration),
// at start-up and again after every Restart.
// Scenes that already exist (e.g. open in the editor) are skipped, so you never get duplicates.
// Scenes are loaded synchronously so the ground exists before the player's first physics step.
public class AdditiveSceneLoader : MonoBehaviour
{
    [SerializeField] private string[] scenesToLoad = { "AlienForest_Environment" };

    private void Awake()
    {
        foreach (string sceneName in scenesToLoad)
        {
            if (string.IsNullOrEmpty(sceneName))
                continue;

            if (SceneAlreadyPresent(sceneName))
                continue;

            SceneManager.LoadScene(sceneName, LoadSceneMode.Additive);
        }
    }

    // True if a scene with this name is loaded OR currently loading.
    private static bool SceneAlreadyPresent(string sceneName)
    {
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            if (SceneManager.GetSceneAt(i).name == sceneName)
                return true;
        }
        return false;
    }
}

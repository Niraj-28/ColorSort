using UnityEngine;

namespace ColorSortMaster.Core
{
    public static class SceneLoader
    {
        public static void LoadSplash() => LoadScene(SceneNames.Splash);
        public static void LoadHome() => LoadScene(SceneNames.Home);
        public static void LoadLevelSelection() => LoadScene(SceneNames.LevelSelection);
        public static void LoadGameplay() => LoadScene(SceneNames.Gameplay);

        public static void LoadScene(string sceneName)
        {
            Time.timeScale = 1f;
            ScreenTransition.Load(sceneName);
        }
    }
}

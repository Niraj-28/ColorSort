namespace ColorSortMaster.Core
{
    public enum GameState
    {
        Splash,
        Home,
        LevelSelection,
        Playing,
        Paused,
        Victory
    }

    public static class SceneNames
    {
        public const string Splash = "SplashScene";
        public const string Home = "HomeScene";
        public const string LevelSelection = "LevelSelectionScene";
        public const string Gameplay = "GameplayScene";
    }
}

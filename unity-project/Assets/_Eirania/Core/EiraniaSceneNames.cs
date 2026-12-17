namespace Eirania.Core
{
    /// <summary>
    /// Canonical Unity scene names & build order for Phase 3 M2 Playable Greybox.
    /// </summary>
    public static class EiraniaSceneNames
    {
        public const string Bootstrap = "Bootstrap";
        public const string MainMenu = "MainMenu";
        public const string CharacterSelection = "CharacterSelection";
        public const string ParentGate = "ParentGate";
        public const string WorldMap = "WorldMap";
        public const string W01LetterForest = "W01_LetterForest";
        public const string Settings = "Settings";

        public static readonly string[] OrderedBuildScenes = new string[]
        {
            Bootstrap,
            MainMenu,
            CharacterSelection,
            ParentGate,
            WorldMap,
            W01LetterForest,
            Settings
        };
    }
}

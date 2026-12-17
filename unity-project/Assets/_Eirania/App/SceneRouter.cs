using Eirania.Core;
using UnityEngine.SceneManagement;

namespace Eirania.App
{
    /// <summary>
    /// Routes cleanly between the 7 canonical M2 scenes while synchronizing GameFlowStateMachine.
    /// </summary>
    public static class SceneRouter
    {
        public static void GoToMainMenu()
        {
            AppContext ctx = AppContext.EnsureInitialized();
            ctx.Flow.BackToMainMenu();
            Load(EiraniaSceneNames.MainMenu);
        }

        public static void GoToCharacterSelection()
        {
            AppContext ctx = AppContext.EnsureInitialized();
            ctx.Flow.OpenCharacterSelect();
            Load(EiraniaSceneNames.CharacterSelection);
        }

        public static void GoToWorldMap()
        {
            AppContext ctx = AppContext.EnsureInitialized();
            ctx.Flow.ConfirmCharacterToWorldSelect();
            Load(EiraniaSceneNames.WorldMap);
        }

        public static void GoToLetterForest()
        {
            AppContext ctx = AppContext.EnsureInitialized();
            ctx.Flow.EnterWorld("W01_LETTER_FOREST");
            Load(EiraniaSceneNames.W01LetterForest);
        }

        public static void OpenParentGate(string returnSceneName)
        {
            AppContext ctx = AppContext.EnsureInitialized();
            ctx.ReturnSceneName = string.IsNullOrEmpty(returnSceneName) ? EiraniaSceneNames.MainMenu : returnSceneName;
            ctx.Flow.RequestParentGate();
            Load(EiraniaSceneNames.ParentGate);
        }

        public static bool EnterSettingsIfUnlocked(bool gatePassed)
        {
            AppContext ctx = AppContext.EnsureInitialized();
            if (!ctx.Flow.UnlockParentDashboard(gatePassed)) return false;
            Load(EiraniaSceneNames.Settings);
            return true;
        }

        public static void ReturnFromParentArea()
        {
            AppContext ctx = AppContext.EnsureInitialized();
            ctx.Flow.CloseOverlays();
            string target = string.IsNullOrEmpty(ctx.ReturnSceneName) ? EiraniaSceneNames.MainMenu : ctx.ReturnSceneName;
            if (target == EiraniaSceneNames.ParentGate || target == EiraniaSceneNames.Settings || target == EiraniaSceneNames.Bootstrap)
            {
                target = EiraniaSceneNames.MainMenu;
            }
            Load(target);
        }

        private static void Load(string sceneName)
        {
            Scene current = SceneManager.GetActiveScene();
            if (current.IsValid() && current.name == sceneName) return;
            SceneManager.LoadScene(sceneName, LoadSceneMode.Single);
        }
    }
}

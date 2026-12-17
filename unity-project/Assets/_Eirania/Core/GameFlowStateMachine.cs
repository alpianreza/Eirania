using System;

namespace Eirania.Core
{
    public enum GameScreenState
    {
        MainMenu = 0,
        CharacterSelect = 1,
        WorldSelect = 2,
        LetterForest = 3,
        MiniGameAE = 4,
        Celebration = 5
    }

    /// <summary>
    /// Deterministic screen & parent overlay router for the W01_LETTER_FOREST Vertical Slice.
    /// </summary>
    public sealed class GameFlowStateMachine
    {
        public GameScreenState CurrentScreen { get; private set; }
        public bool IsParentGateOpen { get; private set; }
        public bool IsParentDashboardOpen { get; private set; }
        public string SelectedCharacterId { get; private set; }
        public string SelectedWorldId { get; private set; }

        public GameFlowStateMachine()
        {
            CurrentScreen = GameScreenState.MainMenu;
            IsParentGateOpen = false;
            IsParentDashboardOpen = false;
            SelectedCharacterId = CharacterRoster.Girl02;
            SelectedWorldId = "W01_LETTER_FOREST";
        }

        public void OpenCharacterSelect()
        {
            CloseOverlays();
            CurrentScreen = GameScreenState.CharacterSelect;
        }

        public void SelectCharacter(string characterId)
        {
            if (!CharacterRoster.IsValidCharacterId(characterId))
            {
                throw new ArgumentException("Invalid canonical characterId: " + characterId, "characterId");
            }
            SelectedCharacterId = characterId;
        }

        public void ConfirmCharacterToWorldSelect()
        {
            CloseOverlays();
            CurrentScreen = GameScreenState.WorldSelect;
        }

        public void EnterWorld(string worldId)
        {
            if (string.IsNullOrEmpty(worldId))
            {
                throw new ArgumentException("worldId required", "worldId");
            }
            SelectedWorldId = worldId;
            CloseOverlays();
            if (string.Equals(worldId, "W01_LETTER_FOREST", StringComparison.Ordinal))
            {
                CurrentScreen = GameScreenState.LetterForest;
            }
        }

        public void StartMiniGameAE()
        {
            if (CurrentScreen != GameScreenState.LetterForest && CurrentScreen != GameScreenState.Celebration)
            {
                throw new InvalidOperationException("Must be inside W01 Letter Forest before starting MiniGame A-E.");
            }
            CloseOverlays();
            CurrentScreen = GameScreenState.MiniGameAE;
        }

        public void CompleteMiniGameToCelebration()
        {
            if (CurrentScreen != GameScreenState.MiniGameAE)
            {
                throw new InvalidOperationException("Must be in MiniGameAE to reach Celebration.");
            }
            CloseOverlays();
            CurrentScreen = GameScreenState.Celebration;
        }

        public void BackToWorldSelect()
        {
            CloseOverlays();
            CurrentScreen = GameScreenState.WorldSelect;
        }

        public void BackToMainMenu()
        {
            CloseOverlays();
            CurrentScreen = GameScreenState.MainMenu;
        }

        public void RequestParentGate()
        {
            IsParentGateOpen = true;
            IsParentDashboardOpen = false;
        }

        public bool UnlockParentDashboard(bool gatePassed)
        {
            if (!IsParentGateOpen || !gatePassed) return false;
            IsParentGateOpen = false;
            IsParentDashboardOpen = true;
            return true;
        }

        public void CloseOverlays()
        {
            IsParentGateOpen = false;
            IsParentDashboardOpen = false;
        }
    }
}

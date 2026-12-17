using System.Collections.Generic;
using System.Globalization;
using Eirania.Core;
using Eirania.Storage;
using Eirania.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Eirania.App
{
    /// <summary>
    /// 6-world adventure map: W01_LETTER_FOREST unlocked, W02-W06 softly locked for later phases.
    /// </summary>
    public sealed class WorldMapController : MonoBehaviour
    {
        private static readonly string[] WorldIds = new string[]
        {
            "W01_LETTER_FOREST",
            "W02_NUMBER_ISLAND",
            "W03_COLOR_VILLAGE",
            "W04_ANIMAL_JUNGLE",
            "W05_PUZZLE_MOUNTAIN",
            "W06_STORY_CASTLE"
        };

        private AppContext _ctx;
        private Text _titleText;
        private Text _statsText;
        private Text _backBtnText;
        private Text _charBtnText;
        private Text _parentBtnText;
        private Text _w01TaglineText;
        private Text _w01EnterBtnText;
        private readonly Dictionary<string, Text> _worldNames = new Dictionary<string, Text>();
        private readonly List<Text> _lockedLabels = new List<Text>();

        private void Start()
        {
            _ctx = AppContext.EnsureInitialized();
            _ctx.OnStateChanged += RefreshView;
            BuildUi();
            RefreshView();
        }

        private void OnDestroy()
        {
            if (_ctx != null) _ctx.OnStateChanged -= RefreshView;
        }

        private void BuildUi()
        {
            RectTransform safe = UiFactory.CreateRootCanvas("WorldMapCanvas", EiraniaTheme.CreamCanvas);

            // Top bar
            Button backBtn = UiFactory.CreateButton(safe, "BackButton", string.Empty, EiraniaTheme.WarmCard, EiraniaTheme.DeepNavy,
                delegate { SceneRouter.GoToMainMenu(); }, out _backBtnText, 24);
            UiFactory.SetAnchors(backBtn.GetComponent<RectTransform>(), 0.03f, 0.87f, 0.16f, 0.96f);

            _titleText = UiFactory.CreateText(safe, "Title", string.Empty, 44, EiraniaTheme.DeepNavy, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.SetAnchors(_titleText.rectTransform, 0.18f, 0.87f, 0.64f, 0.96f);

            Button charBtn = UiFactory.CreateButton(safe, "CharButton", string.Empty, EiraniaTheme.SkyBlue, EiraniaTheme.DeepNavy,
                delegate { SceneRouter.GoToCharacterSelection(); }, out _charBtnText, 22);
            UiFactory.SetAnchors(charBtn.GetComponent<RectTransform>(), 0.65f, 0.87f, 0.81f, 0.96f);

            Button parentBtn = UiFactory.CreateButton(safe, "ParentButton", string.Empty, EiraniaTheme.WarmCard, EiraniaTheme.DeepNavy,
                delegate { SceneRouter.OpenParentGate(EiraniaSceneNames.WorldMap); }, out _parentBtnText, 22);
            UiFactory.SetAnchors(parentBtn.GetComponent<RectTransform>(), 0.82f, 0.87f, 0.97f, 0.96f);

            _statsText = UiFactory.CreateText(safe, "Stats", string.Empty, 26, EiraniaTheme.SkyBlueDark, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.SetAnchors(_statsText.rectTransform, 0.10f, 0.79f, 0.90f, 0.86f);

            // 2x3 world grid
            GameObject gridGo = new GameObject("WorldGrid");
            gridGo.transform.SetParent(safe, false);
            RectTransform gridRt = gridGo.AddComponent<RectTransform>();
            UiFactory.SetAnchors(gridRt, 0.04f, 0.07f, 0.96f, 0.77f);
            GridLayoutGroup grid = gridGo.AddComponent<GridLayoutGroup>();
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;
            grid.spacing = new Vector2(28f, 28f);
            grid.cellSize = new Vector2(560f, 340f);
            grid.childAlignment = TextAnchor.MiddleCenter;

            for (int i = 0; i < WorldIds.Length; i++)
            {
                string wid = WorldIds[i];
                bool unlocked = (wid == "W01_LETTER_FOREST");
                Image card = UiFactory.CreatePanel(gridGo.transform, "Card_" + wid, unlocked ? EiraniaTheme.MeadowGreen : EiraniaTheme.LockedCard);
                Outline o = card.gameObject.AddComponent<Outline>();
                o.effectColor = EiraniaTheme.DeepNavy;
                o.effectDistance = new Vector2(3f, -3f);

                VerticalLayoutGroup vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
                vlg.padding = new RectOffset(28, 28, 26, 26);
                vlg.spacing = 16f;
                vlg.childControlWidth = true;
                vlg.childControlHeight = true;
                vlg.childForceExpandWidth = true;
                vlg.childForceExpandHeight = false;

                Text wName = UiFactory.CreateText(card.transform, "Name", string.Empty, 38, EiraniaTheme.DeepNavy, TextAnchor.MiddleCenter, FontStyle.Bold);
                UiFactory.EnsureLayout(wName.gameObject, 66f);
                _worldNames[wid] = wName;

                if (unlocked)
                {
                    _w01TaglineText = UiFactory.CreateText(card.transform, "Tagline", string.Empty, 24, EiraniaTheme.DeepNavy, TextAnchor.MiddleCenter);
                    UiFactory.EnsureLayout(_w01TaglineText.gameObject, 92f);

                    Button enterBtn = UiFactory.CreateButton(card.transform, "EnterW01", string.Empty, EiraniaTheme.SunGold, EiraniaTheme.DeepNavy,
                        delegate { SceneRouter.GoToLetterForest(); }, out _w01EnterBtnText, 32);
                    UiFactory.EnsureLayout(enterBtn.gameObject, 94f);
                }
                else
                {
                    Text locked = UiFactory.CreateText(card.transform, "Locked", string.Empty, 28, EiraniaTheme.MutedSlate, TextAnchor.MiddleCenter, FontStyle.Italic);
                    UiFactory.EnsureLayout(locked.gameObject, 170f);
                    _lockedLabels.Add(locked);
                }
            }
        }

        private void RefreshView()
        {
            if (_ctx == null) return;
            ChildProfile p = _ctx.GetActiveProfile();
            int colCount = _ctx.Repository.GetCollectibles(p.ChildId).Count;

            _titleText.text = _ctx.L("world_select.title");
            _backBtnText.text = _ctx.L("hud.back");
            _charBtnText.text = _ctx.L("menu.change_character");
            _parentBtnText.text = _ctx.L("menu.parent_area");

            Dictionary<string, string> sTok = new Dictionary<string, string>();
            sTok["stars"] = p.EffortStars.ToString(CultureInfo.InvariantCulture);
            Dictionary<string, string> cTok = new Dictionary<string, string>();
            cTok["count"] = colCount.ToString(CultureInfo.InvariantCulture);
            _statsText.text = _ctx.LF("world_select.stars_summary", sTok) + "   |   " + _ctx.LF("world_select.collectibles_summary", cTok);

            for (int i = 0; i < WorldIds.Length; i++)
            {
                string wid = WorldIds[i];
                _worldNames[wid].text = _ctx.L("world." + wid + ".name");
            }
            if (_w01TaglineText != null) _w01TaglineText.text = _ctx.L("world.W01_LETTER_FOREST.tagline");
            if (_w01EnterBtnText != null) _w01EnterBtnText.text = _ctx.L("world_select.enter_world");

            string soon = _ctx.L("world_select.locked_soon");
            for (int i = 0; i < _lockedLabels.Count; i++) _lockedLabels[i].text = soon;
        }
    }
}

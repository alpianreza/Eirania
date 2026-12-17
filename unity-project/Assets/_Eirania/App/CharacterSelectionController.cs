using System.Collections.Generic;
using Eirania.Core;
using Eirania.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Eirania.App
{
    /// <summary>
    /// 4-character V2 Indonesian selection screen with equal capability & resolved custom names.
    /// </summary>
    public sealed class CharacterSelectionController : MonoBehaviour
    {
        private AppContext _ctx;
        private Text _titleText;
        private Text _subtitleText;
        private Text _hintText;
        private Text _startBtnText;
        private Text _backBtnText;
        private readonly Dictionary<string, Image> _cardBackgrounds = new Dictionary<string, Image>();
        private readonly Dictionary<string, Text> _cardNames = new Dictionary<string, Text>();
        private readonly Dictionary<string, Text> _cardMeta = new Dictionary<string, Text>();
        private readonly Dictionary<string, Text> _cardBadge = new Dictionary<string, Text>();
        private readonly Dictionary<string, ICharacterAvatarView> _avatarViews = new Dictionary<string, ICharacterAvatarView>();
        private string _selectedId;

        private void Start()
        {
            _ctx = AppContext.EnsureInitialized();
            _selectedId = _ctx.GetActiveProfile().ActiveAvatarKey;
            _ctx.OnStateChanged += RefreshView;

            BuildStage();
            BuildUi();
            RefreshView();
        }

        private void OnDestroy()
        {
            if (_ctx != null) _ctx.OnStateChanged -= RefreshView;
        }

        private void BuildStage()
        {
            Camera cam = Camera.main;
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = EiraniaTheme.CreamCanvas;
                cam.transform.position = new Vector3(0f, 1.35f, -4.6f);
                cam.transform.LookAt(new Vector3(0f, 0.55f, 0f));
            }
            GameObject lineup = new GameObject("CharacterLineupStage");
            IReadOnlyList<CharacterDefinition> all = CharacterRoster.All;
            float spacing = 1.45f;
            float startX = -spacing * 1.5f;
            for (int i = 0; i < all.Count; i++)
            {
                string cid = all[i].CharacterId;
                _avatarViews[cid] = GreyboxAvatarFactory.CreateView(cid, lineup.transform, new Vector3(startX + i * spacing, 0.25f, 0f));
            }
        }

        private void BuildUi()
        {
            RectTransform safe = UiFactory.CreateRootCanvas("CharacterSelectionCanvas");

            Button backBtn = UiFactory.CreateButton(
                safe,
                "BackButton",
                string.Empty,
                EiraniaTheme.WarmCard,
                EiraniaTheme.DeepNavy,
                delegate { SceneRouter.GoToMainMenu(); },
                out _backBtnText,
                26);
            UiFactory.SetAnchors(backBtn.GetComponent<RectTransform>(), 0.03f, 0.87f, 0.19f, 0.96f);

            _titleText = UiFactory.CreateText(safe, "Title", string.Empty, 48, EiraniaTheme.DeepNavy, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.SetAnchors(_titleText.rectTransform, 0.20f, 0.88f, 0.80f, 0.97f);

            _subtitleText = UiFactory.CreateText(safe, "Subtitle", string.Empty, 26, EiraniaTheme.MutedSlate, TextAnchor.MiddleCenter);
            UiFactory.SetAnchors(_subtitleText.rectTransform, 0.16f, 0.81f, 0.84f, 0.88f);

            // 4 equal cards along the lower band (leaving center clear for the 4 3D 1.00m placeholders)
            GameObject row = new GameObject("CharacterCardsRow");
            row.transform.SetParent(safe, false);
            RectTransform rowRt = row.AddComponent<RectTransform>();
            UiFactory.SetAnchors(rowRt, 0.04f, 0.24f, 0.96f, 0.56f);
            HorizontalLayoutGroup hlg = row.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 24f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            IReadOnlyList<CharacterDefinition> all = CharacterRoster.All;
            for (int i = 0; i < all.Count; i++)
            {
                CharacterDefinition def = all[i];
                string cid = def.CharacterId;
                Image card = UiFactory.CreatePanel(row.transform, "Card_" + cid, EiraniaTheme.WarmCard);
                Button btn = card.gameObject.AddComponent<Button>();
                btn.targetGraphic = card;
                DebouncedClick dc = card.gameObject.AddComponent<DebouncedClick>();
                dc.Bind(btn, delegate { SelectCharacter(cid); }, 0.15f);

                Outline outline = card.gameObject.AddComponent<Outline>();
                outline.effectColor = EiraniaTheme.DeepNavy;
                outline.effectDistance = new Vector2(3f, -3f);

                VerticalLayoutGroup vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
                vlg.padding = new RectOffset(18, 18, 16, 16);
                vlg.spacing = 10f;
                vlg.childControlWidth = true;
                vlg.childControlHeight = true;
                vlg.childForceExpandWidth = true;
                vlg.childForceExpandHeight = false;

                Image swatch = UiFactory.CreatePanel(card.transform, "Swatch", EiraniaTheme.GetCharacterPrimaryColor(cid));
                UiFactory.EnsureLayout(swatch.gameObject, 42f);
                Image accent = UiFactory.CreatePanel(swatch.transform, "Accent", EiraniaTheme.GetCharacterAccentColor(cid));
                UiFactory.SetAnchors(accent.rectTransform, 0.72f, 0f, 1f, 1f);

                Text nameTxt = UiFactory.CreateText(card.transform, "Name", string.Empty, 36, EiraniaTheme.DeepNavy, TextAnchor.MiddleCenter, FontStyle.Bold, true, 16);
                UiFactory.EnsureLayout(nameTxt.gameObject, 64f);

                Text metaTxt = UiFactory.CreateText(card.transform, "Meta", string.Empty, 20, EiraniaTheme.MutedSlate, TextAnchor.MiddleCenter, FontStyle.Normal, true, 14);
                UiFactory.EnsureLayout(metaTxt.gameObject, 52f);

                Text badgeTxt = UiFactory.CreateText(card.transform, "Badge", string.Empty, 22, EiraniaTheme.SkyBlueDark, TextAnchor.MiddleCenter, FontStyle.Bold);
                UiFactory.EnsureLayout(badgeTxt.gameObject, 36f);

                _cardBackgrounds[cid] = card;
                _cardNames[cid] = nameTxt;
                _cardMeta[cid] = metaTxt;
                _cardBadge[cid] = badgeTxt;
            }

            _hintText = UiFactory.CreateText(safe, "NamingHint", string.Empty, 22, EiraniaTheme.MutedSlate, TextAnchor.MiddleCenter);
            UiFactory.SetAnchors(_hintText.rectTransform, 0.08f, 0.16f, 0.92f, 0.22f);

            Button startBtn = UiFactory.CreateButton(
                safe,
                "StartButton",
                string.Empty,
                EiraniaTheme.SunGold,
                EiraniaTheme.DeepNavy,
                ConfirmSelection,
                out _startBtnText,
                38);
            UiFactory.SetAnchors(startBtn.GetComponent<RectTransform>(), 0.30f, 0.04f, 0.70f, 0.145f);
        }

        public void SelectCharacter(string characterId)
        {
            if (!CharacterRoster.IsValidCharacterId(characterId)) return;
            _selectedId = characterId;
            ICharacterAvatarView view;
            if (_avatarViews.TryGetValue(characterId, out view) && view != null) view.PlayJump();
            RefreshView();
        }

        public void ConfirmSelection()
        {
            _ctx.SetActiveCharacter(_selectedId);
            SceneRouter.GoToWorldMap();
        }

        private void RefreshView()
        {
            if (_ctx == null) return;
            _titleText.text = _ctx.L("char_select.title");
            _subtitleText.text = _ctx.L("char_select.subtitle");
            _hintText.text = _ctx.L("char_select.naming_hint");
            _startBtnText.text = _ctx.L("char_select.start_cta");
            _backBtnText.text = _ctx.L("hud.back");

            IReadOnlyList<CharacterDefinition> all = CharacterRoster.All;
            for (int i = 0; i < all.Count; i++)
            {
                CharacterDefinition def = all[i];
                string cid = def.CharacterId;
                bool isSel = (cid == _selectedId);
                _cardBackgrounds[cid].color = isSel ? EiraniaTheme.HintGlow : EiraniaTheme.WarmCard;
                _cardNames[cid].text = UiFactory.ApplyEllipsis(_ctx.ResolveCharacterName(cid), 16);

                Dictionary<string, string> codeTok = new Dictionary<string, string>();
                codeTok["code"] = def.ConceptCode;
                string codeLine = _ctx.LF("char_select.code_label", codeTok);
                string voLine = _ctx.L(def.VoiceProfile == VoiceProfileId.VOICE_HERO_BOY ? "char_select.voice_boy" : "char_select.voice_girl");
                _cardMeta[cid].text = codeLine + "\n" + voLine;
                _cardBadge[cid].text = isSel ? _ctx.L("char_select.selected_badge") : string.Empty;
            }
        }
    }
}

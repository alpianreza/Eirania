using System;
using System.Collections.Generic;
using System.Globalization;
using Eirania.Core;
using Eirania.Learning;
using Eirania.Storage;
using Eirania.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Eirania.App
{
    /// <summary>
    /// Parent Dashboard / Settings screen strictly gated behind ParentGate.
    /// Manages child profiles, 4 independent custom character names (10 rules),
    /// 3 language modes (without resetting progress), progress summary, and daily time limit.
    /// </summary>
    public sealed class SettingsController : MonoBehaviour
    {
        private AppContext _ctx;
        private Text _titleText;
        private Text _backBtnText;
        private Text _privacyTipText;
        private Text _statusText;
        private Text _profileSectionText;
        private Text _addProfileBtnText;
        private Text _namesSectionText;
        private Text _langSectionText;
        private Text _progressSectionText;
        private Text _progressSummaryText;
        private Text _limitLabelText;
        private Text _storageBackendText;
        private Slider _limitSlider;
        private Text _playTimeText;
        private Image _playTimeFill;
        private Slider _voSlider;
        private Slider _bgmSlider;
        private Slider _sfxSlider;

        private Transform _profileListRoot;
        private readonly Dictionary<LanguageMode, Image> _modeBtnBg = new Dictionary<LanguageMode, Image>();
        private readonly Dictionary<LanguageMode, Text> _modeBtnText = new Dictionary<LanguageMode, Text>();
        private readonly Dictionary<AgeTier, Image> _tierBtnBg = new Dictionary<AgeTier, Image>();
        private readonly Dictionary<AgeTier, Text> _tierBtnText = new Dictionary<AgeTier, Text>();

        private sealed class NameRowRefs
        {
            public string CharacterId;
            public Text CodeLabel;
            public InputField Input;
            public Text PreviewLabel;
            public Text SaveBtnText;
            public Text ResetBtnText;
        }
        private readonly List<NameRowRefs> _nameRows = new List<NameRowRefs>();

        private void Start()
        {
            _ctx = AppContext.EnsureInitialized();
            if (!_ctx.Flow.IsParentDashboardOpen)
            {
                SceneRouter.OpenParentGate(EiraniaSceneNames.MainMenu);
                return;
            }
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
            RectTransform safe = UiFactory.CreateRootCanvas("SettingsCanvas", EiraniaTheme.CreamCanvas);

            // Header
            _titleText = UiFactory.CreateText(safe, "Title", string.Empty, 42, EiraniaTheme.DeepNavy, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.SetAnchors(_titleText.rectTransform, 0.03f, 0.89f, 0.65f, 0.97f);

            Button backBtn = UiFactory.CreateButton(safe, "BackToGame", string.Empty, EiraniaTheme.SkyBlueDark, EiraniaTheme.PureWhite,
                delegate { SceneRouter.ReturnFromParentArea(); }, out _backBtnText, 24);
            UiFactory.SetAnchors(backBtn.GetComponent<RectTransform>(), 0.77f, 0.89f, 0.97f, 0.97f);

            // 2-column dashboard body
            GameObject cols = new GameObject("Columns");
            cols.transform.SetParent(safe, false);
            RectTransform colsRt = cols.AddComponent<RectTransform>();
            UiFactory.SetAnchors(colsRt, 0.03f, 0.08f, 0.97f, 0.87f);
            HorizontalLayoutGroup ch = cols.AddComponent<HorizontalLayoutGroup>();
            ch.spacing = 24f;
            ch.childControlWidth = true;
            ch.childControlHeight = true;
            ch.childForceExpandWidth = true;
            ch.childForceExpandHeight = true;

            BuildLeftColumn(cols.transform);
            BuildRightColumn(cols.transform);

            // Footer status + backend line
            _statusText = UiFactory.CreateText(safe, "StatusText", string.Empty, 24, EiraniaTheme.DeepNavy, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.SetAnchors(_statusText.rectTransform, 0.03f, 0.015f, 0.62f, 0.07f);

            _storageBackendText = UiFactory.CreateText(safe, "BackendText", string.Empty, 20, EiraniaTheme.MutedSlate, TextAnchor.MiddleRight);
            UiFactory.SetAnchors(_storageBackendText.rectTransform, 0.63f, 0.015f, 0.97f, 0.07f);
        }

        private void BuildLeftColumn(Transform parent)
        {
            Image card = UiFactory.CreatePanel(parent, "NamesCard", EiraniaTheme.WarmCard);
            VerticalLayoutGroup vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(24, 24, 20, 20);
            vlg.spacing = 12f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            _namesSectionText = UiFactory.CreateText(card.transform, "NamesTitle", string.Empty, 30, EiraniaTheme.DeepNavy, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.EnsureLayout(_namesSectionText.gameObject, 42f);

            _privacyTipText = UiFactory.CreateText(card.transform, "PrivacyTip", string.Empty, 19, EiraniaTheme.SkyBlueDark, TextAnchor.MiddleLeft, FontStyle.Italic);
            UiFactory.EnsureLayout(_privacyTipText.gameObject, 52f);

            IReadOnlyList<CharacterDefinition> all = CharacterRoster.All;
            for (int i = 0; i < all.Count; i++)
            {
                CharacterDefinition def = all[i];
                string cid = def.CharacterId;

                Image rowBg = UiFactory.CreatePanel(card.transform, "Row_" + cid, EiraniaTheme.CreamCanvas);
                UiFactory.EnsureLayout(rowBg.gameObject, 118f);
                VerticalLayoutGroup rv = rowBg.gameObject.AddComponent<VerticalLayoutGroup>();
                rv.padding = new RectOffset(14, 14, 10, 10);
                rv.spacing = 8f;
                rv.childControlWidth = true;
                rv.childControlHeight = true;
                rv.childForceExpandWidth = true;

                GameObject top = new GameObject("Top");
                top.transform.SetParent(rowBg.transform, false);
                HorizontalLayoutGroup th = top.AddComponent<HorizontalLayoutGroup>();
                th.spacing = 10f;
                th.childControlWidth = true;
                th.childControlHeight = true;
                th.childForceExpandWidth = true;
                UiFactory.EnsureLayout(top, 30f);

                Text codeLbl = UiFactory.CreateText(top.transform, "Code", string.Empty, 20, EiraniaTheme.DeepNavy, TextAnchor.MiddleLeft, FontStyle.Bold);
                Text prevLbl = UiFactory.CreateText(top.transform, "Preview", string.Empty, 20, EiraniaTheme.SkyBlueDark, TextAnchor.MiddleRight, FontStyle.Bold);

                GameObject bot = new GameObject("Controls");
                bot.transform.SetParent(rowBg.transform, false);
                HorizontalLayoutGroup bh = bot.AddComponent<HorizontalLayoutGroup>();
                bh.spacing = 10f;
                bh.childControlWidth = true;
                bh.childControlHeight = true;
                bh.childForceExpandWidth = false;
                UiFactory.EnsureLayout(bot, 56f);

                InputField input = UiFactory.CreateInputField(bot.transform, "Input", string.Empty, CharacterDisplayNameResolver.MaxLength, 24);
                UiFactory.EnsureLayout(input.gameObject, 54f, 360f, 1f);

                NameRowRefs refs = new NameRowRefs { CharacterId = cid, CodeLabel = codeLbl, Input = input, PreviewLabel = prevLbl };

                Button saveBtn = UiFactory.CreateButton(bot.transform, "Save", string.Empty, EiraniaTheme.MeadowGreen, EiraniaTheme.DeepNavy,
                    delegate { SaveCharacterName(refs); }, out refs.SaveBtnText, 20);
                UiFactory.EnsureLayout(saveBtn.gameObject, 54f, 140f);

                Button resetBtn = UiFactory.CreateButton(bot.transform, "Reset", string.Empty, EiraniaTheme.SunGold, EiraniaTheme.DeepNavy,
                    delegate { ResetCharacterNameToSuggestion(refs); }, out refs.ResetBtnText, 18);
                UiFactory.EnsureLayout(resetBtn.gameObject, 54f, 185f);

                _nameRows.Add(refs);
            }
        }

        private void BuildRightColumn(Transform parent)
        {
            GameObject col = new GameObject("RightCol");
            col.transform.SetParent(parent, false);
            VerticalLayoutGroup cv = col.AddComponent<VerticalLayoutGroup>();
            cv.spacing = 18f;
            cv.childControlWidth = true;
            cv.childControlHeight = true;
            cv.childForceExpandWidth = true;
            cv.childForceExpandHeight = false;

            // Profiles & Tier
            Image profCard = UiFactory.CreatePanel(col.transform, "ProfileCard", EiraniaTheme.WarmCard);
            UiFactory.EnsureLayout(profCard.gameObject, 220f);
            VerticalLayoutGroup pv = profCard.gameObject.AddComponent<VerticalLayoutGroup>();
            pv.padding = new RectOffset(22, 22, 16, 16);
            pv.spacing = 10f;
            pv.childControlWidth = true;
            pv.childControlHeight = true;
            pv.childForceExpandWidth = true;

            GameObject pHead = new GameObject("Head");
            pHead.transform.SetParent(profCard.transform, false);
            HorizontalLayoutGroup ph = pHead.AddComponent<HorizontalLayoutGroup>();
            ph.childControlWidth = true;
            ph.childControlHeight = true;
            ph.childForceExpandWidth = false;
            UiFactory.EnsureLayout(pHead, 46f);

            _profileSectionText = UiFactory.CreateText(pHead.transform, "Title", string.Empty, 28, EiraniaTheme.DeepNavy, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.EnsureLayout(_profileSectionText.gameObject, 44f, 200f, 1f);

            Button addBtn = UiFactory.CreateButton(pHead.transform, "AddProfile", string.Empty, EiraniaTheme.SkyBlue, EiraniaTheme.DeepNavy,
                delegate { _ctx.CreateAdditionalProfile(); RebuildProfileButtons(); }, out _addProfileBtnText, 20);
            UiFactory.EnsureLayout(addBtn.gameObject, 44f, 220f);

            GameObject pList = new GameObject("ProfileList");
            pList.transform.SetParent(profCard.transform, false);
            HorizontalLayoutGroup plh = pList.AddComponent<HorizontalLayoutGroup>();
            plh.spacing = 10f;
            plh.childControlWidth = true;
            plh.childControlHeight = true;
            plh.childForceExpandWidth = true;
            UiFactory.EnsureLayout(pList, 52f);
            _profileListRoot = pList.transform;

            GameObject tierRow = new GameObject("TierRow");
            tierRow.transform.SetParent(profCard.transform, false);
            HorizontalLayoutGroup trh = tierRow.AddComponent<HorizontalLayoutGroup>();
            trh.spacing = 10f;
            trh.childControlWidth = true;
            trh.childControlHeight = true;
            trh.childForceExpandWidth = true;
            UiFactory.EnsureLayout(tierRow, 52f);

            AgeTier[] tiers = new AgeTier[] { AgeTier.TIER_A, AgeTier.TIER_B, AgeTier.TIER_C };
            for (int i = 0; i < tiers.Length; i++)
            {
                AgeTier t = tiers[i];
                Text lbl;
                Button b = UiFactory.CreateButton(tierRow.transform, "Tier_" + t, string.Empty, EiraniaTheme.CreamCanvas, EiraniaTheme.DeepNavy,
                    delegate { SetTier(t); }, out lbl, 20);
                _tierBtnBg[t] = b.GetComponent<Image>();
                _tierBtnText[t] = lbl;
            }

            // Language Modes
            Image langCard = UiFactory.CreatePanel(col.transform, "LanguageCard", EiraniaTheme.WarmCard);
            UiFactory.EnsureLayout(langCard.gameObject, 155f);
            VerticalLayoutGroup lv = langCard.gameObject.AddComponent<VerticalLayoutGroup>();
            lv.padding = new RectOffset(22, 22, 16, 16);
            lv.spacing = 12f;
            lv.childControlWidth = true;
            lv.childControlHeight = true;
            lv.childForceExpandWidth = true;

            _langSectionText = UiFactory.CreateText(langCard.transform, "Title", string.Empty, 28, EiraniaTheme.DeepNavy, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.EnsureLayout(_langSectionText.gameObject, 40f);

            GameObject modeRow = new GameObject("ModeRow");
            modeRow.transform.SetParent(langCard.transform, false);
            HorizontalLayoutGroup mh = modeRow.AddComponent<HorizontalLayoutGroup>();
            mh.spacing = 12f;
            mh.childControlWidth = true;
            mh.childControlHeight = true;
            mh.childForceExpandWidth = true;
            UiFactory.EnsureLayout(modeRow, 66f);

            LanguageMode[] modes = new LanguageMode[] { LanguageMode.BILINGUAL, LanguageMode.ID_ONLY, LanguageMode.EN_ONLY };
            for (int i = 0; i < modes.Length; i++)
            {
                LanguageMode m = modes[i];
                Text lbl;
                Button b = UiFactory.CreateButton(modeRow.transform, "Mode_" + m, string.Empty, EiraniaTheme.CreamCanvas, EiraniaTheme.DeepNavy,
                    delegate { _ctx.SetLanguageMode(m); ShowSavedStatus(); }, out lbl, 22);
                _modeBtnBg[m] = b.GetComponent<Image>();
                _modeBtnText[m] = lbl;
            }

            // Progress & Daily Time Limit
            Image progCard = UiFactory.CreateStoryCard(col.transform, "ProgressCard", EiraniaTheme.CardCream, EiraniaTheme.SunGold, 8f);
            UiFactory.EnsureLayout(progCard.gameObject, 285f);
            VerticalLayoutGroup gv = progCard.gameObject.AddComponent<VerticalLayoutGroup>();
            gv.padding = new RectOffset(22, 22, 14, 14);
            gv.spacing = 8f;
            gv.childControlWidth = true;
            gv.childControlHeight = true;
            gv.childForceExpandWidth = true;
            gv.childForceExpandHeight = false;

            _progressSectionText = UiFactory.CreateText(progCard.transform, "Title", string.Empty, 26, EiraniaTheme.DeepNavy, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.EnsureLayout(_progressSectionText.gameObject, 34f);

            _progressSummaryText = UiFactory.CreateText(progCard.transform, "Summary", string.Empty, 22, EiraniaTheme.DeepNavy, TextAnchor.MiddleLeft);
            UiFactory.EnsureLayout(_progressSummaryText.gameObject, 64f);

            // Today's play-duration visual bar (MM:SS / limit:00)
            GameObject ptRow = new GameObject("PlayTimeRow");
            ptRow.transform.SetParent(progCard.transform, false);
            HorizontalLayoutGroup pth = ptRow.AddComponent<HorizontalLayoutGroup>();
            pth.spacing = 12f;
            pth.childAlignment = TextAnchor.MiddleCenter;
            pth.childControlWidth = true;
            pth.childControlHeight = true;
            pth.childForceExpandWidth = false;
            UiFactory.EnsureLayout(ptRow, 28f);

            Image ptBg = UiFactory.CreatePillBadge(ptRow.transform, "PlayTimeBg", EiraniaTheme.LockedCard);
            UiFactory.EnsureLayout(ptBg.gameObject, 22f, 200f, 1f);
            _playTimeFill = UiFactory.CreatePillBadge(ptBg.transform, "Fill", EiraniaTheme.MeadowGreen);
            _playTimeFill.rectTransform.anchorMin = Vector2.zero;
            _playTimeFill.rectTransform.anchorMax = new Vector2(0.05f, 1f);
            _playTimeFill.rectTransform.offsetMin = Vector2.zero;
            _playTimeFill.rectTransform.offsetMax = Vector2.zero;

            _playTimeText = UiFactory.CreateText(ptRow.transform, "PlayTimeValue", "00:00 / 30:00", 20, EiraniaTheme.DeepNavy, TextAnchor.MiddleRight, FontStyle.Bold);
            UiFactory.EnsureLayout(_playTimeText.gameObject, 26f, 155f);

            _limitLabelText = UiFactory.CreateText(progCard.transform, "LimitLabel", string.Empty, 22, EiraniaTheme.SkyBlueDark, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.EnsureLayout(_limitLabelText.gameObject, 28f);

            _limitSlider = UiFactory.CreateSlider(progCard.transform, "LimitSlider", 5f, 180f, 30f, true);
            UiFactory.EnsureLayout(_limitSlider.gameObject, 40f);
            _limitSlider.onValueChanged.AddListener(HandleDailyLimitChanged);

            // Compact inline audio mixer row (VO / BGM / SFX)
            GameObject mixRow = new GameObject("AudioMixRow");
            mixRow.transform.SetParent(progCard.transform, false);
            HorizontalLayoutGroup mxh = mixRow.AddComponent<HorizontalLayoutGroup>();
            mxh.spacing = 12f;
            mxh.childAlignment = TextAnchor.MiddleCenter;
            mxh.childControlWidth = true;
            mxh.childControlHeight = true;
            mxh.childForceExpandWidth = true;
            UiFactory.EnsureLayout(mixRow, 42f);

            _voSlider = BuildMiniVolumeSlider(mixRow.transform, "VO");
            _bgmSlider = BuildMiniVolumeSlider(mixRow.transform, "BGM");
            _sfxSlider = BuildMiniVolumeSlider(mixRow.transform, "SFX");
        }

        private Slider BuildMiniVolumeSlider(Transform parent, string tag)
        {
            GameObject cell = new GameObject("Mix_" + tag);
            cell.transform.SetParent(parent, false);
            HorizontalLayoutGroup ch = cell.AddComponent<HorizontalLayoutGroup>();
            ch.spacing = 6f;
            ch.childAlignment = TextAnchor.MiddleCenter;
            ch.childControlWidth = true;
            ch.childControlHeight = true;
            ch.childForceExpandWidth = false;

            Text lbl = UiFactory.CreateText(cell.transform, "Label", tag, 18, EiraniaTheme.DeepNavy, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.EnsureLayout(lbl.gameObject, 34f, 52f);
            Slider sl = UiFactory.CreateSlider(cell.transform, "Slider", 0f, 1f, 0.8f, false);
            UiFactory.EnsureLayout(sl.gameObject, 38f, 120f, 1f);
            sl.onValueChanged.AddListener(delegate { HandleVolumeChanged(); });
            return sl;
        }

        private void HandleVolumeChanged()
        {
            if (_ctx == null || _ctx.Audio == null || _voSlider == null || _bgmSlider == null || _sfxSlider == null) return;
            _ctx.Audio.SetVolumes(1.0f, _voSlider.value, _bgmSlider.value, _sfxSlider.value, true);
        }

        private void RebuildProfileButtons()
        {
            if (_profileListRoot == null) return;
            for (int i = _profileListRoot.childCount - 1; i >= 0; i--)
            {
                Destroy(_profileListRoot.GetChild(i).gameObject);
            }
            IList<ChildProfile> all = _ctx.Repository.GetAllProfiles();
            for (int i = 0; i < all.Count && i < 4; i++)
            {
                ChildProfile p = all[i];
                string cid = p.ChildId;
                bool active = (cid == _ctx.ActiveChildId);
                Text lbl;
                UiFactory.CreateButton(_profileListRoot, "Prof_" + cid, p.Nickname,
                    active ? EiraniaTheme.SunGold : EiraniaTheme.CreamCanvas, EiraniaTheme.DeepNavy,
                    delegate { _ctx.SwitchActiveProfile(cid); RebuildProfileButtons(); }, out lbl, 20);
            }
        }

        private void SetTier(AgeTier tier)
        {
            ChildProfile p = _ctx.GetActiveProfile();
            p.Tier = tier;
            _ctx.Repository.SaveProfile(p);
            _ctx.NotifyStateChanged();
            ShowSavedStatus();
        }

        private void HandleDailyLimitChanged(float raw)
        {
            int stepped = Mathf.Clamp(Mathf.RoundToInt(raw / 5f) * 5, 5, 180);
            ChildProfile p = _ctx.GetActiveProfile();
            if (p.DailyLimitMinutes != stepped)
            {
                p.DailyLimitMinutes = stepped;
                _ctx.Repository.SaveProfile(p);
            }
            Dictionary<string, string> tok = new Dictionary<string, string>();
            tok["minutes"] = stepped.ToString(CultureInfo.InvariantCulture);
            _limitLabelText.text = _ctx.LF("parent_dash.daily_limit_label", tok);
        }

        private void SaveCharacterName(NameRowRefs row)
        {
            string raw = row.Input.text;
            string now = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);
            NameValidationResult res = _ctx.Repository.SetCustomCharacterName(_ctx.ActiveChildId, row.CharacterId, raw, false, now);
            if (!res.IsValid)
            {
                _statusText.color = EiraniaTheme.ParentAlertRed;
                _statusText.text = _ctx.L("parent_dash.name_validation_error");
                return;
            }
            _ctx.NotifyStateChanged();
            ShowSavedStatus();
        }

        private void ResetCharacterNameToSuggestion(NameRowRefs row)
        {
            string now = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);
            _ctx.Repository.SetCustomCharacterName(_ctx.ActiveChildId, row.CharacterId, string.Empty, true, now);
            _ctx.NotifyStateChanged();
            ShowSavedStatus();
        }

        private void ShowSavedStatus()
        {
            _statusText.color = EiraniaTheme.DeepNavy;
            _statusText.text = _ctx.L("parent_dash.saved_ok");
        }

        private void RefreshView()
        {
            if (_ctx == null || _titleText == null) return;
            ChildProfile p = _ctx.GetActiveProfile();

            _titleText.text = _ctx.L("parent_dash.title");
            _backBtnText.text = _ctx.L("parent_dash.back_to_game");
            _namesSectionText.text = _ctx.L("parent_dash.char_names_title");
            _privacyTipText.text = _ctx.L("parent_dash.privacy_tip");
            _profileSectionText.text = _ctx.L("parent_dash.profile_title");
            _addProfileBtnText.text = _ctx.L("parent_dash.add_profile");
            _langSectionText.text = _ctx.L("parent_dash.language_title");
            _progressSectionText.text = _ctx.L("parent_dash.progress_title");

            RebuildProfileButtons();

            _tierBtnText[AgeTier.TIER_A].text = _ctx.L("parent_dash.tier_a");
            _tierBtnText[AgeTier.TIER_B].text = _ctx.L("parent_dash.tier_b");
            _tierBtnText[AgeTier.TIER_C].text = _ctx.L("parent_dash.tier_c");
            foreach (KeyValuePair<AgeTier, Image> kv in _tierBtnBg)
            {
                kv.Value.color = (kv.Key == p.Tier) ? EiraniaTheme.SunGold : EiraniaTheme.CreamCanvas;
            }

            _modeBtnText[LanguageMode.BILINGUAL].text = _ctx.L("parent_dash.mode_bilingual");
            _modeBtnText[LanguageMode.ID_ONLY].text = _ctx.L("parent_dash.mode_id_only");
            _modeBtnText[LanguageMode.EN_ONLY].text = _ctx.L("parent_dash.mode_en_only");
            foreach (KeyValuePair<LanguageMode, Image> kv in _modeBtnBg)
            {
                kv.Value.color = (kv.Key == p.LanguageMode) ? EiraniaTheme.SunGold : EiraniaTheme.CreamCanvas;
            }

            IDictionary<string, CustomCharacterNameEntry> names = _ctx.Repository.GetCustomCharacterNames(p.ChildId);
            string phText = _ctx.L("parent_dash.name_placeholder");
            string saveLbl = _ctx.L("parent_dash.save_button");
            string resetLbl = _ctx.L("parent_dash.reset_suggestion");
            for (int i = 0; i < _nameRows.Count; i++)
            {
                NameRowRefs r = _nameRows[i];
                CharacterDefinition def = CharacterRoster.Find(r.CharacterId);
                r.CodeLabel.text = def.CharacterId + " (" + def.ConceptCode + " - " + def.OptionalSuggestedName + ")";
                CustomCharacterNameEntry entry;
                names.TryGetValue(r.CharacterId, out entry);
                if (!r.Input.isFocused) r.Input.text = (entry != null) ? entry.DisplayName : string.Empty;
                Text ph = r.Input.placeholder as Text;
                if (ph != null) ph.text = phText;
                Dictionary<string, string> pvTok = new Dictionary<string, string>();
                pvTok["name"] = _ctx.ResolveCharacterName(r.CharacterId);
                r.PreviewLabel.text = _ctx.LF("parent_dash.resolved_preview", pvTok);
                r.SaveBtnText.text = saveLbl;
                r.ResetBtnText.text = resetLbl;
            }

            IList<SkillMasteryRecord> allM = _ctx.Repository.GetAllMastery(p.ChildId);
            HashSet<string> masteredSkills = new HashSet<string>();
            for (int i = 0; i < allM.Count; i++)
            {
                if (allM[i].Status == MasteryStatus.MASTERED) masteredSkills.Add(allM[i].SkillId);
            }
            int cols = _ctx.Repository.GetCollectibles(p.ChildId).Count;

            Dictionary<string, string> st = new Dictionary<string, string>();
            st["stars"] = p.EffortStars.ToString(CultureInfo.InvariantCulture);
            Dictionary<string, string> mt = new Dictionary<string, string>();
            mt["count"] = masteredSkills.Count.ToString(CultureInfo.InvariantCulture);
            Dictionary<string, string> ct = new Dictionary<string, string>();
            ct["count"] = cols.ToString(CultureInfo.InvariantCulture);
            _progressSummaryText.text =
                _ctx.LF("parent_dash.stars_count", st) + "\n" +
                _ctx.LF("parent_dash.mastered_count", mt) + "   |   " +
                _ctx.LF("parent_dash.collectibles_count", ct);

            _limitSlider.SetValueWithoutNotify(p.DailyLimitMinutes);
            Dictionary<string, string> lt = new Dictionary<string, string>();
            lt["minutes"] = p.DailyLimitMinutes.ToString(CultureInfo.InvariantCulture);
            _limitLabelText.text = _ctx.LF("parent_dash.daily_limit_label", lt);

            if (_playTimeText != null && _playTimeFill != null)
            {
                float played = _ctx.TodayPlaySeconds;
                float limitSec = Mathf.Max(60f, p.DailyLimitMinutes * 60f);
                float ratio = Mathf.Clamp01(played / limitSec);
                _playTimeFill.rectTransform.anchorMax = new Vector2(Mathf.Max(0.03f, ratio), 1f);
                _playTimeFill.color = ratio >= 0.90f ? EiraniaTheme.SunGold : EiraniaTheme.MeadowGreen;
                _playTimeText.text = AppContext.FormatPlayDuration(played) + " / " + AppContext.FormatPlayDuration(limitSec);
            }

            if (_ctx.Audio != null && _voSlider != null && _bgmSlider != null && _sfxSlider != null)
            {
                float m, vo, bgm, sfx;
                _ctx.Audio.GetVolumes(out m, out vo, out bgm, out sfx);
                _voSlider.SetValueWithoutNotify(vo);
                _bgmSlider.SetValueWithoutNotify(bgm);
                _sfxSlider.SetValueWithoutNotify(sfx);
            }

            Dictionary<string, string> bt = new Dictionary<string, string>();
            bt["backend"] = _ctx.StorageBackendName;
            _storageBackendText.text = _ctx.LF("parent_dash.storage_backend", bt);
        }
    }
}

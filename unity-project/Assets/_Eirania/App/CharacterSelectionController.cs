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
        private readonly Dictionary<string, Outline> _cardOutlines = new Dictionary<string, Outline>();
        private readonly Dictionary<string, Color> _cardBaseColors = new Dictionary<string, Color>();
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
                cam.backgroundColor = EiraniaTheme.SkyMid;
                cam.transform.position = new Vector3(0f, 1.38f, -4.9f);
                cam.transform.LookAt(new Vector3(0f, 0.18f, 0f));
            }
            GameObject lineup = new GameObject("CharacterLineupStage");

            // Sunny meadow floor + soft distant hill so the 4 avatars stand in a cheerful world
            GameObject meadow = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            meadow.name = "SelectionMeadow";
            meadow.transform.SetParent(lineup.transform, false);
            meadow.transform.localPosition = new Vector3(0f, 0.08f, 1.5f);
            meadow.transform.localScale = new Vector3(26f, 0.10f, 18f);
            Collider mc = meadow.GetComponent<Collider>(); if (mc != null) Destroy(mc);
            GreyboxAvatarFactory.ApplyColor(meadow, EiraniaTheme.HillNear);

            GameObject hill = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            hill.name = "SelectionHill";
            hill.transform.SetParent(lineup.transform, false);
            hill.transform.localPosition = new Vector3(0f, -0.3f, 9.0f);
            hill.transform.localScale = new Vector3(16f, 4.2f, 5f);
            Collider hc = hill.GetComponent<Collider>(); if (hc != null) Destroy(hc);
            GreyboxAvatarFactory.ApplyColor(hill, EiraniaTheme.HillFar);

            IReadOnlyList<CharacterDefinition> all = CharacterRoster.All;
            float spacing = 1.32f;
            float startX = -spacing * 1.5f;
            for (int i = 0; i < all.Count; i++)
            {
                string cid = all[i].CharacterId;
                Vector3 pos = new Vector3(startX + i * spacing, 0.25f, 0f);

                GameObject rim = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                rim.name = "Pedestal_" + i;
                rim.transform.SetParent(lineup.transform, false);
                rim.transform.localPosition = new Vector3(pos.x, 0.20f, pos.z);
                rim.transform.localScale = new Vector3(0.95f, 0.045f, 0.95f);
                Collider rc = rim.GetComponent<Collider>(); if (rc != null) Destroy(rc);
                GreyboxAvatarFactory.ApplyColor(rim, EiraniaTheme.SunGold);

                GameObject pad = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pad.name = "PedestalTop_" + i;
                pad.transform.SetParent(lineup.transform, false);
                pad.transform.localPosition = new Vector3(pos.x, 0.225f, pos.z);
                pad.transform.localScale = new Vector3(0.84f, 0.03f, 0.84f);
                Collider pc = pad.GetComponent<Collider>(); if (pc != null) Destroy(pc);
                GreyboxAvatarFactory.ApplyColor(pad, EiraniaTheme.CardCream);

                ICharacterAvatarView view = GreyboxAvatarFactory.CreateView(cid, lineup.transform, pos);
                _avatarViews[cid] = view;
                Component vc = view as Component;
                if (vc != null)
                {
                    // Face camera cleanly (+Z forward -> rotated 180 deg toward camera at -Z)
                    vc.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                    AmbientPropMotion bob = vc.gameObject.AddComponent<AmbientPropMotion>();
                    bob.SwayDegrees = 1.8f;
                    bob.BobMeters = 0f;
                    bob.SwaySpeed = 1.3f + i * 0.15f;
                }
            }
        }

        private void BuildUi()
        {
            RectTransform safe = UiFactory.CreateRootCanvas("CharacterSelectionCanvas");
            UiFactory.AddSkyDecor(safe);

            Button backBtn = UiFactory.CreateButton(
                safe,
                "BackButton",
                string.Empty,
                EiraniaTheme.CardCream,
                EiraniaTheme.DeepNavy,
                delegate { SceneRouter.GoToMainMenu(); },
                out _backBtnText,
                26);
            UiFactory.SetAnchors(backBtn.GetComponent<RectTransform>(), 0.03f, 0.87f, 0.19f, 0.96f);

            _titleText = UiFactory.CreateText(safe, "Title", string.Empty, 50, EiraniaTheme.DeepNavy, TextAnchor.MiddleCenter, FontStyle.Bold);
            Shadow tsh = _titleText.gameObject.AddComponent<Shadow>();
            tsh.effectColor = new Color(1f, 1f, 1f, 0.90f);
            tsh.effectDistance = new Vector2(0f, -4f);
            UiFactory.SetAnchors(_titleText.rectTransform, 0.20f, 0.88f, 0.80f, 0.97f);

            Image subPill = UiFactory.CreatePillBadge(safe, "SubtitlePill", EiraniaTheme.CandyLemon);
            UiFactory.SetAnchors(subPill.rectTransform, 0.24f, 0.805f, 0.76f, 0.865f);
            _subtitleText = UiFactory.CreateText(subPill.transform, "Subtitle", string.Empty, 24, EiraniaTheme.DeepNavy, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.StretchFull(_subtitleText.rectTransform, 14f, 4f);

            // 4 equal pastel cards along the lower band (leaving upper-middle 100% clear for the 4 3D avatars)
            GameObject row = new GameObject("CharacterCardsRow");
            row.transform.SetParent(safe, false);
            RectTransform rowRt = row.AddComponent<RectTransform>();
            UiFactory.SetAnchors(rowRt, 0.04f, 0.22f, 0.96f, 0.46f);
            HorizontalLayoutGroup hlg = row.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 22f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            Color[] cardTints = new Color[] { EiraniaTheme.CandySky, EiraniaTheme.CandyMint, EiraniaTheme.CandyPink, EiraniaTheme.CandyLavender };
            IReadOnlyList<CharacterDefinition> all = CharacterRoster.All;
            for (int i = 0; i < all.Count; i++)
            {
                CharacterDefinition def = all[i];
                string cid = def.CharacterId;
                Color baseTint = Color.Lerp(EiraniaTheme.CardCream, cardTints[i % cardTints.Length], 0.45f);
                Image card = UiFactory.CreateStoryCard(row.transform, "Card_" + cid, baseTint, EiraniaTheme.Darken(cardTints[i % cardTints.Length], 0.28f), 10f);
                Button btn = card.gameObject.AddComponent<Button>();
                btn.targetGraphic = card;
                card.gameObject.AddComponent<UiSpringBounce>();
                DebouncedClick dc = card.gameObject.AddComponent<DebouncedClick>();
                dc.Bind(btn, delegate { SelectCharacter(cid); }, 0.15f);

                Outline outline = card.GetComponent<Outline>();

                VerticalLayoutGroup vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
                vlg.padding = new RectOffset(18, 18, 14, 14);
                vlg.spacing = 6f;
                vlg.childAlignment = TextAnchor.MiddleCenter;
                vlg.childControlWidth = true;
                vlg.childControlHeight = true;
                vlg.childForceExpandWidth = true;
                vlg.childForceExpandHeight = false;

                Image swatch = UiFactory.CreatePillBadge(card.transform, "Swatch", EiraniaTheme.GetCharacterPrimaryColor(cid));
                UiFactory.EnsureLayout(swatch.gameObject, 28f);
                Image accent = UiFactory.CreatePillBadge(swatch.transform, "Accent", EiraniaTheme.GetCharacterAccentColor(cid));
                UiFactory.SetAnchors(accent.rectTransform, 0.72f, 0f, 1f, 1f);

                Text nameTxt = UiFactory.CreateText(card.transform, "Name", string.Empty, 36, EiraniaTheme.DeepNavy, TextAnchor.MiddleCenter, FontStyle.Bold, true, 16);
                UiFactory.EnsureLayout(nameTxt.gameObject, 54f);

                Text metaTxt = UiFactory.CreateText(card.transform, "Meta", string.Empty, 19, EiraniaTheme.DeepNavy, TextAnchor.MiddleCenter, FontStyle.Normal, true, 13);
                UiFactory.EnsureLayout(metaTxt.gameObject, 46f);

                Text badgeTxt = UiFactory.CreateText(card.transform, "Badge", string.Empty, 22, EiraniaTheme.SkyBlueDark, TextAnchor.MiddleCenter, FontStyle.Bold);
                UiFactory.EnsureLayout(badgeTxt.gameObject, 32f);

                _cardBackgrounds[cid] = card;
                _cardOutlines[cid] = outline;
                _cardBaseColors[cid] = baseTint;
                _cardNames[cid] = nameTxt;
                _cardMeta[cid] = metaTxt;
                _cardBadge[cid] = badgeTxt;
            }

            _hintText = UiFactory.CreateText(safe, "NamingHint", string.Empty, 21, EiraniaTheme.PureWhite, TextAnchor.MiddleCenter, FontStyle.Bold);
            Shadow hsh = _hintText.gameObject.AddComponent<Shadow>();
            hsh.effectColor = new Color(0.08f, 0.20f, 0.14f, 0.75f);
            hsh.effectDistance = new Vector2(0f, -2f);
            UiFactory.SetAnchors(_hintText.rectTransform, 0.08f, 0.155f, 0.92f, 0.21f);

            Button startBtn = UiFactory.CreateButton(
                safe,
                "StartButton",
                string.Empty,
                EiraniaTheme.SunGold,
                EiraniaTheme.DeepNavy,
                ConfirmSelection,
                out _startBtnText,
                38);
            UiFactory.SetAnchors(startBtn.GetComponent<RectTransform>(), 0.30f, 0.035f, 0.70f, 0.145f);
            UiPulse sp = startBtn.gameObject.AddComponent<UiPulse>();
            sp.Amplitude = 0.025f;
            sp.Speed = 2.6f;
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
                Color baseCol;
                if (!_cardBaseColors.TryGetValue(cid, out baseCol)) baseCol = EiraniaTheme.CardCream;
                _cardBackgrounds[cid].color = isSel ? EiraniaTheme.CandyLemon : baseCol;
                Outline ol;
                if (_cardOutlines.TryGetValue(cid, out ol) && ol != null)
                {
                    ol.effectColor = isSel ? EiraniaTheme.SunGold : EiraniaTheme.Darken(baseCol, 0.22f);
                    ol.effectDistance = isSel ? new Vector2(4f, -4f) : new Vector2(2f, -2f);
                }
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

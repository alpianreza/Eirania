using Eirania.Core;
using Eirania.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Eirania.App
{
    /// <summary>
    /// Child-safe Main Menu (zero ads, zero purchases, zero external links).
    /// </summary>
    public sealed class MainMenuController : MonoBehaviour
    {
        private AppContext _ctx;
        private Text _titleText;
        private Text _taglineText;
        private Text _offlineBadge;
        private Text _friendLabel;
        private Text _playBtnText;
        private Text _charBtnText;
        private Text _parentBtnText;
        private GameObject _avatarPreview;

        private void Start()
        {
            _ctx = AppContext.EnsureInitialized();
            _ctx.OnStateChanged += RefreshTexts;
            BuildBackdrop();
            BuildUi();
            RefreshTexts();
        }

        private void OnDestroy()
        {
            if (_ctx != null) _ctx.OnStateChanged -= RefreshTexts;
        }

        private void BuildBackdrop()
        {
            Camera cam = Camera.main;
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = EiraniaTheme.SkyMid;
                cam.transform.position = new Vector3(0f, 1.15f, -3.5f);
                cam.transform.LookAt(new Vector3(0f, 0.56f, 0f));
            }

            // Cheerful 3D sunlit meadow floor + distant rolling hills + fluffy sky clouds (URP Lit via GreyboxAvatarFactory)
            GameObject deco = new GameObject("MenuStorybookWorld");
            CreateDecoPrimitive(PrimitiveType.Cylinder, "Meadow", deco.transform, new Vector3(0f, -0.22f, 2f), new Vector3(24f, 0.12f, 20f), EiraniaTheme.HillNear);
            CreateDecoPrimitive(PrimitiveType.Sphere, "HillLeft", deco.transform, new Vector3(-4.2f, -0.6f, 7.5f), new Vector3(8.5f, 3.6f, 4.5f), EiraniaTheme.HillFar);
            CreateDecoPrimitive(PrimitiveType.Sphere, "HillRight", deco.transform, new Vector3(3.8f, -0.7f, 8.2f), new Vector3(9.5f, 4.0f, 4.5f), EiraniaTheme.HillFar);
            CreateDecoPrimitive(PrimitiveType.Sphere, "SunGlow", deco.transform, new Vector3(-4.2f, 3.1f, 9.5f), new Vector3(2.2f, 2.2f, 0.6f), new Color(1f, 0.94f, 0.60f, 1f));
            CreateCloudCluster(deco.transform, new Vector3(-2.6f, 2.4f, 7.2f), 0.72f);
            CreateCloudCluster(deco.transform, new Vector3(0.6f, 2.75f, 8.0f), 0.62f);
            CreateCloudCluster(deco.transform, new Vector3(-0.9f, 1.85f, 8.6f), 0.48f);

            RebuildAvatar();
        }

        private static GameObject CreateDecoPrimitive(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Color color)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            Collider c = go.GetComponent<Collider>();
            if (c != null) Destroy(c);
            GreyboxAvatarFactory.ApplyColor(go, color);
            return go;
        }

        private static void CreateCloudCluster(Transform parent, Vector3 pos, float s)
        {
            GameObject c = new GameObject("Cloud3D");
            c.transform.SetParent(parent, false);
            c.transform.localPosition = pos;
            Color w = new Color(0.99f, 0.99f, 1f, 1f);
            CreateDecoPrimitive(PrimitiveType.Sphere, "P0", c.transform, Vector3.zero, new Vector3(1.6f, 0.95f, 0.7f) * s, w);
            CreateDecoPrimitive(PrimitiveType.Sphere, "P1", c.transform, new Vector3(-0.7f, -0.1f, 0f) * s, new Vector3(1.1f, 0.75f, 0.6f) * s, w);
            CreateDecoPrimitive(PrimitiveType.Sphere, "P2", c.transform, new Vector3(0.75f, -0.12f, 0f) * s, new Vector3(1.15f, 0.72f, 0.6f) * s, w);
            AmbientPropMotion m = c.AddComponent<AmbientPropMotion>();
            m.SwayDegrees = 0f;
            m.BobMeters = 0.06f;
            m.SwaySpeed = 0.55f + pos.x * 0.1f;
        }

        private void RebuildAvatar()
        {
            if (_avatarPreview != null) Destroy(_avatarPreview);
            GameObject stage = GameObject.Find("MenuAvatarStage");
            if (stage == null)
            {
                stage = new GameObject("MenuAvatarStage");
                stage.transform.position = new Vector3(-1.20f, 0f, 0f);
                GameObject rim = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                rim.name = "PedestalRim";
                rim.transform.SetParent(stage.transform, false);
                rim.transform.localPosition = new Vector3(0f, -0.08f, 0f);
                rim.transform.localScale = new Vector3(1.26f, 0.045f, 1.26f);
                Collider rc = rim.GetComponent<Collider>();
                if (rc != null) Destroy(rc);
                GreyboxAvatarFactory.ApplyColor(rim, EiraniaTheme.SunGold);

                GameObject pad = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pad.name = "Pedestal";
                pad.transform.SetParent(stage.transform, false);
                pad.transform.localPosition = new Vector3(0f, -0.03f, 0f);
                pad.transform.localScale = new Vector3(1.10f, 0.045f, 1.10f);
                Collider c = pad.GetComponent<Collider>();
                if (c != null) Destroy(c);
                GreyboxAvatarFactory.ApplyColor(pad, EiraniaTheme.CardCream);
            }
            string cid = _ctx.GetActiveProfile().ActiveAvatarKey;
            ICharacterAvatarView view = GreyboxAvatarFactory.CreateView(cid, stage.transform, Vector3.zero);
            Component viewComp = view as Component;
            _avatarPreview = viewComp != null ? viewComp.gameObject : null;
            if (_avatarPreview != null)
            {
                // Face camera (+Z forward rotated toward camera at -Z with charming 3/4 greeting angle)
                _avatarPreview.transform.localRotation = Quaternion.Euler(0f, 162f, 0f);
                AmbientPropMotion bob = _avatarPreview.AddComponent<AmbientPropMotion>();
                bob.SwayDegrees = 2.0f;
                bob.BobMeters = 0.025f;
                bob.SwaySpeed = 1.4f;
            }
        }

        private void BuildUi()
        {
            RectTransform safe = UiFactory.CreateRootCanvas("MainMenuCanvas");

            // Subtle twinkling star stickers floating in the sky behind UI buttons
            GameObject decorLayer = new GameObject("SkyStarDecor");
            decorLayer.transform.SetParent(safe, false);
            StretchDecor(decorLayer);
            UiFactory.AddStarSticker(decorLayer.transform, new Vector2(-810f, 290f), 42f, EiraniaTheme.SunGold, 0.2f);
            UiFactory.AddStarSticker(decorLayer.transform, new Vector2(-210f, 340f), 34f, Color.white, 1.4f);
            UiFactory.AddStarSticker(decorLayer.transform, new Vector2(855f, 340f), 38f, EiraniaTheme.SunGold, 2.3f);

            // Top-right Parent Gate button (discreet, WCAG AA)
            Button parentBtn = UiFactory.CreateButton(
                safe,
                "ParentAreaButton",
                string.Empty,
                EiraniaTheme.CardCream,
                EiraniaTheme.DeepNavy,
                delegate { SceneRouter.OpenParentGate(EiraniaSceneNames.MainMenu); },
                out _parentBtnText,
                24);
            UiFactory.SetAnchors(parentBtn.GetComponent<RectTransform>(), 0.77f, 0.87f, 0.97f, 0.96f);

            // Top-left offline-ready playful pill badge
            Image badgeBg = UiFactory.CreatePillBadge(safe, "OfflineBadge", EiraniaTheme.CandyMint);
            UiFactory.SetAnchors(badgeBg.rectTransform, 0.03f, 0.88f, 0.28f, 0.955f);
            _offlineBadge = UiFactory.CreateText(badgeBg.transform, "Text", string.Empty, 22, EiraniaTheme.DeepNavy, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.StretchFull(_offlineBadge.rectTransform, 14f, 4f);

            // Right-side plush storybook title & action card (snug vertical framing)
            Image card = UiFactory.CreateStoryCard(safe, "MenuCard", EiraniaTheme.CardCream, EiraniaTheme.SunGold, 14f);
            UiFactory.SetAnchors(card.rectTransform, 0.44f, 0.20f, 0.95f, 0.80f);

            // Cute decorative twinkling stars flanking the title card corners
            Image s1 = UiFactory.AddStarSticker(safe, new Vector2(-70f, 298f), 54f, EiraniaTheme.SunGold, 0.4f);
            Image s2 = UiFactory.AddStarSticker(safe, new Vector2(840f, -295f), 46f, EiraniaTheme.CandyPink, 1.9f);
            if (s1 != null && s2 != null) { s1.transform.SetAsLastSibling(); s2.transform.SetAsLastSibling(); }

            VerticalLayoutGroup vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(46, 46, 30, 30);
            vlg.spacing = 18f;
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            _titleText = UiFactory.CreateText(card.transform, "Title", string.Empty, 92, EiraniaTheme.DeepNavy, TextAnchor.MiddleCenter, FontStyle.Bold);
            Shadow titleSh = _titleText.gameObject.AddComponent<Shadow>();
            titleSh.effectColor = new Color(1f, 0.72f, 0.02f, 0.55f);
            titleSh.effectDistance = new Vector2(0f, -6f);
            UiFactory.EnsureLayout(_titleText.gameObject, 110f);

            Image tagPill = UiFactory.CreatePillBadge(card.transform, "TaglinePill", EiraniaTheme.CandyLemon);
            UiFactory.EnsureLayout(tagPill.gameObject, 52f);
            _taglineText = UiFactory.CreateText(tagPill.transform, "Tagline", string.Empty, 26, EiraniaTheme.DeepNavy, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.StretchFull(_taglineText.rectTransform, 18f, 4f);

            Image friendPill = UiFactory.CreatePillBadge(card.transform, "FriendPill", EiraniaTheme.CandyMint);
            UiFactory.EnsureLayout(friendPill.gameObject, 48f);
            _friendLabel = UiFactory.CreateText(friendPill.transform, "ActiveFriend", string.Empty, 25, EiraniaTheme.DeepNavy, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.StretchFull(_friendLabel.rectTransform, 16f, 4f);

            Button playBtn = UiFactory.CreateButton(
                card.transform,
                "PlayButton",
                string.Empty,
                EiraniaTheme.SunGold,
                EiraniaTheme.DeepNavy,
                delegate { SceneRouter.GoToWorldMap(); },
                out _playBtnText,
                44);
            UiFactory.EnsureLayout(playBtn.gameObject, 118f);
            UiPulse pulse = playBtn.gameObject.AddComponent<UiPulse>();
            pulse.Amplitude = 0.028f;
            pulse.Speed = 2.8f;

            Button charBtn = UiFactory.CreateButton(
                card.transform,
                "ChangeCharacterButton",
                string.Empty,
                EiraniaTheme.CandySky,
                EiraniaTheme.DeepNavy,
                delegate { SceneRouter.GoToCharacterSelection(); },
                out _charBtnText,
                34);
            UiFactory.EnsureLayout(charBtn.gameObject, 94f);
        }

        private static void StretchDecor(GameObject go)
        {
            RectTransform rt = go.AddComponent<RectTransform>();
            UiFactory.StretchFull(rt);
        }

        private void RefreshTexts()
        {
            if (_ctx == null) return;
            _titleText.text = _ctx.L("brand.title");
            _taglineText.text = _ctx.L("brand.tagline");
            _offlineBadge.text = _ctx.L("menu.offline_ready");
            _friendLabel.text = _ctx.L("menu.active_friend_label");
            _playBtnText.text = _ctx.L("menu.play_button");
            _charBtnText.text = _ctx.L("menu.change_character");
            _parentBtnText.text = _ctx.L("menu.parent_area");
            RebuildAvatar();
        }
    }
}

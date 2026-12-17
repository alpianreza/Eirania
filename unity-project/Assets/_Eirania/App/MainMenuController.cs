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
                cam.backgroundColor = EiraniaTheme.CreamCanvas;
                cam.transform.position = new Vector3(0f, 1.05f, -3.2f);
                cam.transform.LookAt(new Vector3(0f, 0.52f, 0f));
            }
            RebuildAvatar();
        }

        private void RebuildAvatar()
        {
            if (_avatarPreview != null) Destroy(_avatarPreview);
            GameObject stage = GameObject.Find("MenuAvatarStage");
            if (stage == null)
            {
                stage = new GameObject("MenuAvatarStage");
                stage.transform.position = new Vector3(-1.15f, 0f, 0f);
                GameObject pad = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pad.name = "Pedestal";
                pad.transform.SetParent(stage.transform, false);
                pad.transform.localPosition = new Vector3(0f, -0.05f, 0f);
                pad.transform.localScale = new Vector3(1.1f, 0.05f, 1.1f);
                Collider c = pad.GetComponent<Collider>();
                if (c != null) Destroy(c);
                GreyboxAvatarFactory.ApplyColor(pad, EiraniaTheme.MeadowGreen);
            }
            string cid = _ctx.GetActiveProfile().ActiveAvatarKey;
            ICharacterAvatarView view = GreyboxAvatarFactory.CreateView(cid, stage.transform, Vector3.zero);
            Component viewComp = view as Component;
            _avatarPreview = viewComp != null ? viewComp.gameObject : null;
        }

        private void BuildUi()
        {
            RectTransform safe = UiFactory.CreateRootCanvas("MainMenuCanvas");

            // Top-right Parent Gate button (discreet, WCAG AA)
            Button parentBtn = UiFactory.CreateButton(
                safe,
                "ParentAreaButton",
                string.Empty,
                EiraniaTheme.WarmCard,
                EiraniaTheme.DeepNavy,
                delegate { SceneRouter.OpenParentGate(EiraniaSceneNames.MainMenu); },
                out _parentBtnText,
                24);
            UiFactory.SetAnchors(parentBtn.GetComponent<RectTransform>(), 0.78f, 0.87f, 0.97f, 0.96f);

            // Top-left offline-ready pill
            Image badgeBg = UiFactory.CreatePanel(safe, "OfflineBadge", EiraniaTheme.MeadowGreen);
            UiFactory.SetAnchors(badgeBg.rectTransform, 0.03f, 0.88f, 0.28f, 0.95f);
            _offlineBadge = UiFactory.CreateText(badgeBg.transform, "Text", string.Empty, 22, EiraniaTheme.DeepNavy, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.StretchFull(_offlineBadge.rectTransform, 10f, 4f);

            // Right-side title & action column (leaves left side open for 3D greybox avatar)
            Image card = UiFactory.CreatePanel(safe, "MenuCard", new Color(0.97f, 0.95f, 0.87f, 0.94f));
            UiFactory.SetAnchors(card.rectTransform, 0.45f, 0.14f, 0.95f, 0.82f);

            VerticalLayoutGroup vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(44, 44, 38, 38);
            vlg.spacing = 22f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            _titleText = UiFactory.CreateText(card.transform, "Title", string.Empty, 76, EiraniaTheme.DeepNavy, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.EnsureLayout(_titleText.gameObject, 96f);

            _taglineText = UiFactory.CreateText(card.transform, "Tagline", string.Empty, 28, EiraniaTheme.SkyBlueDark, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.EnsureLayout(_taglineText.gameObject, 46f);

            _friendLabel = UiFactory.CreateText(card.transform, "ActiveFriend", string.Empty, 26, EiraniaTheme.DeepNavy, TextAnchor.MiddleCenter, FontStyle.Normal);
            UiFactory.EnsureLayout(_friendLabel.gameObject, 42f);

            Button playBtn = UiFactory.CreateButton(
                card.transform,
                "PlayButton",
                string.Empty,
                EiraniaTheme.SunGold,
                EiraniaTheme.DeepNavy,
                delegate { SceneRouter.GoToWorldMap(); },
                out _playBtnText,
                40);
            UiFactory.EnsureLayout(playBtn.gameObject, 112f);

            Button charBtn = UiFactory.CreateButton(
                card.transform,
                "ChangeCharacterButton",
                string.Empty,
                EiraniaTheme.SkyBlue,
                EiraniaTheme.DeepNavy,
                delegate { SceneRouter.GoToCharacterSelection(); },
                out _charBtnText,
                34);
            UiFactory.EnsureLayout(charBtn.gameObject, 92f);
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

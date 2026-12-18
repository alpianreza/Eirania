using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using Eirania.Core;
using Eirania.Storage;
using Eirania.UI;
using Eirania.Worlds.W01;
using UnityEngine;
using UnityEngine.UI;

namespace Eirania.App
{
    /// <summary>
    /// W01_LETTER_FOREST greybox clearing + playable A-E mini-game supporting UpperLowerMatch,
    /// PhonicsSoundMatch, LetterObjectMatch, 3-tier gentle hints, Effort Stars, and Bilingual bridge.
    /// Zero hardcoded gameplay strings.
    /// </summary>
    public sealed class LetterForestSceneController : MonoBehaviour
    {
        [SerializeField] private GameObject _companionPrefab;
        [SerializeField] private GameObject _magicalTreePrefab;
        [SerializeField] private GameObject _stumpPrefab;
        [SerializeField] private GameObject _grassTuftPrefab;
        [SerializeField] private GameObject _lowRockAPrefab;
        [SerializeField] private GameObject _lowRockBPrefab;
        [SerializeField] private Material _groundMaterial;

        private AppContext _ctx;
        private GameObject _avatarInstance;
        private ICharacterAvatarView _avatarView;
        private LipSyncDriver _avatarLipSync;
        private CompanionAvatarDriver _companionDriver;
        private ICharacterAvatarView _companionView;
        private LipSyncDriver _companionLipSync;
        private int _activeMagicalTreeCount;
        private int _activeGroundPropCount;
        private bool _roundStarted;

        public ICharacterAvatarView ActiveAvatarView { get { return _avatarView; } }
        public CompanionAvatarDriver ActiveCompanion { get { return _companionDriver; } }
        public ICharacterAvatarView ActiveCompanionView { get { return _companionView; } }
        public int ActiveMagicalTreeCount { get { return _activeMagicalTreeCount; } }
        public int ActiveGroundPropCount { get { return _activeGroundPropCount; } }
        private bool _isAdvancing;
        private bool _isCelebration;
        private readonly List<string> _unlockedThisRound = new List<string>();

        private Text _backBtnText;
        private Text _parentBtnText;
        private Text _starsText;
        private Text _modeBadgeText;

        private RectTransform _safeRoot;
        private GameObject _clearingPanel;
        private Text _welcomeText;
        private Text _startBtnText;

        private GameObject _miniGamePanel;
        private Text _progressText;
        private Text _challengeTypeText;
        private Text _bigLetterText;
        private Text _phoneticText;
        private Text _promptSubtitleText;
        private Text _bilingualBridgeText;
        private Image _bilingualBridgePill;
        private Text _audioStubText;
        private Text _replayBtnText;
        private Text _hintBadgeText;
        private Text _feedbackText;
        private readonly Button[] _choiceButtons = new Button[3];
        private readonly Image[] _choiceImages = new Image[3];
        private readonly Text[] _choiceLabels = new Text[3];
        private readonly CanvasGroup[] _choiceGroups = new CanvasGroup[3];
        private readonly Outline[] _choiceOutlines = new Outline[3];

        private GameObject _celebrationPanel;
        private Text _celebrateTitleText;
        private Text _celebrateStarsText;
        private Text _celebrateCollectiblesText;
        private Text _playAgainBtnText;
        private Text _toMapBtnText;

        private void Start()
        {
            _ctx = AppContext.EnsureInitialized();
            _ctx.Flow.EnterWorld("W01_LETTER_FOREST");
            _ctx.OnStateChanged += HandleContextChanged;
            if (_ctx.VoiceOver != null)
            {
                _ctx.VoiceOver.OnVoiceStarted += HandleVoiceStarted;
                _ctx.VoiceOver.OnVoiceEnded += HandleVoiceEnded;
            }

            BuildGreyboxClearing3D();
            BuildUi();
            ShowClearingEntry();
            if (_ctx.Audio != null) _ctx.Audio.StartBgm();
        }

        private void OnDestroy()
        {
            if (_ctx != null)
            {
                _ctx.OnStateChanged -= HandleContextChanged;
                if (_ctx.VoiceOver != null)
                {
                    _ctx.VoiceOver.OnVoiceStarted -= HandleVoiceStarted;
                    _ctx.VoiceOver.OnVoiceEnded -= HandleVoiceEnded;
                }
            }
        }

        private void BuildGreyboxClearing3D()
        {
            Camera cam = Camera.main;
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = EiraniaTheme.SkyMid;
                cam.transform.position = new Vector3(0.15f, 2.35f, -5.2f);
                cam.transform.LookAt(new Vector3(0.0f, 1.05f, 1.2f));
            }

            GameObject env = new GameObject("W01_GreyboxClearing");

            // Wide painterly sunlit meadow ground (fills horizon cleanly — no floating disc!)
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ground.name = "ClearingGround";
            ground.transform.SetParent(env.transform, false);
            ground.transform.localPosition = new Vector3(0f, -0.15f, 1.5f);
            ground.transform.localScale = new Vector3(28f, 0.15f, 28f);
            StripCollider(ground);
            Renderer gr = ground.GetComponent<Renderer>();
            if (_groundMaterial != null && gr != null) gr.sharedMaterial = _groundMaterial;
            else GreyboxAvatarFactory.ApplyColor(ground, EiraniaTheme.ForestGround);

            // Soft distant rolling green hills + fluffy floating sky clouds (URP Lit via GreyboxAvatarFactory so Android never strips the shader)
            Vector3[] hillPos = new Vector3[]
            {
                new Vector3(-11f, -0.8f, 13f), new Vector3(-4.5f, -1.0f, 15.5f),
                new Vector3(3.5f, -0.9f, 15.5f), new Vector3(11.5f, -0.7f, 12.5f)
            };
            Vector3[] hillSc = new Vector3[]
            {
                new Vector3(13f, 5.2f, 8f), new Vector3(14f, 6.0f, 8f),
                new Vector3(14f, 5.8f, 8f), new Vector3(13f, 5.4f, 8f)
            };
            for (int i = 0; i < hillPos.Length; i++)
            {
                GameObject h = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                h.name = "DistantHill_" + i;
                h.transform.SetParent(env.transform, false);
                h.transform.localPosition = hillPos[i];
                h.transform.localScale = hillSc[i];
                StripCollider(h);
                GreyboxAvatarFactory.ApplyColor(h, i % 2 == 0 ? EiraniaTheme.HillFar : new Color(0.56f, 0.85f, 0.56f, 1f));
            }
            SpawnSkyCloud3D(env.transform, new Vector3(-5.8f, 5.4f, 12f), 1.35f);
            SpawnSkyCloud3D(env.transform, new Vector3(0.4f, 6.1f, 13.5f), 1.15f);
            SpawnSkyCloud3D(env.transform, new Vector3(6.2f, 5.2f, 11.8f), 1.40f);

            // Clearing trees: instantiate Magical Tree v3 LOD0-LOD2 when wired, otherwise keep greybox fallback
            _activeMagicalTreeCount = 0;
            Vector3[] treePos = new Vector3[]
            {
                new Vector3(-4.2f, 0f, 2.2f),
                new Vector3(-2.6f, 0f, 3.8f),
                new Vector3(0.0f, 0f, 4.4f),
                new Vector3(2.8f, 0f, 3.6f),
                new Vector3(4.3f, 0f, 2.0f)
            };
            float[] treeYaw = new float[] { 18f, 102f, 210f, 295f, 56f };
            float[] treeScale = new float[] { 0.96f, 1.08f, 1.12f, 1.02f, 0.92f };
            for (int i = 0; i < treePos.Length; i++)
            {
                if (_magicalTreePrefab != null)
                {
                    GameObject tree = Instantiate(_magicalTreePrefab, env.transform);
                    tree.name = "MagicalTree_" + i;
                    tree.transform.localPosition = treePos[i];
                    tree.transform.localRotation = Quaternion.Euler(0f, treeYaw[i], 0f);
                    tree.transform.localScale = Vector3.one * treeScale[i];
                    AmbientPropMotion sway = tree.AddComponent<AmbientPropMotion>();
                    sway.SwayDegrees = 1.25f;
                    sway.SwaySpeed = 0.72f + i * 0.08f;
                    sway.PhaseOffset = i * 1.3f;
                    _activeMagicalTreeCount++;
                    continue;
                }

                GameObject greyTree = new GameObject("GreyboxTree_" + i);
                greyTree.transform.SetParent(env.transform, false);
                greyTree.transform.localPosition = treePos[i];

                GameObject trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                trunk.transform.SetParent(greyTree.transform, false);
                trunk.transform.localPosition = new Vector3(0f, 0.9f, 0f);
                trunk.transform.localScale = new Vector3(0.45f, 0.9f, 0.45f);
                StripCollider(trunk);
                GreyboxAvatarFactory.ApplyColor(trunk, EiraniaTheme.ForestTrunk);

                GameObject crown = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                crown.transform.SetParent(greyTree.transform, false);
                crown.transform.localPosition = new Vector3(0f, 2.3f, 0f);
                crown.transform.localScale = new Vector3(2.1f, 2.0f, 2.1f);
                StripCollider(crown);
                GreyboxAvatarFactory.ApplyColor(crown, EiraniaTheme.ForestTree);
            }

            // M3/M4 Ground props: PROP_W01_LETTER_STUMP + 12 grass tufts + 6 low mossy rocks
            _activeGroundPropCount = 0;
            if (_stumpPrefab != null)
            {
                GameObject stump = Instantiate(_stumpPrefab, env.transform);
                stump.name = "LetterStump";
                stump.transform.localPosition = new Vector3(1.4f, 0f, 0.8f);
                stump.transform.localRotation = Quaternion.Euler(0f, 22f, 0f);
                _activeGroundPropCount++;
            }
            else
            {
                GameObject stump = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                stump.name = "LetterStump";
                stump.transform.SetParent(env.transform, false);
                stump.transform.localPosition = new Vector3(1.4f, 0.25f, 0.8f);
                stump.transform.localScale = new Vector3(0.95f, 0.25f, 0.95f);
                StripCollider(stump);
                GreyboxAvatarFactory.ApplyColor(stump, EiraniaTheme.SunGold);
            }

            if (_grassTuftPrefab != null)
            {
                Vector3[] grassPos = new Vector3[]
                {
                    new Vector3(-3.3f, 0f, 1.4f), new Vector3(-3.8f, 0f, 2.9f), new Vector3(-1.8f, 0f, 2.9f),
                    new Vector3(-0.9f, 0f, 3.6f), new Vector3(0.8f, 0f, 3.4f),  new Vector3(2.1f, 0f, 2.7f),
                    new Vector3(3.5f, 0f, 2.5f),  new Vector3(3.9f, 0f, 1.1f),  new Vector3(2.2f, 0f, 0.4f),
                    new Vector3(0.6f, 0f, 1.3f),  new Vector3(-1.3f, 0f, 1.4f), new Vector3(-3.1f, 0f, -0.3f)
                };
                for (int i = 0; i < grassPos.Length; i++)
                {
                    GameObject g = Instantiate(_grassTuftPrefab, env.transform);
                    g.name = "GrassTuft_" + i;
                    g.transform.localPosition = grassPos[i];
                    g.transform.localRotation = Quaternion.Euler(0f, (i * 67f) % 360f, 0f);
                    float sc = 0.85f + (i % 4) * 0.14f;
                    g.transform.localScale = Vector3.one * sc;
                    AmbientPropMotion sw = g.AddComponent<AmbientPropMotion>();
                    sw.SwayDegrees = 3.0f;
                    sw.SwaySpeed = 1.45f + (i % 3) * 0.25f;
                    sw.PhaseOffset = i * 0.9f;
                    _activeGroundPropCount++;
                }
            }

            if (_lowRockAPrefab != null || _lowRockBPrefab != null)
            {
                Vector3[] rockPos = new Vector3[]
                {
                    new Vector3(-3.5f, 0f, 1.9f), new Vector3(-1.5f, 0f, 3.4f), new Vector3(1.2f, 0f, 3.8f),
                    new Vector3(3.4f, 0f, 2.1f),  new Vector3(2.4f, 0f, 1.0f),  new Vector3(-3.4f, 0f, 0.4f)
                };
                for (int i = 0; i < rockPos.Length; i++)
                {
                    GameObject src = (i % 2 == 0) ? (_lowRockAPrefab ?? _lowRockBPrefab) : (_lowRockBPrefab ?? _lowRockAPrefab);
                    GameObject rk = Instantiate(src, env.transform);
                    rk.name = "LowRock_" + i;
                    rk.transform.localPosition = rockPos[i];
                    rk.transform.localRotation = Quaternion.Euler(0f, (i * 83f) % 360f, 0f);
                    float sc = 0.85f + (i % 3) * 0.16f;
                    rk.transform.localScale = Vector3.one * sc;
                    _activeGroundPropCount++;
                }
            }

            // Approved W01 supporting companion: Lenteru (SUP_W01_A) perched on top of LetterStump
            if (_companionPrefab != null)
            {
                GameObject compGo = Instantiate(_companionPrefab, env.transform);
                compGo.name = "Companion_SUP_W01_A";
                compGo.transform.localPosition = new Vector3(1.4f, 0.50f, 0.8f);
                compGo.transform.localRotation = Quaternion.Euler(0f, 195f, 0f);
                _companionDriver = compGo.GetComponent<CompanionAvatarDriver>();
                _companionView = _companionDriver;
                _companionLipSync = _companionDriver != null && _companionDriver.LipSync != null
                    ? _companionDriver.LipSync
                    : compGo.GetComponent<LipSyncDriver>();
            }

            RebuildAvatar();
        }

        private void RebuildAvatar()
        {
            if (_avatarInstance != null) Destroy(_avatarInstance);
            _avatarView = GreyboxAvatarFactory.CreateView(_ctx.GetActiveProfile().ActiveAvatarKey, null, new Vector3(-2.4f, 0f, 0.3f));
            Component comp = _avatarView as Component;
            _avatarInstance = comp != null ? comp.gameObject : null;
            _avatarLipSync = comp != null ? comp.GetComponent<LipSyncDriver>() : null;
        }

        private void HandleVoiceStarted(string clipKey, float durationSec)
        {
            string visJson = _ctx != null && _ctx.Audio != null ? _ctx.Audio.GetVisemeTimelineJson(clipKey) : null;
            if (_avatarView != null) _avatarView.SetTalking(true);
            if (_avatarLipSync != null)
            {
                _avatarLipSync.LoadVisemeTimelineJson(visJson);
                _avatarLipSync.BeginSpeech(clipKey, durationSec);
            }
            if (_companionView != null) _companionView.SetTalking(true);
            if (_companionLipSync != null)
            {
                _companionLipSync.LoadVisemeTimelineJson(visJson);
                _companionLipSync.BeginSpeech(clipKey, durationSec);
            }
        }

        private void HandleVoiceEnded()
        {
            if (_avatarView != null) _avatarView.SetTalking(false);
            if (_avatarLipSync != null) _avatarLipSync.EndSpeech();
            if (_companionView != null) _companionView.SetTalking(false);
            if (_companionLipSync != null) _companionLipSync.EndSpeech();
        }

        private static void StripCollider(GameObject go)
        {
            Collider c = go.GetComponent<Collider>();
            if (c != null) Destroy(c);
        }

        private static void SpawnSkyCloud3D(Transform parent, Vector3 pos, float s)
        {
            GameObject c = new GameObject("SkyCloud3D");
            c.transform.SetParent(parent, false);
            c.transform.localPosition = pos;
            Vector3[] offs = new Vector3[] { Vector3.zero, new Vector3(-0.9f, -0.12f, 0f), new Vector3(0.95f, -0.14f, 0f) };
            Vector3[] scs = new Vector3[] { new Vector3(2.0f, 1.1f, 0.9f), new Vector3(1.35f, 0.85f, 0.8f), new Vector3(1.4f, 0.82f, 0.8f) };
            for (int i = 0; i < offs.Length; i++)
            {
                GameObject p = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                p.transform.SetParent(c.transform, false);
                p.transform.localPosition = offs[i] * s;
                p.transform.localScale = scs[i] * s;
                StripCollider(p);
                GreyboxAvatarFactory.ApplyColor(p, new Color(0.99f, 0.99f, 1f, 1f));
            }
            AmbientPropMotion mtn = c.AddComponent<AmbientPropMotion>();
            mtn.SwayDegrees = 0f;
            mtn.BobMeters = 0.09f;
            mtn.SwaySpeed = 0.45f + pos.x * 0.05f;
        }

        private void BuildUi()
        {
            RectTransform safe = UiFactory.CreateRootCanvas("W01Canvas");
            _safeRoot = safe;

            // HUD Top Bar (chunky playful pills)
            Button backBtn = UiFactory.CreateButton(safe, "BackButton", string.Empty, EiraniaTheme.CardCream, EiraniaTheme.DeepNavy,
                delegate { SceneRouter.GoToWorldMap(); }, out _backBtnText, 24);
            UiFactory.SetAnchors(backBtn.GetComponent<RectTransform>(), 0.03f, 0.88f, 0.16f, 0.96f);

            Image starPill = UiFactory.CreatePillBadge(safe, "StarPill", EiraniaTheme.SunGold);
            UiFactory.SetAnchors(starPill.rectTransform, 0.18f, 0.88f, 0.43f, 0.96f);
            _starsText = UiFactory.CreateText(starPill.transform, "Text", string.Empty, 28, EiraniaTheme.DeepNavy, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.StretchFull(_starsText.rectTransform, 16f, 4f);

            Image modePill = UiFactory.CreatePillBadge(safe, "ModePill", EiraniaTheme.CandySky);
            UiFactory.SetAnchors(modePill.rectTransform, 0.45f, 0.88f, 0.68f, 0.96f);
            _modeBadgeText = UiFactory.CreateText(modePill.transform, "Text", string.Empty, 24, EiraniaTheme.DeepNavy, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.StretchFull(_modeBadgeText.rectTransform, 14f, 4f);

            Button parentBtn = UiFactory.CreateButton(safe, "ParentButton", string.Empty, EiraniaTheme.CardCream, EiraniaTheme.DeepNavy,
                delegate { SceneRouter.OpenParentGate(EiraniaSceneNames.W01LetterForest); }, out _parentBtnText, 24);
            UiFactory.SetAnchors(parentBtn.GetComponent<RectTransform>(), 0.80f, 0.88f, 0.97f, 0.96f);

            BuildClearingPanel(safe);
            BuildMiniGamePanel(safe);
            BuildCelebrationPanel(safe);
        }

        private void BuildClearingPanel(RectTransform safe)
        {
            // Compact lower card so Lenteru, full mossy stump, avatar, & all 5 Magical Trees shine above!
            Image panel = UiFactory.CreateStoryCard(safe, "ClearingPanel", new Color(1f, 0.99f, 0.96f, 0.96f), EiraniaTheme.SunGold, 12f);
            UiFactory.SetAnchors(panel.rectTransform, 0.22f, 0.04f, 0.78f, 0.34f);
            _clearingPanel = panel.gameObject;

            VerticalLayoutGroup vlg = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(36, 36, 22, 22);
            vlg.spacing = 14f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            _welcomeText = UiFactory.CreateText(panel.transform, "Welcome", string.Empty, 34, EiraniaTheme.DeepNavy, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.EnsureLayout(_welcomeText.gameObject, 100f);

            Button startBtn = UiFactory.CreateButton(panel.transform, "StartMiniGame", string.Empty, EiraniaTheme.SunGold, EiraniaTheme.DeepNavy,
                StartMiniGameRound, out _startBtnText, 38);
            UiFactory.EnsureLayout(startBtn.gameObject, 106f);
            UiPulse pulse = startBtn.gameObject.AddComponent<UiPulse>();
            pulse.Amplitude = 0.028f;
            pulse.Speed = 2.8f;
        }

        private void BuildMiniGamePanel(RectTransform safe)
        {
            Image panel = UiFactory.CreateStoryCard(safe, "MiniGamePanel", EiraniaTheme.CardCream, EiraniaTheme.SunGold, 14f);
            UiFactory.SetAnchors(panel.rectTransform, 0.11f, 0.05f, 0.89f, 0.83f);
            _miniGamePanel = panel.gameObject;

            VerticalLayoutGroup vlg = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(38, 38, 22, 22);
            vlg.spacing = 14f;
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            // Header row
            GameObject header = new GameObject("Header");
            header.transform.SetParent(panel.transform, false);
            HorizontalLayoutGroup hh = header.AddComponent<HorizontalLayoutGroup>();
            hh.spacing = 16f;
            hh.childControlWidth = true;
            hh.childControlHeight = true;
            hh.childForceExpandWidth = true;
            UiFactory.EnsureLayout(header, 44f);

            _progressText = UiFactory.CreateText(header.transform, "Progress", string.Empty, 26, EiraniaTheme.SkyBlueDark, TextAnchor.MiddleLeft, FontStyle.Bold);
            _challengeTypeText = UiFactory.CreateText(header.transform, "ChallengeType", string.Empty, 26, EiraniaTheme.DeepNavy, TextAnchor.MiddleRight, FontStyle.Bold);

            // Big letter showcase + replay audio
            GameObject heroRow = new GameObject("HeroRow");
            heroRow.transform.SetParent(panel.transform, false);
            HorizontalLayoutGroup heroH = heroRow.AddComponent<HorizontalLayoutGroup>();
            heroH.spacing = 24f;
            heroH.childControlWidth = true;
            heroH.childControlHeight = true;
            heroH.childForceExpandWidth = false;
            heroH.childAlignment = TextAnchor.MiddleCenter;
            UiFactory.EnsureLayout(heroRow, 175f);

            Image letterCard = UiFactory.CreateStoryCard(heroRow.transform, "LetterCard", EiraniaTheme.CandyLemon, EiraniaTheme.SunGold, 10f);
            letterCard.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -3.5f);
            UiPulse lp = letterCard.gameObject.AddComponent<UiPulse>();
            lp.Amplitude = 0.03f;
            lp.Speed = 2.2f;
            UiFactory.EnsureLayout(letterCard.gameObject, 178f, 224f);
            _bigLetterText = UiFactory.CreateText(letterCard.transform, "BigLetter", string.Empty, 128, EiraniaTheme.DeepNavy, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.StretchFull(_bigLetterText.rectTransform, 8f, 4f);

            GameObject audioCol = new GameObject("AudioCol");
            audioCol.transform.SetParent(heroRow.transform, false);
            VerticalLayoutGroup av = audioCol.AddComponent<VerticalLayoutGroup>();
            av.spacing = 12f;
            av.childAlignment = TextAnchor.MiddleCenter;
            av.childControlWidth = true;
            av.childControlHeight = true;
            av.childForceExpandWidth = true;
            av.childForceExpandHeight = false;
            UiFactory.EnsureLayout(audioCol, 178f, 460f);

            Image phPill = UiFactory.CreatePillBadge(audioCol.transform, "PhoneticPill", EiraniaTheme.CandyPink);
            UiFactory.EnsureLayout(phPill.gameObject, 48f);
            _phoneticText = UiFactory.CreateText(phPill.transform, "Phonetic", string.Empty, 28, EiraniaTheme.DeepNavy, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.StretchFull(_phoneticText.rectTransform, 14f, 4f);

            Button replayBtn = UiFactory.CreateButton(audioCol.transform, "ReplayAudio", string.Empty, EiraniaTheme.SkyBlueDark, EiraniaTheme.PureWhite,
                ReplayCurrentAudio, out _replayBtnText, 30);
            UiFactory.EnsureLayout(replayBtn.gameObject, 88f);

            // Keep internal debug text object for compatibility, hidden from children aged 2-7
            _audioStubText = UiFactory.CreateText(audioCol.transform, "AudioStub", string.Empty, 14, EiraniaTheme.MutedSlate, TextAnchor.MiddleCenter);
            _audioStubText.gameObject.SetActive(false);

            _promptSubtitleText = UiFactory.CreateText(panel.transform, "PromptSubtitle", string.Empty, 40, EiraniaTheme.DeepNavy, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.EnsureLayout(_promptSubtitleText.gameObject, 70f);

            _bilingualBridgePill = UiFactory.CreatePillBadge(panel.transform, "BilingualBridge", EiraniaTheme.CandyLemon);
            UiFactory.EnsureLayout(_bilingualBridgePill.gameObject, 52f);
            _bilingualBridgeText = UiFactory.CreateText(_bilingualBridgePill.transform, "Text", string.Empty, 26, EiraniaTheme.DeepNavy, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.StretchFull(_bilingualBridgeText.rectTransform, 16f, 4f);

            // 3 large child-friendly choice cards
            GameObject choicesRow = new GameObject("ChoicesRow");
            choicesRow.transform.SetParent(panel.transform, false);
            HorizontalLayoutGroup ch = choicesRow.AddComponent<HorizontalLayoutGroup>();
            ch.spacing = 28f;
            ch.childControlWidth = true;
            ch.childControlHeight = true;
            ch.childForceExpandWidth = true;
            ch.childForceExpandHeight = true;
            UiFactory.EnsureLayout(choicesRow, 185f);

            Color[] choicePalette = new Color[] { EiraniaTheme.CandySky, EiraniaTheme.CandyPeach, EiraniaTheme.CandyMint };
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                Text lbl;
                Button btn = UiFactory.CreateButton(choicesRow.transform, "Choice_" + i, string.Empty, choicePalette[i], EiraniaTheme.DeepNavy,
                    delegate { SubmitChoiceIndex(idx); }, out lbl, 84, 0.25f);
                _choiceButtons[i] = btn;
                _choiceImages[i] = btn.GetComponent<Image>();
                _choiceLabels[i] = lbl;
                _choiceGroups[i] = btn.gameObject.AddComponent<CanvasGroup>();
                _choiceOutlines[i] = btn.GetComponent<Outline>();
            }

            _hintBadgeText = UiFactory.CreateText(panel.transform, "HintBadge", string.Empty, 24, EiraniaTheme.SkyBlueDark, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.EnsureLayout(_hintBadgeText.gameObject, 32f);

            _feedbackText = UiFactory.CreateText(panel.transform, "Feedback", string.Empty, 30, EiraniaTheme.DeepNavy, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.EnsureLayout(_feedbackText.gameObject, 52f);
        }

        private void BuildCelebrationPanel(RectTransform safe)
        {
            Image panel = UiFactory.CreateStoryCard(safe, "CelebrationPanel", EiraniaTheme.CardCream, EiraniaTheme.SunGold, 16f);
            UiFactory.SetAnchors(panel.rectTransform, 0.20f, 0.16f, 0.80f, 0.78f);
            _celebrationPanel = panel.gameObject;

            VerticalLayoutGroup vlg = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(44, 44, 38, 38);
            vlg.spacing = 24f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            _celebrateTitleText = UiFactory.CreateText(panel.transform, "Title", string.Empty, 46, EiraniaTheme.DeepNavy, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.EnsureLayout(_celebrateTitleText.gameObject, 120f);

            _celebrateStarsText = UiFactory.CreateText(panel.transform, "Stars", string.Empty, 34, EiraniaTheme.SkyBlueDark, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.EnsureLayout(_celebrateStarsText.gameObject, 58f);

            _celebrateCollectiblesText = UiFactory.CreateText(panel.transform, "Collectibles", string.Empty, 26, EiraniaTheme.DeepNavy, TextAnchor.MiddleCenter);
            UiFactory.EnsureLayout(_celebrateCollectiblesText.gameObject, 66f);

            Button againBtn = UiFactory.CreateButton(panel.transform, "PlayAgain", string.Empty, EiraniaTheme.SunGold, EiraniaTheme.DeepNavy,
                StartMiniGameRound, out _playAgainBtnText, 34);
            UiFactory.EnsureLayout(againBtn.gameObject, 96f);

            Button mapBtn = UiFactory.CreateButton(panel.transform, "ToMap", string.Empty, EiraniaTheme.SkyBlue, EiraniaTheme.DeepNavy,
                delegate { SceneRouter.GoToWorldMap(); }, out _toMapBtnText, 30);
            UiFactory.EnsureLayout(mapBtn.gameObject, 84f);
        }

        private void ShowClearingEntry()
        {
            _roundStarted = false;
            _isCelebration = false;
            _isAdvancing = false;
            _clearingPanel.SetActive(true);
            _miniGamePanel.SetActive(false);
            _celebrationPanel.SetActive(false);
            RefreshHud();
            _welcomeText.text = _ctx.L("w01.welcome");
            _startBtnText.text = _ctx.L("w01.start_minigame");
        }

        public void StartMiniGameRound()
        {
            _unlockedThisRound.Clear();
            _isCelebration = false;
            _isAdvancing = false;
            _roundStarted = true;

            _ctx.Flow.StartMiniGameAE();
            _ctx.LetterForest.StartRound(_ctx.ActiveChildId, 5, DateTime.UtcNow);

            _clearingPanel.SetActive(false);
            _celebrationPanel.SetActive(false);
            _miniGamePanel.SetActive(true);

            RenderCurrentPrompt(true);
        }

        private void RenderCurrentPrompt(bool playAudio)
        {
            RefreshHud();
            LetterChallengePrompt prompt = _ctx.LetterForest.GetCurrentPrompt();
            if (prompt == null)
            {
                ShowCelebration();
                return;
            }

            Dictionary<string, string> pTok = new Dictionary<string, string>();
            pTok["current"] = (_ctx.LetterForest.CurrentIndex + 1).ToString(CultureInfo.InvariantCulture);
            pTok["total"] = _ctx.LetterForest.TotalChallenges.ToString(CultureInfo.InvariantCulture);
            _progressText.text = _ctx.LF("w01.progress_label", pTok);

            string typeKey = "w01.challenge_upper_lower";
            if (prompt.ChallengeType == LetterChallengeType.PhonicsSoundMatch) typeKey = "w01.challenge_phonics";
            else if (prompt.ChallengeType == LetterChallengeType.LetterObjectMatch) typeKey = "w01.challenge_object";
            _challengeTypeText.text = _ctx.L(typeKey);

            _bigLetterText.text = prompt.ChallengeType == LetterChallengeType.PhonicsSoundMatch ? "?" : prompt.PromptLetter;
            Dictionary<string, string> phTok = new Dictionary<string, string>();
            phTok["sound"] = prompt.PhoneticSound;
            _phoneticText.text = _ctx.LF("w01.phonetic_label", phTok);

            _replayBtnText.text = _ctx.L("hud.replay_audio");
            Dictionary<string, string> aTok = new Dictionary<string, string>();
            aTok["clip"] = prompt.PrimaryVoClipKey;
            _audioStubText.text = _ctx.LF("w01.audio_stub_label", aTok);

            _promptSubtitleText.text = _ctx.BindNames(prompt.PromptSubtitle);

            bool hasBridge = !string.IsNullOrEmpty(prompt.StructuredEnglishBridge);
            _bilingualBridgePill.gameObject.SetActive(hasBridge);
            if (hasBridge)
            {
                Dictionary<string, string> bTok = new Dictionary<string, string>();
                bTok["english_word"] = prompt.BilingualEnglishWord;
                _bilingualBridgeText.text = _ctx.LF("w01.bilingual_bridge", bTok) + " (" + prompt.StructuredEnglishBridge + ")";
            }

            Color[] choicePalette = new Color[] { EiraniaTheme.CandySky, EiraniaTheme.CandyPeach, EiraniaTheme.CandyMint };
            for (int i = 0; i < 3; i++)
            {
                bool active = i < prompt.Choices.Length;
                _choiceButtons[i].gameObject.SetActive(active);
                if (!active) continue;
                _choiceLabels[i].text = prompt.Choices[i];
                _choiceImages[i].color = choicePalette[i];
                Shadow sh = _choiceButtons[i].GetComponent<Shadow>();
                if (sh != null) sh.effectColor = EiraniaTheme.Darken(choicePalette[i], 0.36f);
                _choiceGroups[i].alpha = 1f;
                _choiceButtons[i].interactable = true;
                _choiceOutlines[i].effectColor = new Color(0.12f, 0.18f, 0.30f, 0.42f);
                _choiceOutlines[i].effectDistance = new Vector2(2.5f, -2.5f);
            }

            _hintBadgeText.text = string.Empty;
            _feedbackText.text = string.Empty;
            if (_companionDriver != null) _companionDriver.SetExplaining(false);

            if (playAudio && _ctx.Audio != null)
            {
                _ctx.Audio.PlayVo(prompt.PrimaryVoClipKey, prompt.SecondaryEnglishVoClipKey);
            }
        }

        public void ReplayCurrentAudio()
        {
            LetterChallengePrompt prompt = _ctx.LetterForest.GetCurrentPrompt();
            if (prompt != null && _ctx.Audio != null)
            {
                _ctx.Audio.PlayVo(prompt.PrimaryVoClipKey, prompt.SecondaryEnglishVoClipKey);
            }
        }

        public void SubmitChoiceIndex(int index)
        {
            if (_isAdvancing || !_ctx.LetterForest.IsRoundActive) return;
            LetterChallengePrompt prompt = _ctx.LetterForest.GetCurrentPrompt();
            if (prompt == null || index < 0 || index >= prompt.Choices.Length) return;

            string chosen = prompt.Choices[index];
            AttemptFeedbackResult res = _ctx.LetterForest.SubmitAnswer(chosen, DateTime.UtcNow);
            RefreshHud();

            _feedbackText.text = _ctx.L(res.FeedbackMessageKey);

            if (res.IsCorrect)
            {
                _choiceImages[index].color = EiraniaTheme.MeadowGreen;
                if (!string.IsNullOrEmpty(res.UnlockedCollectibleId) && !_unlockedThisRound.Contains(res.UnlockedCollectibleId))
                {
                    _unlockedThisRound.Add(res.UnlockedCollectibleId);
                }
                if (_ctx.Audio != null) _ctx.Audio.PlaySuccess();
                if (_avatarView != null) _avatarView.PlayHappy();
                if (_companionView != null) _companionView.PlayHappy();
                if (_safeRoot != null) UiFactory.SpawnConfettiBurst(_safeRoot, new Vector2((index - 1) * 380f, -140f), 18);
                _isAdvancing = true;
                StartCoroutine(AdvanceAfterDelay(res.SessionCompleted));
            }
            else
            {
                if (_ctx.Audio != null) _ctx.Audio.PlayGentleRetry();
                if (_avatarView != null)
                {
                    if (res.ActiveHintLevel > 0) _avatarView.PlayInteraction(res.ActiveHintLevel);
                    else _avatarView.PlaySadSoft();
                }
                if (_companionView != null)
                {
                    if (res.ActiveHintLevel > 0) _companionView.PlayInteraction(res.ActiveHintLevel);
                    else _companionView.PlaySadSoft();
                }
                if (res.ActiveHintLevel > 0)
                {
                    Dictionary<string, string> hTok = new Dictionary<string, string>();
                    hTok["level"] = res.ActiveHintLevel.ToString(CultureInfo.InvariantCulture);
                    _hintBadgeText.text = _ctx.LF("w01.hint_badge", hTok);
                }

                for (int i = 0; i < prompt.Choices.Length && i < 3; i++)
                {
                    bool isTarget = string.Equals(prompt.Choices[i], prompt.ExpectedAnswer, StringComparison.Ordinal);
                    if (isTarget && res.ActiveHintLevel >= 1)
                    {
                        _choiceImages[i].color = EiraniaTheme.HintGlow;
                        _choiceOutlines[i].effectColor = EiraniaTheme.SunGold;
                        _choiceOutlines[i].effectDistance = new Vector2(6f, -6f);
                    }
                    else if (!isTarget && res.FadeDistractors)
                    {
                        _choiceGroups[i].alpha = 0.45f;
                    }
                }
            }
        }

        private IEnumerator AdvanceAfterDelay(bool completed)
        {
            yield return new WaitForSeconds(0.9f);
            _isAdvancing = false;
            if (completed) ShowCelebration();
            else RenderCurrentPrompt(true);
        }

        private void ShowCelebration()
        {
            _isCelebration = true;
            _roundStarted = false;
            if (_ctx.Flow.CurrentScreen == GameScreenState.MiniGameAE)
            {
                _ctx.Flow.CompleteMiniGameToCelebration();
            }
            if (_ctx.Audio != null) _ctx.Audio.PlayCelebrate();
            if (_avatarView != null) _avatarView.PlayCelebrating();
            if (_companionView != null) _companionView.PlayCelebrating();
            if (_safeRoot != null) UiFactory.SpawnConfettiBurst(_safeRoot, Vector2.zero, 36);
            _clearingPanel.SetActive(false);
            _miniGamePanel.SetActive(false);
            _celebrationPanel.SetActive(true);
            RefreshHud();

            _celebrateTitleText.text = _ctx.L("feedback.celebrate_ae");
            Dictionary<string, string> sTok = new Dictionary<string, string>();
            sTok["stars"] = _ctx.GetActiveProfile().EffortStars.ToString(CultureInfo.InvariantCulture);
            _celebrateStarsText.text = _ctx.LF("w01.stars_earned_label", sTok);

            Dictionary<string, string> cTok = new Dictionary<string, string>();
            cTok["item"] = string.Join(", ", _unlockedThisRound.ToArray());
            _celebrateCollectiblesText.text = _ctx.LF("w01.collectible_unlocked", cTok);
            _playAgainBtnText.text = _ctx.L("w01.play_again");
            _toMapBtnText.text = _ctx.L("hud.back");
        }

        private void RefreshHud()
        {
            ChildProfile p = _ctx.GetActiveProfile();
            _backBtnText.text = _ctx.L("hud.back");
            _parentBtnText.text = _ctx.L("menu.parent_area");
            _starsText.text = _ctx.L("hud.effort_stars") + ": " + p.EffortStars.ToString(CultureInfo.InvariantCulture);

            string modeKey = "parent_dash.mode_bilingual";
            if (p.LanguageMode == LanguageMode.ID_ONLY) modeKey = "parent_dash.mode_id_only";
            else if (p.LanguageMode == LanguageMode.EN_ONLY) modeKey = "parent_dash.mode_en_only";
            _modeBadgeText.text = _ctx.L(modeKey);
        }

        private void HandleContextChanged()
        {
            RebuildAvatar();
            if (_isCelebration) ShowCelebration();
            else if (_roundStarted) RenderCurrentPrompt(false);
            else ShowClearingEntry();
        }
    }
}

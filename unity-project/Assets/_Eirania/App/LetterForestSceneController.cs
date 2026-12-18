using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using Eirania.Core;
using Eirania.Learning;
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
        private GameObject _playerMover;
        private GameObject _avatarInstance;
        private ICharacterAvatarView _avatarView;
        private LipSyncDriver _avatarLipSync;
        private CompanionAvatarDriver _companionDriver;
        private ICharacterAvatarView _companionView;
        private LipSyncDriver _companionLipSync;
        private int _activeMagicalTreeCount;
        private int _activeGroundPropCount;
        private int _totalWorldTreeCount;
        private int _totalWorldPropCount;
        private bool _roundStarted;
        private bool _prevFog;
        private GameObject _companionGo;
        private LetterForestAdventureRig _adventureRig;
        private readonly bool[] _discoveredLetters = new bool[5];
        private readonly Image[] _trackerBadges = new Image[5];
        private GameObject _exploreHudRoot;
        private GameObject _compassBtnGo;

        public ICharacterAvatarView ActiveAvatarView { get { return _avatarView; } }
        public CompanionAvatarDriver ActiveCompanion { get { return _companionDriver; } }
        public ICharacterAvatarView ActiveCompanionView { get { return _companionView; } }
        public int ActiveMagicalTreeCount { get { return _activeMagicalTreeCount; } }
        public int ActiveGroundPropCount { get { return _activeGroundPropCount; } }
        public int TotalWorldTreeCount { get { return _totalWorldTreeCount; } }
        public int TotalWorldPropCount { get { return _totalWorldPropCount; } }
        public LetterForestAdventureRig AdventureRig { get { return _adventureRig; } }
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
        private readonly Image[] _choiceIcons = new Image[3];
        private readonly UiDragChoice[] _choiceDrags = new UiDragChoice[3];
        private readonly CanvasGroup[] _choiceGroups = new CanvasGroup[3];
        private readonly Outline[] _choiceOutlines = new Outline[3];
        private Image _letterCardImage;
        private Image _promptObjectIcon;
        private Image _bridgeObjectIcon;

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
            RenderSettings.fog = _prevFog;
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
            _prevFog = RenderSettings.fog;
            Color skyFog = new Color(0.75f, 0.92f, 1.0f, 1f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = skyFog;
            RenderSettings.fogStartDistance = 26f;
            RenderSettings.fogEndDistance = 68f;

            Camera cam = Camera.main;
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = skyFog;
                cam.farClipPlane = 120f;
                cam.transform.position = new Vector3(0.15f, 3.05f, -6.2f);
                cam.transform.LookAt(new Vector3(0.0f, 1.05f, 2.0f));
            }

            GameObject env = new GameObject("W01_GreyboxClearing");
            _adventureRig = env.AddComponent<LetterForestAdventureRig>();

            // Expansive 95x95m seamless hand-painted meadow plane (square UVs tile crisply at 12x12)
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "ClearingGround";
            ground.transform.SetParent(env.transform, false);
            ground.transform.localPosition = new Vector3(0f, 0f, 0f);
            ground.transform.localScale = new Vector3(9.5f, 1f, 9.5f);
            StripCollider(ground);
            Renderer gr = ground.GetComponent<Renderer>();
            if (_groundMaterial != null && gr != null) gr.sharedMaterial = _groundMaterial;
            else GreyboxAvatarFactory.ApplyColor(ground, EiraniaTheme.ForestGround);

            // 8 large rolling 360-degree distant hills + warm sun orb + 8 drifting 3D fluffy clouds
            for (int i = 0; i < 8; i++)
            {
                float ang = (i * Mathf.PI * 2f / 8f) + 0.25f;
                float dist = (i % 2 == 0) ? 43f : 47f;
                GameObject h = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                h.name = "DistantHill_" + i;
                h.transform.SetParent(env.transform, false);
                h.transform.localPosition = new Vector3(Mathf.Cos(ang) * dist, -1.8f, Mathf.Sin(ang) * dist);
                h.transform.localScale = new Vector3(30f + (i % 3) * 5f, 11.5f + (i % 2) * 3.0f, 22f);
                h.transform.localRotation = Quaternion.Euler(0f, -ang * Mathf.Rad2Deg, 0f);
                StripCollider(h);
                GreyboxAvatarFactory.ApplyColor(h, i % 2 == 0 ? EiraniaTheme.HillFar : new Color(0.56f, 0.85f, 0.58f, 1f));
            }
            GameObject sun = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sun.name = "ForestSunOrb";
            sun.transform.SetParent(env.transform, false);
            sun.transform.localPosition = new Vector3(-24f, 21f, 44f);
            sun.transform.localScale = new Vector3(6.8f, 6.8f, 2.2f);
            StripCollider(sun);
            GreyboxAvatarFactory.ApplyColor(sun, new Color(1.0f, 0.94f, 0.62f, 1f));

            for (int i = 0; i < 8; i++)
            {
                float ang = i * (Mathf.PI * 2f / 8f) + 0.5f;
                float dist = 20f + (i % 3) * 7f;
                float y = 10.5f + (i % 3) * 2.2f;
                SpawnSkyCloud3D(env.transform, new Vector3(Mathf.Cos(ang) * dist, y, Mathf.Sin(ang) * dist), 1.45f + (i % 3) * 0.35f);
            }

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
                    _adventureRig.RegisterInteractiveProp(tree.transform, 1.35f);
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
                _companionGo = compGo;
                _companionDriver = compGo.GetComponent<CompanionAvatarDriver>();
                _companionView = _companionDriver;
                _companionLipSync = _companionDriver != null && _companionDriver.LipSync != null
                    ? _companionDriver.LipSync
                    : compGo.GetComponent<LipSyncDriver>();
            }

            RebuildAvatar();

            // Expand into a full 48x48m explorable forest with 5 connected themed letter zones (A-E)
            BuildExpandedForestWorld(env.transform);

            _adventureRig.Initialize(
                cam,
                _playerMover != null ? _playerMover.transform : null,
                _avatarView,
                _companionGo != null ? _companionGo.transform : null,
                _companionView);
            _adventureRig.OnLandmarkTriggered += HandleLandmarkTriggered;
            _adventureRig.OnPlayerStartedWalking += HandlePlayerStartedWalking;
            _adventureRig.OnPropTapped += HandlePropTapped;
            SyncDiscoveredLettersFromMastery();
        }

        private void BuildExpandedForestWorld(Transform env)
        {
            _totalWorldTreeCount = _activeMagicalTreeCount;
            _totalWorldPropCount = _activeGroundPropCount;

            // 5 distinct themed zone centers connected by winding feathered dirt footpaths
            Vector3[] zonePos = new Vector3[]
            {
                new Vector3(-0.15f, 0f, 1.75f),   // A — Central Clearing (between avatar & Lenteru)
                new Vector3(-12.5f, 0f, 8.5f),    // B — Twin-Tree Grove (NW)
                new Vector3(12.5f, 0f, 9.0f),     // C — Mossy Stone Circle (NE)
                new Vector3(-11.5f, 0f, -9.5f),   // D — Wildflower Hill (SW)
                new Vector3(12.0f, 0f, -9.0f)     // E — Lantern Gate (SE)
            };
            string[] letters = new string[] { "A", "B", "C", "D", "E" };
            Color[] accents = new Color[]
            {
                EiraniaTheme.CandyLemon, EiraniaTheme.CandySky, EiraniaTheme.CandyMint,
                EiraniaTheme.CandyPink, EiraniaTheme.CandyLavender
            };

            BuildWindingDirtPaths(env, zonePos);

            for (int i = 0; i < zonePos.Length; i++)
            {
                Vector3 zp = zonePos[i];
                _adventureRig.AddLandmark(i, letters[i], zp, accents[i], env);
                if (i > 0 && _stumpPrefab != null)
                {
                    GameObject st = Instantiate(_stumpPrefab, env);
                    st.name = "ZoneStump_" + letters[i];
                    st.transform.localPosition = zp + new Vector3(1.1f, 0f, 0.35f);
                    st.transform.localRotation = Quaternion.Euler(0f, i * 54f, 0f);
                    st.transform.localScale = Vector3.one * 0.92f;
                    _adventureRig.RegisterInteractiveProp(st.transform, 1.0f);
                    _totalWorldPropCount++;
                }
            }

            // Outer natural forest border ring (24 trees) + cozy grove trees framing zones B-E (10 trees)
            System.Random rng = new System.Random(202601);
            List<Vector3> extraTrees = new List<Vector3>();
            for (int i = 0; i < 24; i++)
            {
                float ang = i * (Mathf.PI * 2f / 24f) + (float)(rng.NextDouble() * 0.14 - 0.07);
                float r = 22.8f + (float)(rng.NextDouble() * 4.8);
                extraTrees.Add(new Vector3(Mathf.Cos(ang) * r, 0f, Mathf.Sin(ang) * r));
            }
            // Mid-forest decorative grove clusters (kept clear of paths & zone centers)
            Vector3[] groves = new Vector3[]
            {
                new Vector3(-8.5f, 0f, 12.8f), new Vector3(-16.2f, 0f, 11.4f),
                new Vector3(8.2f, 0f, 13.4f),  new Vector3(16.4f, 0f, 11.8f),
                new Vector3(-15.5f, 0f, -6.2f), new Vector3(-8.0f, 0f, -14.2f),
                new Vector3(15.8f, 0f, -5.8f), new Vector3(8.2f, 0f, -13.8f),
                new Vector3(-16.5f, 0f, 1.8f), new Vector3(16.5f, 0f, 2.2f),
                new Vector3(0.0f, 0f, 14.5f),  new Vector3(0.5f, 0f, -13.5f)
            };
            extraTrees.AddRange(groves);

            if (_magicalTreePrefab != null)
            {
                for (int i = 0; i < extraTrees.Count; i++)
                {
                    GameObject t = Instantiate(_magicalTreePrefab, env);
                    t.name = "OuterTree_" + i;
                    t.transform.localPosition = extraTrees[i];
                    t.transform.localRotation = Quaternion.Euler(0f, (float)(rng.NextDouble() * 360.0), 0f);
                    float sc = 0.88f + (float)(rng.NextDouble() * 0.42);
                    t.transform.localScale = Vector3.one * sc;
                    if (i < 16)
                    {
                        AmbientPropMotion sw = t.AddComponent<AmbientPropMotion>();
                        sw.SwayDegrees = 1.0f;
                        sw.SwaySpeed = 0.65f + (i % 4) * 0.1f;
                        sw.PhaseOffset = i * 0.8f;
                    }
                    _adventureRig.RegisterInteractiveProp(t.transform, 1.45f);
                    _totalWorldTreeCount++;
                }
            }

            // Scatter 56 extra LOD grass tufts & 22 mossy rocks across the 48x48m forest
            if (_grassTuftPrefab != null)
            {
                for (int i = 0; i < 56; i++)
                {
                    Vector3 p = PickForestScatterPos(rng, 5.2f, 21.8f, zonePos);
                    GameObject g = Instantiate(_grassTuftPrefab, env);
                    g.name = "OuterGrass_" + i;
                    g.transform.localPosition = p;
                    g.transform.localRotation = Quaternion.Euler(0f, (float)(rng.NextDouble() * 360.0), 0f);
                    g.transform.localScale = Vector3.one * (0.85f + (float)(rng.NextDouble() * 0.55));
                    _totalWorldPropCount++;
                }
            }
            if (_lowRockAPrefab != null || _lowRockBPrefab != null)
            {
                for (int i = 0; i < 22; i++)
                {
                    Vector3 p = PickForestScatterPos(rng, 6.0f, 22.0f, zonePos);
                    GameObject src = (i % 2 == 0) ? (_lowRockAPrefab ?? _lowRockBPrefab) : (_lowRockBPrefab ?? _lowRockAPrefab);
                    GameObject rk = Instantiate(src, env);
                    rk.name = "OuterRock_" + i;
                    rk.transform.localPosition = p;
                    rk.transform.localRotation = Quaternion.Euler(0f, (float)(rng.NextDouble() * 360.0), 0f);
                    rk.transform.localScale = Vector3.one * (0.85f + (float)(rng.NextDouble() * 0.70));
                    _adventureRig.RegisterInteractiveProp(rk.transform, 0.95f);
                    _totalWorldPropCount++;
                }
            }

            // 38 cheerful 3D storybook wildflower blooms & red-capped toadstool mushrooms
            Color[] flowerCols = new Color[]
            {
                new Color(1f, 0.98f, 0.88f), EiraniaTheme.CandyPink,
                EiraniaTheme.SunGold, EiraniaTheme.CandySky, EiraniaTheme.CandyLavender
            };
            for (int i = 0; i < 38; i++)
            {
                Vector3 p = PickForestScatterPos(rng, 3.0f, 20.5f, zonePos);
                if (i % 4 == 0)
                {
                    // Cute storybook red-capped mushroom
                    GameObject stem = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    stem.name = "Mushroom_" + i;
                    stem.transform.SetParent(env, false);
                    stem.transform.localPosition = new Vector3(p.x, 0.11f, p.z);
                    stem.transform.localScale = new Vector3(0.14f, 0.11f, 0.14f);
                    StripCollider(stem);
                    GreyboxAvatarFactory.ApplyColor(stem, new Color(1f, 0.95f, 0.85f));
                    GameObject cap = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    cap.transform.SetParent(stem.transform, false);
                    cap.transform.localPosition = new Vector3(0f, 1.05f, 0f);
                    cap.transform.localScale = new Vector3(2.4f, 1.15f, 2.4f);
                    StripCollider(cap);
                    GreyboxAvatarFactory.ApplyColor(cap, new Color(0.92f, 0.28f, 0.30f));
                }
                else
                {
                    GameObject fl = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    fl.name = "Flower_" + i;
                    fl.transform.SetParent(env, false);
                    fl.transform.localPosition = new Vector3(p.x, 0.10f, p.z);
                    float fs = 0.16f + (float)(rng.NextDouble() * 0.12);
                    fl.transform.localScale = new Vector3(fs, fs * 0.55f, fs);
                    StripCollider(fl);
                    GreyboxAvatarFactory.ApplyColor(fl, flowerCols[i % flowerCols.Length]);
                }
            }
        }

        private static Vector3 PickForestScatterPos(System.Random rng, float minR, float maxR, Vector3[] avoid)
        {
            for (int attempt = 0; attempt < 16; attempt++)
            {
                float ang = (float)(rng.NextDouble() * Mathf.PI * 2.0);
                float r = minR + (float)(rng.NextDouble() * (maxR - minR));
                Vector3 p = new Vector3(Mathf.Cos(ang) * r, 0f, Mathf.Sin(ang) * r);
                bool ok = true;
                for (int k = 0; k < avoid.Length; k++)
                {
                    if ((p - avoid[k]).sqrMagnitude < 2.9f * 2.9f) { ok = false; break; }
                }
                if (ok) return p;
            }
            return new Vector3(minR, 0f, minR);
        }

        private static void BuildWindingDirtPaths(Transform env, Vector3[] zonePos)
        {
            Texture2D tex = Resources.Load<Texture2D>("Textures/T_W01_Dirt_Path");
            if (tex == null) return;
            Sprite disc = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);

            // Single batched flat world-space Canvas at y=0.018m (uses UI/Default — 100% immune to URP shader stripping!)
            GameObject pc = new GameObject("PathCanvas");
            pc.transform.SetParent(env, false);
            pc.transform.localPosition = new Vector3(0f, 0.018f, 0f);
            pc.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            pc.transform.localScale = Vector3.one;
            Canvas cv = pc.AddComponent<Canvas>();
            cv.renderMode = RenderMode.WorldSpace;

            Action<Vector3, float, float> stamp = delegate(Vector3 wp, float diam, float alpha)
            {
                GameObject go = new GameObject("P");
                go.transform.SetParent(pc.transform, false);
                Image img = go.AddComponent<Image>();
                img.sprite = disc;
                img.color = new Color(1f, 0.98f, 0.93f, alpha);
                img.raycastTarget = false;
                RectTransform rt = img.rectTransform;
                rt.sizeDelta = new Vector2(diam, diam);
                rt.localPosition = new Vector3(wp.x, wp.z, 0f);
            };

            // Warm central clearing plaza
            stamp(new Vector3(0f, 0f, 0.4f), 6.2f, 0.72f);

            // Curved footpath splines from central hub (0,0,0) out to zones B, C, D, E (skirting around the 5 hero trees)
            Vector3[] controls = new Vector3[]
            {
                new Vector3(0f, 0f, 0.8f),     // A
                new Vector3(-7.2f, 0f, 1.0f),  // B curve around hero tree (-4.2, 2.2)
                new Vector3(7.4f, 0f, 1.2f),   // C curve around hero tree (4.3, 2.0)
                new Vector3(-6.2f, 0f, -4.5f), // D
                new Vector3(6.4f, 0f, -4.2f)   // E
            };
            Vector3 hub = new Vector3(0f, 0f, 0.2f);
            for (int z = 1; z < zonePos.Length; z++)
            {
                Vector3 end = zonePos[z];
                Vector3 ctrl = controls[z];
                int steps = 11;
                for (int s = 1; s <= steps; s++)
                {
                    float u = (float)s / steps;
                    float omt = 1f - u;
                    Vector3 pt = omt * omt * hub + 2f * omt * u * ctrl + u * u * end;
                    float diam = (s == steps) ? 4.4f : (2.35f + (s % 2) * 0.25f);
                    stamp(pt, diam, (s == steps) ? 0.78f : 0.74f);
                }
            }
        }

        private void HandleLandmarkTriggered(int index)
        {
            if (_ctx != null && _ctx.Audio != null) _ctx.Audio.PlaySuccess();
            if (!_roundStarted)
            {
                StartMiniGameRound();
            }
        }

        private void HandlePlayerStartedWalking()
        {
            if (_clearingPanel != null && _clearingPanel.activeSelf)
            {
                _clearingPanel.SetActive(false);
            }
        }

        private void HandlePropTapped()
        {
            if (_ctx != null && _ctx.Audio != null) _ctx.Audio.PlayTap();
        }

        private void SyncDiscoveredLettersFromMastery()
        {
            if (_ctx == null) return;
            string[] ids = new string[] { "LF.ALPHA.A", "LF.ALPHA.B", "LF.ALPHA.C", "LF.ALPHA.D", "LF.ALPHA.E" };
            IList<SkillMasteryRecord> allM = _ctx.Repository.GetAllMastery(_ctx.ActiveChildId);
            for (int i = 0; i < 5; i++)
            {
                bool known = _discoveredLetters[i];
                for (int k = 0; k < allM.Count; k++)
                {
                    if (string.Equals(allM[k].SkillId, ids[i], StringComparison.Ordinal) && allM[k].Status == MasteryStatus.MASTERED)
                    {
                        known = true;
                        break;
                    }
                }
                _discoveredLetters[i] = known;
                if (_adventureRig != null) _adventureRig.SetLandmarkDiscovered(i, known);
                if (_trackerBadges[i] != null)
                {
                    _trackerBadges[i].color = known ? EiraniaTheme.SunGold : new Color(1f, 0.99f, 0.95f, 0.92f);
                }
            }
        }

        private void RebuildAvatar()
        {
            if (_playerMover == null)
            {
                _playerMover = new GameObject("PlayerMover");
                _playerMover.transform.position = new Vector3(-1.65f, 0f, -0.35f);
                _playerMover.transform.rotation = Quaternion.Euler(0f, 158f, 0f);
            }
            if (_avatarInstance != null) Destroy(_avatarInstance);
            // Spawn avatar at localPosition zero inside _playerMover so frozen CharacterAnimatorDriver
            // hops/bounces locally without locking world locomotion across the 48x48m forest.
            _avatarView = GreyboxAvatarFactory.CreateView(_ctx.GetActiveProfile().ActiveAvatarKey, _playerMover.transform, Vector3.zero);
            Component comp = _avatarView as Component;
            _avatarInstance = comp != null ? comp.gameObject : null;
            _avatarLipSync = comp != null ? comp.GetComponent<LipSyncDriver>() : null;
            if (_adventureRig != null)
            {
                _adventureRig.UpdateAvatarReference(_playerMover.transform, _avatarView);
            }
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

            // Compact top-center A-E discovery tracker badges + bottom-right compass button (for free exploration)
            _exploreHudRoot = new GameObject("ExploreHud");
            _exploreHudRoot.transform.SetParent(safe, false);
            RectTransform ehRt = _exploreHudRoot.AddComponent<RectTransform>();
            UiFactory.StretchFull(ehRt);

            GameObject trackRow = new GameObject("LetterTracker");
            trackRow.transform.SetParent(_exploreHudRoot.transform, false);
            RectTransform trRt = trackRow.AddComponent<RectTransform>();
            UiFactory.SetAnchors(trRt, 0.34f, 0.79f, 0.66f, 0.865f);
            HorizontalLayoutGroup th = trackRow.AddComponent<HorizontalLayoutGroup>();
            th.spacing = 12f;
            th.childAlignment = TextAnchor.MiddleCenter;
            th.childControlWidth = false;
            th.childControlHeight = false;
            string[] trLetters = new string[] { "A", "B", "C", "D", "E" };
            for (int i = 0; i < 5; i++)
            {
                int idx = i;
                Image bImg = new GameObject("Badge_" + trLetters[i]).AddComponent<Image>();
                bImg.transform.SetParent(trackRow.transform, false);
                bImg.sprite = UiFactory.CircleSprite;
                bImg.color = new Color(1f, 0.99f, 0.95f, 0.92f);
                bImg.rectTransform.sizeDelta = new Vector2(66f, 66f);
                Outline bol = bImg.gameObject.AddComponent<Outline>();
                bol.effectColor = EiraniaTheme.SunGold;
                bol.effectDistance = new Vector2(2.5f, -2.5f);
                Button bb = bImg.gameObject.AddComponent<Button>();
                bb.targetGraphic = bImg;
                bImg.gameObject.AddComponent<UiSpringBounce>();
                DebouncedClick bdc = bImg.gameObject.AddComponent<DebouncedClick>();
                bdc.Bind(bb, delegate { if (_adventureRig != null) _adventureRig.GuideToLandmark(idx); }, 0.25f);
                Text bt = UiFactory.CreateText(bImg.transform, "Glyph", trLetters[i], 34, EiraniaTheme.DeepNavy, TextAnchor.MiddleCenter, FontStyle.Bold);
                bt.font = UiFactory.BlackFont;
                bt.fontStyle = FontStyle.Normal;
                UiFactory.StretchFull(bt.rectTransform);
                _trackerBadges[i] = bImg;
            }

            Sprite compassSpr = UiFactory.LoadIconSprite("ICO_COMPASS");
            Text dummyCompass;
            Button compassBtn = UiFactory.CreateButton(_exploreHudRoot.transform, "CompassGuideBtn", string.Empty, EiraniaTheme.CandyLemon, EiraniaTheme.DeepNavy,
                delegate
                {
                    if (_adventureRig == null) return;
                    int next = _adventureRig.GetNearestUndiscoveredIndex();
                    if (next < 0) next = 0;
                    _adventureRig.GuideToLandmark(next);
                }, out dummyCompass, 20);
            UiFactory.SetAnchors(compassBtn.GetComponent<RectTransform>(), 0.895f, 0.045f, 0.97f, 0.175f);
            if (compassSpr != null)
            {
                Image ci = new GameObject("Icon").AddComponent<Image>();
                ci.transform.SetParent(compassBtn.transform, false);
                ci.sprite = compassSpr;
                ci.preserveAspect = true;
                ci.raycastTarget = false;
                UiFactory.StretchFull(ci.rectTransform, 14f, 14f);
            }
            _compassBtnGo = compassBtn.gameObject;

            BuildClearingPanel(safe);
            BuildMiniGamePanel(safe);
            BuildCelebrationPanel(safe);
        }

        private void BuildClearingPanel(RectTransform safe)
        {
            // Sleek compact lower bar so 75% of the screen showcases the wide 48x48m sunlit forest immediately!
            Image panel = UiFactory.CreateStoryCard(safe, "ClearingPanel", new Color(1f, 0.99f, 0.96f, 0.94f), EiraniaTheme.SunGold, 10f);
            UiFactory.SetAnchors(panel.rectTransform, 0.21f, 0.03f, 0.79f, 0.245f);
            _clearingPanel = panel.gameObject;

            VerticalLayoutGroup vlg = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(32, 32, 16, 16);
            vlg.spacing = 10f;
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            _welcomeText = UiFactory.CreateText(panel.transform, "Welcome", string.Empty, 30, EiraniaTheme.DeepNavy, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.EnsureLayout(_welcomeText.gameObject, 66f);

            Button startBtn = UiFactory.CreateButton(panel.transform, "StartMiniGame", string.Empty, EiraniaTheme.SunGold, EiraniaTheme.DeepNavy,
                StartMiniGameRound, out _startBtnText, 36);
            UiFactory.EnsureLayout(startBtn.gameObject, 92f);
            UiPulse pulse = startBtn.gameObject.AddComponent<UiPulse>();
            pulse.Amplitude = 0.026f;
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
            _letterCardImage = letterCard;
            letterCard.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -3.5f);
            UiPulse lp = letterCard.gameObject.AddComponent<UiPulse>();
            lp.Amplitude = 0.03f;
            lp.Speed = 2.2f;
            UiFactory.EnsureLayout(letterCard.gameObject, 178f, 224f);
            _bigLetterText = UiFactory.CreateText(letterCard.transform, "BigLetter", string.Empty, 128, EiraniaTheme.DeepNavy, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.StretchFull(_bigLetterText.rectTransform, 8f, 4f);

            // Adorable storybook object sticker right next to LetterCard (for pre-readers aged 2-4!)
            _promptObjectIcon = new GameObject("PromptObjectIcon").AddComponent<Image>();
            _promptObjectIcon.transform.SetParent(heroRow.transform, false);
            _promptObjectIcon.preserveAspect = true;
            _promptObjectIcon.raycastTarget = false;
            UiFactory.EnsureLayout(_promptObjectIcon.gameObject, 156f, 156f);
            _promptObjectIcon.gameObject.SetActive(false);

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
            Sprite spk = UiFactory.LoadIconSprite("ICO_SPEAKER");
            if (spk != null)
            {
                Image si = new GameObject("SpeakerIcon").AddComponent<Image>();
                si.transform.SetParent(replayBtn.transform, false);
                si.sprite = spk;
                si.preserveAspect = true;
                si.raycastTarget = false;
                si.rectTransform.anchorMin = new Vector2(0.05f, 0.18f);
                si.rectTransform.anchorMax = new Vector2(0.19f, 0.82f);
                si.rectTransform.offsetMin = Vector2.zero;
                si.rectTransform.offsetMax = Vector2.zero;
            }

            // Keep internal debug text object for compatibility, hidden from children aged 2-7
            _audioStubText = UiFactory.CreateText(audioCol.transform, "AudioStub", string.Empty, 14, EiraniaTheme.MutedSlate, TextAnchor.MiddleCenter);
            _audioStubText.gameObject.SetActive(false);

            _promptSubtitleText = UiFactory.CreateText(panel.transform, "PromptSubtitle", string.Empty, 40, EiraniaTheme.DeepNavy, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.EnsureLayout(_promptSubtitleText.gameObject, 70f);

            _bilingualBridgePill = UiFactory.CreatePillBadge(panel.transform, "BilingualBridge", EiraniaTheme.CandyLemon);
            UiFactory.EnsureLayout(_bilingualBridgePill.gameObject, 56f);
            _bridgeObjectIcon = new GameObject("BridgeIcon").AddComponent<Image>();
            _bridgeObjectIcon.transform.SetParent(_bilingualBridgePill.transform, false);
            _bridgeObjectIcon.preserveAspect = true;
            _bridgeObjectIcon.raycastTarget = false;
            _bridgeObjectIcon.rectTransform.anchorMin = new Vector2(0.015f, 0.08f);
            _bridgeObjectIcon.rectTransform.anchorMax = new Vector2(0.075f, 0.92f);
            _bridgeObjectIcon.rectTransform.offsetMin = Vector2.zero;
            _bridgeObjectIcon.rectTransform.offsetMax = Vector2.zero;
            _bridgeObjectIcon.gameObject.SetActive(false);
            _bilingualBridgeText = UiFactory.CreateText(_bilingualBridgePill.transform, "Text", string.Empty, 26, EiraniaTheme.DeepNavy, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.StretchFull(_bilingualBridgeText.rectTransform, 64f, 4f);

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

                // Optional top-centered visual object sticker for LetterObjectMatch (kids 2-4 who can't read yet!)
                Image cIco = new GameObject("ObjIcon").AddComponent<Image>();
                cIco.transform.SetParent(btn.transform, false);
                cIco.preserveAspect = true;
                cIco.raycastTarget = false;
                cIco.rectTransform.anchorMin = new Vector2(0.24f, 0.34f);
                cIco.rectTransform.anchorMax = new Vector2(0.76f, 0.92f);
                cIco.rectTransform.offsetMin = Vector2.zero;
                cIco.rectTransform.offsetMax = Vector2.zero;
                cIco.gameObject.SetActive(false);
                _choiceIcons[i] = cIco;

                // Drag-and-drop choice card straight onto LetterCard (in addition to normal tap!)
                UiDragChoice drag = btn.gameObject.AddComponent<UiDragChoice>();
                drag.DropTarget = letterCard.rectTransform;
                drag.OnDroppedOnTarget = delegate { SubmitChoiceIndex(idx); };
                drag.OnHoverTargetChanged = HandleDropTargetHover;
                _choiceDrags[i] = drag;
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
            if (_exploreHudRoot != null) _exploreHudRoot.SetActive(true);
            if (_adventureRig != null) _adventureRig.ExplorationEnabled = true;
            SyncDiscoveredLettersFromMastery();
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
            if (_exploreHudRoot != null) _exploreHudRoot.SetActive(false);
            if (_adventureRig != null) _adventureRig.ExplorationEnabled = false;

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

            Sprite promptSpr = ResolveObjectIconSprite(prompt.PromptAnchorWord)
                ?? ResolveObjectIconSprite(prompt.BilingualIndonesianWord)
                ?? ResolveObjectIconSprite(prompt.BilingualEnglishWord);
            if (_promptObjectIcon != null)
            {
                bool choicesAreWords = prompt.Choices != null && prompt.Choices.Length > 0 && prompt.Choices[0].Length > 2;
                // Show storybook picture sticker beside the letter when it won't spoil word-icon choices or pure phonics
                bool showHeroIcon = promptSpr != null && prompt.ChallengeType != LetterChallengeType.PhonicsSoundMatch
                    && !(prompt.ChallengeType == LetterChallengeType.LetterObjectMatch && choicesAreWords);
                _promptObjectIcon.sprite = promptSpr;
                _promptObjectIcon.gameObject.SetActive(showHeroIcon);
            }
            if (_bridgeObjectIcon != null)
            {
                bool showBridgeIcon = hasBridge && promptSpr != null;
                _bridgeObjectIcon.sprite = promptSpr;
                _bridgeObjectIcon.gameObject.SetActive(showBridgeIcon);
            }
            HandleDropTargetHover(false);

            Color[] choicePalette = new Color[] { EiraniaTheme.CandySky, EiraniaTheme.CandyPeach, EiraniaTheme.CandyMint };
            for (int i = 0; i < 3; i++)
            {
                bool active = i < prompt.Choices.Length;
                _choiceButtons[i].gameObject.SetActive(active);
                if (_choiceDrags[i] != null) _choiceDrags[i].ResetOrigin();
                if (!active) continue;
                _choiceLabels[i].text = prompt.Choices[i];
                Sprite cSpr = (prompt.ChallengeType == LetterChallengeType.LetterObjectMatch)
                    ? ResolveObjectIconSprite(prompt.Choices[i])
                    : null;
                if (_choiceIcons[i] != null)
                {
                    _choiceIcons[i].sprite = cSpr;
                    _choiceIcons[i].gameObject.SetActive(cSpr != null);
                }
                if (cSpr != null)
                {
                    _choiceLabels[i].fontSize = 34;
                    _choiceLabels[i].rectTransform.anchorMin = new Vector2(0f, 0.04f);
                    _choiceLabels[i].rectTransform.anchorMax = new Vector2(1f, 0.36f);
                    _choiceLabels[i].rectTransform.offsetMin = new Vector2(10f, 0f);
                    _choiceLabels[i].rectTransform.offsetMax = new Vector2(-10f, 0f);
                }
                else
                {
                    _choiceLabels[i].fontSize = prompt.Choices[i].Length > 2 ? 42 : 84;
                    UiFactory.StretchFull(_choiceLabels[i].rectTransform, 14f, 8f);
                }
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
                MarkSkillDiscovered(prompt.SkillId);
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
            if (_exploreHudRoot != null) _exploreHudRoot.SetActive(false);
            if (_adventureRig != null)
            {
                _adventureRig.ExplorationEnabled = false;
                _adventureRig.SetCooldown(1.5f);
            }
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

        private void HandleDropTargetHover(bool hovering)
        {
            if (_letterCardImage == null) return;
            _letterCardImage.color = hovering ? EiraniaTheme.MeadowGreen : EiraniaTheme.CandyLemon;
        }

        private void MarkSkillDiscovered(string skillId)
        {
            string[] ids = new string[] { "LF.ALPHA.A", "LF.ALPHA.B", "LF.ALPHA.C", "LF.ALPHA.D", "LF.ALPHA.E" };
            for (int i = 0; i < ids.Length; i++)
            {
                if (string.Equals(skillId, ids[i], StringComparison.OrdinalIgnoreCase))
                {
                    _discoveredLetters[i] = true;
                    if (_adventureRig != null) _adventureRig.SetLandmarkDiscovered(i, true);
                    if (_trackerBadges[i] != null) _trackerBadges[i].color = EiraniaTheme.SunGold;
                    break;
                }
            }
        }

        private static readonly Dictionary<string, string> _wordToIconAsset = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "OBJ_APPLE", "OBJ_APPLE" }, { "Apel", "OBJ_APPLE" }, { "Apple", "OBJ_APPLE" },
            { "OBJ_BALL", "OBJ_BALL" },   { "Bola", "OBJ_BALL" },  { "Ball", "OBJ_BALL" },
            { "OBJ_CUP", "OBJ_CUP" },     { "Cangkir", "OBJ_CUP" }, { "Cup", "OBJ_CUP" },
            { "OBJ_LEAF", "OBJ_LEAF" },   { "Daun", "OBJ_LEAF" },  { "Leaf", "OBJ_LEAF" },
            { "OBJ_BUCKET", "OBJ_BUCKET" }, { "Ember", "OBJ_BUCKET" }, { "Bucket", "OBJ_BUCKET" },
            { "OBJ_CAT", "OBJ_CAT" },     { "Kucing", "OBJ_CAT" }, { "Cat", "OBJ_CAT" },
            { "OBJ_DUCK", "OBJ_DUCK" },   { "Bebek", "OBJ_DUCK" }, { "Duck", "OBJ_DUCK" },
            { "OBJ_EGG", "OBJ_EGG" },     { "Telur", "OBJ_EGG" },  { "Egg", "OBJ_EGG" }
        };

        private static Sprite ResolveObjectIconSprite(string wordOrId)
        {
            if (string.IsNullOrEmpty(wordOrId)) return null;
            string asset;
            if (_wordToIconAsset.TryGetValue(wordOrId.Trim(), out asset))
            {
                return UiFactory.LoadIconSprite(asset);
            }
            return null;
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

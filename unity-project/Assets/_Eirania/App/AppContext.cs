using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Eirania.Core;
using Eirania.Learning;
using Eirania.Localization;
using Eirania.Storage;
using Eirania.Storage.Unity;
using Eirania.UI;
using Eirania.Worlds.W01;
using UnityEngine;

namespace Eirania.App
{
    /// <summary>
    /// Persistent DontDestroyOnLoad service container wiring all M1/M2 modules.
    /// Any scene may call EnsureInitialized() so individual scenes can run directly in Editor Play Mode.
    /// </summary>
    public sealed class AppContext : MonoBehaviour
    {
        public const string DefaultChildId = "CHILD_DEFAULT";

        private static string _pendingOverrideStorageDir;

        public static AppContext Instance { get; private set; }

        public ILocalizationService Localization { get; private set; }
        public IProgressRepository Repository { get; private set; }
        public string StorageBackendName { get; private set; }
        public string StoragePath { get; private set; }
        public AdaptiveLearningEngine LearningEngine { get; private set; }
        public ParentGateService ParentGate { get; private set; }
        public GameFlowStateMachine Flow { get; private set; }
        public LetterForestMiniGameController LetterForest { get; private set; }
        public AudioVoStub Audio { get; private set; }
        public IVoiceOverService VoiceOver { get { return Audio; } }

        public string ActiveChildId { get; private set; }
        public string ReturnSceneName { get; set; }
        public bool IsInitialized { get; private set; }
        public float TodayPlaySeconds { get; private set; }

        private float _playFlushAccum;
        private string _playPrefKey = string.Empty;

        public event Action OnStateChanged;

        public static AppContext EnsureInitialized(string overrideStorageDir = null)
        {
            if (Instance != null && Instance.IsInitialized) return Instance;

            GameObject go = new GameObject("EiraniaAppContext");
            if (Application.isPlaying) DontDestroyOnLoad(go);
            _pendingOverrideStorageDir = overrideStorageDir;
            AppContext ctx;
            try
            {
                ctx = go.AddComponent<AppContext>();
            }
            finally
            {
                _pendingOverrideStorageDir = null;
            }
            if (!ctx.IsInitialized) ctx.Initialize(overrideStorageDir);
            return ctx;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            if (Application.isPlaying) DontDestroyOnLoad(gameObject);
            if (!IsInitialized) Initialize(_pendingOverrideStorageDir);
        }

        public void Initialize(string overrideStorageDir)
        {
            if (IsInitialized) return;
            Instance = this;
            ReturnSceneName = EiraniaSceneNames.MainMenu;

            JsonLocalizationService loc = new JsonLocalizationService();
            LoadLocalizationFromResources(loc);
            Localization = loc;

            string storageDir = string.IsNullOrEmpty(overrideStorageDir)
                ? Path.Combine(Application.persistentDataPath, "eirania_data")
                : overrideStorageDir;
            string schemaSql = TryLoadSchemaSql();
            RepositoryCreationResult created = ProgressRepositoryFactory.Create(storageDir, schemaSql);
            Repository = created.Repository;
            StorageBackendName = created.BackendName;
            StoragePath = created.StoragePath;

            LearningEngine = new AdaptiveLearningEngine();
            ParentGate = new ParentGateService();
            Flow = new GameFlowStateMachine();
            LetterForest = new LetterForestMiniGameController(Repository, LearningEngine, Localization);

            Audio = GetComponent<AudioVoStub>();
            if (Audio == null) Audio = gameObject.AddComponent<AudioVoStub>();
            Audio.LoadVolumesFromPrefs();
            DebouncedClick.OnAnyButtonClicked = Audio.PlayTap;

            EnsureDefaultProfile();
            ChildProfile active = GetActiveProfile();
            Flow.SelectCharacter(active.ActiveAvatarKey);

            IsInitialized = true;
            Debug.Log("[EIRANIA] Initialized AppContext. Storage=" + StorageBackendName + " Path=" + StoragePath + " ActiveChild=" + ActiveChildId);
        }

        private void EnsureDefaultProfile()
        {
            IList<ChildProfile> all = Repository.GetAllProfiles();
            if (all.Count > 0)
            {
                ActiveChildId = all[0].ChildId;
                return;
            }

            string defaultNick = Localization.Get("id-ID", "parent_dash.default_profile_name");
            ChildProfile profile = new ChildProfile
            {
                ChildId = DefaultChildId,
                Nickname = defaultNick,
                ActiveAvatarKey = CharacterRoster.Girl02,
                Tier = AgeTier.TIER_B,
                LanguageMode = LanguageMode.BILINGUAL,
                UiLocale = "id-ID",
                DailyLimitMinutes = 30,
                EffortStars = 0
            };
            Repository.SaveProfile(profile);
            SeedOptionalSuggestedNames(DefaultChildId);
            ActiveChildId = DefaultChildId;
        }

        public void SeedOptionalSuggestedNames(string childId)
        {
            string now = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);
            IReadOnlyList<CharacterDefinition> roster = CharacterRoster.All;
            IDictionary<string, CustomCharacterNameEntry> existing = Repository.GetCustomCharacterNames(childId);
            for (int i = 0; i < roster.Count; i++)
            {
                string cid = roster[i].CharacterId;
                if (!existing.ContainsKey(cid))
                {
                    Repository.SetCustomCharacterName(childId, cid, string.Empty, true, now);
                }
            }
        }

        public ChildProfile GetActiveProfile()
        {
            ChildProfile p = Repository.GetProfile(ActiveChildId);
            if (p == null)
            {
                EnsureDefaultProfile();
                p = Repository.GetProfile(ActiveChildId);
            }
            return p;
        }

        public void SwitchActiveProfile(string childId)
        {
            ChildProfile p = Repository.GetProfile(childId);
            if (p == null) return;
            ActiveChildId = p.ChildId;
            Flow.SelectCharacter(p.ActiveAvatarKey);
            NotifyStateChanged();
        }

        public ChildProfile CreateAdditionalProfile()
        {
            IList<ChildProfile> all = Repository.GetAllProfiles();
            int nextIndex = all.Count + 1;
            string newId = "CHILD_" + nextIndex.ToString(CultureInfo.InvariantCulture) + "_" + DateTime.UtcNow.Ticks.ToString(CultureInfo.InvariantCulture).Substring(10);
            Dictionary<string, string> tokens = new Dictionary<string, string>();
            tokens["index"] = nextIndex.ToString(CultureInfo.InvariantCulture);
            string nick = Localization.Format(GetPrimaryLocale(), "parent_dash.new_profile_prefix", tokens);

            ChildProfile p = new ChildProfile
            {
                ChildId = newId,
                Nickname = nick,
                ActiveAvatarKey = CharacterRoster.Boy01,
                Tier = AgeTier.TIER_B,
                LanguageMode = LanguageMode.BILINGUAL,
                UiLocale = "id-ID",
                DailyLimitMinutes = 30,
                EffortStars = 0
            };
            Repository.SaveProfile(p);
            SeedOptionalSuggestedNames(newId);
            ActiveChildId = newId;
            Flow.SelectCharacter(p.ActiveAvatarKey);
            NotifyStateChanged();
            return p;
        }

        public string GetPrimaryLocale()
        {
            ChildProfile p = GetActiveProfile();
            return Localization.ResolvePrimaryLocale(p.UiLocale, p.LanguageMode);
        }

        public string L(string key)
        {
            string raw = Localization.Get(GetPrimaryLocale(), key);
            return BindNames(raw);
        }

        public string LF(string key, IDictionary<string, string> tokens)
        {
            string raw = Localization.Format(GetPrimaryLocale(), key, tokens);
            return BindNames(raw);
        }

        public string BindNames(string template)
        {
            if (string.IsNullOrEmpty(template)) return string.Empty;
            ChildProfile p = GetActiveProfile();
            IDictionary<string, CustomCharacterNameEntry> names = Repository.GetCustomCharacterNames(p.ChildId);
            return CharacterDisplayNameResolver.FormatTemplate(template, p.ActiveAvatarKey, names, GetPrimaryLocale());
        }

        public string ResolveCharacterName(string characterId)
        {
            ChildProfile p = GetActiveProfile();
            IDictionary<string, CustomCharacterNameEntry> names = Repository.GetCustomCharacterNames(p.ChildId);
            CustomCharacterNameEntry entry;
            names.TryGetValue(characterId, out entry);
            return CharacterDisplayNameResolver.Resolve(characterId, entry, GetPrimaryLocale());
        }

        public void SetLanguageMode(LanguageMode mode)
        {
            ChildProfile p = GetActiveProfile();
            string targetLocale = (mode == LanguageMode.EN_ONLY) ? "en-US" : "id-ID";
            Repository.SetLanguageSettings(p.ChildId, targetLocale, mode);
            NotifyStateChanged();
        }

        public void SetActiveCharacter(string characterId)
        {
            if (!CharacterRoster.IsValidCharacterId(characterId)) return;
            ChildProfile p = GetActiveProfile();
            p.ActiveAvatarKey = characterId;
            Repository.SaveProfile(p);
            Flow.SelectCharacter(characterId);
            NotifyStateChanged();
        }

        public void NotifyStateChanged()
        {
            if (OnStateChanged != null) OnStateChanged();
        }

        public static string FormatPlayDuration(float seconds)
        {
            int total = Mathf.Max(0, Mathf.FloorToInt(seconds));
            int mins = total / 60;
            int secs = total % 60;
            return mins.ToString("00", CultureInfo.InvariantCulture) + ":" + secs.ToString("00", CultureInfo.InvariantCulture);
        }

        public void RefreshTodayPlaySeconds()
        {
            string cid = string.IsNullOrEmpty(ActiveChildId) ? DefaultChildId : ActiveChildId;
            string day = DateTime.Now.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
            _playPrefKey = "eirania_playsec_" + cid + "_" + day;
            TodayPlaySeconds = Mathf.Max(0f, PlayerPrefs.GetFloat(_playPrefKey, 0f));
            _playFlushAccum = 0f;
        }

        private void FlushPlaySeconds()
        {
            if (string.IsNullOrEmpty(_playPrefKey) || !IsInitialized) return;
            PlayerPrefs.SetFloat(_playPrefKey, TodayPlaySeconds);
        }

        private void Update()
        {
            if (!IsInitialized || !Application.isPlaying) return;
            string cid = string.IsNullOrEmpty(ActiveChildId) ? DefaultChildId : ActiveChildId;
            string expectedKey = "eirania_playsec_" + cid + "_" + DateTime.Now.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
            if (!string.Equals(_playPrefKey, expectedKey, StringComparison.Ordinal))
            {
                FlushPlaySeconds();
                _playPrefKey = expectedKey;
                TodayPlaySeconds = Mathf.Max(0f, PlayerPrefs.GetFloat(_playPrefKey, 0f));
            }
            float dt = Mathf.Clamp(Time.unscaledDeltaTime, 0f, 1.0f);
            TodayPlaySeconds += dt;
            _playFlushAccum += dt;
            if (_playFlushAccum >= 10f)
            {
                _playFlushAccum = 0f;
                FlushPlaySeconds();
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) { FlushPlaySeconds(); PlayerPrefs.Save(); }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                FlushPlaySeconds();
                IDisposable disp = Repository as IDisposable;
                if (disp != null) disp.Dispose();
                Instance = null;
            }
        }

        private static void LoadLocalizationFromResources(JsonLocalizationService loc)
        {
            string[] locales = new string[] { "id-ID", "en-US" };
            int loadedCount = 0;
            for (int i = 0; i < locales.Length; i++)
            {
                string locale = locales[i];
                TextAsset ui = Resources.Load<TextAsset>("Localization/" + locale + "/UI");
                if (ui != null) { loc.LoadStringTableJson(locale, ui.text); loadedCount++; }
                TextAsset inst = Resources.Load<TextAsset>("Localization/" + locale + "/Instructions");
                if (inst != null) { loc.LoadStringTableJson(locale, inst.text); loadedCount++; }
                TextAsset lc = Resources.Load<TextAsset>("Localization/" + locale + "/LearningContent");
                if (lc != null) { loc.LoadLearningContentJson(locale, lc.text); loadedCount++; }
            }

            if (loadedCount == 0)
            {
                string repoRoot = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Localization"));
                if (Directory.Exists(repoRoot))
                {
                    loc.LoadFromDirectory(repoRoot);
                }
            }
        }

        private static string TryLoadSchemaSql()
        {
            string editorSchema = Path.Combine(Application.dataPath, "_Eirania", "Storage", "Schema", "001_initial_schema.sql");
            if (File.Exists(editorSchema))
            {
                return File.ReadAllText(editorSchema);
            }
            return ProgressRepositoryFactory.EmbeddedSchema001;
        }
    }
}

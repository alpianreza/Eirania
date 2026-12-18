using System;
using System.Collections.Generic;
using System.IO;
using Eirania.Core;
using UnityEngine;

namespace Eirania.App
{
    /// <summary>
    /// M4 offline-first audio &amp; voice-over service implementing IVoiceOverService.
    /// Keeps full M2/M3 API compatibility while playing real offline OGG clips from
    /// Resources/Audio/{VO,BGM,SFX}, exposing 30 fps viseme JSON sidecars from
    /// Resources/Audio/Visemes/, queuing structured bilingual bridges, and smoothly
    /// ducking looping BGM while VO is active. Zero live online TTS.
    /// </summary>
    public sealed class AudioVoStub : MonoBehaviour, IVoiceOverService
    {
        private AudioSource _voSource;
        private AudioSource _sfxSource;
        private AudioSource _bgmSource;
        private AudioSource _ambSource;

        private AudioClip _sfxTap;
        private AudioClip _sfxPrompt;
        private AudioClip _sfxSuccess;
        private AudioClip _sfxGentle;
        private AudioClip _sfxCelebrate;
        private AudioClip _bgmW01;
        private AudioClip _ambW01;

        private readonly Dictionary<string, AudioClip> _voCache = new Dictionary<string, AudioClip>(StringComparer.OrdinalIgnoreCase);
        private float _voiceEndTime = -1f;
        private string _queuedSecondaryKey = string.Empty;
        private float _secondaryStartTime = -1f;
        private bool _isSpeaking;

        private float _masterVol = 1.0f;
        private float _voVol = 0.95f;
        private float _sfxVol = 0.65f;
        private float _bgmVol = 0.30f;
        private float _bgmDuckFactor = 1.0f;

        public string LastPlayedClipKey { get; private set; }
        public string LastSecondaryClipKey { get; private set; }
        public bool LastUsedOfflineClip { get; private set; }
        public int LoadedVoClipCount { get { return _voCache.Count; } }
        public bool IsBgmPlaying { get { return _bgmSource != null && _bgmSource.isPlaying; } }

        public event Action<string, float> OnVoiceStarted;
        public event Action OnVoiceEnded;

        private void Awake()
        {
            LastPlayedClipKey = string.Empty;
            LastSecondaryClipKey = string.Empty;

            _voSource = GetComponent<AudioSource>();
            if (_voSource == null) _voSource = gameObject.AddComponent<AudioSource>();
            ConfigureSource(_voSource, false);

            _sfxSource = gameObject.AddComponent<AudioSource>();
            ConfigureSource(_sfxSource, false);

            _bgmSource = gameObject.AddComponent<AudioSource>();
            ConfigureSource(_bgmSource, true);

            _ambSource = gameObject.AddComponent<AudioSource>();
            ConfigureSource(_ambSource, true);

            if (Application.isPlaying)
            {
                _sfxTap = Resources.Load<AudioClip>("Audio/SFX/sfx_tap") ?? CreateToneClip("TapChime", 680f, 0.08f);
                _sfxPrompt = Resources.Load<AudioClip>("Audio/SFX/sfx_prompt") ?? CreateToneClip("PromptChime", 523.25f, 0.14f);
                _sfxSuccess = Resources.Load<AudioClip>("Audio/SFX/sfx_success") ?? CreateToneClip("SuccessChime", 659.25f, 0.22f);
                _sfxGentle = Resources.Load<AudioClip>("Audio/SFX/sfx_gentle_retry") ?? CreateToneClip("GentleChime", 392.00f, 0.16f);
                _sfxCelebrate = Resources.Load<AudioClip>("Audio/SFX/sfx_celebrate") ?? CreateToneClip("CelebrateChime", 783.99f, 0.45f);
                _bgmW01 = Resources.Load<AudioClip>("Audio/BGM/bgm_w01_letter_forest");
                _ambW01 = Resources.Load<AudioClip>("Audio/BGM/amb_w01_forest_breeze");
            }
            ApplyVolumes();
        }

        private static void ConfigureSource(AudioSource src, bool loop)
        {
            src.playOnAwake = false;
            src.loop = loop;
            src.spatialBlend = 0f;
        }

        public void SetVolumes(float master, float vo, float bgm, float sfx, bool persist = true)
        {
            _masterVol = Mathf.Clamp01(master);
            _voVol = Mathf.Clamp01(vo);
            _bgmVol = Mathf.Clamp01(bgm);
            _sfxVol = Mathf.Clamp01(sfx);
            if (persist)
            {
                PlayerPrefs.SetFloat("eirania_vol_master", _masterVol);
                PlayerPrefs.SetFloat("eirania_vol_vo", _voVol);
                PlayerPrefs.SetFloat("eirania_vol_bgm", _bgmVol);
                PlayerPrefs.SetFloat("eirania_vol_sfx", _sfxVol);
            }
            ApplyVolumes();
        }

        public void LoadVolumesFromPrefs()
        {
            _masterVol = Mathf.Clamp01(PlayerPrefs.GetFloat("eirania_vol_master", 1.0f));
            _voVol = Mathf.Clamp01(PlayerPrefs.GetFloat("eirania_vol_vo", 0.95f));
            _bgmVol = Mathf.Clamp01(PlayerPrefs.GetFloat("eirania_vol_bgm", 0.30f));
            _sfxVol = Mathf.Clamp01(PlayerPrefs.GetFloat("eirania_vol_sfx", 0.65f));
            ApplyVolumes();
        }

        public void GetVolumes(out float master, out float vo, out float bgm, out float sfx)
        {
            master = _masterVol;
            vo = _voVol;
            bgm = _bgmVol;
            sfx = _sfxVol;
        }

        private void ApplyVolumes()
        {
            if (_voSource != null) _voSource.volume = _masterVol * _voVol;
            if (_sfxSource != null) _sfxSource.volume = _masterVol * _sfxVol;
            if (_bgmSource != null) _bgmSource.volume = _masterVol * _bgmVol * _bgmDuckFactor;
            if (_ambSource != null) _ambSource.volume = _masterVol * _bgmVol * 0.65f * Mathf.Lerp(0.55f, 1.0f, _bgmDuckFactor);
        }

        public void StartBgm()
        {
            if (_bgmSource != null && _bgmW01 != null)
            {
                if (_bgmSource.clip != _bgmW01) _bgmSource.clip = _bgmW01;
                if (!_bgmSource.isPlaying) _bgmSource.Play();
            }
            if (_ambSource != null && _ambW01 != null)
            {
                if (_ambSource.clip != _ambW01) _ambSource.clip = _ambW01;
                if (!_ambSource.isPlaying) _ambSource.Play();
            }
            ApplyVolumes();
        }

        public void StopBgm()
        {
            if (_bgmSource != null && _bgmSource.isPlaying) _bgmSource.Stop();
            if (_ambSource != null && _ambSource.isPlaying) _ambSource.Stop();
        }

        public AudioClip LoadOfflineVoClip(string clipKey)
        {
            if (string.IsNullOrEmpty(clipKey)) return null;
            string resPath = ToVoResourcePath(clipKey);
            AudioClip cached;
            if (_voCache.TryGetValue(resPath, out cached)) return cached;
            AudioClip loaded = Resources.Load<AudioClip>(resPath);
            if (loaded != null) _voCache[resPath] = loaded;
            return loaded;
        }

        public string GetVisemeTimelineJson(string clipKey)
        {
            if (string.IsNullOrEmpty(clipKey)) return null;
            string noExt = StripAudioExt(clipKey.Replace('\\', '/').TrimStart('/'));
            TextAsset ta = Resources.Load<TextAsset>("Audio/Visemes/" + noExt + ".viseme");
            return ta != null ? ta.text : null;
        }

        public void PlayVo(string primaryClipKey, string secondaryEnglishClipKey = "")
        {
            LastPlayedClipKey = primaryClipKey ?? string.Empty;
            LastSecondaryClipKey = secondaryEnglishClipKey ?? string.Empty;
            _queuedSecondaryKey = string.Empty;
            _secondaryStartTime = -1f;

            if (_voSource != null && _voSource.isPlaying) _voSource.Stop();

            float dur = PlaySingleVoInternal(LastPlayedClipKey, true);
            if (!string.IsNullOrEmpty(LastSecondaryClipKey))
            {
                _queuedSecondaryKey = LastSecondaryClipKey;
                _secondaryStartTime = Time.unscaledTime + dur + 0.30f;
            }
            else
            {
                _voiceEndTime = Time.unscaledTime + dur;
            }
            _isSpeaking = true;
            if (OnVoiceStarted != null) OnVoiceStarted(LastPlayedClipKey, dur);
        }

        private float PlaySingleVoInternal(string clipKey, bool recordPrimaryFlag)
        {
            AudioClip clip = LoadOfflineVoClip(clipKey);
            if (clip != null)
            {
                if (recordPrimaryFlag) LastUsedOfflineClip = true;
                if (_voSource != null)
                {
                    _voSource.clip = clip;
                    _voSource.Play();
                }
                return Mathf.Max(0.25f, clip.length);
            }

            // Native clip not yet on disk (e.g. id-ID awaiting Colab Ultra / human VA):
            // never route Indonesian text through an English voice — play gentle prompt chime + subtitle.
            if (recordPrimaryFlag) LastUsedOfflineClip = false;
            PlaySfx(_sfxPrompt);
            string vis = GetVisemeTimelineJson(clipKey);
            if (!string.IsNullOrEmpty(vis))
            {
                // Rough frame count estimate (30 fps) without heavy JSON allocation
                int approxFrames = 0;
                for (int i = 0; i < vis.Length; i++) if (vis[i] == '[') approxFrames++;
                return Mathf.Clamp(Mathf.Max(0, approxFrames - 1) / 30f, 0.45f, 3.2f);
            }
            return 0.65f;
        }

        public void PlayTap() { PlaySfx(_sfxTap); }
        public void PlaySuccess() { PlaySfx(_sfxSuccess); }
        public void PlayGentleRetry() { PlaySfx(_sfxGentle); }
        public void PlayCelebrate() { PlaySfx(_sfxCelebrate); }

        private void Update()
        {
            float now = Time.unscaledTime;
            if (!string.IsNullOrEmpty(_queuedSecondaryKey) && now >= _secondaryStartTime)
            {
                string sec = _queuedSecondaryKey;
                _queuedSecondaryKey = string.Empty;
                _secondaryStartTime = -1f;
                float dur = PlaySingleVoInternal(sec, false);
                _voiceEndTime = now + dur;
                if (OnVoiceStarted != null) OnVoiceStarted(sec, dur);
            }
            else if (_voiceEndTime > 0f && now >= _voiceEndTime)
            {
                _voiceEndTime = -1f;
                _isSpeaking = false;
                if (OnVoiceEnded != null) OnVoiceEnded();
            }

            // Smooth BGM auto-ducking while VO is playing
            float targetDuck = _isSpeaking ? 0.28f : 1.0f;
            if (Mathf.Abs(_bgmDuckFactor - targetDuck) > 0.005f)
            {
                _bgmDuckFactor = Mathf.MoveTowards(_bgmDuckFactor, targetDuck, Time.unscaledDeltaTime * 3.5f);
                if (_bgmSource != null) _bgmSource.volume = _masterVol * _bgmVol * _bgmDuckFactor;
                if (_ambSource != null) _ambSource.volume = _masterVol * _bgmVol * 0.65f * Mathf.Lerp(0.55f, 1.0f, _bgmDuckFactor);
            }
        }

        private void PlaySfx(AudioClip clip)
        {
            if (_sfxSource != null && clip != null) _sfxSource.PlayOneShot(clip);
        }

        private static string ToVoResourcePath(string clipKey)
        {
            return "Audio/VO/" + StripAudioExt(clipKey.Replace('\\', '/').TrimStart('/'));
        }

        private static string StripAudioExt(string path)
        {
            string ext = Path.GetExtension(path);
            if (!string.IsNullOrEmpty(ext)) return path.Substring(0, path.Length - ext.Length);
            return path;
        }

        private static AudioClip CreateToneClip(string name, float frequencyHz, float durationSec)
        {
            const int sampleRate = 22050;
            int samples = Mathf.Max(1, Mathf.RoundToInt(sampleRate * durationSec));
            AudioClip clip = AudioClip.Create(name, samples, 1, sampleRate, false);
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sampleRate;
                float env = Mathf.Sin(Mathf.PI * ((float)i / samples));
                data[i] = Mathf.Sin(2f * Mathf.PI * frequencyHz * t) * env * 0.4f;
            }
            clip.SetData(data, 0);
            return clip;
        }
    }
}

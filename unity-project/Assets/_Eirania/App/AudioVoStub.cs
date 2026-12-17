using System;
using UnityEngine;

namespace Eirania.App
{
    /// <summary>
    /// Offline audio placeholder for M2 greybox: logs canonical universal VO clip keys
    /// (without hardcoded character names or live online TTS) and plays gentle procedural chimes.
    /// </summary>
    public sealed class AudioVoStub : MonoBehaviour
    {
        private AudioSource _source;
        private AudioClip _chimePrompt;
        private AudioClip _chimeSuccess;
        private AudioClip _chimeGentle;

        public string LastPlayedClipKey { get; private set; }
        public string LastSecondaryClipKey { get; private set; }

        private void Awake()
        {
            LastPlayedClipKey = string.Empty;
            LastSecondaryClipKey = string.Empty;
            _source = GetComponent<AudioSource>();
            if (_source == null) _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
            _source.volume = 0.25f;

            if (Application.isPlaying)
            {
                _chimePrompt = CreateToneClip("PromptChime", 523.25f, 0.14f);
                _chimeSuccess = CreateToneClip("SuccessChime", 659.25f, 0.22f);
                _chimeGentle = CreateToneClip("GentleChime", 392.00f, 0.16f);
            }
        }

        public void PlayVo(string primaryClipKey, string secondaryEnglishClipKey = "")
        {
            LastPlayedClipKey = primaryClipKey ?? string.Empty;
            LastSecondaryClipKey = secondaryEnglishClipKey ?? string.Empty;
            Debug.Log("[EIRANIA-VO-STUB] Primary=" + LastPlayedClipKey + (string.IsNullOrEmpty(LastSecondaryClipKey) ? "" : " | Bridge=" + LastSecondaryClipKey));
            PlayClip(_chimePrompt);
        }

        public void PlaySuccess() { PlayClip(_chimeSuccess); }
        public void PlayGentleRetry() { PlayClip(_chimeGentle); }

        private void PlayClip(AudioClip clip)
        {
            if (_source != null && clip != null)
            {
                _source.PlayOneShot(clip);
            }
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

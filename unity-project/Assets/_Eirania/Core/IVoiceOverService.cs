using System;

namespace Eirania.Core
{
    /// <summary>
    /// Offline-first voice-over contract bridging M2 AudioVoStub and M4 Addressables VO service.
    /// Supports 2 universal profiles (VOICE_HERO_BOY / VOICE_HERO_GIRL) across separate native id-ID &amp; en-US voices.
    /// </summary>
    public interface IVoiceOverService
    {
        string LastPlayedClipKey { get; }
        string LastSecondaryClipKey { get; }
        event Action<string, float> OnVoiceStarted;
        event Action OnVoiceEnded;

        void PlayVo(string primaryClipKey, string secondaryEnglishClipKey = "");
        void PlaySuccess();
        void PlayGentleRetry();
    }
}

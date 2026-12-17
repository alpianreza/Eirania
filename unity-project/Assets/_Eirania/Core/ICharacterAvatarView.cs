namespace Eirania.Core
{
    /// <summary>
    /// Canonical 11 mandatory character animation states defined in EIRANIA Character System V2.
    /// Shared across all 4 Indonesian child protagonists (IB1, IB3, IG1, IG3).
    /// </summary>
    public enum CharacterAnimationState
    {
        Idle = 0,
        Walking = 1,
        Running = 2,
        Jumping = 3,
        Talking = 4,
        Happy = 5,
        Sad = 6,
        Surprised = 7,
        Celebrating = 8,
        Interaction = 9,
        Sleepy_Rest = 10
    }

    /// <summary>
    /// Canonical 7 facial expressions + 2 learning-specific states from V2 expression sheets.
    /// </summary>
    public enum CharacterExpression
    {
        Neutral = 0,
        Happy = 1,
        Sad = 2,
        Surprised = 3,
        Curious = 4,
        Thinking = 5,
        Excited = 6,
        Listening = 7,
        Encouraging = 8
    }

    /// <summary>
    /// Contract bridging gameplay controllers (M2/M3) with both greybox placeholder avatars (Track A)
    /// and final shared-rig SkinnedMeshRenderer + Animator prefabs (Track B).
    /// </summary>
    public interface ICharacterAvatarView
    {
        string CharacterId { get; }
        CharacterAnimationState CurrentState { get; }
        CharacterExpression CurrentExpression { get; }
        bool IsTalking { get; }

        void SetMoveSpeed(float metersPerSecond);
        void SetTalking(bool talking);
        void SetListening(bool listening);
        void SetResting(bool resting);
        void SetExpression(CharacterExpression expression);
        void PlayHappy();
        void PlaySadSoft();
        void PlaySurprised();
        void PlayCelebrating();
        void PlayJump();
        void PlayInteraction(int hintLevel);
    }

    /// <summary>
    /// Receives normalized viseme weights [0..1] for the 6 standardized lip-sync channels:
    /// jawOpen, mouthEE, mouthO, mouthFunnel, mouthClosedMBP, mouthFV.
    /// </summary>
    public interface IVisemeConsumer
    {
        bool IsActive { get; }
        void BeginSpeech(string clipKey, float estimatedDurationSec);
        void EndSpeech();
        void ApplyVisemeFrame(float jawOpen, float mouthEE, float mouthO, float mouthFunnel, float mouthClosedMBP, float mouthFV);
    }
}

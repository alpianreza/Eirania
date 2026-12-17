using Eirania.Core;
using UnityEngine;

namespace Eirania.App
{
    /// <summary>
    /// Drives the 11 canonical animation states and 9 facial expressions via ICharacterAvatarView.
    /// - When a real Animator + AC_Eirania_SharedCharacter (Track B) is attached, forwards exact parameters/triggers.
    /// - When attached to a Track A greybox placeholder without Animator, tracks state accurately and plays
    ///   gentle procedural breathing/bounce feedback with zero null-reference errors.
    /// </summary>
    public sealed class CharacterAnimatorDriver : MonoBehaviour, ICharacterAvatarView
    {
        public const string ParamSpeed = "Speed";
        public const string ParamIsTalking = "IsTalking";
        public const string ParamIsListening = "IsListening";
        public const string ParamIsResting = "IsResting";
        public const string ParamHintLevel = "HintLevel";
        public const string ParamTriggerJump = "TriggerJump";
        public const string ParamTriggerHappy = "TriggerHappy";
        public const string ParamTriggerSad = "TriggerSad";
        public const string ParamTriggerSurprised = "TriggerSurprised";
        public const string ParamTriggerCelebrate = "TriggerCelebrate";
        public const string ParamTriggerInteract = "TriggerInteract";

        private Animator _animator;
        private SkinnedMeshRenderer _faceMesh;
        private LipSyncDriver _lipSync;
        private Vector3 _baseLocalPosition;
        private Vector3 _baseLocalScale = Vector3.one;
        private float _bounceTimer;
        private float _bounceAmplitude;
        private float _spinRemainingDeg;

        public string CharacterId { get; private set; }
        public CharacterAnimationState CurrentState { get; private set; }
        public CharacterExpression CurrentExpression { get; private set; }
        public bool IsTalking { get; private set; }
        public float MoveSpeed { get; private set; }
        public int LastHintLevel { get; private set; }
        public bool HasBoundAnimator { get { return _animator != null && _animator.runtimeAnimatorController != null; } }
        public LipSyncDriver LipSync { get { return _lipSync; } }

        public void Initialize(string characterId, Animator animator = null, SkinnedMeshRenderer faceMesh = null, LipSyncDriver lipSync = null)
        {
            CharacterId = CharacterRoster.IsValidCharacterId(characterId) ? characterId : CharacterRoster.Girl02;
            _animator = animator != null ? animator : GetComponentInChildren<Animator>();
            _faceMesh = faceMesh != null ? faceMesh : GetComponentInChildren<SkinnedMeshRenderer>();
            _lipSync = lipSync != null ? lipSync : GetComponent<LipSyncDriver>();
            if (_lipSync != null && _faceMesh != null) _lipSync.BindFaceMesh(_faceMesh);

            _baseLocalPosition = transform.localPosition;
            _baseLocalScale = transform.localScale;
            CurrentState = CharacterAnimationState.Idle;
            CurrentExpression = CharacterExpression.Neutral;
        }

        private void Awake()
        {
            _baseLocalPosition = transform.localPosition;
            _baseLocalScale = transform.localScale;
            if (string.IsNullOrEmpty(CharacterId)) CharacterId = CharacterRoster.Girl02;
            if (_animator == null) _animator = GetComponentInChildren<Animator>();
            if (_lipSync == null) _lipSync = GetComponent<LipSyncDriver>();
        }

        public void SetMoveSpeed(float metersPerSecond)
        {
            MoveSpeed = Mathf.Max(0f, metersPerSecond);
            if (HasBoundAnimator) _animator.SetFloat(ParamSpeed, MoveSpeed);
            if (MoveSpeed >= 1.8f) CurrentState = CharacterAnimationState.Running;
            else if (MoveSpeed >= 0.05f) CurrentState = CharacterAnimationState.Walking;
            else if (!IsTalking && CurrentState != CharacterAnimationState.Sleepy_Rest) CurrentState = CharacterAnimationState.Idle;
        }

        public void SetTalking(bool talking)
        {
            IsTalking = talking;
            if (HasBoundAnimator) _animator.SetBool(ParamIsTalking, talking);
            if (talking) CurrentState = CharacterAnimationState.Talking;
            else if (CurrentState == CharacterAnimationState.Talking) CurrentState = CharacterAnimationState.Idle;
        }

        public void SetListening(bool listening)
        {
            if (HasBoundAnimator) _animator.SetBool(ParamIsListening, listening);
            if (listening) SetExpression(CharacterExpression.Listening);
        }

        public void SetResting(bool resting)
        {
            if (HasBoundAnimator) _animator.SetBool(ParamIsResting, resting);
            CurrentState = resting ? CharacterAnimationState.Sleepy_Rest : CharacterAnimationState.Idle;
            if (resting) SetExpression(CharacterExpression.Neutral);
        }

        public void SetExpression(CharacterExpression expression)
        {
            CurrentExpression = expression;
            if (_faceMesh == null || _faceMesh.sharedMesh == null) return;

            ClearExpressionBlendshapes();
            switch (expression)
            {
                case CharacterExpression.Happy:
                    SetShape("mouthSmile", 80f);
                    SetShape("eyeSquintHappy", 45f);
                    break;
                case CharacterExpression.Sad:
                    SetShape("mouthFrownSoft", 45f);
                    SetShape("browSadSoft", 55f);
                    break;
                case CharacterExpression.Surprised:
                    SetShape("eyeWide", 75f);
                    SetShape("browUp_L", 65f);
                    SetShape("browUp_R", 65f);
                    SetShape("mouthO", 55f);
                    break;
                case CharacterExpression.Curious:
                    SetShape("browCurious", 70f);
                    SetShape("mouthSmile", 30f);
                    break;
                case CharacterExpression.Thinking:
                    SetShape("browCurious", 40f);
                    SetShape("eyeSquintHappy", 20f);
                    break;
                case CharacterExpression.Excited:
                    SetShape("mouthSmileBig", 95f);
                    SetShape("mouthOpenExcited", 60f);
                    SetShape("eyeWide", 35f);
                    break;
                case CharacterExpression.Encouraging:
                    SetShape("mouthSmile", 60f);
                    SetShape("browUp_L", 25f);
                    SetShape("browUp_R", 25f);
                    break;
            }
        }

        public void PlayHappy()
        {
            CurrentState = CharacterAnimationState.Happy;
            SetExpression(CharacterExpression.Happy);
            FireTrigger(ParamTriggerHappy);
            TriggerProceduralBounce(0.14f, 0.45f);
        }

        public void PlaySadSoft()
        {
            CurrentState = CharacterAnimationState.Sad;
            SetExpression(CharacterExpression.Sad);
            FireTrigger(ParamTriggerSad);
            TriggerProceduralBounce(-0.04f, 0.35f);
        }

        public void PlaySurprised()
        {
            CurrentState = CharacterAnimationState.Surprised;
            SetExpression(CharacterExpression.Surprised);
            FireTrigger(ParamTriggerSurprised);
            TriggerProceduralBounce(0.10f, 0.30f);
        }

        public void PlayCelebrating()
        {
            CurrentState = CharacterAnimationState.Celebrating;
            SetExpression(CharacterExpression.Excited);
            FireTrigger(ParamTriggerCelebrate);
            TriggerProceduralBounce(0.22f, 0.70f);
            _spinRemainingDeg = 360f;
        }

        public void PlayJump()
        {
            CurrentState = CharacterAnimationState.Jumping;
            FireTrigger(ParamTriggerJump);
            TriggerProceduralBounce(0.32f, 0.50f);
        }

        public void PlayInteraction(int hintLevel)
        {
            LastHintLevel = Mathf.Clamp(hintLevel, 0, 2);
            CurrentState = CharacterAnimationState.Interaction;
            SetExpression(CharacterExpression.Encouraging);
            if (HasBoundAnimator) _animator.SetInteger(ParamHintLevel, LastHintLevel);
            FireTrigger(ParamTriggerInteract);
            TriggerProceduralBounce(0.08f, 0.30f);
        }

        private void FireTrigger(string triggerName)
        {
            if (HasBoundAnimator) _animator.SetTrigger(triggerName);
        }

        private void TriggerProceduralBounce(float amplitude, float duration)
        {
            _bounceAmplitude = amplitude;
            _bounceTimer = duration;
        }

        private void ClearExpressionBlendshapes()
        {
            string[] exprShapes = new string[]
            {
                "eyeWide", "eyeSquintHappy", "browUp_L", "browUp_R", "browSadSoft", "browCurious",
                "mouthSmile", "mouthSmileBig", "mouthFrownSoft", "mouthOpenExcited"
            };
            for (int i = 0; i < exprShapes.Length; i++) SetShape(exprShapes[i], 0f);
        }

        private void SetShape(string shapeName, float weight)
        {
            int idx = _faceMesh.sharedMesh.GetBlendShapeIndex(shapeName);
            if (idx >= 0) _faceMesh.SetBlendShapeWeight(idx, Mathf.Clamp(weight, 0f, 100f));
        }

        private void Update()
        {
            if (!Application.isPlaying || HasBoundAnimator) return;

            float breath = Mathf.Sin(Time.time * 2.2f) * 0.015f;
            float yOffset = 0f;
            if (_bounceTimer > 0f)
            {
                _bounceTimer -= Time.deltaTime;
                yOffset = Mathf.Sin(Mathf.Clamp01(_bounceTimer * 4f) * Mathf.PI) * _bounceAmplitude;
            }
            transform.localPosition = _baseLocalPosition + new Vector3(0f, yOffset, 0f);
            float talkPulse = IsTalking ? (Mathf.Abs(Mathf.Sin(Time.time * 16f)) * 0.03f) : 0f;
            transform.localScale = new Vector3(_baseLocalScale.x, _baseLocalScale.y + breath + talkPulse, _baseLocalScale.z);

            if (_spinRemainingDeg > 0f)
            {
                float step = Mathf.Min(_spinRemainingDeg, 480f * Time.deltaTime);
                transform.Rotate(0f, step, 0f, Space.Self);
                _spinRemainingDeg -= step;
            }
        }
    }
}

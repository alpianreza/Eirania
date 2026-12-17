using Eirania.Core;
using UnityEngine;

namespace Eirania.App
{
    /// <summary>
    /// Companion-specific animation states for SUP_W01_A (Burung Hantu Kayu-Lentera).
    /// </summary>
    public enum CompanionAnimationState
    {
        Idle = 0,
        Blink = 1,
        Fly = 2,
        Land = 3,
        Walk = 4,
        Talk = 5,
        Happy = 6,
        Sad = 7,
        Explain = 8
    }

    /// <summary>
    /// Integrates SUP_W01_A (14-bone supporting character) into EIRANIA's shared ICharacterAvatarView
    /// contract WITHOUT modifying CharacterAnimatorDriver, CharacterRoster, or shared_rig_contract.json.
    /// Drives AC_SUP_W01_A (9 states), binds LipSyncDriver to jawOpen/mouthEE/mouthO, runs gentle
    /// auto-blinking, and modulates the glowing heart-lantern emission color per emotional state.
    /// </summary>
    public sealed class CompanionAvatarDriver : MonoBehaviour, ICharacterAvatarView
    {
        public const string ParamSpeed = "Speed";
        public const string ParamIsFlying = "IsFlying";
        public const string ParamIsTalking = "IsTalking";
        public const string ParamIsExplaining = "IsExplaining";
        public const string ParamTriggerBlink = "TriggerBlink";
        public const string ParamTriggerLand = "TriggerLand";
        public const string ParamTriggerHappy = "TriggerHappy";
        public const string ParamTriggerSad = "TriggerSad";

        [SerializeField] private string _characterId = "SUP_W01_A";
        [SerializeField] private Animator _animator;
        [SerializeField] private SkinnedMeshRenderer _bodyMesh;
        [SerializeField] private LipSyncDriver _lipSync;
        [SerializeField] private int _lanternMaterialSlot = 1;
        [SerializeField] private bool _enableAutoBlink = true;
        [SerializeField] private float _blinkIntervalMin = 2.8f;
        [SerializeField] private float _blinkIntervalMax = 5.2f;

        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly Color LanternBaseGold = new Color(1.0f, 0.718f, 0.012f, 1.0f);

        private MaterialPropertyBlock _mpb;
        private float _targetLanternIntensity = 1.0f;
        private float _currentLanternIntensity = 1.0f;
        private float _nextBlinkTimer = 3.2f;

        public string CharacterId { get { return _characterId; } }
        public CharacterAnimationState CurrentState { get; private set; }
        public CompanionAnimationState CurrentCompanionState { get; private set; }
        public CharacterExpression CurrentExpression { get; private set; }
        public bool IsTalking { get; private set; }
        public bool IsFlying { get; private set; }
        public bool IsExplaining { get; private set; }
        public float MoveSpeed { get; private set; }
        public float TargetLanternIntensity { get { return _targetLanternIntensity; } }
        public bool HasBoundAnimator { get { return _animator != null && _animator.runtimeAnimatorController != null; } }
        public LipSyncDriver LipSync { get { return _lipSync; } }
        public SkinnedMeshRenderer BodyMesh { get { return _bodyMesh; } }

        public void ConfigureReferences(string characterId, Animator animator, SkinnedMeshRenderer bodyMesh, LipSyncDriver lipSync, int lanternSlot = 1)
        {
            _characterId = string.IsNullOrEmpty(characterId) ? "SUP_W01_A" : characterId;
            _animator = animator;
            _bodyMesh = bodyMesh;
            _lipSync = lipSync;
            _lanternMaterialSlot = lanternSlot;
            if (_lipSync != null && _bodyMesh != null) _lipSync.BindFaceMesh(_bodyMesh);
        }

        private void Awake()
        {
            if (_animator == null) _animator = GetComponentInChildren<Animator>();
            if (_bodyMesh == null)
            {
                SkinnedMeshRenderer[] smrs = GetComponentsInChildren<SkinnedMeshRenderer>(true);
                for (int i = 0; i < smrs.Length; i++)
                {
                    if (smrs[i].name.EndsWith("_LOD0") || _bodyMesh == null) _bodyMesh = smrs[i];
                }
            }
            if (_lipSync == null) _lipSync = GetComponent<LipSyncDriver>();
            if (_lipSync != null && _bodyMesh != null) _lipSync.BindFaceMesh(_bodyMesh);
            _mpb = new MaterialPropertyBlock();
            ApplyLanternIntensity(_targetLanternIntensity);
            ResetBlinkTimer();
        }

        private void Update()
        {
            if (Mathf.Abs(_currentLanternIntensity - _targetLanternIntensity) > 0.005f)
            {
                _currentLanternIntensity = Mathf.MoveTowards(_currentLanternIntensity, _targetLanternIntensity, Time.deltaTime * 3.5f);
                ApplyLanternIntensity(_currentLanternIntensity);
            }
            else if (CurrentCompanionState == CompanionAnimationState.Idle || CurrentCompanionState == CompanionAnimationState.Explain)
            {
                float pulse = Mathf.Sin(Time.time * 2.4f) * 0.12f;
                ApplyLanternIntensity(Mathf.Max(0.2f, _targetLanternIntensity + pulse));
            }

            if (_enableAutoBlink && HasBoundAnimator && CurrentCompanionState == CompanionAnimationState.Idle)
            {
                _nextBlinkTimer -= Time.deltaTime;
                if (_nextBlinkTimer <= 0f)
                {
                    PlayBlink();
                    ResetBlinkTimer();
                }
            }
        }

        // --- Companion-specific triggers (all 9 states) ---

        public void PlayIdle()
        {
            IsFlying = false;
            IsTalking = false;
            IsExplaining = false;
            MoveSpeed = 0f;
            if (HasBoundAnimator)
            {
                _animator.SetBool(ParamIsFlying, false);
                _animator.SetBool(ParamIsTalking, false);
                _animator.SetBool(ParamIsExplaining, false);
                _animator.SetFloat(ParamSpeed, 0f);
            }
            CurrentCompanionState = CompanionAnimationState.Idle;
            CurrentState = CharacterAnimationState.Idle;
            SetExpression(CharacterExpression.Neutral);
            _targetLanternIntensity = 1.0f;
        }

        public void PlayBlink()
        {
            CurrentCompanionState = CompanionAnimationState.Blink;
            if (HasBoundAnimator) _animator.SetTrigger(ParamTriggerBlink);
        }

        public void SetFlying(bool flying)
        {
            IsFlying = flying;
            if (HasBoundAnimator) _animator.SetBool(ParamIsFlying, flying);
            if (flying)
            {
                CurrentCompanionState = CompanionAnimationState.Fly;
                CurrentState = CharacterAnimationState.Running;
                _targetLanternIntensity = 1.35f;
            }
            else if (CurrentCompanionState == CompanionAnimationState.Fly)
            {
                PlayLand();
            }
        }

        public void PlayLand()
        {
            IsFlying = false;
            CurrentCompanionState = CompanionAnimationState.Land;
            CurrentState = CharacterAnimationState.Idle;
            if (HasBoundAnimator)
            {
                _animator.SetBool(ParamIsFlying, false);
                _animator.SetTrigger(ParamTriggerLand);
            }
            _targetLanternIntensity = 1.0f;
        }

        public void SetExplaining(bool explaining)
        {
            IsExplaining = explaining;
            if (HasBoundAnimator) _animator.SetBool(ParamIsExplaining, explaining);
            if (explaining)
            {
                CurrentCompanionState = CompanionAnimationState.Explain;
                CurrentState = CharacterAnimationState.Interaction;
                SetExpression(CharacterExpression.Curious);
                _targetLanternIntensity = 1.25f;
            }
            else if (CurrentCompanionState == CompanionAnimationState.Explain)
            {
                CurrentCompanionState = CompanionAnimationState.Idle;
                CurrentState = CharacterAnimationState.Idle;
                _targetLanternIntensity = 1.0f;
            }
        }

        // --- ICharacterAvatarView shared pipeline contract ---

        public void SetMoveSpeed(float metersPerSecond)
        {
            MoveSpeed = Mathf.Max(0f, metersPerSecond);
            if (HasBoundAnimator) _animator.SetFloat(ParamSpeed, MoveSpeed);
            if (MoveSpeed >= 1.5f)
            {
                SetFlying(true);
            }
            else if (MoveSpeed >= 0.05f)
            {
                if (IsFlying) PlayLand();
                CurrentCompanionState = CompanionAnimationState.Walk;
                CurrentState = CharacterAnimationState.Walking;
                _targetLanternIntensity = 1.1f;
            }
            else if (!IsTalking && !IsExplaining && !IsFlying)
            {
                CurrentCompanionState = CompanionAnimationState.Idle;
                CurrentState = CharacterAnimationState.Idle;
                _targetLanternIntensity = 1.0f;
            }
        }

        public void SetTalking(bool talking)
        {
            IsTalking = talking;
            if (HasBoundAnimator) _animator.SetBool(ParamIsTalking, talking);
            if (talking)
            {
                CurrentCompanionState = CompanionAnimationState.Talk;
                CurrentState = CharacterAnimationState.Talking;
                _targetLanternIntensity = 1.3f;
            }
            else if (CurrentCompanionState == CompanionAnimationState.Talk)
            {
                CurrentCompanionState = CompanionAnimationState.Idle;
                CurrentState = CharacterAnimationState.Idle;
                _targetLanternIntensity = 1.0f;
            }
        }

        public void SetListening(bool listening)
        {
            SetExpression(listening ? CharacterExpression.Listening : CharacterExpression.Neutral);
            _targetLanternIntensity = listening ? 1.15f : 1.0f;
        }

        public void SetResting(bool resting)
        {
            CurrentState = resting ? CharacterAnimationState.Sleepy_Rest : CharacterAnimationState.Idle;
            CurrentCompanionState = CompanionAnimationState.Idle;
            _targetLanternIntensity = resting ? 0.55f : 1.0f;
        }

        public void SetExpression(CharacterExpression expression)
        {
            CurrentExpression = expression;
            if (_bodyMesh == null || _bodyMesh.sharedMesh == null) return;
            SetShape("BS_Smile", 0f);
            SetShape("BS_Surprised", 0f);
            SetShape("BS_Sad", 0f);
            SetShape("BS_Happy_Squint", 0f);
            switch (expression)
            {
                case CharacterExpression.Happy:
                case CharacterExpression.Encouraging:
                    SetShape("BS_Smile", 85f);
                    break;
                case CharacterExpression.Excited:
                    SetShape("BS_Happy_Squint", 100f);
                    break;
                case CharacterExpression.Surprised:
                    SetShape("BS_Surprised", 90f);
                    break;
                case CharacterExpression.Sad:
                    SetShape("BS_Sad", 100f);
                    break;
            }
        }

        public void PlayHappy()
        {
            CurrentCompanionState = CompanionAnimationState.Happy;
            CurrentState = CharacterAnimationState.Happy;
            SetExpression(CharacterExpression.Happy);
            if (HasBoundAnimator) _animator.SetTrigger(ParamTriggerHappy);
            _targetLanternIntensity = 1.75f;
        }

        public void PlaySadSoft()
        {
            CurrentCompanionState = CompanionAnimationState.Sad;
            CurrentState = CharacterAnimationState.Sad;
            SetExpression(CharacterExpression.Sad);
            if (HasBoundAnimator) _animator.SetTrigger(ParamTriggerSad);
            _targetLanternIntensity = 0.7f;
        }

        public void PlaySurprised()
        {
            CurrentState = CharacterAnimationState.Surprised;
            SetExpression(CharacterExpression.Surprised);
            _targetLanternIntensity = 1.55f;
        }

        public void PlayCelebrating()
        {
            CurrentCompanionState = CompanionAnimationState.Happy;
            CurrentState = CharacterAnimationState.Celebrating;
            SetExpression(CharacterExpression.Excited);
            if (HasBoundAnimator) _animator.SetTrigger(ParamTriggerHappy);
            _targetLanternIntensity = 2.0f;
        }

        public void PlayJump()
        {
            CurrentState = CharacterAnimationState.Jumping;
            SetFlying(true);
        }

        public void PlayInteraction(int hintLevel)
        {
            SetExplaining(true);
        }

        private void SetShape(string name, float weight)
        {
            if (_bodyMesh == null || _bodyMesh.sharedMesh == null) return;
            int idx = _bodyMesh.sharedMesh.GetBlendShapeIndex(name);
            if (idx >= 0) _bodyMesh.SetBlendShapeWeight(idx, weight);
        }

        private void ApplyLanternIntensity(float intensity)
        {
            if (_bodyMesh == null || _mpb == null) return;
            if (_lanternMaterialSlot < 0 || _lanternMaterialSlot >= _bodyMesh.sharedMaterials.Length) return;
            _bodyMesh.GetPropertyBlock(_mpb, _lanternMaterialSlot);
            _mpb.SetColor(EmissionColorId, LanternBaseGold * intensity);
            _bodyMesh.SetPropertyBlock(_mpb, _lanternMaterialSlot);
        }

        private void ResetBlinkTimer()
        {
            _nextBlinkTimer = Random.Range(_blinkIntervalMin, _blinkIntervalMax);
        }
    }
}

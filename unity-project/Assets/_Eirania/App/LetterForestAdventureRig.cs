using System;
using System.Collections.Generic;
using Eirania.Core;
using Eirania.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Eirania.App
{
    /// <summary>
    /// Interactive 3D exploration rig for W01_LetterForest:
    /// - Tap-to-walk on the wide 48x48m forest floor (virtual y=0 plane, zero physics colliders required)
    /// - Smooth follow camera framing the avatar, Lenteru, and upcoming landmarks
    /// - Lenteru gentle companion follow AI (perches on stump until first move, nudges toward next letter)
    /// - 5 glowing discoverable letter landmarks (A-E) with crisp Nunito world-space billboard medals
    /// - Tap-to-wobble environmental interaction for trees, stumps, and rocks
    /// - Golden directional compass chevron pointing toddlers toward the nearest undiscovered letter
    /// Zero hardcoded display strings.
    /// </summary>
    public sealed class LetterForestAdventureRig : MonoBehaviour
    {
        public sealed class LandmarkNode
        {
            public int Index;
            public string Letter;
            public Vector3 Position;
            public Transform Root;
            public Transform Medal;
            public Transform Orbiters;
            public Renderer HaloRenderer;
            public Image MedalBg;
            public bool Discovered;
        }

        private sealed class PropBounce
        {
            public Transform Target;
            public Vector3 Position;
            public float Radius;
            public Vector3 BaseScale;
            public float Timer;
        }

        public float WorldRadius = 20.5f;
        public float WalkSpeed = 4.6f;
        public bool ExplorationEnabled = true;

        public event Action<int> OnLandmarkTriggered;
        public event Action OnPlayerStartedWalking;
        public event Action OnPropTapped;

        private Camera _cam;
        private Transform _avatar;
        private ICharacterAvatarView _avatarView;
        private Transform _companion;
        private ICharacterAvatarView _companionView;
        private Vector3 _companionPerchPos;
        private bool _companionFollowing;
        private bool _hasWalkedOnce;

        private Vector3 _walkTarget;
        private bool _hasWalkTarget;
        private int _pendingLandmarkIndex = -1;
        private int _guidedLandmarkIndex = -1;
        private float _walkCycle;
        private float _retriggerCooldown;

        private Vector3 _camVelocity;
        private Vector3 _camOffset = new Vector3(0.0f, 3.85f, -6.8f);
        private Vector3 _camLookOffset = new Vector3(0.0f, 1.05f, 1.85f);

        private Transform _ripple;
        private float _rippleTimer = -1f;
        private Transform _compassArrow;

        private readonly List<LandmarkNode> _landmarks = new List<LandmarkNode>();
        private readonly List<PropBounce> _props = new List<PropBounce>();

        public int LandmarkCount { get { return _landmarks.Count; } }

        public void Initialize(Camera cam, Transform avatar, ICharacterAvatarView avatarView, Transform companion, ICharacterAvatarView companionView)
        {
            _cam = cam;
            _avatar = avatar;
            _avatarView = avatarView;
            _companion = companion;
            _companionView = companionView;
            if (_avatar != null)
            {
                _walkTarget = _avatar.position;
                // Disable AmbientPropMotion on avatar if present so locomotion stays clean
                AmbientPropMotion apm = _avatar.GetComponent<AmbientPropMotion>();
                if (apm != null) Destroy(apm);
            }
            if (_companion != null)
            {
                _companionPerchPos = _companion.position;
            }
            CreateTapRipple();
            CreateCompassArrow();
        }

        public void UpdateAvatarReference(Transform avatar, ICharacterAvatarView avatarView)
        {
            Vector3 prevPos = _avatar != null ? _avatar.position : new Vector3(-1.35f, 0f, -0.55f);
            Quaternion prevRot = _avatar != null ? _avatar.rotation : Quaternion.identity;
            _avatar = avatar;
            _avatarView = avatarView;
            if (_avatar != null)
            {
                _avatar.position = new Vector3(prevPos.x, 0f, prevPos.z);
                _avatar.rotation = prevRot;
            }
        }

        public void RegisterInteractiveProp(Transform target, float tapRadius)
        {
            if (target == null) return;
            _props.Add(new PropBounce
            {
                Target = target,
                Position = target.position,
                Radius = tapRadius,
                BaseScale = target.localScale,
                Timer = -1f
            });
        }

        public LandmarkNode AddLandmark(int index, string letter, Vector3 worldPos, Color accentColor, Transform parent)
        {
            GameObject root = new GameObject("LetterLandmark_" + letter);
            root.transform.SetParent(parent, false);
            root.transform.position = worldPos;

            // Soft glowing golden ground halo ring
            GameObject halo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            halo.name = "Halo";
            halo.transform.SetParent(root.transform, false);
            halo.transform.localPosition = new Vector3(0f, 0.025f, 0f);
            halo.transform.localScale = new Vector3(2.35f, 0.02f, 2.35f);
            DestroyCollider(halo);
            GreyboxAvatarFactory.ApplyColor(halo, new Color(1.0f, 0.84f, 0.25f, 1f));

            GameObject inner = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            inner.name = "HaloInner";
            inner.transform.SetParent(root.transform, false);
            inner.transform.localPosition = new Vector3(0f, 0.032f, 0f);
            inner.transform.localScale = new Vector3(1.65f, 0.022f, 1.65f);
            DestroyCollider(inner);
            GreyboxAvatarFactory.ApplyColor(inner, accentColor);

            // Floating world-space circular Nunito letter medal (billboarded toward camera)
            GameObject medalGo = new GameObject("Medal_" + letter);
            medalGo.transform.SetParent(root.transform, false);
            medalGo.transform.localPosition = new Vector3(0f, 1.85f, 0f);
            medalGo.transform.localScale = Vector3.one * 0.0066f;
            Canvas cv = medalGo.AddComponent<Canvas>();
            cv.renderMode = RenderMode.WorldSpace;
            RectTransform cvRt = medalGo.GetComponent<RectTransform>();
            cvRt.sizeDelta = new Vector2(180f, 180f);

            Image rim = new GameObject("Rim").AddComponent<Image>();
            rim.transform.SetParent(medalGo.transform, false);
            rim.sprite = UiFactory.CircleSprite;
            rim.color = EiraniaTheme.SunGold;
            rim.raycastTarget = false;
            UiFactory.StretchFull(rim.rectTransform);

            Image bg = new GameObject("Bg").AddComponent<Image>();
            bg.transform.SetParent(medalGo.transform, false);
            bg.sprite = UiFactory.CircleSprite;
            bg.color = EiraniaTheme.CardCream;
            bg.raycastTarget = false;
            UiFactory.StretchFull(bg.rectTransform, 14f, 14f);

            Text txt = UiFactory.CreateText(bg.transform, "Glyph", letter, 108, EiraniaTheme.DeepNavy, TextAnchor.MiddleCenter, FontStyle.Bold);
            txt.font = UiFactory.BlackFont;
            txt.fontStyle = FontStyle.Normal;
            txt.raycastTarget = false;
            UiFactory.StretchFull(txt.rectTransform);

            // Two tiny orbiting golden sparkle stars around the floating medal
            GameObject orb = new GameObject("Orbiters");
            orb.transform.SetParent(root.transform, false);
            orb.transform.localPosition = new Vector3(0f, 1.95f, 0f);
            for (int k = 0; k < 3; k++)
            {
                float a = k * (Mathf.PI * 2f / 3f);
                GameObject sp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                sp.name = "Spark_" + k;
                sp.transform.SetParent(orb.transform, false);
                sp.transform.localPosition = new Vector3(Mathf.Cos(a) * 0.95f, (k - 1) * 0.22f, Mathf.Sin(a) * 0.95f);
                sp.transform.localScale = Vector3.one * 0.14f;
                DestroyCollider(sp);
                GreyboxAvatarFactory.ApplyColor(sp, k % 2 == 0 ? EiraniaTheme.SunGold : Color.white);
            }

            LandmarkNode node = new LandmarkNode
            {
                Index = index,
                Letter = letter,
                Position = worldPos,
                Root = root.transform,
                Medal = medalGo.transform,
                Orbiters = orb.transform,
                HaloRenderer = halo.GetComponent<Renderer>(),
                MedalBg = bg,
                Discovered = false
            };
            _landmarks.Add(node);
            return node;
        }

        public void SetLandmarkDiscovered(int index, bool discovered)
        {
            if (index < 0 || index >= _landmarks.Count) return;
            LandmarkNode n = _landmarks[index];
            n.Discovered = discovered;
            if (n.MedalBg != null)
            {
                n.MedalBg.color = discovered ? EiraniaTheme.CandyLemon : EiraniaTheme.CardCream;
            }
            if (n.HaloRenderer != null && n.HaloRenderer.sharedMaterial != null)
            {
                GreyboxAvatarFactory.ApplyColor(n.HaloRenderer.gameObject, discovered ? EiraniaTheme.MeadowGreen : new Color(1.0f, 0.84f, 0.25f, 1f));
            }
        }

        public void GuideToLandmark(int index)
        {
            if (index < 0 || index >= _landmarks.Count || _avatar == null) return;
            _guidedLandmarkIndex = index;
            _pendingLandmarkIndex = index;
            Vector3 target = _landmarks[index].Position;
            Vector3 dir = target - _avatar.position;
            dir.y = 0f;
            if (dir.magnitude <= 2.15f)
            {
                TriggerLandmark(index);
                return;
            }
            Vector3 stop = target - dir.normalized * 1.55f;
            SetWalkTarget(stop);
            _companionFollowing = true;
            if (_companionView != null) _companionView.PlayHappy();
        }

        public void SetCooldown(float seconds)
        {
            _retriggerCooldown = Mathf.Max(_retriggerCooldown, seconds);
            _pendingLandmarkIndex = -1;
            _hasWalkTarget = false;
        }

        public int GetNearestUndiscoveredIndex()
        {
            if (_avatar == null || _landmarks.Count == 0) return -1;
            if (_guidedLandmarkIndex >= 0 && _guidedLandmarkIndex < _landmarks.Count && !_landmarks[_guidedLandmarkIndex].Discovered)
            {
                return _guidedLandmarkIndex;
            }
            int best = -1;
            float bestD2 = float.MaxValue;
            Vector3 p = _avatar.position;
            for (int i = 0; i < _landmarks.Count; i++)
            {
                if (_landmarks[i].Discovered) continue;
                Vector3 d = _landmarks[i].Position - p;
                d.y = 0f;
                float d2 = d.sqrMagnitude;
                if (d2 < bestD2) { bestD2 = d2; best = i; }
            }
            return best;
        }

        private void CreateTapRipple()
        {
            GameObject r = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            r.name = "TapRipple";
            r.transform.SetParent(transform, false);
            r.transform.localScale = new Vector3(0.6f, 0.015f, 0.6f);
            DestroyCollider(r);
            GreyboxAvatarFactory.ApplyColor(r, new Color(1.0f, 0.90f, 0.35f, 1f));
            r.SetActive(false);
            _ripple = r.transform;
        }

        private void CreateCompassArrow()
        {
            GameObject root = new GameObject("GuideCompassArrow");
            root.transform.SetParent(transform, false);

            GameObject shaft = GameObject.CreatePrimitive(PrimitiveType.Cube);
            shaft.name = "Shaft";
            shaft.transform.SetParent(root.transform, false);
            shaft.transform.localPosition = new Vector3(0f, 0f, -0.08f);
            shaft.transform.localScale = new Vector3(0.18f, 0.04f, 0.34f);
            DestroyCollider(shaft);
            GreyboxAvatarFactory.ApplyColor(shaft, EiraniaTheme.SunGold);

            GameObject tipL = GameObject.CreatePrimitive(PrimitiveType.Cube);
            tipL.name = "TipL";
            tipL.transform.SetParent(root.transform, false);
            tipL.transform.localPosition = new Vector3(-0.12f, 0f, 0.14f);
            tipL.transform.localRotation = Quaternion.Euler(0f, 40f, 0f);
            tipL.transform.localScale = new Vector3(0.14f, 0.045f, 0.34f);
            DestroyCollider(tipL);
            GreyboxAvatarFactory.ApplyColor(tipL, EiraniaTheme.SunGold);

            GameObject tipR = GameObject.CreatePrimitive(PrimitiveType.Cube);
            tipR.name = "TipR";
            tipR.transform.SetParent(root.transform, false);
            tipR.transform.localPosition = new Vector3(0.12f, 0f, 0.14f);
            tipR.transform.localRotation = Quaternion.Euler(0f, -40f, 0f);
            tipR.transform.localScale = new Vector3(0.14f, 0.045f, 0.34f);
            DestroyCollider(tipR);
            GreyboxAvatarFactory.ApplyColor(tipR, EiraniaTheme.SunGold);

            _compassArrow = root.transform;
            root.SetActive(false);
        }

        private void Update()
        {
            float dt = Mathf.Clamp(Time.deltaTime, 0f, 0.05f);
            if (_retriggerCooldown > 0f) _retriggerCooldown -= Time.unscaledDeltaTime;

            if (ExplorationEnabled)
            {
                HandlePointerTap();
                UpdateAvatarMovement(dt);
                UpdateCompanionFollow(dt);
                UpdateCompassArrow();
            }
            UpdateCamera(dt);
            UpdateLandmarks(Time.time);
            UpdateRipple(dt);
            UpdatePropBounces(dt);
        }

        private void HandlePointerTap()
        {
            if (_cam == null) return;
            bool pressed = false;
            Vector2 screenPos = Vector2.zero;
            int pointerId = -1;

#if ENABLE_INPUT_SYSTEM
            Pointer ptr = Pointer.current;
            if (ptr != null && ptr.press.wasPressedThisFrame)
            {
                pressed = true;
                screenPos = ptr.position.ReadValue();
                pointerId = ptr.deviceId;
            }
#else
            if (Input.GetMouseButtonDown(0))
            {
                pressed = true;
                screenPos = Input.mousePosition;
            }
            else if (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began)
            {
                pressed = true;
                screenPos = Input.GetTouch(0).position;
                pointerId = Input.GetTouch(0).fingerId;
            }
#endif
            if (!pressed) return;

            // Ignore taps on any UI button/panel
            if (IsPointerOverUi(screenPos, pointerId)) return;

            Ray ray = _cam.ScreenPointToRay(screenPos);
            if (Mathf.Abs(ray.direction.y) < 0.01f) return;
            float t = -ray.origin.y / ray.direction.y;
            if (t < 0.2f || t > 85f) return;
            Vector3 hit = ray.origin + ray.direction * t;
            hit.y = 0f;

            // 1) Check if tapping any glowing landmark medal/ring directly
            for (int i = 0; i < _landmarks.Count; i++)
            {
                Vector3 d = _landmarks[i].Position - hit;
                d.y = 0f;
                // Also test proximity to elevated floating medal along the ray
                Vector3 medalWorld = _landmarks[i].Position + new Vector3(0f, 1.95f, 0f);
                float distToRay = Vector3.Cross(ray.direction, medalWorld - ray.origin).magnitude;
                if (d.sqrMagnitude <= 2.3f * 2.3f || distToRay <= 1.05f)
                {
                    GuideToLandmark(i);
                    ShowRipple(_landmarks[i].Position);
                    return;
                }
            }

            // 2) Check if tapping any interactive tree/stump/rock for a playful wobble
            for (int i = 0; i < _props.Count; i++)
            {
                PropBounce pb = _props[i];
                if (pb.Target == null) continue;
                Vector3 d = pb.Position - hit;
                d.y = 0f;
                if (d.sqrMagnitude <= pb.Radius * pb.Radius)
                {
                    pb.Timer = 0.001f;
                    if (OnPropTapped != null) OnPropTapped();
                    // Still walk gently nearby if far away
                    break;
                }
            }

            // 3) Clamp to natural forest clearing boundary and walk there
            _pendingLandmarkIndex = -1;
            Vector2 xz = new Vector2(hit.x, hit.z);
            if (xz.magnitude > WorldRadius) xz = xz.normalized * WorldRadius;
            SetWalkTarget(new Vector3(xz.x, 0f, xz.y));
        }

        private static readonly List<RaycastResult> _uiHits = new List<RaycastResult>(16);

        private static bool IsPointerOverUi(Vector2 screenPos, int pointerId)
        {
            if (EventSystem.current == null) return false;
            if (EventSystem.current.IsPointerOverGameObject()) return true;
            if (pointerId >= 0 && EventSystem.current.IsPointerOverGameObject(pointerId)) return true;
            PointerEventData ped = new PointerEventData(EventSystem.current) { position = screenPos };
            _uiHits.Clear();
            EventSystem.current.RaycastAll(ped, _uiHits);
            for (int i = 0; i < _uiHits.Count; i++)
            {
                // Ignore world-space floating letter medals so kids can tap them cleanly
                Canvas cv = _uiHits[i].gameObject.GetComponentInParent<Canvas>();
                if (cv != null && cv.renderMode == RenderMode.WorldSpace) continue;
                return true;
            }
            return false;
        }

        private void SetWalkTarget(Vector3 target)
        {
            _walkTarget = new Vector3(target.x, 0f, target.z);
            _hasWalkTarget = true;
            _companionFollowing = true;
            ShowRipple(_walkTarget);
            if (!_hasWalkedOnce)
            {
                _hasWalkedOnce = true;
                if (OnPlayerStartedWalking != null) OnPlayerStartedWalking();
            }
        }

        private void UpdateAvatarMovement(float dt)
        {
            if (_avatar == null) return;
            if (_hasWalkTarget)
            {
                Vector3 pos = _avatar.position;
                Vector3 flat = new Vector3(_walkTarget.x - pos.x, 0f, _walkTarget.z - pos.z);
                float dist = flat.magnitude;
                if (dist <= 0.14f)
                {
                    _avatar.position = new Vector3(_walkTarget.x, 0f, _walkTarget.z);
                    _hasWalkTarget = false;
                    if (_avatarView != null) _avatarView.SetMoveSpeed(0f);
                    if (_pendingLandmarkIndex >= 0)
                    {
                        int idx = _pendingLandmarkIndex;
                        _pendingLandmarkIndex = -1;
                        TriggerLandmark(idx);
                    }
                }
                else
                {
                    Vector3 dir = flat / dist;
                    float step = Mathf.Min(dist, WalkSpeed * dt);
                    Vector3 next = new Vector3(pos.x + dir.x * step, 0f, pos.z + dir.z * step);
                    // Soft sliding pushout around solid tree trunks & rocks so avatar walks around them smoothly
                    for (int k = 0; k < _props.Count; k++)
                    {
                        float minR = (_props[k].Radius >= 1.2f) ? 1.15f : 0.72f;
                        Vector3 away = next - new Vector3(_props[k].Position.x, 0f, _props[k].Position.z);
                        float d2 = away.sqrMagnitude;
                        if (d2 > 0.0001f && d2 < minR * minR)
                        {
                            float d = Mathf.Sqrt(d2);
                            next += (away / d) * (minR - d);
                        }
                    }
                    _walkCycle += dt * 11.5f;
                    next.y = Mathf.Abs(Mathf.Sin(_walkCycle)) * 0.12f;
                    _avatar.position = next;
                    Quaternion wantRot = Quaternion.LookRotation(dir, Vector3.up);
                    _avatar.rotation = Quaternion.Slerp(_avatar.rotation, wantRot, Mathf.Clamp01(dt * 12f));
                    if (_avatarView != null) _avatarView.SetMoveSpeed(WalkSpeed);
                }
            }
            else if (_avatar.position.y > 0.001f)
            {
                Vector3 p = _avatar.position;
                p.y = Mathf.MoveTowards(p.y, 0f, dt * 1.6f);
                _avatar.position = p;
            }

            // Proximity discovery of undiscovered landmarks while wandering
            if (_retriggerCooldown <= 0f)
            {
                Vector3 ap = _avatar.position;
                for (int i = 0; i < _landmarks.Count; i++)
                {
                    if (_landmarks[i].Discovered) continue;
                    // Don't auto-pop landmark A on frame 0 before player moves
                    if (!_hasWalkedOnce && i == 0) continue;
                    Vector3 d = _landmarks[i].Position - ap;
                    d.y = 0f;
                    if (d.sqrMagnitude <= 1.85f * 1.85f)
                    {
                        TriggerLandmark(i);
                        break;
                    }
                }
            }
        }

        private void TriggerLandmark(int index)
        {
            if (_retriggerCooldown > 0f) return;
            _retriggerCooldown = 1.1f;
            _hasWalkTarget = false;
            _pendingLandmarkIndex = -1;
            if (_avatarView != null) _avatarView.SetMoveSpeed(0f);
            if (index >= 0 && index < _landmarks.Count)
            {
                if (_avatarView != null) _avatarView.PlayHappy();
                if (_companionView != null) _companionView.PlayHappy();
                if (OnLandmarkTriggered != null) OnLandmarkTriggered(index);
            }
        }

        private void UpdateCompanionFollow(float dt)
        {
            if (_companion == null || _avatar == null) return;
            if (!_companionFollowing)
            {
                // Perched cozily on Lenteru's starting stump, facing camera/player
                float bob = Mathf.Sin(Time.time * 2.1f) * 0.025f;
                _companion.position = new Vector3(_companionPerchPos.x, _companionPerchPos.y + bob, _companionPerchPos.z);
                return;
            }
            Vector3 desired = _avatar.position + new Vector3(1.35f, 0.85f + Mathf.Sin(Time.time * 3.1f) * 0.14f, 0.55f);
            int nextIdx = GetNearestUndiscoveredIndex();
            if (!_hasWalkTarget && nextIdx >= 0)
            {
                Vector3 toGoal = _landmarks[nextIdx].Position - _avatar.position;
                toGoal.y = 0f;
                if (toGoal.sqrMagnitude > 4f)
                {
                    Vector3 dir = toGoal.normalized;
                    desired = _avatar.position + dir * 2.1f + new Vector3(0f, 1.05f + Mathf.Sin(Time.time * 3.4f) * 0.16f, 0f);
                }
            }
            _companion.position = Vector3.Lerp(_companion.position, desired, Mathf.Clamp01(dt * 3.6f));
            Vector3 look = _hasWalkTarget ? (_walkTarget - _companion.position) : (_avatar.position - _companion.position);
            look.y = 0f;
            if (look.sqrMagnitude > 0.04f)
            {
                _companion.rotation = Quaternion.Slerp(_companion.rotation, Quaternion.LookRotation(look.normalized, Vector3.up), Mathf.Clamp01(dt * 6f));
            }
        }

        private void UpdateCamera(float dt)
        {
            if (_cam == null || _avatar == null) return;
            Vector3 anchor = _hasWalkedOnce ? new Vector3(_avatar.position.x, 0f, _avatar.position.z) : new Vector3(0.0f, 0f, 0.0f);
            Vector3 wantPos = _hasWalkedOnce ? (anchor + _camOffset) : new Vector3(0.15f, 3.05f, -6.2f);
            Vector3 wantLook = _hasWalkedOnce ? (anchor + _camLookOffset) : new Vector3(0.0f, 1.05f, 2.0f);
            _cam.transform.position = Vector3.SmoothDamp(_cam.transform.position, wantPos, ref _camVelocity, 0.28f, 30f, dt);
            Quaternion wantRot = Quaternion.LookRotation(wantLook - _cam.transform.position, Vector3.up);
            _cam.transform.rotation = Quaternion.Slerp(_cam.transform.rotation, wantRot, Mathf.Clamp01(dt * 7f));
        }

        private void UpdateCompassArrow()
        {
            if (_compassArrow == null || _avatar == null) return;
            int idx = GetNearestUndiscoveredIndex();
            if (idx < 0 || !_hasWalkedOnce)
            {
                if (_compassArrow.gameObject.activeSelf) _compassArrow.gameObject.SetActive(false);
                return;
            }
            Vector3 d = _landmarks[idx].Position - _avatar.position;
            d.y = 0f;
            if (d.magnitude < 2.6f)
            {
                if (_compassArrow.gameObject.activeSelf) _compassArrow.gameObject.SetActive(false);
                return;
            }
            if (!_compassArrow.gameObject.activeSelf) _compassArrow.gameObject.SetActive(true);
            Vector3 dir = d.normalized;
            float pulse = 1.25f + Mathf.Sin(Time.time * 4.2f) * 0.14f;
            _compassArrow.position = new Vector3(_avatar.position.x, 0.09f, _avatar.position.z) + dir * pulse;
            _compassArrow.rotation = Quaternion.LookRotation(dir, Vector3.up);
        }

        private void UpdateLandmarks(float t)
        {
            for (int i = 0; i < _landmarks.Count; i++)
            {
                LandmarkNode n = _landmarks[i];
                if (n.Medal != null)
                {
                    float y = 1.85f + Mathf.Sin(t * 2.4f + i * 1.1f) * 0.14f;
                    n.Medal.localPosition = new Vector3(0f, y, 0f);
                    if (_cam != null)
                    {
                        // Parallel camera-plane billboard keeps circular medals perfectly round near screen edges
                        n.Medal.rotation = _cam.transform.rotation;
                    }
                    float s = n.Discovered ? 0.0056f : 0.0066f;
                    n.Medal.localScale = Vector3.one * s;
                }
                if (n.Orbiters != null)
                {
                    n.Orbiters.Rotate(0f, (n.Discovered ? 45f : 95f) * Time.deltaTime, 0f, Space.Self);
                }
            }
        }

        private void ShowRipple(Vector3 pos)
        {
            if (_ripple == null) return;
            _ripple.position = new Vector3(pos.x, 0.03f, pos.z);
            _ripple.localScale = new Vector3(0.35f, 0.015f, 0.35f);
            _ripple.gameObject.SetActive(true);
            _rippleTimer = 0f;
        }

        private void UpdateRipple(float dt)
        {
            if (_ripple == null || _rippleTimer < 0f) return;
            _rippleTimer += dt;
            float u = _rippleTimer / 0.42f;
            if (u >= 1f)
            {
                _ripple.gameObject.SetActive(false);
                _rippleTimer = -1f;
                return;
            }
            float s = Mathf.Lerp(0.35f, 1.55f, u);
            float h = Mathf.Lerp(0.02f, 0.002f, u);
            _ripple.localScale = new Vector3(s, h, s);
        }

        private void UpdatePropBounces(float dt)
        {
            for (int i = 0; i < _props.Count; i++)
            {
                PropBounce pb = _props[i];
                if (pb.Timer < 0f || pb.Target == null) continue;
                pb.Timer += dt;
                float u = pb.Timer / 0.45f;
                if (u >= 1f)
                {
                    pb.Target.localScale = pb.BaseScale;
                    pb.Timer = -1f;
                    continue;
                }
                float damp = (1f - u) * (1f - u);
                float w = Mathf.Sin(u * Mathf.PI * 3.0f) * 0.14f * damp;
                pb.Target.localScale = new Vector3(pb.BaseScale.x * (1f + w), pb.BaseScale.y * (1f - w * 1.15f), pb.BaseScale.z * (1f + w));
            }
        }

        private static void DestroyCollider(GameObject go)
        {
            Collider c = go.GetComponent<Collider>();
            if (c != null) Destroy(c);
        }
    }
}

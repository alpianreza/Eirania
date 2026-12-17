using System.Collections.Generic;
using System.Globalization;
using Eirania.Core;
using Eirania.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Eirania.App
{
    /// <summary>
    /// Adult-gated challenge (MATH + HOLD_3S) protecting Settings / Parent Dashboard.
    /// Zero punishment on failed attempts.
    /// </summary>
    public sealed class ParentGateController : MonoBehaviour
    {
        private AppContext _ctx;
        private ParentGateMode _mode = ParentGateMode.MATH;
        private MathGateChallenge _challenge;

        private Text _titleText;
        private Text _promptText;
        private Text _errorText;
        private Text _submitBtnText;
        private Text _switchBtnText;
        private Text _backBtnText;
        private Text _holdBtnText;
        private Text _holdProgressText;
        private InputField _answerInput;
        private GameObject _mathGroup;
        private GameObject _holdGroup;
        private HoldButton _holdButton;

        public MathGateChallenge CurrentChallenge { get { return _challenge; } }

        private void Start()
        {
            _ctx = AppContext.EnsureInitialized();
            _challenge = _ctx.ParentGate.CreateMathChallenge();
            BuildUi();
            RefreshView();
        }

        private void BuildUi()
        {
            RectTransform safe = UiFactory.CreateRootCanvas("ParentGateCanvas", EiraniaTheme.CreamCanvas);

            Button backBtn = UiFactory.CreateButton(
                safe,
                "BackButton",
                string.Empty,
                EiraniaTheme.WarmCard,
                EiraniaTheme.DeepNavy,
                delegate { SceneRouter.ReturnFromParentArea(); },
                out _backBtnText,
                26);
            UiFactory.SetAnchors(backBtn.GetComponent<RectTransform>(), 0.03f, 0.87f, 0.19f, 0.96f);

            Image card = UiFactory.CreatePanel(safe, "GateCard", EiraniaTheme.WarmCard);
            UiFactory.SetAnchors(card.rectTransform, 0.24f, 0.18f, 0.76f, 0.84f);
            Outline o = card.gameObject.AddComponent<Outline>();
            o.effectColor = EiraniaTheme.DeepNavy;
            o.effectDistance = new Vector2(3f, -3f);

            VerticalLayoutGroup vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(48, 48, 40, 40);
            vlg.spacing = 22f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            _titleText = UiFactory.CreateText(card.transform, "Title", string.Empty, 48, EiraniaTheme.DeepNavy, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.EnsureLayout(_titleText.gameObject, 68f);

            _promptText = UiFactory.CreateText(card.transform, "Prompt", string.Empty, 34, EiraniaTheme.SkyBlueDark, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.EnsureLayout(_promptText.gameObject, 78f);

            // Math group
            _mathGroup = new GameObject("MathGroup");
            _mathGroup.transform.SetParent(card.transform, false);
            VerticalLayoutGroup mv = _mathGroup.AddComponent<VerticalLayoutGroup>();
            mv.spacing = 18f;
            mv.childControlWidth = true;
            mv.childControlHeight = true;
            mv.childForceExpandWidth = true;
            mv.childForceExpandHeight = false;

            _answerInput = UiFactory.CreateInputField(_mathGroup.transform, "AnswerInput", string.Empty, 6, 36);
            _answerInput.contentType = InputField.ContentType.IntegerNumber;
            UiFactory.EnsureLayout(_answerInput.gameObject, 80f);

            Button submitBtn = UiFactory.CreateButton(
                _mathGroup.transform,
                "SubmitButton",
                string.Empty,
                EiraniaTheme.SkyBlueDark,
                EiraniaTheme.PureWhite,
                SubmitMath,
                out _submitBtnText,
                32);
            UiFactory.EnsureLayout(submitBtn.gameObject, 86f);

            // Hold 3s group
            _holdGroup = new GameObject("HoldGroup");
            _holdGroup.transform.SetParent(card.transform, false);
            VerticalLayoutGroup hv = _holdGroup.AddComponent<VerticalLayoutGroup>();
            hv.spacing = 16f;
            hv.childControlWidth = true;
            hv.childControlHeight = true;
            hv.childForceExpandWidth = true;
            hv.childForceExpandHeight = false;

            Button holdBtn = UiFactory.CreateButton(
                _holdGroup.transform,
                "Hold3sButton",
                string.Empty,
                EiraniaTheme.SunGold,
                EiraniaTheme.DeepNavy,
                null,
                out _holdBtnText,
                34);
            UiFactory.EnsureLayout(holdBtn.gameObject, 110f);
            _holdButton = holdBtn.gameObject.AddComponent<HoldButton>();
            _holdButton.RequiredMilliseconds = ParentGateService.RequiredHoldMs;
            _holdButton.OnProgressChanged = HandleHoldProgress;
            _holdButton.OnHoldCompleted = HandleHoldCompleted;

            _holdProgressText = UiFactory.CreateText(_holdGroup.transform, "HoldProgress", string.Empty, 24, EiraniaTheme.DeepNavy);
            UiFactory.EnsureLayout(_holdProgressText.gameObject, 42f);

            _errorText = UiFactory.CreateText(card.transform, "Error", string.Empty, 24, EiraniaTheme.ParentAlertRed, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.EnsureLayout(_errorText.gameObject, 40f);

            Button switchBtn = UiFactory.CreateButton(
                card.transform,
                "SwitchModeButton",
                string.Empty,
                EiraniaTheme.CreamCanvas,
                EiraniaTheme.DeepNavy,
                ToggleMode,
                out _switchBtnText,
                24);
            UiFactory.EnsureLayout(switchBtn.gameObject, 64f);
        }

        public bool SubmitMathInput(string rawInput)
        {
            bool ok = _ctx.ParentGate.VerifyMathAnswer(_challenge, rawInput);
            if (ok)
            {
                _errorText.text = string.Empty;
                SceneRouter.EnterSettingsIfUnlocked(true);
                return true;
            }
            _errorText.text = _ctx.L("parent_gate.wrong_retry");
            _challenge = _ctx.ParentGate.CreateMathChallenge();
            if (_answerInput != null) _answerInput.text = string.Empty;
            RefreshView();
            return false;
        }

        private void SubmitMath()
        {
            SubmitMathInput(_answerInput != null ? _answerInput.text : string.Empty);
        }

        private void ToggleMode()
        {
            _mode = (_mode == ParentGateMode.MATH) ? ParentGateMode.HOLD_3S : ParentGateMode.MATH;
            _errorText.text = string.Empty;
            if (_holdButton != null) _holdButton.ResetHold();
            RefreshView();
        }

        private void HandleHoldProgress(float heldMs)
        {
            Dictionary<string, string> tok = new Dictionary<string, string>();
            tok["seconds"] = (heldMs / 1000f).ToString("0.0", CultureInfo.InvariantCulture);
            _holdProgressText.text = _ctx.LF("parent_gate.hold_progress", tok);
        }

        private void HandleHoldCompleted()
        {
            if (_ctx.ParentGate.VerifyHoldDuration(ParentGateService.RequiredHoldMs))
            {
                SceneRouter.EnterSettingsIfUnlocked(true);
            }
        }

        private void RefreshView()
        {
            _titleText.text = _ctx.L("parent_gate.title");
            _backBtnText.text = _ctx.L("hud.back");
            _submitBtnText.text = _ctx.L("parent_gate.submit");
            _holdBtnText.text = _ctx.L("parent_gate.hold_button");
            Text ph = _answerInput.placeholder as Text;
            if (ph != null) ph.text = _ctx.L("parent_gate.input_placeholder");

            bool isMath = (_mode == ParentGateMode.MATH);
            _mathGroup.SetActive(isMath);
            _holdGroup.SetActive(!isMath);

            if (isMath)
            {
                Dictionary<string, string> tok = new Dictionary<string, string>();
                tok["a"] = _challenge.FactorA.ToString(CultureInfo.InvariantCulture);
                tok["b"] = _challenge.FactorB.ToString(CultureInfo.InvariantCulture);
                _promptText.text = _ctx.LF("parent_gate.math_prompt", tok);
                _switchBtnText.text = _ctx.L("parent_gate.switch_hold");
            }
            else
            {
                _promptText.text = _ctx.L("parent_gate.hold_prompt");
                _switchBtnText.text = _ctx.L("parent_gate.switch_math");
                HandleHoldProgress(0f);
            }
        }
    }
}

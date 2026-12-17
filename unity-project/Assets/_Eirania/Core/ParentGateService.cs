using System;

namespace Eirania.Core
{
    public enum ParentGateMode
    {
        MATH = 0,
        HOLD_3S = 1
    }

    public sealed class MathGateChallenge
    {
        public int FactorA { get; private set; }
        public int FactorB { get; private set; }
        public int ExpectedAnswer { get { return FactorA * FactorB; } }

        public MathGateChallenge(int a, int b)
        {
            FactorA = a;
            FactorB = b;
        }
    }

    /// <summary>
    /// Adult-gated check before entering Parent Dashboard, character naming, or language mode controls.
    /// Never penalizes a child on failed attempt.
    /// </summary>
    public sealed class ParentGateService
    {
        public const int RequiredHoldMs = 3000;
        private readonly Random _rng;

        public ParentGateService(int? seed = null)
        {
            _rng = seed.HasValue ? new Random(seed.Value) : new Random();
        }

        public MathGateChallenge CreateMathChallenge()
        {
            int a = _rng.Next(6, 13);
            int b = _rng.Next(4, 10);
            return new MathGateChallenge(a, b);
        }

        public bool VerifyMathAnswer(MathGateChallenge challenge, string userInput)
        {
            if (challenge == null || string.IsNullOrWhiteSpace(userInput)) return false;
            int parsed;
            if (!int.TryParse(userInput.Trim(), out parsed)) return false;
            return parsed == challenge.ExpectedAnswer;
        }

        public bool VerifyHoldDuration(int heldMilliseconds)
        {
            return heldMilliseconds >= RequiredHoldMs;
        }
    }
}

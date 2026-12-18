using UnityEngine;

namespace Eirania.App
{
    /// <summary>
    /// Lightweight zero-GC ambient motion for M4 world life in W01_LETTER_FOREST:
    /// gentle breeze sway for trees & grass tufts, or soft idle bobbing for accents.
    /// </summary>
    public sealed class AmbientPropMotion : MonoBehaviour
    {
        public float SwayDegrees = 1.6f;
        public float SwaySpeed = 0.85f;
        public float PhaseOffset = 0f;
        public float BobMeters = 0f;

        private Quaternion _baseRotation;
        private Vector3 _baseLocalPos;

        private void Awake()
        {
            _baseRotation = transform.localRotation;
            _baseLocalPos = transform.localPosition;
        }

        private void Update()
        {
            float t = Time.time * SwaySpeed + PhaseOffset;
            if (SwayDegrees > 0.001f)
            {
                float rx = Mathf.Sin(t) * SwayDegrees;
                float rz = Mathf.Cos(t * 0.77f) * (SwayDegrees * 0.65f);
                transform.localRotation = _baseRotation * Quaternion.Euler(rx, 0f, rz);
            }
            if (BobMeters > 0.0001f)
            {
                Vector3 p = _baseLocalPos;
                p.y += Mathf.Sin(t * 1.4f) * BobMeters;
                transform.localPosition = p;
            }
        }
    }
}

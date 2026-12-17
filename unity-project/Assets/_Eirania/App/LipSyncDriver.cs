using System.Collections.Generic;
using Eirania.Core;
using Eirania.Localization;
using UnityEngine;

namespace Eirania.App
{
    /// <summary>
    /// Viseme-driven lip-sync stub bound to the 6 standardized viseme blendshapes
    /// (jawOpen, mouthEE, mouthO, mouthFunnel, mouthClosedMBP, mouthFV).
    /// Supports JSON viseme timelines (viseme_metadata_contract.json) and amplitude-envelope fallback.
    /// </summary>
    public sealed class LipSyncDriver : MonoBehaviour, IVisemeConsumer
    {
        public static readonly string[] ChannelNames = new string[]
        {
            "jawOpen",
            "mouthEE",
            "mouthO",
            "mouthFunnel",
            "mouthClosedMBP",
            "mouthFV"
        };

        private SkinnedMeshRenderer _faceMesh;
        private readonly int[] _channelIndices = new int[] { -1, -1, -1, -1, -1, -1 };
        private readonly float[] _currentWeights = new float[6];
        private List<float[]> _timelineFrames;
        private float _timelineFps = 30f;
        private float _elapsedSec;
        private float _estimatedDurationSec;

        public bool IsActive { get; private set; }
        public string ActiveClipKey { get; private set; }
        public int BoundChannelCount { get; private set; }

        public void BindFaceMesh(SkinnedMeshRenderer faceMesh)
        {
            _faceMesh = faceMesh;
            BoundChannelCount = 0;
            for (int i = 0; i < 6; i++)
            {
                _channelIndices[i] = -1;
                if (_faceMesh != null && _faceMesh.sharedMesh != null)
                {
                    int idx = _faceMesh.sharedMesh.GetBlendShapeIndex(ChannelNames[i]);
                    _channelIndices[i] = idx;
                    if (idx >= 0) BoundChannelCount++;
                }
            }
        }

        public bool LoadVisemeTimelineJson(string json)
        {
            _timelineFrames = null;
            if (string.IsNullOrEmpty(json)) return false;
            Dictionary<string, object> root = SimpleJson.Parse(json) as Dictionary<string, object>;
            if (root == null) return false;

            object fpsObj;
            if (root.TryGetValue("fps", out fpsObj) && fpsObj is double)
            {
                _timelineFps = Mathf.Max(1f, (float)(double)fpsObj);
            }
            object framesObj;
            if (!root.TryGetValue("frames", out framesObj)) return false;
            List<object> rawFrames = framesObj as List<object>;
            if (rawFrames == null || rawFrames.Count == 0) return false;

            List<float[]> parsed = new List<float[]>(rawFrames.Count);
            for (int i = 0; i < rawFrames.Count; i++)
            {
                List<object> row = rawFrames[i] as List<object>;
                if (row == null || row.Count < 6) continue;
                float[] f = new float[6];
                for (int c = 0; c < 6; c++)
                {
                    f[c] = (row[c] is double) ? Mathf.Clamp01((float)(double)row[c]) : 0f;
                }
                parsed.Add(f);
            }
            if (parsed.Count == 0) return false;
            _timelineFrames = parsed;
            return true;
        }

        public void BeginSpeech(string clipKey, float estimatedDurationSec)
        {
            ActiveClipKey = clipKey ?? string.Empty;
            _estimatedDurationSec = Mathf.Max(0.1f, estimatedDurationSec);
            _elapsedSec = 0f;
            IsActive = true;
        }

        public void EndSpeech()
        {
            IsActive = false;
            _elapsedSec = 0f;
            ApplyVisemeFrame(0f, 0f, 0f, 0f, 0f, 0f);
        }

        public void ApplyVisemeFrame(float jawOpen, float mouthEE, float mouthO, float mouthFunnel, float mouthClosedMBP, float mouthFV)
        {
            _currentWeights[0] = Mathf.Clamp01(jawOpen);
            _currentWeights[1] = Mathf.Clamp01(mouthEE);
            _currentWeights[2] = Mathf.Clamp01(mouthO);
            _currentWeights[3] = Mathf.Clamp01(mouthFunnel);
            _currentWeights[4] = Mathf.Clamp01(mouthClosedMBP);
            _currentWeights[5] = Mathf.Clamp01(mouthFV);

            if (_faceMesh == null) return;
            for (int i = 0; i < 6; i++)
            {
                if (_channelIndices[i] >= 0)
                {
                    _faceMesh.SetBlendShapeWeight(_channelIndices[i], _currentWeights[i] * 100f);
                }
            }
        }

        public float GetChannelWeight(int index)
        {
            if (index < 0 || index >= 6) return 0f;
            return _currentWeights[index];
        }

        private void Update()
        {
            if (!IsActive) return;
            _elapsedSec += Time.deltaTime;
            if (_elapsedSec >= _estimatedDurationSec)
            {
                EndSpeech();
                return;
            }

            if (_timelineFrames != null && _timelineFrames.Count > 0)
            {
                int idx = Mathf.Clamp(Mathf.FloorToInt(_elapsedSec * _timelineFps), 0, _timelineFrames.Count - 1);
                float[] f = _timelineFrames[idx];
                ApplyVisemeFrame(f[0], f[1], f[2], f[3], f[4], f[5]);
                return;
            }

            // Soft procedural syllable envelope fallback while M4 audio clips are not yet produced.
            float env = Mathf.Abs(Mathf.Sin(_elapsedSec * 14f)) * 0.65f;
            ApplyVisemeFrame(env, env * 0.2f, 0f, 0f, 0f, 0f);
        }
    }
}

using BepInEx.Configuration;
using UnityEngine;

namespace BananaMenu
{
    internal sealed class PerformanceOptimizer
    {
        private readonly ConfigEntry<bool> _enabled;
        private readonly int _originalVSyncCount;
        private readonly int _originalAntiAliasing;
        private readonly ShadowQuality _originalShadows;
        private readonly float _originalShadowDistance;
        private readonly float _originalLodBias;
        private readonly int _originalTargetFrameRate;
        private float _lastSampleTime;
        private int _sampledFrames;

        public bool Enabled { get { return _enabled.Value; } }
        public int FramesPerSecond { get; private set; }
        public float FrameTimeMilliseconds { get; private set; }

        public PerformanceOptimizer(ConfigFile config)
        {
            _enabled = config.Bind("Performance", "Enabled", false,
                "Use the optional lower-cost PC graphics profile.");
            _originalVSyncCount = QualitySettings.vSyncCount;
            _originalAntiAliasing = QualitySettings.antiAliasing;
            _originalShadows = QualitySettings.shadows;
            _originalShadowDistance = QualitySettings.shadowDistance;
            _originalLodBias = QualitySettings.lodBias;
            _originalTargetFrameRate = Application.targetFrameRate;
            _lastSampleTime = Time.unscaledTime;

            if (_enabled.Value) ApplyProfile();
        }

        public void Tick()
        {
            _sampledFrames++;
            float now = Time.unscaledTime;
            float elapsed = now - _lastSampleTime;
            if (elapsed < 1f) return;

            FramesPerSecond = Mathf.RoundToInt(_sampledFrames / elapsed);
            FrameTimeMilliseconds = FramesPerSecond > 0 ? 1000f / FramesPerSecond : 0f;
            _sampledFrames = 0;
            _lastSampleTime = now;
        }

        public void SetEnabled(bool enabled)
        {
            if (_enabled.Value == enabled) return;
            _enabled.Value = enabled;
            if (enabled) ApplyProfile();
            else RestoreOriginalSettings();
        }

        public void RestoreOnShutdown()
        {
            if (_enabled.Value) RestoreOriginalSettings();
        }

        private static void ApplyProfile()
        {
            QualitySettings.vSyncCount = 0;
            QualitySettings.antiAliasing = 0;
            QualitySettings.shadows = ShadowQuality.Disable;
            QualitySettings.shadowDistance = 0f;
            QualitySettings.lodBias = 0.7f;
            Application.targetFrameRate = 120;
        }

        private void RestoreOriginalSettings()
        {
            QualitySettings.vSyncCount = _originalVSyncCount;
            QualitySettings.antiAliasing = _originalAntiAliasing;
            QualitySettings.shadows = _originalShadows;
            QualitySettings.shadowDistance = _originalShadowDistance;
            QualitySettings.lodBias = _originalLodBias;
            Application.targetFrameRate = _originalTargetFrameRate;
        }
    }
}

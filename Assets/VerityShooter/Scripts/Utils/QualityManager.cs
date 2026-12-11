using UnityEngine;
using VerityShooter.Core;

namespace VerityShooter.Utils
{
    public static class QualityManager
    {
        public static event System.Action<GameQuality> Changed;

        public static GameQuality Current { get; private set; } = GameQuality.Medium;

        public static void Apply(GameQuality quality, Camera camera, GameSettings settings = null)
        {
            Current = quality;
            switch (quality)
            {
                case GameQuality.Low:
                    QualitySettings.shadows = ShadowQuality.Disable;
                    QualitySettings.shadowDistance = 30f;
                    QualitySettings.shadowCascades = 0;
                    QualitySettings.shadowResolution = ShadowResolution.Low;
                    QualitySettings.antiAliasing = 0;
                    QualitySettings.pixelLightCount = 1;
                    QualitySettings.lodBias = 0.75f;
                    QualitySettings.maximumLODLevel = 2;
                    break;
                case GameQuality.High:
                    QualitySettings.shadows = ShadowQuality.All;
                    QualitySettings.shadowDistance = 95f;
                    QualitySettings.shadowCascades = 4;
                    QualitySettings.shadowResolution = ShadowResolution.High;
                    QualitySettings.antiAliasing = 4;
                    QualitySettings.pixelLightCount = 4;
                    QualitySettings.lodBias = 1.25f;
                    QualitySettings.maximumLODLevel = 0;
                    break;
                default:
                    QualitySettings.shadows = ShadowQuality.HardOnly;
                    QualitySettings.shadowDistance = 65f;
                    QualitySettings.shadowCascades = 2;
                    QualitySettings.shadowResolution = ShadowResolution.Medium;
                    QualitySettings.antiAliasing = 2;
                    QualitySettings.pixelLightCount = 2;
                    QualitySettings.lodBias = 1.0f;
                    QualitySettings.maximumLODLevel = 0;
                    break;
            }

            if (settings != null)
            {
                ApplyFrameSettings(settings);
            }
            else
            {
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = quality == GameQuality.High ? 120 : (quality == GameQuality.Low ? 60 : 90);
            }

            if (camera != null)
            {
                camera.farClipPlane = quality == GameQuality.Low ? 230f : (quality == GameQuality.High ? 420f : 320f);
                camera.allowDynamicResolution = true;
                float scale = quality == GameQuality.Low ? 0.72f : (quality == GameQuality.High ? 1f : 0.88f);
                ScalableBufferManager.ResizeBuffers(scale, scale);
                if (settings != null) camera.fieldOfView = Mathf.Clamp(settings.fieldOfView, 60f, 100f);
            }

            Changed?.Invoke(quality);
        }

        /// <summary>Applies vsync, frame cap and the saved window resolution.</summary>
        public static void ApplyDisplay(GameSettings settings)
        {
            if (settings == null) return;

            settings.resolutionWidth = Mathf.Clamp(settings.resolutionWidth, 1024, 3840);
            settings.resolutionHeight = Mathf.Clamp(settings.resolutionHeight, 600, 2160);
            settings.fullscreenMode = Mathf.Clamp(settings.fullscreenMode, 0, 2);
            settings.fpsLimit = settings.fpsLimit <= 0 ? 0 : Mathf.Clamp(settings.fpsLimit, 30, 240);

            FullScreenMode mode = settings.fullscreenMode == 0
                ? FullScreenMode.Windowed
                : (settings.fullscreenMode == 2 ? FullScreenMode.ExclusiveFullScreen : FullScreenMode.FullScreenWindow);

            if (Screen.width != settings.resolutionWidth || Screen.height != settings.resolutionHeight ||
                Screen.fullScreenMode != mode)
            {
                Screen.SetResolution(settings.resolutionWidth, settings.resolutionHeight, mode);
            }

            ApplyFrameSettings(settings);
        }

        private static void ApplyFrameSettings(GameSettings settings)
        {
            QualitySettings.vSyncCount = settings.vsync ? 1 : 0;
            Application.targetFrameRate = settings.vsync ? -1 : (settings.fpsLimit <= 0 ? -1 : settings.fpsLimit);
        }
    }
}

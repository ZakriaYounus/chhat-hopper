using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Applies the Low / Medium / High graphics setting (Optimization topic, Profiler-guided).
///
/// Before: "High" (the default) used the PC render profile everywhere, including the browser and phones:
/// 4 soft shadow cascades at 2048 px, extra full-screen depth and colour copy passes, HDR, bloom and
/// high-quality SMAA. On integrated / phone GPUs that is far too heavy, so the game stuttered.
/// Now web and phones use the light Mobile profile, tuned per level, and run at 60 fps instead of 30 on Android.
///
///                 render scale  HDR  shadows        post-processing  anti-aliasing
///   Desktop High  1.0 (PC)      on   soft, 4 casc.  full bloom       SMAA high
///   Web/phone High 1.0          on   hard, 1 casc.  light bloom      FXAA
///   Medium        0.85          off  hard, short    light bloom      none
///   Low           0.7           off  none           none             none
/// </summary>
public static class GraphicsQuality
{
    public const int Low = 0, Medium = 1, High = 2;

    /// <summary>Web and phones have weaker GPUs; a fresh install starts on Medium there.</summary>
    public static bool IsLightPlatform => Application.isMobilePlatform || Application.platform == RuntimePlatform.WebGLPlayer;
    public static int DefaultLevel => IsLightPlatform ? Medium : High;

    static UniversalRenderPipelineAsset runtimeAsset;   // a copy, so the project's asset files are never changed

    public static void Apply(int level)
    {
        level = Mathf.Clamp(level, Low, High);
        Application.targetFrameRate = 60;               // Android defaults to 30 fps
        if (IsLightPlatform) QualitySettings.vSyncCount = 0;

        bool desktopHigh = level == High && !IsLightPlatform;
        // Quality level 0 = "Mobile" profile, 1 = "PC" profile (ProjectSettings > Quality).
        int index = desktopHigh ? Mathf.Min(1, QualitySettings.names.Length - 1) : 0;
        QualitySettings.SetQualityLevel(index, true);

        if (!desktopHigh && QualitySettings.renderPipeline is UniversalRenderPipelineAsset source)
        {
            if (runtimeAsset) Object.Destroy(runtimeAsset);
            runtimeAsset = Object.Instantiate(source);
            runtimeAsset.name = source.name + " (runtime " + level + ")";
            runtimeAsset.renderScale = level == High ? 1f : level == Medium ? 0.85f : 0.7f;
            runtimeAsset.supportsHDR = level == High;
            runtimeAsset.supportsCameraDepthTexture = false;   // no extra full-screen copy passes
            runtimeAsset.supportsCameraOpaqueTexture = false;
            runtimeAsset.msaaSampleCount = 1;
            runtimeAsset.shadowCascadeCount = 1;
            runtimeAsset.shadowDistance = level == Low ? 0f : level == Medium ? 30f : 45f;
            QualitySettings.renderPipeline = runtimeAsset;
        }

        // The sun: soft shadows only on desktop High.
        foreach (var light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (light.type == LightType.Directional)
                light.shadows = level == Low ? LightShadows.None : desktopHigh ? LightShadows.Soft : LightShadows.Hard;

        // Camera: post-processing and anti-aliasing.
        var cam = Camera.main;
        if (cam)
        {
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = level != Low;
            data.antialiasing = desktopHigh ? AntialiasingMode.SubpixelMorphologicalAntiAliasing
                              : level == High ? AntialiasingMode.FastApproximateAntialiasing : AntialiasingMode.None;
            data.antialiasingQuality = AntialiasingQuality.High;
        }

        // Bloom: a cheaper blur (quarter resolution, fewer passes) except on desktop High.
        foreach (var volume in Object.FindObjectsByType<Volume>(FindObjectsSortMode.None))
        {
            if (!volume.isGlobal || volume.sharedProfile == null) continue;
            if (volume.profile.TryGet(out Bloom bloom))   // .profile = this scene's own copy
            {
                bloom.downscale.Override(desktopHigh ? BloomDownscaleMode.Half : BloomDownscaleMode.Quarter);
                bloom.maxIterations.Override(desktopHigh ? 6 : 3);
            }
        }
    }
}

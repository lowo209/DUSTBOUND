using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static Dustbound.Ink;
using static UnityEngine.Mathf;

namespace Dustbound
{
    public sealed class Look
    {
        public readonly Material paint,
            sky,
            spray;
        public readonly Texture2D grain;
        readonly Light sun;
        readonly Camera camera;
        readonly VolumeProfile profile;
        readonly Volume volume;
        Bloom bloom;
        Vignette vignette;
        ColorAdjustments grade;
        public float wet,
            flurry;
        public Color haze;
        public int detail = 2;
        // Restore the shared pipeline asset after testing graphics presets in Play mode.
#if UNITY_EDITOR
        readonly UniversalRenderPipelineAsset editorPipeline;
        readonly float originalScale,
            originalDistance,
            originalVolume;
        readonly int originalSamples,
            originalMapSize,
            originalVsync,
            originalLimit;
#endif

        public Look(Camera view, Light source)
        {
#if UNITY_EDITOR
            editorPipeline = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
            originalScale = editorPipeline.renderScale;
            originalSamples = editorPipeline.msaaSampleCount;
            originalDistance = editorPipeline.shadowDistance;
            originalMapSize = editorPipeline.mainLightShadowmapResolution;
            originalVsync = QualitySettings.vSyncCount;
            originalLimit = Application.targetFrameRate;
            originalVolume = AudioListener.volume;
#endif
            camera = view;
            sun = source;
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.allowHDR = true;
            camera.allowMSAA = true;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = .89f;
            sun.shadowBias = .19f;
            sun.shadowNormalBias = .32f;
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Hex(0xc3e8ff);
            RenderSettings.ambientEquatorColor = Hex(0xabafa9);
            RenderSettings.ambientGroundColor = Hex(0x875738);
            grain = Resources.Load<Texture2D>("Grain");
            paint = new Material(Resources.Load<Shader>("Enamel"));
            sky = new Material(Resources.Load<Shader>("Sky"));
            spray = new Material(Resources.Load<Shader>("Soft"));
            paint.SetTexture("_Grain", grain);
            sky.SetTexture("_Grain", grain);
            RenderSettings.skybox = sky;
            volume = Object.FindAnyObjectByType<Volume>();
            if (volume == null)
                volume = new GameObject("Colour grade").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10;
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            volume.profile = profile;
            bloom = profile.Add<Bloom>();
            bloom.threshold.Override(1.05f);
            bloom.intensity.Override(.16f);
            bloom.scatter.Override(.59f);
            grade = profile.Add<ColorAdjustments>();
            grade.contrast.Override(6);
            grade.saturation.Override(7);
            vignette = profile.Add<Vignette>();
            vignette.intensity.Override(.19f);
            vignette.smoothness.Override(.55f);
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        }

        public void Quality(int amount, int limit)
        {
            detail = amount;
            var rp = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
            rp.renderScale = amount == 0 ? .80f : 1;
            rp.msaaSampleCount =
                amount == 2 ? 4
                : amount == 1 ? 2
                : 1;
            rp.shadowDistance =
                amount == 0 ? 49
                : amount == 1 ? 86
                : 125;
            rp.mainLightShadowmapResolution = amount == 2 ? 4096 : 2048;
            bloom.active = amount != 0;
            QualitySettings.vSyncCount = limit == 1 ? 1 : 0;
            Application.targetFrameRate = limit == 1 ? -1 : limit;
        }

        public void Set(Itinerary plan, float distance, bool studio = false, bool panorama = false)
        {
            float skyCover = 0,
                mist = 0;
            wet = flurry = 0;
            var day = plan.light;
            bool high = plan.Region((int)distance) == Biome.Snow;
            switch (plan.weather)
            {
                case Weather.Overcast:
                    skyCover = .84f;
                    break;
                case Weather.Rain:
                    wet = 1;
                    skyCover = .96f;
                    mist = .24f;
                    break;
                case Weather.Mist:
                    skyCover = .76f;
                    mist = 1;
                    wet = .23f;
                    break;
                case Weather.Snow:
                    if (plan.Region((int)distance) == Biome.Desert)
                    {
                        skyCover = .50f;
                        mist = .18f;
                        break;
                    }
                    flurry = 1;
                    skyCover = .58f;
                    mist = .39f;
                    break;
                case Weather.Changing:
                    // Keep the distance component even for large route seeds.
                    double phase = plan.seed + distance * .0039;
                    skyCover = SmoothStep(0, 1, .54f + .53f * (float)System.Math.Sin(phase));
                    mist = skyCover * .19f;
                    if (high)
                        flurry = InverseLerp(.48f, .95f, skyCover);
                    else
                        wet = InverseLerp(.64f, .94f, skyCover);
                    break;
            }
            if (studio)
            {
                skyCover = mist = wet = flurry = 0;
                day = Sun.Afternoon;
            }
            bool noon = day == Sun.Afternoon;
            sun.transform.rotation = Quaternion.Euler(
                noon ? 39
                    : day == Sun.Dawn ? 17
                    : 13,
                day == Sun.Dawn ? 120 : -123,
                0
            );
            sun.color = Color.Lerp(
                Hex(
                    noon ? 0xffefd7
                    : day == Sun.Dawn ? 0xffd9ba
                    : 0xffbb84
                ),
                Hex(0xd2e6ff),
                skyCover * .85f
            );
            sun.intensity = Lerp(noon ? 1.37f : 1.55f, .34f, skyCover);
            sun.shadowStrength = Lerp(.96f, .32f, skyCover);
            Color zenith = Color.Lerp(
                Hex(
                    noon ? 0x228cc0
                    : day == Sun.Dawn ? 0x78a3cd
                    : 0x716fa1
                ),
                Hex(0x8097ae),
                skyCover
            );
            haze = Color.Lerp(
                Hex(
                    noon ? 0xd1e8e8
                    : day == Sun.Dawn ? 0xffdfc1
                    : 0xffaf79
                ),
                Hex(0xc6d4df),
                Max(skyCover, mist)
            );
            var fill = Color.Lerp(
                noon ? new Color(.43f, .54f, .67f) : new Color(.36f, .32f, .48f),
                new Color(.48f, .55f, .66f),
                skyCover
            );
            float density = Lerp(
                high ? .004f
                    : panorama ? .00162f
                    : .00255f,
                .022f,
                mist
            );
            if (studio)
            {
                fill = new Color(.53f, .62f, .72f);
                density = .0017f;
            }
            var fog = haze.linear;
            fog.a = density;
            Shader.SetGlobalVector("_DBFog", fog);
            Shader.SetGlobalVector("_DBZenith", zenith.linear);
            Shader.SetGlobalVector("_DBSun", Color.Lerp(sun.color, Color.white, .3f).linear);
            Shader.SetGlobalVector("_DBDir", -sun.transform.forward);
            Shader.SetGlobalVector("_DBFill", fill);
            Shader.SetGlobalFloat("_DBCloud", skyCover);
            Shader.SetGlobalFloat("_DBRain", wet);
        }

        public void Release()
        {
#if UNITY_EDITOR
            if (editorPipeline)
            {
                editorPipeline.renderScale = originalScale;
                editorPipeline.msaaSampleCount = originalSamples;
                editorPipeline.shadowDistance = originalDistance;
                editorPipeline.mainLightShadowmapResolution = originalMapSize;
            }
            QualitySettings.vSyncCount = originalVsync;
            Application.targetFrameRate = originalLimit;
            AudioListener.volume = originalVolume;
#endif
            if (RenderSettings.skybox == sky)
                RenderSettings.skybox = null;
            Object.Destroy(paint);
            Object.Destroy(sky);
            Object.Destroy(spray);
            if (profile)
                foreach (var item in profile.components)
                    Object.Destroy(item);
            Object.Destroy(profile);
        }
    }
}

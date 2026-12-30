using System;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using Bulbul;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace MyPaceWB
{
    [BepInPlugin("local.chill.mypacewb", "My Pace White Balance", "0.0.2")]
    [BepInProcess("Chill With You.exe")]
    public sealed partial class Plugin : BaseUnityPlugin
    {
        ConfigEntry<bool> on, auto, allModes;
        ConfigEntry<float> strength, warmth, tint, exposure;
        RoomGameManager room;
        RoomCameraManager manager;
        HeroineActivityService activity;
        Camera cam;
        UniversalAdditionalCameraData data;
        FieldInfo serviceField, cameraField;
        bool forced, pending, failed, sampled;

        float nextFind, nextSample;
        readonly CorrectionTransition transition = new CorrectionTransition();
        readonly Meter meter = new Meter();
        RenderTexture small;
        GradePass grade;
        SamplePass sample;
        ChannelMixer mix;
        ColorAdjustments color;
        float oldR, oldG, oldB, oldEv;

        ConfigEntry<float> SliderSetting(string name, float value, float low, float high, string help)
        {
            return Config.Bind("Balance", name, value,
                new ConfigDescription(help, new AcceptableValueRange<float>(low, high)));
        }
        void Awake()
        {
            gameObject.hideFlags |= HideFlags.HideAndDontSave;
            DontDestroyOnLoad(gameObject);
            on = Config.Bind("Balance", "Enabled", true, "F9 toggles correction within the selected scope.");
            allModes = Config.Bind("Balance", "AllRoomModes", false, "Apply to the room camera in every mode instead of Side by Side only.");
            auto = Config.Bind("Balance", "Auto", true, "Estimate the illuminant from the room camera.");
            strength = SliderSetting("Strength", 0.70f, 0, 1, "Automatic correction strength.");
            warmth = SliderSetting("Warmth", 0, -75, 75, "Negative is cooler.");
            tint = SliderSetting("Tint", 0, -60, 60, "Positive adds magenta.");
            exposure = SliderSetting("Exposure", -.35f, -1.5f, 1, "Exposure compensation in stops.");
            const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
            serviceField = typeof(RoomGameManager).GetField("activityService", flags);
            cameraField = typeof(RoomGameManager).GetField("_roomCameraManager", flags);
            if (serviceField == null || cameraField == null) {
                Logger.LogError("Room API changed. No correction applied."); enabled = false; return;
            }
            grade = new GradePass(this);
            sample = new SamplePass(this);
            // Both the stack-only pass and the transfer/readback pass must be
            // outside a native render pass. Never change the renderer's global flag.
            try {
                RenderCompatibility.Prepare(grade);
                RenderCompatibility.Prepare(sample);
            } catch (Exception ex) {
                Logger.LogError("Unsupported URP pass API. No render hooks registered. " + ex);
                enabled = false;
                return;
            }
            Logger.LogInfo("Grade and sample passes configured for non-native execution.");
            RenderPipelineManager.beginCameraRendering += BeginCamera;
            RenderPipelineManager.endCameraRendering += EndCamera;
            Logger.LogInfo("Ready. All room modes: " + allModes.Value + ". F8 settings, F9 bypass. Async readback: " + SystemInfo.supportsAsyncGPUReadback);
        }
        void LateUpdate()
        {
            UpdateSettings();
            if (failed) return;
            try {
                bool all = allModes.Value;
                if (!room || !manager || (!all && activity == null) || !cam || !data || manager.RoomCamera != cam) {
                    StopCorrection();
                    if (Time.unscaledTime < nextFind) return;
                    nextFind = Time.unscaledTime + 1;
                    room = FindObjectOfType<RoomGameManager>(true);
                    if (!room) return;
                    manager = cameraField.GetValue(room) as RoomCameraManager;
                    activity = serviceField.GetValue(room) as HeroineActivityService;
                    if (!manager || (!all && activity == null) || !manager.RoomCamera) {
                        return;
                    }
                    cam = manager.RoomCamera;
                    data = cam.GetComponent<UniversalAdditionalCameraData>();
                    Logger.LogInfo("Room connected: " + cam.name + ", pipeline=" +
                        GraphicsSettings.currentRenderPipeline + ", PP=" + (data && data.renderPostProcessing));
                }
                if (!room.isActiveAndEnabled || !cam.isActiveAndEnabled || !data) {
                    StopCorrection();
                    return;
                }
                int previous = transition.Generation;
                transition.Step(Time.unscaledTime, Time.unscaledDeltaTime, on.Value, all,
                    !all && activity.IsShownAsMyPace, auto.Value && SystemInfo.supportsAsyncGPUReadback,
                    strength.Value, warmth.Value, tint.Value, exposure.Value);
                if (transition.Generation != previous) { nextSample = 0; sampled = false; }
                if (transition.Weight > 0) {
                    if (!data.renderPostProcessing) { data.renderPostProcessing = true; forced = true; }
                } else ReleasePostProcessing();
            } catch (Exception ex) { Fail(ex); }
        }
        void Fail(Exception ex)
        {
            failed = true;
            StopCorrection();
            Logger.LogError("Correction stopped: " + ex);
        }
        void StopCorrection()
        {
            Restore();
            ReleasePostProcessing();
            transition.Reset();
        }
        void ReleasePostProcessing()
        {
            if (forced && data) data.renderPostProcessing = false;
            forced = false;
        }
        void BeginCamera(ScriptableRenderContext context, Camera current)
        {
            if (current != cam || !data || failed) return;
            try {
                Restore();
                if (transition.Weight == 0 && !transition.Metering) return;
                var renderer = data.scriptableRenderer;
                if (transition.Weight > 0) renderer.EnqueuePass(grade);
                if (transition.Metering && !pending && Time.unscaledTime >= nextSample) {
                    nextSample = Time.unscaledTime + .85f;
                    renderer.EnqueuePass(sample);
                }
            } catch (Exception ex) { Fail(ex); }
        }
        void EndCamera(ScriptableRenderContext context, Camera current)
        {
            if (current == cam) Restore();
        }
        // Only modify the current frame's blended stack, never the scene's VolumeProfile.
        sealed class GradePass : ScriptableRenderPass
        {
            readonly Plugin owner;
            public GradePass(Plugin p) { owner = p; renderPassEvent = RenderPassEvent.BeforeRendering; }
            public override void Execute(ScriptableRenderContext context, ref RenderingData frame)
            {
                if (owner.transition.Weight > 0 && frame.cameraData.camera == owner.cam) {
                    try { owner.Apply(); } catch (Exception ex) { owner.Fail(ex); }
                }
            }
        }
        void Apply()
        {
            // A duplicate pass must not multiply the same stack twice.
            if (mix || color) return;
            var stack = VolumeManager.instance.stack;
            var m = stack.GetComponent<ChannelMixer>();
            var c = stack.GetComponent<ColorAdjustments>();
            if (!m || !c) return;
            oldR = m.redOutRedIn.value; oldG = m.greenOutGreenIn.value;
            oldB = m.blueOutBlueIn.value; oldEv = c.postExposure.value;
            mix = m; color = c;
            m.redOutRedIn.value = oldR * transition.Red;
            m.greenOutGreenIn.value = oldG * transition.Green;
            m.blueOutBlueIn.value = oldB * transition.Blue;
            c.postExposure.value = oldEv + transition.Exposure;
        }
        void Restore()
        {
            if (mix) {
                mix.redOutRedIn.value = oldR; mix.greenOutGreenIn.value = oldG;
                mix.blueOutBlueIn.value = oldB;
            }
            if (color) color.postExposure.value = oldEv;
            mix = null; color = null;
        }
        sealed class SamplePass : ScriptableRenderPass
        {
            readonly Plugin owner;
            public SamplePass(Plugin p)
            {
                owner = p;
                renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing - 1;
            }
            public override void Execute(ScriptableRenderContext context, ref RenderingData frame)
            {
                if (!owner.transition.Metering || owner.pending || frame.cameraData.camera != owner.cam) return;
                try { owner.Sample(context, frame.cameraData.renderer.cameraColorTargetHandle.nameID); }
                catch (Exception ex) { owner.Fail(ex); }
            }
        }
        void Sample(ScriptableRenderContext context, RenderTargetIdentifier source)
        {
            if (!small) {
                small = new RenderTexture(96, 54, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                small.name = "MyPaceWB meter";
                small.Create();
            }
            int id = transition.Generation;
            var cmd = CommandBufferPool.Get("My Pace WB sample");
            try {
                cmd.Blit(source, new RenderTargetIdentifier(small));
                cmd.RequestAsyncReadback(small, 0, TextureFormat.RGBA32, delegate(AsyncGPUReadbackRequest result) {
                    pending = false;
                    if (!this || !transition.Metering || id != transition.Generation) return;
                    try {
                        if (result.hasError) {
                            if (!sampled) Logger.LogWarning("Readback unavailable. Manual sliders remain available.");
                            sampled = true; return;
                        }
                        var pixels = result.GetData<Color32>();
                        meter.Clear();
                        for (int y = 4; y < 50; ++y) for (int x = 7; x < 89; ++x) {
                            var px = pixels[y*96+x];
                            meter.Add(px.r,px.g,px.b);
                        }
                        float nr, nb;
                        if (meter.Estimate(out nr, out nb)) {
                            if (!transition.Measured) Logger.LogInfo("Auto WB metered " + meter.Count + " pixels, log R/B " + nr + ", " + nb);
                            transition.Accept(id, Time.unscaledTime, nr, nb);
                        } else if (!sampled) Logger.LogInfo("Waiting for neutral pixels.");
                        sampled = true;
                    } catch (Exception ex) { Fail(ex); }
                });
                pending = true;
                context.ExecuteCommandBuffer(cmd);
            } finally { CommandBufferPool.Release(cmd); }
        }
        void OnDestroy()
        {
            Logger.LogInfo("Component unloaded.");
            RenderPipelineManager.beginCameraRendering -= BeginCamera;
            RenderPipelineManager.endCameraRendering -= EndCamera;
            StopCorrection();
            if (small) Destroy(small);
            RemoveSettings();
        }
    }
}


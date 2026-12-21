namespace UnityEngine.Rendering.Universal
{
    public enum RenderPassEvent { BeforeRendering = 0, BeforeRenderingPostProcessing = 550 }
    public abstract class ScriptableRenderPass
    {
        public RenderPassEvent renderPassEvent { get; set; }
        public abstract void Execute(ScriptableRenderContext context, ref RenderingData frame);
    }
    public abstract class ScriptableRenderer
    {
        public RTHandle cameraColorTargetHandle { get; private set; }
        public void EnqueuePass(ScriptableRenderPass pass) { throw new System.NotSupportedException(); }
    }
    public struct CameraData { public Camera camera; public ScriptableRenderer renderer; }
    public struct RenderingData { public CameraData cameraData; }
    public class UniversalAdditionalCameraData : MonoBehaviour
    {
        public bool renderPostProcessing { get; set; }
        public ScriptableRenderer scriptableRenderer { get; private set; }
    }
    public class ColorAdjustments : VolumeComponent { public FloatParameter postExposure; }
    public class ChannelMixer : VolumeComponent
    {
        public ClampedFloatParameter redOutRedIn, greenOutGreenIn, blueOutBlueIn;
    }
}

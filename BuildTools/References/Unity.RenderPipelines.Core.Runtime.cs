using UnityEngine;
namespace UnityEngine.Rendering
{
    public class VolumeManager
    {
        public static VolumeManager instance { get; private set; }
        public VolumeStack stack { get; private set; }
    }
    public class VolumeStack
    {
        public T GetComponent<T>() where T : VolumeComponent { throw new System.NotSupportedException(); }
    }
    public class VolumeComponent : ScriptableObject { }
    public class VolumeParameter<T> { public virtual T value { get; set; } }
    public class FloatParameter : VolumeParameter<float> { }
    public class ClampedFloatParameter : FloatParameter { }
    public class RTHandle { public RenderTargetIdentifier nameID { get; private set; } }
    public static class CommandBufferPool
    {
        public static CommandBuffer Get(string name) { throw new System.NotSupportedException(); }
        public static void Release(CommandBuffer cmd) { throw new System.NotSupportedException(); }
    }
}

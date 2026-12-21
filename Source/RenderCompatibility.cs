using System;
using System.Reflection;
using UnityEngine.Rendering.Universal;

namespace MyPaceWB
{
    internal static class RenderCompatibility
    {
        // This URP build exposes the per-pass switch only inside the URP assembly.
        // Use its property once at startup, before the pass can ever be enqueued.
        internal static void Prepare(ScriptableRenderPass pass)
        {
            var flag = typeof(ScriptableRenderPass).GetProperty("useNativeRenderPass",
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (flag == null || flag.PropertyType != typeof(bool) ||
                flag.GetSetMethod(true) == null || flag.GetGetMethod(true) == null)
                throw new MissingMemberException(typeof(ScriptableRenderPass).FullName, "useNativeRenderPass");
            flag.SetValue(pass, false, null);
            if ((bool)flag.GetValue(pass, null))
                throw new InvalidOperationException("URP rejected non-native execution for " + pass.GetType().Name);
        }
    }
}

using UnityEngine.Events;
[assembly:System.Reflection.AssemblyVersion("1.0.0.0")]
namespace UnityEngine.UI
{
    public class Graphic : MonoBehaviour { public bool raycastTarget { get; set; } }
    public class Selectable : MonoBehaviour
    {
        public bool interactable { get; set; }
        public virtual bool IsInteractable() { throw new System.NotSupportedException(); }
    }
    public class Button : Selectable
    {
        public class ButtonClickedEvent : UnityEvent { }
        public ButtonClickedEvent onClick { get; set; }
    }
    public class Slider : Selectable
    {
        public class SliderEvent : UnityEvent<float> { }
        public SliderEvent onValueChanged { get; set; }
        public float minValue { get; set; }
        public float maxValue { get; set; }
        public bool wholeNumbers { get; set; }
        public virtual void SetValueWithoutNotify(float value) { throw new System.NotSupportedException(); }
    }
    public class ScrollRect : MonoBehaviour
    {
        public RectTransform content { get; set; }
        public RectTransform viewport { get; set; }
        public float verticalNormalizedPosition { get; set; }
        public virtual void StopMovement() { throw new System.NotSupportedException(); }
    }
    public class LayoutGroup : MonoBehaviour { public RectOffset padding { get; set; } }
    public class HorizontalOrVerticalLayoutGroup : LayoutGroup { public bool reverseArrangement { get; set; } }
    public class VerticalLayoutGroup : HorizontalOrVerticalLayoutGroup { }
    public class LayoutElement : MonoBehaviour
    {
        public float preferredWidth { get; set; }
        public float preferredHeight { get; set; }
        public float minHeight { get; set; }
    }
    public static class LayoutRebuilder
    {
        public static void MarkLayoutForRebuild(RectTransform rt) { throw new System.NotSupportedException(); }
        public static void ForceRebuildLayoutImmediate(RectTransform rt) { throw new System.NotSupportedException(); }
    }
}

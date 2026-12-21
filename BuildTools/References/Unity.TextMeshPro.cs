using UnityEngine;
using UnityEngine.UI;
namespace TMPro
{
    public enum TextAlignmentOptions { Center = 514, MidlineLeft = 4097, MidlineRight = 4100 }
    public class TMP_FontAsset : ScriptableObject { }
    public abstract class TMP_Text : Graphic
    {
        public TMP_FontAsset font { get; set; }
        public Material fontSharedMaterial { get; set; }
        public string text { get; set; }
        public bool enableWordWrapping { get; set; }
        public bool enableAutoSizing { get; set; }
        public float fontSize { get; set; }
        public float fontSizeMin { get; set; }
        public float fontSizeMax { get; set; }
        public TextAlignmentOptions alignment { get; set; }
        public RectTransform rectTransform { get; private set; }
    }
    public class TextMeshProUGUI : TMP_Text { }
}

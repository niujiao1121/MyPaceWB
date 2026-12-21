// Compile-only API surface used by MyPaceWB for Steam build 27492737.
// Never include these stand-ins in a plugin or load them in the game.
using UnityEngine;

namespace Bulbul
{
    public enum SettingType { Graphic = 1 }
    public enum GameLanguageType
    {
        None = 0, Japanese = 1, English = 2, ChineseSimplified = 3,
        ChineseTraditional = 4, Portuguese = 5, Korean = 6, Russian = 7
    }

    public class RoomGameManager : MonoBehaviour { }
    public class RoomCameraManager : MonoBehaviour { public Camera RoomCamera { get; private set; } }
    public class HeroineActivityService { public bool IsShownAsMyPace { get; private set; } }
    public class LanguageSupplier
    {
        public R3.ReadOnlyReactiveProperty<GameLanguageType> Language { get; private set; }
    }
    public class SettingUI : MonoBehaviour
    {
        public bool IsActive() { throw new System.NotSupportedException(); }
    }
    public class SettingService
    {
        public void SelectSettingType(SettingType type) { throw new System.NotSupportedException(); }
    }
    public class InteractableUI : MonoBehaviour
    {
        public void Setup() { throw new System.NotSupportedException(); }
        public void SetUseUI(bool value, bool force) { throw new System.NotSupportedException(); }
    }
}

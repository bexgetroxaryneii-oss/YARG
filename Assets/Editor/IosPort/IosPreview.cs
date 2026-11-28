using UnityEditor;

namespace YARG.Editor.IosPort
{
    /// <summary>
    /// YARG iOS port: "YARG iOS > Preview in iPhone Simulator" switches the Game view to
    /// Unity's Device Simulator and enters Play mode, to check the touch layout on a PC.
    /// </summary>
    public static class IosPreview
    {
        [MenuItem("YARG iOS/Preview in iPhone Simulator")]
        public static void Preview()
        {
            PlayModeWindow.SetViewType(PlayModeWindow.PlayModeViewTypes.SimulatorView);
            EditorApplication.EnterPlaymode();
        }
    }
}

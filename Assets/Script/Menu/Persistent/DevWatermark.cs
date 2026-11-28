using TMPro;
using UnityEngine;

namespace YARG.Menu.Persistent
{
    public class DevWatermark : MonoBehaviour
    {
        [SerializeField]
        private TextMeshProUGUI _watermarkText;

        private void Start()
        {
#if UNITY_IOS || YARG_MOBILE_UI
            // iOS port: just the version ("YARG iOS Port ver ...").
            _watermarkText.text = GlobalVariables.Instance.CurrentVersion;
#elif UNITY_EDITOR
            _watermarkText.text = $"<b>YARG {GlobalVariables.Instance.CurrentVersion}</b> Unity Editor ({SystemInfo.graphicsDeviceType})";
#elif YARG_DEV_BUILD
            _watermarkText.text = $"<b>YARG {GlobalVariables.Instance.CurrentVersion}</b> Development Build ({SystemInfo.graphicsDeviceType})";
#elif YARG_TEST_BUILD
            _watermarkText.text = $"<b>YARG {GlobalVariables.Instance.CurrentVersion}</b> Testing Build ({SystemInfo.graphicsDeviceType})";
#elif YARG_NIGHTLY_BUILD
            _watermarkText.text = $"<b>YARG {GlobalVariables.Instance.CurrentVersion}</b> Nightly Build ({SystemInfo.graphicsDeviceType})";
#else
            gameObject.SetActive(false);
#endif
        }
    }
}

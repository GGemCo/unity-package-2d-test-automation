using UnityEngine;

namespace GGemCo2DTestAutomation
{
    /// <summary>
    /// 씬 전환 중에도 자동화 실행기를 유지하는 런타임 호스트입니다.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("")]
    public sealed class AutomationRuntimeHost : MonoBehaviour
    {
        private const string HostObjectName = "[GGemCo Test Automation]";
        private static AutomationRuntimeHost _instance;

        /// <summary>
        /// 이 호스트가 소유한 자동화 실행기입니다.
        /// </summary>
        public AutomationRunner Runner { get; private set; }

        /// <summary>
        /// 현재 호스트를 반환하거나 테스트 전용 호스트 오브젝트를 생성합니다.
        /// </summary>
        /// <returns>씬 전환에도 유지되는 자동화 런타임 호스트입니다.</returns>
        public static AutomationRuntimeHost GetOrCreate()
        {
            if (_instance != null)
            {
                return _instance;
            }

            GameObject hostObject = new GameObject(HostObjectName)
            {
                hideFlags = HideFlags.HideInHierarchy | HideFlags.DontSaveInBuild
            };
            DontDestroyOnLoad(hostObject);
            _instance = hostObject.AddComponent<AutomationRuntimeHost>();
            return _instance;
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);

            Runner = GetComponent<AutomationRunner>();
            if (Runner == null)
            {
                Runner = gameObject.AddComponent<AutomationRunner>();
            }
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }
        }
    }
}

using GGemCo2DCoreEditor;

namespace GGemCo2DTestAutomationEditor
{
    /// <summary>
    /// TestAutomation 에디터 확장(툴 메뉴)에서 사용하는 메뉴 경로 문자열과 정렬 순서를 정의합니다.
    /// </summary>
    /// <remarks>
    /// UnityEditor.MenuItem의 경로/우선순위(order) 값으로 사용되며,
    /// GGemCoToolMenu의 패키지/카테고리 경로를 기반으로 메뉴 트리를 구성합니다.
    /// </remarks>
    public static class ConfigEditorTestAutomation
    {
        /// <summary>
        /// TestAutomation 패키지 Unity 메뉴 항목의 정렬 순서(order) 값을 정의합니다.
        /// </summary>
        /// <remarks>
        /// 공통 메뉴 우선순위 기준값에 TestAutomation 내부 로컬 순서를 더해 메뉴 배치 순서를 결정합니다.
        /// </remarks>
        public enum ToolOrdering
        {
            /// <summary>자동 셋팅 메뉴 섹션의 시작 위치입니다.</summary>
            AutoSetting = GGemCoToolMenuPriority.TestAutomationSettings + 1,

            /// <summary>기본 셋팅 메뉴 섹션의 시작 위치입니다.</summary>
            DefaultSetting,

            /// <summary>Addressables 셋팅 메뉴의 위치입니다.</summary>
            SettingAddressable,

            /// <summary>개발 도구 메뉴 섹션의 시작 위치입니다.</summary>
            Development = GGemCoToolMenuPriority.TestAutomationDevelopment,
            CreateTestAutomation,

            /// <summary>테스트 도구 메뉴 섹션의 시작 위치입니다.</summary>
            Test = GGemCoToolMenuPriority.TestAutomationTest,
            TestAutomation = GGemCoToolMenuPriority.TestAutomationTest + 1,
            
            Debug = GGemCoToolMenuPriority.TestAutomationDebug,

            /// <summary>기타 도구 메뉴 섹션의 시작 위치입니다.</summary>
            Etc = GGemCoToolMenuPriority.TestAutomationEtc,
        }

        /// <summary>
        /// TestAutomation 툴 메뉴의 최상위 경로 접두사입니다.
        /// </summary>
        private const string NameToolGGemCoTestAutomation = GGemCoToolMenu.TestAutomation;

        // 기본 셋팅하기

        /// <summary>
        /// 기본 셋팅 메뉴(설정하기)의 경로 접두사입니다.
        /// </summary>
        private const string NameToolSettings = NameToolGGemCoTestAutomation + GGemCoToolMenu.Settings;

        /// <summary>
        /// "자동 셋팅하기" 메뉴 경로입니다.
        /// </summary>
        public const string NameToolSettingAuto = NameToolSettings + "자동 셋팅하기";

        /// <summary>
        /// "기본 셋팅하기" 메뉴 경로입니다.
        /// </summary>
        public const string NameToolSettingDefault = NameToolSettings + "기본 셋팅하기";

        /// <summary>
        /// "Addressable 셋팅하기" 메뉴 경로입니다.
        /// </summary>
        public const string NameToolSettingAddressable = NameToolSettings + "Addressable 셋팅하기";

        /// <summary>
        /// 개발툴 메뉴의 경로 접두사입니다.
        /// </summary>
        private const string NameToolDevelopment = NameToolGGemCoTestAutomation + GGemCoToolMenu.Development;

        /// <summary>
        /// 테스트툴 메뉴의 경로 접두사입니다.
        /// </summary>
        private const string NameToolTest = NameToolGGemCoTestAutomation + GGemCoToolMenu.Test;
        /// <summary>
        /// "Addressable 셋팅하기" 메뉴 경로입니다.
        /// </summary>
        public const string NameToolTestAutomation = NameToolTest + "자동 테스트 실행기";
        
        // 디버그
        private const string NameToolDebug = NameToolGGemCoTestAutomation + GGemCoToolMenu.Debug;

        /// <summary>
        /// 기타 메뉴의 경로 접두사입니다.
        /// </summary>
        private const string NameToolEtc = NameToolGGemCoTestAutomation + GGemCoToolMenu.Etc;

        /// <summary>
        /// 패키지 내 TestAutomation 에디터에서 참조하는 기본 경로(패키지 루트)입니다.
        /// </summary>
        public const string PathPackageCore = "Packages/com.ggemco.2d.tutorial";

        /// <summary>
        /// 튜토리얼 가이드 설명을 저장하는 String Table Collection 이름입니다.
        /// </summary>
        public const string LocalizationGuideCollectionName =
            "GGemCo_TestAutomation_Guide";

        /// <summary>
        /// 가이드 String Table Collection이 없을 때 생성할 프로젝트 경로입니다.
        /// </summary>
        public const string LocalizationGuideOutputPath =
            "Assets/Localization/TestAutomation";

        /// <summary>
        /// 튜토리얼 제작툴에서 입력하는 원문 Locale 코드입니다.
        /// </summary>
        public const string LocalizationGuideSourceLocaleCode = "ko";
    }
}

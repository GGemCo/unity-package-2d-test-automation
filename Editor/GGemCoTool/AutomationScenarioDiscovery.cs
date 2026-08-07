using System;
using System.Collections.Generic;
using GGemCo2DTestAutomation;
using UnityEditor;

namespace GGemCo2DTestAutomationEditor
{
    /// <summary>
    /// Editor에서 표시하고 실행할 수 있는 자동화 시나리오 타입 정보입니다.
    /// </summary>
    internal sealed class AutomationScenarioDescriptor
    {
        private readonly Type _scenarioType;

        /// <summary>
        /// 시나리오 타입과 메타데이터를 연결합니다.
        /// </summary>
        internal AutomationScenarioDescriptor(Type scenarioType, AutomationScenarioMetadata metadata, string error)
        {
            _scenarioType = scenarioType;
            Metadata = metadata;
            Error = error ?? string.Empty;
            DisplayLabel = metadata == null
                ? scenarioType != null ? scenarioType.FullName : "Invalid Scenario"
                : $"[{metadata.Category}] {metadata.DisplayName}";
        }

        /// <summary>
        /// 시나리오 표시와 필터에 사용하는 메타데이터입니다.
        /// </summary>
        internal AutomationScenarioMetadata Metadata { get; }

        /// <summary>
        /// 목록에서 반복 생성하지 않고 재사용할 표시 문자열입니다.
        /// </summary>
        internal string DisplayLabel { get; }

        /// <summary>
        /// 타입 생성 또는 메타데이터 검증 중 확인된 오류입니다.
        /// </summary>
        internal string Error { get; private set; }

        /// <summary>
        /// 새 시나리오 인스턴스를 생성할 수 있는지 여부입니다.
        /// </summary>
        internal bool IsValid => _scenarioType != null && Metadata != null && string.IsNullOrEmpty(Error);

        /// <summary>
        /// 실행마다 상태가 분리되도록 새 시나리오 인스턴스를 생성합니다.
        /// </summary>
        internal bool TryCreate(out IAutomationScenario scenario, out string error)
        {
            scenario = null;
            error = string.Empty;

            if (!IsValid)
            {
                error = string.IsNullOrEmpty(Error) ? "유효하지 않은 자동화 시나리오입니다." : Error;
                return false;
            }

            try
            {
                scenario = Activator.CreateInstance(_scenarioType) as IAutomationScenario;
                if (scenario != null)
                {
                    return true;
                }

                error = $"시나리오 타입을 생성하지 못했습니다. type:{_scenarioType.FullName}";
                return false;
            }
            catch (Exception exception)
            {
                error = $"시나리오 생성 중 예외가 발생했습니다. type:{_scenarioType.FullName}, error:{exception.Message}";
                return false;
            }
        }

        /// <summary>
        /// 중복 ID 등 검색 이후 확인된 오류를 기록합니다.
        /// </summary>
        internal void SetError(string error)
        {
            Error = error ?? string.Empty;
        }
    }

    /// <summary>
    /// TypeCache를 사용해 프로젝트와 패키지의 자동화 시나리오 구현을 검색합니다.
    /// </summary>
    internal static class AutomationScenarioDiscovery
    {
        private static readonly List<AutomationScenarioDescriptor> Descriptors =
            new List<AutomationScenarioDescriptor>();
        private static readonly Dictionary<string, AutomationScenarioDescriptor> IdLookup =
            new Dictionary<string, AutomationScenarioDescriptor>(StringComparer.Ordinal);

        /// <summary>
        /// 프로젝트에 컴파일된 시나리오 타입을 다시 검색합니다.
        /// </summary>
        internal static IReadOnlyList<AutomationScenarioDescriptor> Refresh()
        {
            Descriptors.Clear();
            IdLookup.Clear();

            TypeCache.TypeCollection scenarioTypes = TypeCache.GetTypesDerivedFrom<IAutomationScenario>();
            foreach (Type scenarioType in scenarioTypes)
            {
                if (scenarioType == null ||
                    scenarioType.IsAbstract ||
                    scenarioType.IsInterface ||
                    scenarioType.IsGenericType ||
                    (!scenarioType.IsPublic && !scenarioType.IsNestedPublic))
                {
                    continue;
                }

                AutomationScenarioDescriptor descriptor = CreateDescriptor(scenarioType);
                Descriptors.Add(descriptor);
                RegisterScenarioId(descriptor);
            }

            Descriptors.Sort(CompareDescriptors);
            return Descriptors;
        }

        private static AutomationScenarioDescriptor CreateDescriptor(Type scenarioType)
        {
            if (scenarioType.GetConstructor(Type.EmptyTypes) == null)
            {
                return new AutomationScenarioDescriptor(
                    scenarioType,
                    null,
                    $"public 기본 생성자가 필요합니다. type:{scenarioType.FullName}");
            }

            try
            {
                IAutomationScenario scenario = Activator.CreateInstance(scenarioType) as IAutomationScenario;
                if (scenario == null)
                {
                    return new AutomationScenarioDescriptor(
                        scenarioType,
                        null,
                        $"IAutomationScenario 인스턴스를 생성하지 못했습니다. type:{scenarioType.FullName}");
                }

                AutomationScenarioMetadata metadata = scenario.Metadata;
                return metadata == null
                    ? new AutomationScenarioDescriptor(
                        scenarioType,
                        null,
                        $"시나리오 메타데이터가 null입니다. type:{scenarioType.FullName}")
                    : new AutomationScenarioDescriptor(scenarioType, metadata, string.Empty);
            }
            catch (Exception exception)
            {
                return new AutomationScenarioDescriptor(
                    scenarioType,
                    null,
                    $"시나리오 메타데이터 확인 중 예외가 발생했습니다. type:{scenarioType.FullName}, error:{exception.Message}");
            }
        }

        private static void RegisterScenarioId(AutomationScenarioDescriptor descriptor)
        {
            if (descriptor == null || !descriptor.IsValid)
            {
                return;
            }

            string id = descriptor.Metadata.Id;
            if (!IdLookup.TryGetValue(id, out AutomationScenarioDescriptor existing))
            {
                IdLookup.Add(id, descriptor);
                return;
            }

            string error = $"중복된 시나리오 ID입니다. id:{id}";
            existing.SetError(error);
            descriptor.SetError(error);
        }

        private static int CompareDescriptors(AutomationScenarioDescriptor left, AutomationScenarioDescriptor right)
        {
            return string.Compare(left?.DisplayLabel, right?.DisplayLabel, StringComparison.OrdinalIgnoreCase);
        }
    }
}

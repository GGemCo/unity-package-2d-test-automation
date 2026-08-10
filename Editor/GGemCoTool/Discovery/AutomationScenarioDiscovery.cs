using System;
using System.Collections.Generic;
using GGemCo2DTestAutomation;
using UnityEditor;

namespace GGemCo2DTestAutomationEditor
{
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
        /// <returns>표시 순서로 정렬된 시나리오 설명자 목록입니다.</returns>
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

        /// <summary>
        /// 검색된 타입의 기본 생성자와 메타데이터를 검증해 설명자를 생성합니다.
        /// </summary>
        /// <param name="scenarioType">검증할 시나리오 타입입니다.</param>
        /// <returns>검증 결과와 메타데이터를 보관하는 시나리오 설명자입니다.</returns>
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

        /// <summary>
        /// 시나리오 ID를 등록하고 기존 ID와 중복되면 양쪽 설명자에 오류를 기록합니다.
        /// </summary>
        /// <param name="descriptor">ID를 등록할 시나리오 설명자입니다.</param>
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

        /// <summary>
        /// Editor 목록에서 카테고리와 표시 이름 기준으로 설명자를 정렬합니다.
        /// </summary>
        /// <param name="left">왼쪽 시나리오 설명자입니다.</param>
        /// <param name="right">오른쪽 시나리오 설명자입니다.</param>
        /// <returns>대소문자를 구분하지 않는 표시 문자열 비교 결과입니다.</returns>
        private static int CompareDescriptors(AutomationScenarioDescriptor left, AutomationScenarioDescriptor right)
        {
            return string.Compare(left?.DisplayLabel, right?.DisplayLabel, StringComparison.OrdinalIgnoreCase);
        }
    }
}

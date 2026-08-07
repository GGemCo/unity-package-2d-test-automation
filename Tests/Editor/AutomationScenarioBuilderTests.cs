using System;
using NUnit.Framework;

namespace GGemCo2DTestAutomation.Tests
{
    /// <summary>
    /// 자동화 시나리오 빌더와 메타데이터의 기본 계약을 검증합니다.
    /// </summary>
    public sealed class AutomationScenarioBuilderTests
    {
        /// <summary>
        /// 일반 단계와 정리 단계가 각각 등록 순서를 유지하는지 검증합니다.
        /// </summary>
        [Test]
        public void BuildPlan_PreservesStepAndCleanupOrder()
        {
            AutomationScenarioBuilder builder = new AutomationScenarioBuilder();
            builder
                .Do("prepare", _ => { })
                .Expect("assert", _ => true, "failure")
                .Cleanup("cleanup", _ => { });

            AutomationScenarioPlan plan = builder.BuildPlan();

            Assert.AreEqual(2, plan.Steps.Count);
            Assert.AreEqual("prepare", plan.Steps[0].Name);
            Assert.AreEqual("assert", plan.Steps[1].Name);
            Assert.AreEqual(1, plan.CleanupSteps.Count);
            Assert.AreEqual("cleanup", plan.CleanupSteps[0].Name);
        }

        /// <summary>
        /// 호출자가 전달한 태그 배열 변경이 메타데이터에 영향을 주지 않는지 검증합니다.
        /// </summary>
        [Test]
        public void Metadata_CopiesTagsFromCaller()
        {
            string[] tags = { "smoke", "combat" };
            AutomationScenarioMetadata metadata = new AutomationScenarioMetadata(
                "test.metadata.tags",
                "Metadata Tags",
                tags: tags);

            tags[0] = "changed";

            Assert.AreEqual("smoke", metadata.Tags[0]);
            Assert.AreEqual("combat", metadata.Tags[1]);
        }

        /// <summary>
        /// 빈 시나리오 ID가 즉시 거부되는지 검증합니다.
        /// </summary>
        [Test]
        public void Metadata_ThrowsForEmptyId()
        {
            Assert.Throws<ArgumentException>(() => new AutomationScenarioMetadata(" ", "Invalid"));
        }
    }
}

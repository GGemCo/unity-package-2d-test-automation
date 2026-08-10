using System;
using System.Collections.Generic;

namespace GGemCo2DTestAutomation
{
    /// <summary>
    /// 자동화 시나리오를 검색하고 표시하는 데 필요한 불변 메타데이터입니다.
    /// </summary>
    public sealed class AutomationScenarioMetadata
    {
        private static readonly string[] EmptyTags = Array.Empty<string>();
        private readonly string[] _tags;

        /// <summary>
        /// 시나리오 메타데이터를 생성합니다.
        /// </summary>
        /// <param name="id">결과와 CI 필터에서 사용하는 안정적인 고유 ID입니다.</param>
        /// <param name="displayName">사용자에게 표시할 이름입니다.</param>
        /// <param name="description">시나리오 목적에 대한 설명입니다.</param>
        /// <param name="category">시나리오 분류입니다.</param>
        /// <param name="tags">실행 Suite와 CI 필터에 사용할 태그입니다.</param>
        public AutomationScenarioMetadata(
            string id,
            string displayName,
            string description = "",
            string category = "General",
            params string[] tags)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("시나리오 ID는 비어 있을 수 없습니다.", nameof(id));
            }

            Id = id.Trim();
            DisplayName = string.IsNullOrWhiteSpace(displayName) ? Id : displayName.Trim();
            Description = description ?? string.Empty;
            Category = string.IsNullOrWhiteSpace(category) ? "General" : category.Trim();

            if (tags == null || tags.Length == 0)
            {
                _tags = EmptyTags;
                return;
            }

            _tags = new string[tags.Length];
            Array.Copy(tags, _tags, tags.Length);
        }

        /// <summary>
        /// 결과와 CI 필터에서 사용하는 안정적인 고유 ID입니다.
        /// </summary>
        public string Id { get; }

        /// <summary>
        /// 사용자에게 표시할 이름입니다.
        /// </summary>
        public string DisplayName { get; }

        /// <summary>
        /// 시나리오의 목적과 검증 범위에 대한 설명입니다.
        /// </summary>
        public string Description { get; }

        /// <summary>
        /// Editor 실행 창에서 시나리오를 분류할 때 사용하는 카테고리입니다.
        /// </summary>
        public string Category { get; }

        /// <summary>
        /// 실행 Suite와 CI 필터에 사용할 읽기 전용 태그 목록입니다.
        /// </summary>
        public IReadOnlyList<string> Tags => _tags;
    }
}

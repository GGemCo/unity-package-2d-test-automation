using System.Collections.Generic;
using GGemCo2DTestAutomation;
using UnityEditor;
using UnityEngine;

namespace GGemCo2DTestAutomationEditor
{
    /// <summary>
    /// 프로젝트 자동화 시나리오를 검색하고 Play Mode에서 실행하는 Editor 창입니다.
    /// </summary>
    public sealed class AutomationRunnerWindow : EditorWindow
    {
        private static readonly GUIContent RefreshContent = new GUIContent("새로고침");
        private static readonly GUIContent RunContent = new GUIContent("선택 시나리오 실행");
        private static readonly GUIContent CancelContent = new GUIContent("실행 취소");
        private static readonly GUIContent OpenResultContent = new GUIContent("결과 파일 열기");
        private static readonly GUIContent RepeatCountContent = new GUIContent(
            "시나리오 반복 횟수",
            "선택한 시나리오 전체를 준비와 정리 단계까지 포함하여 다시 실행할 횟수입니다.");

        private const int MinimumRepeatCount = 1;
        private const int MaximumRepeatCount = 1000;

        private IReadOnlyList<AutomationScenarioDescriptor> _descriptors;
        private AutomationRunner _runner;
        private AutomationScenarioResult _lastResult;
        private AutomationScenarioDescriptor _repeatDescriptor;
        private Vector2 _scenarioScroll;
        private Vector2 _resultScroll;
        private int _selectedIndex = -1;
        [SerializeField] private int _scenarioRepeatCount = MinimumRepeatCount;
        private int _targetRepeatCount;
        private int _completedRepeatCount;
        private int _passedRepeatCount;
        private bool _isRepeatRunActive;
        private string _repeatError = string.Empty;

        /// <summary>
        /// 자동화 실행 창을 엽니다.
        /// </summary>
        [MenuItem(
            ConfigEditorTestAutomation.NameToolTestAutomation,
            false,
            (int)ConfigEditorTestAutomation.ToolOrdering.TestAutomation)]
        public static void Open()
        {
            AutomationRunnerWindow window = GetWindow<AutomationRunnerWindow>();
            window.titleContent = new GUIContent("Test Automation");
            window.minSize = new Vector2(560f, 420f);
            window.Show();
        }

        private void OnEnable()
        {
            _scenarioRepeatCount = Mathf.Clamp(
                _scenarioRepeatCount,
                MinimumRepeatCount,
                MaximumRepeatCount);
            RefreshScenarios();
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        private void OnDisable()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            StopRepeatRun();
            UnbindRunner();
        }

        private void OnInspectorUpdate()
        {
            if (_runner != null && _runner.IsRunning)
            {
                Repaint();
            }
        }

        private void OnGUI()
        {
            DrawToolbar();
            EditorGUILayout.Space(4f);
            DrawPlayModeNotice();
            DrawScenarioList();
            EditorGUILayout.Space(8f);
            DrawExecutionControls();
            EditorGUILayout.Space(8f);
            DrawResult();
        }

        private void DrawToolbar()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                GUILayout.Label("GGemCo 2D Test Automation", EditorStyles.boldLabel);
                GUILayout.FlexibleSpace();

                if (GUILayout.Button(RefreshContent, EditorStyles.toolbarButton, GUILayout.Width(80f)))
                {
                    RefreshScenarios();
                }
            }
        }

        private static void DrawPlayModeNotice()
        {
            if (!EditorApplication.isPlaying)
            {
                EditorGUILayout.HelpBox(
                    "게임 자동화 시나리오는 Play Mode에서 실행할 수 있습니다.",
                    MessageType.Info);
            }
        }

        private void DrawScenarioList()
        {
            EditorGUILayout.LabelField("시나리오", EditorStyles.boldLabel);
            _scenarioScroll = EditorGUILayout.BeginScrollView(_scenarioScroll, GUILayout.MinHeight(120f));

            if (_descriptors == null || _descriptors.Count == 0)
            {
                EditorGUILayout.HelpBox(
                    "IAutomationScenario 구현을 찾지 못했습니다. Basic Scenario 샘플을 Import하거나 프로젝트 시나리오를 추가하세요.",
                    MessageType.Warning);
            }
            else
            {
                for (int i = 0; i < _descriptors.Count; i++)
                {
                    AutomationScenarioDescriptor descriptor = _descriptors[i];
                    bool selected = i == _selectedIndex;
                    bool nextSelected = GUILayout.Toggle(selected, descriptor.DisplayLabel, "Button");
                    if (nextSelected && !selected)
                    {
                        _selectedIndex = i;
                    }

                    if (!descriptor.IsValid)
                    {
                        EditorGUILayout.HelpBox(descriptor.Error, MessageType.Error);
                    }
                }
            }

            EditorGUILayout.EndScrollView();

            AutomationScenarioDescriptor selectedDescriptor = GetSelectedDescriptor();
            if (selectedDescriptor?.Metadata != null)
            {
                EditorGUILayout.LabelField("ID", selectedDescriptor.Metadata.Id);
                EditorGUILayout.LabelField("설명", selectedDescriptor.Metadata.Description, EditorStyles.wordWrappedLabel);
            }
        }

        private void DrawExecutionControls()
        {
            bool isRunning = _isRepeatRunActive || (_runner != null && _runner.IsRunning);
            AutomationScenarioDescriptor descriptor = GetSelectedDescriptor();

            using (new EditorGUI.DisabledScope(isRunning))
            {
                _scenarioRepeatCount = Mathf.Clamp(
                    EditorGUILayout.IntField(RepeatCountContent, _scenarioRepeatCount),
                    MinimumRepeatCount,
                    MaximumRepeatCount);
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(
                           !EditorApplication.isPlaying ||
                           isRunning ||
                           descriptor == null ||
                           !descriptor.IsValid))
                {
                    if (GUILayout.Button(RunContent, GUILayout.Height(28f)))
                    {
                        RunSelectedScenario(descriptor);
                    }
                }

                using (new EditorGUI.DisabledScope(!isRunning))
                {
                    if (GUILayout.Button(CancelContent, GUILayout.Width(100f), GUILayout.Height(28f)))
                    {
                        StopRepeatRun();
                        _runner?.Cancel("Editor 실행 창에서 취소했습니다.");
                    }
                }
            }

            if (isRunning)
            {
                EditorGUILayout.LabelField(
                    "반복 진행",
                    $"{Mathf.Min(_completedRepeatCount + 1, _targetRepeatCount)} / {_targetRepeatCount}");
                EditorGUILayout.LabelField("현재 단계", _runner?.CurrentStepName ?? string.Empty);
            }

            if (_targetRepeatCount > 0)
            {
                EditorGUILayout.LabelField(
                    "반복 결과",
                    $"완료:{_completedRepeatCount} / 통과:{_passedRepeatCount} / 전체:{_targetRepeatCount}");
            }

            if (!string.IsNullOrEmpty(_repeatError))
            {
                EditorGUILayout.HelpBox(_repeatError, MessageType.Error);
            }
        }

        private void DrawResult()
        {
            AutomationScenarioResult result = _lastResult ?? _runner?.LastResult;
            if (result == null)
            {
                return;
            }

            EditorGUILayout.LabelField("최근 결과", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("상태", result.Status.ToString());
            EditorGUILayout.LabelField("실행 시간", $"{result.DurationSeconds:0.###}초");

            if (!string.IsNullOrEmpty(result.Message))
            {
                MessageType messageType = result.Status == AutomationStatus.Passed
                    ? MessageType.Info
                    : MessageType.Error;
                EditorGUILayout.HelpBox(result.Message, messageType);
            }

            _resultScroll = EditorGUILayout.BeginScrollView(_resultScroll, GUILayout.MinHeight(100f));
            IReadOnlyList<AutomationStepResult> steps = result.Steps;
            for (int i = 0; i < steps.Count; i++)
            {
                AutomationStepResult step = steps[i];
                string prefix = step.IsCleanup ? "[Cleanup] " : string.Empty;
                EditorGUILayout.LabelField(
                    $"{prefix}{step.Name}",
                    $"{step.Status} / {step.DurationSeconds:0.###}초");
            }
            EditorGUILayout.EndScrollView();

            if (result.Artifacts.Count > 0 && GUILayout.Button(OpenResultContent))
            {
                EditorUtility.RevealInFinder(result.Artifacts[0].Path);
            }
        }

        private void RunSelectedScenario(AutomationScenarioDescriptor descriptor)
        {
            if (descriptor == null)
            {
                EditorUtility.DisplayDialog(
                    "Test Automation",
                    "실행할 시나리오가 선택되지 않았습니다.",
                    "확인");
                return;
            }

            if (!descriptor.TryCreate(out IAutomationScenario scenario, out string error))
            {
                EditorUtility.DisplayDialog(
                    "Test Automation",
                    error,
                    "확인");
                return;
            }

            AutomationRuntimeHost host = AutomationRuntimeHost.GetOrCreate();
            BindRunner(host.Runner);

            _repeatDescriptor = descriptor;
            _targetRepeatCount = Mathf.Clamp(
                _scenarioRepeatCount,
                MinimumRepeatCount,
                MaximumRepeatCount);
            _completedRepeatCount = 0;
            _passedRepeatCount = 0;
            _lastResult = null;
            _repeatError = string.Empty;
            _isRepeatRunActive = true;

            if (!TryStartScenarioRepeat(scenario))
            {
                StopRepeatRun();
                EditorUtility.DisplayDialog(
                    "Test Automation",
                    "시나리오 실행을 시작하지 못했습니다.",
                    "확인");
            }
        }

        private void BindRunner(AutomationRunner runner)
        {
            if (_runner == runner)
            {
                return;
            }

            UnbindRunner();
            _runner = runner;
            if (_runner != null)
            {
                _runner.StateChanged += Repaint;
                _runner.ScenarioCompleted += OnScenarioCompleted;
            }
        }

        private void UnbindRunner()
        {
            if (_runner != null)
            {
                _runner.StateChanged -= Repaint;
                _runner.ScenarioCompleted -= OnScenarioCompleted;
                _runner = null;
            }
        }

        private void OnScenarioCompleted(AutomationScenarioResult result)
        {
            _lastResult = result;
            if (result != null)
            {
                _completedRepeatCount++;
                if (result.Status == AutomationStatus.Passed)
                {
                    _passedRepeatCount++;
                }
            }

            if (!_isRepeatRunActive ||
                result == null ||
                result.Status != AutomationStatus.Passed ||
                _completedRepeatCount >= _targetRepeatCount ||
                !EditorApplication.isPlaying)
            {
                StopRepeatRun();
                Repaint();
                return;
            }

            if (_repeatDescriptor == null)
            {
                _repeatError = "다음 반복에 사용할 시나리오 정보가 없습니다.";
                StopRepeatRun(clearError: false);
                Repaint();
                return;
            }

            if (!_repeatDescriptor.TryCreate(
                    out IAutomationScenario nextScenario,
                    out string error))
            {
                _repeatError = string.IsNullOrEmpty(error)
                    ? "다음 반복에 사용할 시나리오 인스턴스를 생성하지 못했습니다."
                    : error;

                StopRepeatRun(clearError: false);
                Repaint();
                return;
            }

            if (!TryStartScenarioRepeat(nextScenario))
            {
                _repeatError = "다음 시나리오 반복 실행을 시작하지 못했습니다.";
                StopRepeatRun(clearError: false);
            }

            Repaint();
        }

        /// <summary>
        /// 현재 반복 번호를 Console에 기록하고 Runner에 새 시나리오 실행을 요청합니다.
        /// </summary>
        /// <param name="scenario">이번 반복에서 사용할 새 시나리오 인스턴스입니다.</param>
        /// <returns>Runner가 실행 요청을 수락하면 <see langword="true"/>입니다.</returns>
        private bool TryStartScenarioRepeat(IAutomationScenario scenario)
        {
            if (_runner == null || scenario == null || !_isRepeatRunActive)
            {
                return false;
            }

            int repeatNumber = _completedRepeatCount + 1;
            string scenarioId = _repeatDescriptor?.Metadata?.Id ?? "<unknown>";
            Debug.Log(
                $"[Automation] 시나리오 반복 실행. id:{scenarioId}, " +
                $"repeat:{repeatNumber}/{_targetRepeatCount}");
            return _runner.StartScenario(scenario);
        }

        /// <summary>
        /// 현재 반복 실행 예약을 중단하고 다음 시나리오가 시작되지 않도록 상태를 정리합니다.
        /// </summary>
        /// <param name="clearError">반복 시작 오류 메시지도 함께 지울지 여부입니다.</param>
        private void StopRepeatRun(bool clearError = true)
        {
            _isRepeatRunActive = false;
            _repeatDescriptor = null;
            if (clearError)
            {
                _repeatError = string.Empty;
            }
        }

        private void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingPlayMode || state == PlayModeStateChange.EnteredEditMode)
            {
                StopRepeatRun();
                UnbindRunner();
            }

            Repaint();
        }

        private void RefreshScenarios()
        {
            _descriptors = AutomationScenarioDiscovery.Refresh();
            if (_descriptors.Count == 0)
            {
                _selectedIndex = -1;
            }
            else if (_selectedIndex < 0 || _selectedIndex >= _descriptors.Count)
            {
                _selectedIndex = 0;
            }

            Repaint();
        }

        private AutomationScenarioDescriptor GetSelectedDescriptor()
        {
            if (_descriptors == null || _selectedIndex < 0 || _selectedIndex >= _descriptors.Count)
            {
                return null;
            }

            return _descriptors[_selectedIndex];
        }
    }
}

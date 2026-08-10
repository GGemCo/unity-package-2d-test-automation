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

        private IReadOnlyList<AutomationScenarioDescriptor> _descriptors;
        private AutomationRunner _runner;
        private AutomationScenarioResult _lastResult;
        private Vector2 _scenarioScroll;
        private Vector2 _resultScroll;
        private int _selectedIndex = -1;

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
            RefreshScenarios();
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        private void OnDisable()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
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
            bool isRunning = _runner != null && _runner.IsRunning;
            AutomationScenarioDescriptor descriptor = GetSelectedDescriptor();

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
                        _runner.Cancel("Editor 실행 창에서 취소했습니다.");
                    }
                }
            }

            if (isRunning)
            {
                EditorGUILayout.LabelField("현재 단계", _runner.CurrentStepName);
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

            if (!_runner.StartScenario(scenario))
            {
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
            Repaint();
        }

        private void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingPlayMode || state == PlayModeStateChange.EnteredEditMode)
            {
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

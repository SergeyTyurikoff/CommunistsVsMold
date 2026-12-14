using UnityEngine;

namespace Kommunisty.Games1
{
    public sealed class LinocutPreview : MonoBehaviour
    {
        public const string RunResource = "Games1Art/run";
        public const string PosesResource = "Games1Art/poses";
        public const string RailResource = "Games1Art/rail";

        private const int Columns = 3;
        private const int Rows = 2;
        private const int FrameCount = Columns * Rows;
        private const float PreviewHeight = 256f;

        private static readonly int[] FrameRates = { 8, 12, 16 };
        private static readonly string[] RateLabels = { "8 FPS", "12 FPS", "16 FPS" };
        private static readonly int[] FrameHeights = { 96, 128, 256 };
        private static readonly string[] HeightLabels = { "96 px", "128 px", "256 px" };
        private static readonly string[] PoseLabels = { "1", "2", "3", "4", "5", "6" };

        private Texture2D run;
        private Texture2D poses;
        private Texture2D rail;
        private string inputError;
        private GUIStyle errorStyle;
        private Rect window = new Rect(12f, 12f, 360f, 0f);
        private float desiredWidth = 360f;
        private float frameProgress;
        private int runFrame;
        private int poseIndex;
        private int rateIndex = 1;
        private int heightIndex = 1;
        private bool showingPoses;
        private bool paused;
        private bool mirrored;

        private void Awake()
        {
            if (!Application.isEditor || !Application.isPlaying)
            {
                enabled = false;
                return;
            }

            run = Resources.Load<Texture2D>(RunResource);
            poses = Resources.Load<Texture2D>(PosesResource);
            rail = Resources.Load<Texture2D>(RailResource);

            inputError = ValidateSheet(run, RunResource) ?? ValidateSheet(poses, PosesResource);
            if (inputError == null && (run.width != 1536 || run.height != 1024))
                inputError = $"Resources/{RunResource} имеет размер {run.width}×{run.height}. Нужен 1536×1024.";
            if (inputError == null && rail == null)
                inputError = $"Не найдена текстура Resources/{RailResource}.";

            if (inputError == null)
                desiredWidth = Mathf.Max(desiredWidth, PreviewHeight * Mathf.Max(FrameAspect(run), FrameAspect(poses)) + 24f);
        }

        private static string ValidateSheet(Texture2D sheet, string resource)
        {
            if (sheet == null)
                return $"Не найдена текстура Resources/{resource}.";

            if (sheet.width < Columns || sheet.height < Rows || sheet.width % Columns != 0 || sheet.height % Rows != 0)
                return $"Размер Resources/{resource} ({sheet.width}×{sheet.height}) не делится на сетку 3×2.";

            return null;
        }

        private static float FrameAspect(Texture2D sheet)
        {
            return (float)(sheet.width / Columns) / (sheet.height / Rows);
        }

        private void Update()
        {
            if (inputError != null || paused || showingPoses)
                return;

            frameProgress += Time.unscaledDeltaTime * FrameRates[rateIndex];
            int elapsedFrames = (int)frameProgress;
            frameProgress -= elapsedFrames;
            runFrame = (runFrame + elapsedFrames) % FrameCount;
        }

        private void OnGUI()
        {
            float width = Mathf.Min(desiredWidth, Mathf.Max(300f, Screen.width - 24f));
            window.x = Mathf.Clamp(window.x, 0f, Mathf.Max(0f, Screen.width - width));
            window.y = Mathf.Clamp(window.y, 0f, Mathf.Max(0f, Screen.height - window.height));

            int previousDepth = GUI.depth;
            GUI.depth = -100;
            window = GUILayout.Window(GetEntityId().GetHashCode(), window, DrawWindow, "Проба линогравюры", GUILayout.Width(width));
            GUI.depth = previousDepth;
        }

        private void DrawWindow(int windowId)
        {
            using (new GUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Закрыть", GUILayout.ExpandWidth(false)))
                {
                    enabled = false;
                    Destroy(gameObject);
                }

                if (inputError == null)
                {
                    if (GUILayout.Button(showingPoses ? "К бегу" : "К позам"))
                        showingPoses = !showingPoses;

                    if (GUILayout.Button("Следующая поза"))
                    {
                        if (showingPoses)
                            poseIndex = (poseIndex + 1) % FrameCount;
                        showingPoses = true;
                    }
                }
            }

            if (inputError == null)
            {
                DrawControls();
                DrawPreview();
            }
            else
            {
                if (errorStyle == null)
                    errorStyle = new GUIStyle(GUI.skin.label) { wordWrap = true };
                GUILayout.Label(inputError, errorStyle);
            }

            GUI.DragWindow(new Rect(0f, 0f, window.width, 18f));
        }

        private void DrawControls()
        {
            int selectedPose = GUILayout.Toolbar(showingPoses ? poseIndex : -1, PoseLabels);
            if (selectedPose >= 0)
            {
                poseIndex = selectedPose;
                showingPoses = true;
            }

            using (new GUILayout.HorizontalScope())
            {
                bool wasEnabled = GUI.enabled;
                GUI.enabled = wasEnabled && !showingPoses;
                if (GUILayout.Button(paused ? "Продолжить" : "Пауза"))
                    paused = !paused;
                if (GUILayout.Button("Шаг"))
                {
                    paused = true;
                    runFrame = (runFrame + 1) % FrameCount;
                    frameProgress = 0f;
                }
                rateIndex = GUILayout.Toolbar(rateIndex, RateLabels);
                GUI.enabled = wasEnabled;
            }

            using (new GUILayout.HorizontalScope())
            {
                mirrored = GUILayout.Toggle(mirrored, "Отразить", GUILayout.ExpandWidth(false));
                heightIndex = GUILayout.Toolbar(heightIndex, HeightLabels);
            }
        }

        private void DrawPreview()
        {
            Rect stage = GUILayoutUtility.GetRect(0f, PreviewHeight, GUILayout.ExpandWidth(true));
            if (Event.current.type != EventType.Repaint)
                return;

            Texture2D sheet = showingPoses ? poses : run;
            int index = showingPoses ? poseIndex : runFrame;
            int column = index % Columns;
            int row = index / Columns;
            // The sheet starts at the top left. Texture UVs start at the bottom left.
            Rect uv = new Rect((float)column / Columns, (float)(Rows - 1 - row) / Rows, 1f / Columns, 1f / Rows);
            if (mirrored)
            {
                uv.x += uv.width;
                uv.width = -uv.width;
            }

            float height = FrameHeights[heightIndex];
            float width = height * FrameAspect(sheet);
            var frame = new Rect((stage.width - width) / 2f, (stage.height - height) / 2f, width, height);

            GUI.DrawTexture(stage, rail, ScaleMode.ScaleAndCrop);
            GUI.BeginGroup(stage);
            GUI.DrawTextureWithTexCoords(frame, sheet, uv, true);
            GUI.EndGroup();
        }
    }
}

using UnityEngine;
using UnityEngine.UI;

namespace Kommunisty
{
    /// <summary>
    /// Панель диалога для катсцен: внизу экрана — имя говорящего + реплика.
    /// Самодостаточна (строит свой Canvas), синглтон. Управляется из CutsceneManager:
    /// Show(speaker, text) показать, Hide() убрать.
    /// </summary>
    public class DialogueUI : MonoBehaviour
    {
        public static DialogueUI Instance { get; private set; }

        GameObject panel;
        Text speakerText, bodyText;
        GameObject choicePanel;
        Text choicePrompt;
        Image choiceBackground, choiceFrame;
        GameObject choiceRedBar;
        Button primaryButton, secondaryButton;
        Text primaryLabel, secondaryLabel;
        Image primaryImage, secondaryImage;
        Text choiceHint;

        public int ChoiceResult { get; private set; } = -1;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            Build();
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        public void Show(string speaker, string text)
        {
            if (panel == null) Build();
            panel.SetActive(true);
            speakerText.text = speaker;
            bodyText.text = text;
        }

        public void Hide() { if (panel != null) panel.SetActive(false); }

        public void ShowChoice(string prompt, string primary, string secondary)
        {
            if (choicePanel == null) Build();
            ChoiceResult = -1;
            choicePrompt.text = prompt;
            choicePrompt.fontSize = 27;
            choiceBackground.color = new Color(0.015f, 0.012f, 0.01f, 0.88f);
            choiceFrame.color = new Color(0.08f, 0.065f, 0.05f, 0.98f);
            choiceRedBar.SetActive(true);

            bool hasPrimary = !string.IsNullOrWhiteSpace(primary);
            bool hasSecondary = !string.IsNullOrWhiteSpace(secondary);
            primaryButton.gameObject.SetActive(hasPrimary);
            secondaryButton.gameObject.SetActive(hasSecondary);
            choiceHint.gameObject.SetActive(hasPrimary || hasSecondary);
            primaryLabel.text = primary;
            secondaryLabel.text = secondary;

            RectTransform primaryRect = primaryButton.GetComponent<RectTransform>();
            primaryRect.anchoredPosition = hasSecondary ? new Vector2(-180f, -118f) : new Vector2(0f, -118f);
            SetChoiceSelection(0);
            choicePanel.SetActive(true);
        }

        public void ShowTitle(string text)
        {
            if (choicePanel == null) Build();
            ChoiceResult = -1;
            choicePrompt.text = text;
            choicePrompt.fontSize = 38;
            choiceBackground.color = new Color(0.015f, 0.012f, 0.01f, 0.18f);
            choiceFrame.color = new Color(0.025f, 0.02f, 0.015f, 0.56f);
            choiceRedBar.SetActive(true);
            primaryButton.gameObject.SetActive(false);
            secondaryButton.gameObject.SetActive(false);
            choiceHint.gameObject.SetActive(false);
            choicePanel.SetActive(true);
        }

        public void SetChoiceSelection(int selection)
        {
            if (primaryImage == null || secondaryImage == null) return;
            primaryImage.color = selection == 0
                ? new Color(0.84f, 0.13f, 0.09f, 1f)
                : new Color(0.42f, 0.07f, 0.06f, 0.96f);
            secondaryImage.color = selection == 1
                ? new Color(0.14f, 0.35f, 0.78f, 1f)
                : new Color(0.07f, 0.16f, 0.38f, 0.96f);
        }

        public void ConfirmChoice(int selection)
        {
            if (ChoiceResult >= 0) return;
            ChoiceResult = selection;
        }

        public void HideChoice()
        {
            if (choicePanel != null) choicePanel.SetActive(false);
            ChoiceResult = -1;
        }

        void Build()
        {
            var cgo = new GameObject("DialogueCanvas");
            cgo.transform.SetParent(transform, false);
            var canvas = cgo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 120;
            var scaler = cgo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1024, 576);
            cgo.AddComponent<GraphicRaycaster>();

            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Панель внизу.
            panel = new GameObject("DialoguePanel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(cgo.transform, false);
            var prt = panel.GetComponent<RectTransform>();
            prt.anchorMin = new Vector2(0.5f, 0f); prt.anchorMax = new Vector2(0.5f, 0f); prt.pivot = new Vector2(0.5f, 0f);
            prt.sizeDelta = new Vector2(820f, 120f);
            prt.anchoredPosition = new Vector2(0f, 24f);
            panel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.86f);

            // Жёлтая рамка-полоса сверху панели.
            var bar = new GameObject("Bar", typeof(RectTransform), typeof(Image));
            bar.transform.SetParent(panel.transform, false);
            var brt = bar.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0f, 1f); brt.anchorMax = new Vector2(1f, 1f); brt.pivot = new Vector2(0.5f, 1f);
            brt.sizeDelta = new Vector2(0f, 5f); brt.anchoredPosition = Vector2.zero;
            bar.GetComponent<Image>().color = new Color(0.78f, 0.12f, 0.1f, 1f); // красная (большевистская)

            speakerText = MakeText(font, 20, new Color(1f, 0.82f, 0.11f), FontStyle.Bold, TextAnchor.UpperLeft, new Vector2(20f, -14f), new Vector2(780f, 26f));
            bodyText = MakeText(font, 18, Color.white, FontStyle.Normal, TextAnchor.UpperLeft, new Vector2(20f, -44f), new Vector2(780f, 64f));

            panel.SetActive(false);

            BuildChoicePanel(cgo.transform, font);
        }

        void BuildChoicePanel(Transform canvasRoot, Font font)
        {
            choicePanel = new GameObject("CutsceneChoice", typeof(RectTransform), typeof(Image));
            choicePanel.transform.SetParent(canvasRoot, false);
            RectTransform root = choicePanel.GetComponent<RectTransform>();
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;
            choiceBackground = choicePanel.GetComponent<Image>();
            choiceBackground.color = new Color(0.015f, 0.012f, 0.01f, 0.88f);

            GameObject frame = new GameObject("ConstructivistFrame", typeof(RectTransform), typeof(Image));
            frame.transform.SetParent(choicePanel.transform, false);
            RectTransform frameRect = frame.GetComponent<RectTransform>();
            frameRect.anchorMin = new Vector2(0.5f, 0.5f);
            frameRect.anchorMax = new Vector2(0.5f, 0.5f);
            frameRect.pivot = new Vector2(0.5f, 0.5f);
            frameRect.sizeDelta = new Vector2(840f, 360f);
            frameRect.anchoredPosition = Vector2.zero;
            choiceFrame = frame.GetComponent<Image>();
            choiceFrame.color = new Color(0.08f, 0.065f, 0.05f, 0.98f);

            choiceRedBar = new GameObject("RedDiagonal", typeof(RectTransform), typeof(Image));
            choiceRedBar.transform.SetParent(frame.transform, false);
            RectTransform redBarRect = choiceRedBar.GetComponent<RectTransform>();
            redBarRect.anchorMin = new Vector2(0f, 1f);
            redBarRect.anchorMax = new Vector2(1f, 1f);
            redBarRect.pivot = new Vector2(0.5f, 1f);
            redBarRect.sizeDelta = new Vector2(0f, 14f);
            redBarRect.anchoredPosition = Vector2.zero;
            choiceRedBar.GetComponent<Image>().color = new Color(0.72f, 0.08f, 0.06f, 1f);

            choicePrompt = MakeChoiceText(font, frame.transform, "Prompt", 27, Color.white,
                FontStyle.Bold, TextAnchor.MiddleCenter, new Vector2(0f, 58f), new Vector2(730f, 160f));

            primaryButton = MakeChoiceButton(frame.transform, font, "Primary", new Vector2(-180f, -118f),
                out primaryLabel, out primaryImage);
            secondaryButton = MakeChoiceButton(frame.transform, font, "Secondary", new Vector2(180f, -118f),
                out secondaryLabel, out secondaryImage);
            primaryButton.onClick.AddListener(() => ConfirmChoice(0));
            secondaryButton.onClick.AddListener(() => ConfirmChoice(1));

            choiceHint = MakeChoiceText(font, frame.transform, "Hint", 15,
                new Color(0.82f, 0.76f, 0.64f), FontStyle.Normal, TextAnchor.MiddleCenter,
                new Vector2(0f, -164f), new Vector2(720f, 28f));
            choiceHint.text = "A/D или ←/→ — выбрать · Enter/Space — подтвердить";
            choicePanel.SetActive(false);
        }

        static Button MakeChoiceButton(Transform parent, Font font, string name, Vector2 position,
            out Text label, out Image image)
        {
            GameObject buttonObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            RectTransform rect = buttonObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(300f, 72f);
            rect.anchoredPosition = position;
            image = buttonObject.GetComponent<Image>();

            label = MakeChoiceText(font, buttonObject.transform, "Label", 23, Color.white,
                FontStyle.Bold, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(280f, 62f));
            return buttonObject.GetComponent<Button>();
        }

        static Text MakeChoiceText(Font font, Transform parent, string name, int size, Color color,
            FontStyle style, TextAnchor anchor, Vector2 position, Vector2 dimensions)
        {
            GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(Text));
            textObject.transform.SetParent(parent, false);
            RectTransform rect = textObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = dimensions;
            rect.anchoredPosition = position;
            Text text = textObject.GetComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.color = color;
            text.fontStyle = style;
            text.alignment = anchor;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        Text MakeText(Font font, int size, Color color, FontStyle style, TextAnchor anchor, Vector2 pos, Vector2 sz)
        {
            var go = new GameObject("T", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(panel.transform, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(0f, 1f); rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = sz; rt.anchoredPosition = pos;
            var t = go.GetComponent<Text>();
            t.font = font; t.fontSize = size; t.color = color; t.fontStyle = style; t.alignment = anchor;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }
    }
}

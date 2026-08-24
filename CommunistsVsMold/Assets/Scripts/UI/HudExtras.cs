using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Kommunisty
{
    /// <summary>
    /// Дополнения HUD: компактный хотбар всего переносимого оружия и строка цели.
    /// Хотбар строится программно на существующем Canvas, поэтому сразу отражает
    /// подбор оружия, смену по Q и расход боеприпасов без привязок в сцене.
    /// </summary>
    public class HudExtras : MonoBehaviour
    {
        [SerializeField] Text weaponsLabel;
        [SerializeField] Text goalLabel;

        sealed class WeaponSlot
        {
            public RectTransform Root;
            public Image Background;
            public Outline Outline;
            public Image Icon;
            public Text Number;
            public Text Name;
            public Text Ammo;
            public Image SelectedBar;
        }

        WeaponController weapon;
        AmmoInventory ammo;
        RectTransform hotbarRoot;
        Text hotbarTitle;
        readonly List<WeaponSlot> slots = new List<WeaponSlot>();

        static readonly Color Panel = new Color(0.02f, 0.027f, 0.04f, 0.88f);
        static readonly Color PanelSelected = new Color(0.08f, 0.14f, 0.18f, 0.96f);
        static readonly Color Accent = new Color(1f, 0.82f, 0.11f);
        static readonly Color Muted = new Color(0.67f, 0.72f, 0.77f);
        static readonly Color LowAmmo = new Color(1f, 0.36f, 0.36f);

        void Awake()
        {
            // Старую текстовую строку заменяет визуальный хотбар. Объект оставляем
            // в сцене, чтобы не ломать сериализованную ссылку и чужие правки сцены.
            if (weaponsLabel != null)
                weaponsLabel.gameObject.SetActive(false);

            BuildHotbar();
        }

        void Update()
        {
            // При перекомпиляции скриптов прямо в Play Mode Unity может восстановить
            // компонент без повторного Awake. В таком случае спокойно пересобираем UI.
            if (hotbarRoot == null)
                BuildHotbar();

            CachePlayer();
            RefreshHotbar();
            RefreshGoal();
        }

        void CachePlayer()
        {
            if (weapon != null && ammo != null)
                return;

            var p = GameObject.FindWithTag("Player");
            if (p == null)
                return;

            weapon = p.GetComponent<WeaponController>();
            ammo = p.GetComponent<AmmoInventory>();
        }

        void RefreshHotbar()
        {
            var carried = weapon != null ? weapon.Weapons : null;
            int count = carried != null ? carried.Count : 0;
            EnsureSlotCount(count);

            if (hotbarRoot != null)
                hotbarRoot.gameObject.SetActive(count > 0);
            if (count == 0)
                return;

            LayoutSlots(count);
            int selected = weapon.CurrentIndex;

            for (int i = 0; i < count; i++)
            {
                WeaponSO w = carried[i];
                WeaponSlot slot = slots[i];
                bool active = i == selected;

                slot.Background.color = active ? PanelSelected : Panel;
                slot.Outline.effectColor = active ? Accent : new Color(0.28f, 0.34f, 0.39f, 0.75f);
                slot.Outline.effectDistance = active ? new Vector2(2f, -2f) : new Vector2(1f, -1f);
                slot.SelectedBar.gameObject.SetActive(active);
                slot.Number.text = (i + 1).ToString();
                slot.Number.color = active ? Color.black : new Color(0.62f, 0.78f, 1f);
                slot.Number.transform.parent.GetComponent<Image>().color = active ? Accent : new Color(0.08f, 0.11f, 0.14f, 0.96f);

                slot.Name.text = w != null && !string.IsNullOrWhiteSpace(w.displayName) ? w.displayName : "—";
                slot.Name.color = active ? Color.white : new Color(0.82f, 0.86f, 0.89f);

                Sprite icon = w != null ? w.overlaySprite : null;
                slot.Icon.enabled = icon != null;
                slot.Icon.sprite = icon;
                slot.Icon.color = active ? Color.white : new Color(0.72f, 0.76f, 0.8f, 0.92f);

                SetAmmo(slot, w);
            }
        }

        void SetAmmo(WeaponSlot slot, WeaponSO w)
        {
            if (w == null)
            {
                slot.Ammo.text = "—";
                slot.Ammo.color = Muted;
                return;
            }

            if (w.ammo == AmmoKind.None)
            {
                slot.Ammo.text = "∞";
                slot.Ammo.color = Muted;
                return;
            }

            int current = ammo != null ? ammo.Get(w.ammo) : 0;
            int maximum = ammo != null ? ammo.Max(w.ammo) : 0;
            slot.Ammo.text = current + " / " + maximum;
            bool low = current < Mathf.Max(w.ammoPerShot, Mathf.CeilToInt(maximum * 0.15f));
            slot.Ammo.color = low ? LowAmmo : (slot == slots[weapon.CurrentIndex] ? Accent : Muted);
        }

        void RefreshGoal()
        {
            if (goalLabel == null)
                return;

            int biome = BiomeManager.Instance != null ? BiomeManager.Instance.CurrentBiome : 0;
            goalLabel.text = biome == 0
                ? "Обучение — дойди до портала →"
                : "Цель: зачисти путь и дойди до портала →";
        }

        void BuildHotbar()
        {
            Transform stale = transform.Find("WeaponHotbar");
            if (stale != null)
                Destroy(stale.gameObject);
            slots.Clear();

            var root = new GameObject("WeaponHotbar", typeof(RectTransform));
            root.transform.SetParent(transform, false);
            hotbarRoot = root.GetComponent<RectTransform>();
            hotbarRoot.anchorMin = hotbarRoot.anchorMax = new Vector2(0f, 0f);
            hotbarRoot.pivot = new Vector2(0f, 0f);
            hotbarRoot.anchoredPosition = new Vector2(18f, 122f);
            hotbarRoot.sizeDelta = new Vector2(900f, 94f);

            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            hotbarTitle = CreateText("Title", hotbarRoot, font, 14, Accent, TextAnchor.MiddleLeft, FontStyle.Bold);
            var titleRt = hotbarTitle.rectTransform;
            titleRt.anchorMin = titleRt.anchorMax = new Vector2(0f, 1f);
            titleRt.pivot = new Vector2(0f, 1f);
            titleRt.anchoredPosition = Vector2.zero;
            titleRt.sizeDelta = new Vector2(400f, 20f);
            hotbarTitle.text = "ОРУЖИЕ    Q — СЛЕДУЮЩЕЕ";
            hotbarRoot.gameObject.SetActive(false);
        }

        void EnsureSlotCount(int count)
        {
            if (slots.Count == count)
                return;

            for (int i = 0; i < slots.Count; i++)
                if (slots[i].Root != null)
                    Destroy(slots[i].Root.gameObject);
            slots.Clear();

            if (hotbarRoot == null)
                return;

            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            for (int i = 0; i < count; i++)
                slots.Add(CreateSlot(i, font));
        }

        WeaponSlot CreateSlot(int index, Font font)
        {
            var go = new GameObject("WeaponSlot" + (index + 1), typeof(RectTransform), typeof(Image), typeof(Outline));
            go.transform.SetParent(hotbarRoot, false);

            var slot = new WeaponSlot
            {
                Root = go.GetComponent<RectTransform>(),
                Background = go.GetComponent<Image>(),
                Outline = go.GetComponent<Outline>()
            };
            slot.Root.anchorMin = slot.Root.anchorMax = new Vector2(0f, 0f);
            slot.Root.pivot = new Vector2(0f, 0f);
            slot.Background.raycastTarget = false;

            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(slot.Root, false);
            slot.Icon = iconGo.GetComponent<Image>();
            slot.Icon.preserveAspect = true;
            slot.Icon.raycastTarget = false;
            var iconRt = slot.Icon.rectTransform;
            iconRt.anchorMin = iconRt.anchorMax = new Vector2(0.5f, 1f);
            iconRt.pivot = new Vector2(0.5f, 1f);
            iconRt.anchoredPosition = new Vector2(0f, -20f);
            iconRt.sizeDelta = new Vector2(84f, 27f);

            slot.Name = CreateText("Name", slot.Root, font, 12, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            var nameRt = slot.Name.rectTransform;
            nameRt.anchorMin = new Vector2(0f, 1f); nameRt.anchorMax = new Vector2(1f, 1f);
            nameRt.pivot = new Vector2(0.5f, 1f);
            nameRt.offsetMin = new Vector2(25f, -19f); nameRt.offsetMax = new Vector2(-4f, 0f);
            slot.Name.resizeTextForBestFit = true;
            slot.Name.resizeTextMinSize = 9;
            slot.Name.resizeTextMaxSize = 12;

            slot.Ammo = CreateText("Ammo", slot.Root, font, 12, Muted, TextAnchor.LowerCenter, FontStyle.Bold);
            var ammoRt = slot.Ammo.rectTransform;
            ammoRt.anchorMin = new Vector2(0f, 0f); ammoRt.anchorMax = new Vector2(1f, 0f);
            ammoRt.pivot = new Vector2(0.5f, 0f);
            ammoRt.offsetMin = new Vector2(4f, 6f); ammoRt.offsetMax = new Vector2(-4f, 23f);

            var badge = new GameObject("SlotNumber", typeof(RectTransform), typeof(Image));
            badge.transform.SetParent(slot.Root, false);
            var badgeRt = badge.GetComponent<RectTransform>();
            badgeRt.anchorMin = badgeRt.anchorMax = new Vector2(0f, 1f);
            badgeRt.pivot = new Vector2(0f, 1f);
            badgeRt.anchoredPosition = new Vector2(4f, -4f);
            badgeRt.sizeDelta = new Vector2(18f, 18f);
            badge.GetComponent<Image>().raycastTarget = false;
            slot.Number = CreateText("Number", badgeRt, font, 11, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            Stretch(slot.Number.rectTransform);

            var bar = new GameObject("Selected", typeof(RectTransform), typeof(Image));
            bar.transform.SetParent(slot.Root, false);
            slot.SelectedBar = bar.GetComponent<Image>();
            slot.SelectedBar.color = Accent;
            slot.SelectedBar.raycastTarget = false;
            var barRt = slot.SelectedBar.rectTransform;
            barRt.anchorMin = new Vector2(0f, 0f); barRt.anchorMax = new Vector2(1f, 0f);
            barRt.pivot = new Vector2(0.5f, 0f);
            barRt.offsetMin = Vector2.zero; barRt.offsetMax = new Vector2(0f, 3f);

            return slot;
        }

        void LayoutSlots(int count)
        {
            const float gap = 7f;
            const float maxWidth = 900f;
            float width = Mathf.Clamp((maxWidth - gap * (count - 1)) / Mathf.Max(1, count), 86f, 124f);
            float total = count * width + (count - 1) * gap;
            hotbarRoot.sizeDelta = new Vector2(total, 94f);
            hotbarTitle.rectTransform.sizeDelta = new Vector2(total, 20f);

            for (int i = 0; i < count; i++)
            {
                slots[i].Root.sizeDelta = new Vector2(width, 68f);
                slots[i].Root.anchoredPosition = new Vector2(i * (width + gap), 0f);
            }
        }

        static Text CreateText(string name, Transform parent, Font font, int size, Color color, TextAnchor anchor, FontStyle style)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.color = color;
            text.alignment = anchor;
            text.fontStyle = style;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}

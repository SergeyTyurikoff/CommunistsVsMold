using System;
using System.Collections.Generic;
using UnityEngine;

namespace Kommunisty
{
    /// <summary>
    /// Риг только для представления оружия игрока. Держит тело, руки и оружие
    /// независимыми рендер-слоями, а <see cref="WeaponController"/> по-прежнему
    /// отвечает за стрельбу и боезапас.
    ///
    /// Представление задаётся данными, а не кодом под конкретный WeaponSO:
    /// для нового оружия достаточно добавить строку и выбрать семейство хвата.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerWeaponVisualRig : MonoBehaviour
    {
        public enum GripFamily
        {
            OneHanded,
            LongGun
        }

        [Serializable]
        public sealed class WeaponPresentation
        {
            [Tooltip("Оставить пустым только у запасного представления.")]
            public WeaponSO weapon;
            public GripFamily grip = GripFamily.OneHanded;
            [Tooltip("Необязательная замена. Если пусто, берётся WeaponSO.overlaySprite.")]
            public Sprite weaponSprite;
            [Tooltip("Необязательная замена для нестандартной позы внутри семейства хвата.")]
            public Sprite armsSprite;
            public Vector2 shoulderOffset;
            public Vector2 armsOffset;
            public Vector2 weaponOffset;
            [Min(0.01f)] public float armsScale = 1f;
            [Min(0.01f)] public float weaponScale = 0.15f;
            [Tooltip("-1 использует общий лимит рига.")]
            [Range(-1f, 89f)] public float maxAimAngleOverride = -1f;
        }

        [Header("Ссылки на слои")]
        [SerializeField] SpriteRenderer bodyRenderer;
        [SerializeField] Transform shoulderPivot;
        [SerializeField] SpriteRenderer armsRenderer;
        [SerializeField] SpriteRenderer weaponRenderer;
        [SerializeField] bool buildMissingRuntimeLayers = true;

        [Header("Семейства хвата")]
        [SerializeField] Sprite oneHandedArmsSprite;
        [SerializeField] Sprite longGunArmsSprite;
        [SerializeField] WeaponPresentation fallbackPresentation = new WeaponPresentation();
        [SerializeField] List<WeaponPresentation> weaponPresentations = new List<WeaponPresentation>();

        [Header("Прицел и порядок слоёв")]
        [SerializeField] Vector2 rightShoulderAnchor = new Vector2(0.11f, 1.49f);
        [SerializeField, Range(0f, 89f)] float maxAimAngle = 62f;
        [SerializeField] int armsSortingOffset = 1;
        [SerializeField] int weaponSortingOffset = 2;

        SpriteRenderer placeholderRenderer;
        bool initialized;

        void Awake()
        {
            EnsureLayers();
            Clear();
        }

        /// <summary>
        /// Обновляет представление текущего оружия. false возвращается только
        /// если у рига нет подходящего pivot: тогда WeaponController использует
        /// прежний overlay.
        /// </summary>
        public bool TryPresent(WeaponSO weapon, Vector2 aimDirection, int facing)
        {
            if (!EnsureLayers()) return false;
            if (weapon == null)
            {
                Clear();
                return true;
            }

            WeaponPresentation presentation = FindPresentation(weapon);
            Sprite weaponSprite = presentation.weaponSprite != null
                ? presentation.weaponSprite
                : weapon.overlaySprite;
            Sprite armsSprite = presentation.armsSprite != null
                ? presentation.armsSprite
                : SpriteFor(presentation.grip);

            if (weaponSprite == null)
            {
                Clear();
                return true;
            }

            int safeFacing = facing < 0 ? -1 : 1;
            Vector2 forward = new Vector2(safeFacing, 0f);
            if (aimDirection.sqrMagnitude < 0.0001f) aimDirection = forward;
            else aimDirection.Normalize();

            float clamp = presentation.maxAimAngleOverride >= 0f
                ? presentation.maxAimAngleOverride
                : maxAimAngle;
            float relativeAngle = Mathf.Clamp(
                Vector2.SignedAngle(forward, aimDirection), -clamp, clamp);
            float worldAngle = (safeFacing < 0 ? 180f : 0f) + relativeAngle;

            shoulderPivot.localPosition = new Vector3(
                safeFacing * (rightShoulderAnchor.x + presentation.shoulderOffset.x),
                rightShoulderAnchor.y + presentation.shoulderOffset.y,
                shoulderPivot.localPosition.z);
            shoulderPivot.localRotation = Quaternion.Euler(0f, 0f, worldAngle);
            shoulderPivot.localScale = Vector3.one;

            armsRenderer.sprite = armsSprite;
            armsRenderer.enabled = armsSprite != null;
            armsRenderer.flipX = false;
            armsRenderer.flipY = safeFacing < 0;
            armsRenderer.transform.localPosition = presentation.armsOffset;
            armsRenderer.transform.localRotation = Quaternion.identity;
            armsRenderer.transform.localScale = Vector3.one * Mathf.Max(0.01f, presentation.armsScale);

            weaponRenderer.sprite = weaponSprite;
            weaponRenderer.enabled = true;
            weaponRenderer.flipX = false;
            weaponRenderer.flipY = safeFacing < 0;
            weaponRenderer.transform.localPosition = presentation.weaponOffset;
            weaponRenderer.transform.localRotation = Quaternion.identity;
            weaponRenderer.transform.localScale = Vector3.one * Mathf.Max(0.01f, presentation.weaponScale);

            ApplySorting();
            return true;
        }

        /// <summary>Скрывает руки и оружие, не затрагивая слой тела.</summary>
        public void Clear()
        {
            if (armsRenderer != null) armsRenderer.enabled = false;
            if (weaponRenderer != null) weaponRenderer.enabled = false;
        }

        WeaponPresentation FindPresentation(WeaponSO weapon)
        {
            if (weaponPresentations != null)
            {
                for (int i = 0; i < weaponPresentations.Count; i++)
                {
                    WeaponPresentation presentation = weaponPresentations[i];
                    if (presentation != null && presentation.weapon == weapon)
                        return presentation;
                }
            }

            return fallbackPresentation ?? (fallbackPresentation = new WeaponPresentation());
        }

        Sprite SpriteFor(GripFamily grip)
        {
            return grip == GripFamily.LongGun ? longGunArmsSprite : oneHandedArmsSprite;
        }

        bool EnsureLayers()
        {
            if (initialized) return shoulderPivot != null && armsRenderer != null && weaponRenderer != null;

            if (bodyRenderer == null) bodyRenderer = GetComponent<SpriteRenderer>();
            if (shoulderPivot == null)
            {
                Transform existing = transform.Find("WeaponVisual");
                if (existing != null) shoulderPivot = existing;
            }

            if (shoulderPivot == null) return false;

            placeholderRenderer = shoulderPivot.GetComponent<SpriteRenderer>();
            if (armsRenderer == null) armsRenderer = FindLayer("ArmsVisual");
            if (weaponRenderer == null) weaponRenderer = FindLayer("WeaponSprite");
            if (buildMissingRuntimeLayers)
            {
                if (armsRenderer == null) armsRenderer = CreateLayer("ArmsVisual");
                if (weaponRenderer == null) weaponRenderer = CreateLayer("WeaponSprite");
            }

            // Старый рендерер WeaponVisual теперь только pivot/template: он не
            // должен рисовать четвёртый устаревший слой под модульными детьми.
            if (placeholderRenderer != null && placeholderRenderer != armsRenderer && placeholderRenderer != weaponRenderer)
                placeholderRenderer.enabled = false;

            initialized = armsRenderer != null && weaponRenderer != null;
            return initialized;
        }

        SpriteRenderer FindLayer(string layerName)
        {
            Transform child = shoulderPivot.Find(layerName);
            if (child != null)
            {
                SpriteRenderer existing = child.GetComponent<SpriteRenderer>();
                if (existing != null) return existing;
            }

            return null;
        }

        SpriteRenderer CreateLayer(string layerName)
        {
            var layer = new GameObject(layerName);
            layer.transform.SetParent(shoulderPivot, false);
            var renderer = layer.AddComponent<SpriteRenderer>();
            SpriteRenderer template = placeholderRenderer != null ? placeholderRenderer : bodyRenderer;
            if (template != null)
            {
                renderer.sharedMaterial = template.sharedMaterial;
                renderer.color = template.color;
                renderer.sortingLayerID = template.sortingLayerID;
            }
            return renderer;
        }

        void ApplySorting()
        {
            SpriteRenderer baseRenderer = bodyRenderer != null ? bodyRenderer : placeholderRenderer;
            if (baseRenderer == null) return;

            armsRenderer.sortingLayerID = baseRenderer.sortingLayerID;
            armsRenderer.sortingOrder = baseRenderer.sortingOrder + armsSortingOffset;
            weaponRenderer.sortingLayerID = baseRenderer.sortingLayerID;
            weaponRenderer.sortingOrder = baseRenderer.sortingOrder + weaponSortingOffset;
        }
    }
}

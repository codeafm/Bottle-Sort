using UnityEngine;

namespace BottleSort.UI
{
    // Фон на весь экран, у которого одна точка картинки стоит под нужным элементом интерфейса:
    // в магазине нарисованная подставка всегда под бутылкой витрины, на любом телефоне.
    // Если для этого фону не хватает высоты, он растёт вокруг этой точки.
    [ExecuteAlways]
    [RequireComponent(typeof(RectTransform))]
    public sealed class PinnedBackdrop : MonoBehaviour
    {
        [SerializeField] Vector2 artSize = new Vector2(1080f, 2340f);
        // Точка на картинке, пиксели, y сверху
        [SerializeField] Vector2 artPoint = new Vector2(540f, 790f);
        [SerializeField] RectTransform target;
        [SerializeField] Vector2 targetPivot = new Vector2(0.5f, 0f);

        readonly Vector3[] _corners = new Vector3[4];

        void LateUpdate()
        {
            var rect = (RectTransform)transform;
            var parent = rect.parent as RectTransform;
            var canvas = GetComponentInParent<Canvas>();
            if (parent == null || canvas == null || target == null)
                return;
            var root = (RectTransform)canvas.rootCanvas.transform;
            root.GetWorldCorners(_corners);
            Vector2 screenMin = parent.InverseTransformPoint(_corners[0]);
            Vector2 screenMax = parent.InverseTransformPoint(_corners[2]);
            target.GetWorldCorners(_corners);
            Vector3 world = Vector3.Lerp(Vector3.Lerp(_corners[0], _corners[3], targetPivot.x),
                Vector3.Lerp(_corners[1], _corners[2], targetPivot.x), targetPivot.y);
            Vector2 anchor = parent.InverseTransformPoint(world);

            // Ширина по экрану, затем, если нужно, крупнее: сверху и снизу не должно оставаться пустоты
            float scale = (screenMax.x - screenMin.x) / artSize.x;
            float above = screenMax.y - anchor.y;
            float below = anchor.y - screenMin.y;
            scale = Mathf.Max(scale, above / artPoint.y, below / (artSize.y - artPoint.y));

            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(artPoint.x / artSize.x, 1f - artPoint.y / artSize.y);
            rect.sizeDelta = artSize * scale;
            rect.anchoredPosition = new Vector2((screenMin.x + screenMax.x) * 0.5f, anchor.y) - parent.rect.center
                + new Vector2((rect.pivot.x - 0.5f) * rect.sizeDelta.x, 0f);
        }
    }
}

using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace BottleSort.UI
{
    // Бонус недели как свиток: забрал награду — лента скатывается снизу вверх в валик, валик сжимается
    // и поднимается под полку, там превращается в свиток с бантом и печатью. По нажатию разворачивается обратно.
    public sealed class WeeklyScroll : MonoBehaviour
    {
        const float RollSeconds = 0.45f;
        const float TravelSeconds = 0.4f;

        [SerializeField] RectTransform panel;
        [SerializeField] CanvasGroup panelGroup;
        [SerializeField] RectTransform roll;
        [SerializeField] Button tab;
        [SerializeField] RoomArt sparks;

        public bool Collapsed { get; private set; }
        bool _busy;
        Vector2 _rollTop;
        float _rollWidth;

        void Awake()
        {
            tab.onClick.AddListener(() => Expand(true));
            _rollTop = roll.anchoredPosition;
            _rollWidth = roll.sizeDelta.x;
        }

        public void Collapse(bool animated)
        {
            if (Collapsed || _busy)
                return;
            Collapsed = true;
            if (!animated || !isActiveAndEnabled)
            {
                ShowCollapsed();
                return;
            }
            StartCoroutine(RollUp());
        }

        public void Expand(bool animated)
        {
            if (!Collapsed || _busy)
                return;
            Collapsed = false;
            if (!animated || !isActiveAndEnabled)
            {
                ShowExpanded();
                return;
            }
            StartCoroutine(Unroll());
        }

        void ShowCollapsed()
        {
            StopAllCoroutines();
            _busy = false;
            panel.gameObject.SetActive(false);
            roll.gameObject.SetActive(false);
            tab.gameObject.SetActive(true);
            tab.transform.localScale = Vector3.one;
        }

        void ShowExpanded()
        {
            StopAllCoroutines();
            _busy = false;
            panel.gameObject.SetActive(true);
            panel.localScale = Vector3.one;
            panelGroup.alpha = 1f;
            roll.gameObject.SetActive(false);
            tab.gameObject.SetActive(false);
        }

        float PanelBottom(float scale) => panel.anchoredPosition.y - panel.rect.height * scale;

        IEnumerator RollUp()
        {
            _busy = true;
            UiFeedback.Play(UiSound.Whoosh, 0.9f);
            roll.gameObject.SetActive(true);
            roll.localRotation = Quaternion.identity;
            roll.sizeDelta = new Vector2(_rollWidth, roll.sizeDelta.y);
            yield return Animate(RollSeconds, t =>
            {
                float scale = 1f - Ease(t);
                panel.localScale = new Vector3(1f, Mathf.Max(0.001f, scale), 1f);
                panelGroup.alpha = Mathf.Clamp01(scale * 3f);
                roll.anchoredPosition = new Vector2(_rollTop.x, PanelBottom(scale));
                roll.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * Mathf.PI * 3f) * 1.5f);
            });
            panel.gameObject.SetActive(false);
            if (sparks != null && sparks.star != null)
                StartCoroutine(MiniGameBoard.BurstRoutine((RectTransform)transform, roll.anchoredPosition, 14, new Color(1f, 0.85f, 0.4f), sparks));

            UiFeedback.Play(UiSound.Whoosh, 1.2f);
            var start = roll.anchoredPosition;
            var target = TabPosition();
            yield return Animate(TravelSeconds, t =>
            {
                float k = Ease(t);
                roll.anchoredPosition = Vector2.Lerp(start, target, k) + new Vector2(0f, Mathf.Sin(t * Mathf.PI) * 60f);
                roll.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * Mathf.PI) * -8f);
                roll.sizeDelta = new Vector2(Mathf.Lerp(_rollWidth, TabLength, k), roll.sizeDelta.y);
            });
            roll.gameObject.SetActive(false);
            tab.gameObject.SetActive(true);
            UiFeedback.Play(UiSound.Popup);
            if (sparks != null && sparks.star != null)
                StartCoroutine(MiniGameBoard.BurstRoutine((RectTransform)transform, target, 10, new Color(0.8f, 0.5f, 1f), sparks));
            yield return Animate(0.35f, t => tab.transform.localScale = Vector3.one * (t < 0.5f ? Mathf.Lerp(0.6f, 1.2f, t * 2f) : Mathf.Lerp(1.2f, 1f, (t - 0.5f) * 2f)));
            _busy = false;
        }

        IEnumerator Unroll()
        {
            _busy = true;
            UiFeedback.Play(UiSound.Whoosh, 1.1f);
            tab.gameObject.SetActive(false);
            roll.gameObject.SetActive(true);
            var start = TabPosition();
            var target = new Vector2(_rollTop.x, PanelBottom(0f));
            yield return Animate(TravelSeconds, t =>
            {
                float k = Ease(t);
                roll.anchoredPosition = Vector2.Lerp(start, target, k) + new Vector2(0f, Mathf.Sin(t * Mathf.PI) * 60f);
                roll.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * Mathf.PI) * 8f);
                roll.sizeDelta = new Vector2(Mathf.Lerp(TabLength, _rollWidth, k), roll.sizeDelta.y);
            });
            panel.gameObject.SetActive(true);
            yield return Animate(RollSeconds, t =>
            {
                float scale = Ease(t);
                panel.localScale = new Vector3(1f, Mathf.Max(0.001f, scale), 1f);
                panelGroup.alpha = Mathf.Clamp01(scale * 3f);
                roll.anchoredPosition = new Vector2(_rollTop.x, PanelBottom(scale));
            });
            roll.gameObject.SetActive(false);
            _busy = false;
        }

        const float TabLength = 250f;

        // Закладка прибита к левому краю, валик — к середине верха: переводим её точку в координаты валика
        Vector2 TabPosition()
        {
            var parent = (RectTransform)roll.parent;
            Vector2 local = parent.InverseTransformPoint(tab.transform.position);
            var rect = parent.rect;
            return local - new Vector2(Mathf.Lerp(rect.xMin, rect.xMax, roll.anchorMin.x), Mathf.Lerp(rect.yMin, rect.yMax, roll.anchorMin.y));
        }

        static float Ease(float t) => t * t * (3f - 2f * t);

        static IEnumerator Animate(float seconds, System.Action<float> step)
        {
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                step(t / seconds);
                yield return null;
            }
            step(1f);
        }
    }
}

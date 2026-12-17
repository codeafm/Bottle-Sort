using BottleSort.Services;
using UnityEngine;
using UnityEngine.UI;

namespace BottleSort.UI
{
    // Стол в комнате сам показывает суть игры по кругу: кубки прячут каплю и мешаются, сундук приоткрывается,
    // капля скачет по доске, пара карт переворачивается. Только в игре: в редакторе всё стоит, как разложено.
    public sealed class StationDemo : MonoBehaviour
    {
        [SerializeField] MiniGame game;
        [SerializeField] RectTransform[] pieces = new RectTransform[0];
        [SerializeField] RectTransform drop;
        [SerializeField] Image glow;
        [SerializeField] RectTransform prize;
        [SerializeField] Sprite closedSprite;
        [SerializeField] Sprite openSprite;
        [SerializeField] float offset;

        Vector2[] _rest;
        Vector2 _dropRest;
        Vector3[] _scale;

        void OnEnable()
        {
            _rest = new Vector2[pieces.Length];
            _scale = new Vector3[pieces.Length];
            for (int i = 0; i < pieces.Length; i++)
            {
                _rest[i] = pieces[i].anchoredPosition;
                _scale[i] = pieces[i].localScale;
            }
            if (drop != null)
                _dropRest = drop.anchoredPosition;
        }

        void OnDisable()
        {
            if (_rest == null)
                return;
            for (int i = 0; i < pieces.Length; i++)
            {
                pieces[i].anchoredPosition = _rest[i];
                pieces[i].localScale = _scale[i];
            }
            if (drop != null)
                drop.anchoredPosition = _dropRest;
        }

        void Update()
        {
            if (_rest == null || _rest.Length != pieces.Length)
                OnEnable();
            float time = Time.unscaledTime + offset;
            switch (game)
            {
                case MiniGame.Cups: Cups(time % 4.2f); break;
                case MiniGame.Chests: Chests(time % 3.6f); break;
                case MiniGame.Drop: Drop(time % 2.6f); break;
                default: Pairs(time % 3.4f); break;
            }
        }

        static float Smooth(float t) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));

        // 0–1.1 средний кубок показывает каплю, 1.2–2.8 три перестановки, дальше покой
        void Cups(float t)
        {
            float lift = t < 1.1f ? Mathf.Sin(Mathf.Clamp01(t / 1.1f) * Mathf.PI) * 46f : 0f;
            drop.gameObject.SetActive(t < 1.1f);
            if (glow != null)
                glow.enabled = t < 1.1f;
            for (int i = 0; i < pieces.Length; i++)
                pieces[i].anchoredPosition = _rest[i] + new Vector2(0f, i == 1 ? lift : 0f);
            if (t < 1.2f || t > 2.8f)
                return;
            int swap = Mathf.Min(2, (int)((t - 1.2f) / 0.53f));
            float k = Smooth((t - 1.2f - swap * 0.53f) / 0.45f);
            int a = swap == 1 ? 1 : 0;
            int b = swap == 1 ? 2 : swap == 0 ? 1 : 2;
            float arc = Mathf.Sin(k * Mathf.PI) * 18f;
            pieces[a].anchoredPosition = Vector2.Lerp(_rest[a], _rest[b], k) + new Vector2(0f, arc);
            pieces[b].anchoredPosition = Vector2.Lerp(_rest[b], _rest[a], k) - new Vector2(0f, arc * 0.5f);
        }

        // Средний сундук подпрыгивает, открывается со свечением, из него поднимается приз
        void Chests(float t)
        {
            var chest = pieces[1];
            var image = chest.GetComponent<Image>();
            bool open = t > 1f && t < 2.9f;
            image.sprite = open ? openSprite : closedSprite;
            float hop = t > 0.6f && t < 1f ? Mathf.Sin((t - 0.6f) / 0.4f * Mathf.PI) * 14f : 0f;
            chest.anchoredPosition = _rest[1] + new Vector2(0f, hop);
            float shine = open ? Mathf.Sin(Mathf.Clamp01((t - 1f) / 1.9f) * Mathf.PI) : 0f;
            if (glow != null)
            {
                glow.enabled = open;
                glow.color = new Color(1f, 0.82f, 0.35f, 0.85f * shine);
            }
            if (prize != null)
            {
                prize.gameObject.SetActive(open);
                prize.anchoredPosition = _rest[1] + new Vector2(0f, 90f + 50f * Smooth((t - 1f) / 0.6f));
                prize.localScale = Vector3.one * Mathf.Lerp(0.4f, 1f, Smooth((t - 1f) / 0.4f)) * Mathf.Clamp01(shine * 4f);
            }
        }

        // Капля скачет вниз по рядам штырьков, влево-вправо, и тает в лунке
        void Drop(float t)
        {
            const int rows = 4;
            float fall = Mathf.Clamp01(t / 2f);
            float rowF = fall * rows;
            int row = Mathf.Min(rows - 1, (int)rowF);
            float inRow = rowF - row;
            float x = 0f;
            for (int r = 0; r < row; r++)
                x += (r % 2 == 0 ? 1f : -1f) * 14f + (r == 2 ? 14f : 0f);
            float next = x + ((row % 2 == 0 ? 1f : -1f) * 14f + (row == 2 ? 14f : 0f));
            x = Mathf.Lerp(x, next, Smooth(inRow));
            float y = _dropRest.y - fall * 120f + Mathf.Sin(inRow * Mathf.PI) * 8f;
            drop.anchoredPosition = new Vector2(_dropRest.x + x, y);
            float alpha = t < 2f ? Mathf.Clamp01(t / 0.2f) : 1f - Mathf.Clamp01((t - 2f) / 0.4f);
            drop.localScale = Vector3.one * Mathf.Lerp(0.6f, 1f, alpha);
            if (glow != null)
            {
                glow.rectTransform.anchoredPosition = drop.anchoredPosition;
                glow.color = new Color(1f, 0.4f, 0.85f, 0.7f * alpha);
            }
        }

        // Две карты переворачиваются, показывают одинаковую картинку, светятся и закрываются
        void Pairs(float t)
        {
            foreach (int index in new[] { 1, 3 })
            {
                var card = pieces[index];
                var image = card.GetComponent<Image>();
                float start = index == 1 ? 0.3f : 0.9f;
                bool open = t > start + 0.15f && t < 2.75f;
                float squash = 1f;
                if (t > start && t < start + 0.3f)
                    squash = Mathf.Abs(Mathf.Cos((t - start) / 0.3f * Mathf.PI));
                else if (t > 2.6f && t < 2.9f)
                    squash = Mathf.Abs(Mathf.Cos((t - 2.6f) / 0.3f * Mathf.PI));
                image.sprite = open ? openSprite : closedSprite;
                card.localScale = new Vector3(_scale[index].x * squash, _scale[index].y, 1f);
                if (card.childCount > 0)
                    card.GetChild(0).gameObject.SetActive(open);
            }
            if (glow != null)
            {
                glow.enabled = t > 1.3f && t < 2.6f;
                glow.color = new Color(1f, 0.82f, 0.35f, 0.8f * Mathf.Sin(Mathf.Clamp01((t - 1.3f) / 1.3f) * Mathf.PI));
            }
        }
    }
}

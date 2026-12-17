using UnityEngine;
using UnityEngine.UI;

namespace BottleSort.UI
{
    // Волшебная пыль: искорки медленно всплывают, покачиваются и мерцают. Цвет задаёт окно игры.
    [RequireComponent(typeof(RectTransform))]
    public sealed class MagicMotes : MonoBehaviour
    {
        [SerializeField] Sprite sprite;
        [SerializeField] int count = 22;
        [SerializeField] Vector2 sizeRange = new Vector2(14f, 34f);
        [SerializeField] Color tint = new Color(1f, 0.85f, 0.45f);

        Image[] _motes;
        Vector2[] _start;
        float[] _speed, _phase, _size;

        public void SetTint(Color color) => tint = color;

        void Start()
        {
            var area = ((RectTransform)transform).rect;
            _motes = new Image[count];
            _start = new Vector2[count];
            _speed = new float[count];
            _phase = new float[count];
            _size = new float[count];
            for (int i = 0; i < count; i++)
            {
                var image = new GameObject("Mote", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                image.rectTransform.SetParent(transform, false);
                image.sprite = sprite;
                image.raycastTarget = false;
                _motes[i] = image;
                _start[i] = new Vector2(Random.Range(area.xMin, area.xMax), Random.Range(area.yMin, area.yMax));
                _speed[i] = Random.Range(18f, 46f);
                _phase[i] = Random.Range(0f, 100f);
                _size[i] = Random.Range(sizeRange.x, sizeRange.y);
            }
        }

        void Update()
        {
            if (_motes == null)
                return;
            var area = ((RectTransform)transform).rect;
            float time = Time.unscaledTime;
            for (int i = 0; i < _motes.Length; i++)
            {
                float travel = (time + _phase[i]) * _speed[i];
                float y = Mathf.Repeat(_start[i].y - area.yMin + travel, area.height) + area.yMin;
                float x = _start[i].x + Mathf.Sin((time + _phase[i]) * 0.9f) * 18f;
                var rect = _motes[i].rectTransform;
                rect.anchoredPosition = new Vector2(x, y);
                float twinkle = 0.5f + 0.5f * Mathf.Sin((time + _phase[i]) * 3.1f);
                rect.sizeDelta = Vector2.one * _size[i] * (0.7f + twinkle * 0.5f);
                rect.localRotation = Quaternion.Euler(0f, 0f, (time + _phase[i]) * 40f);
                // У краев области искорки тают, чтобы не появлялись из ниоткуда
                float edge = Mathf.Clamp01(Mathf.Min(y - area.yMin, area.yMax - y) / 120f);
                _motes[i].color = new Color(tint.r, tint.g, tint.b, (0.25f + twinkle * 0.65f) * edge);
            }
        }
    }
}

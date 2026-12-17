using UnityEngine;
using UnityEngine.UI;

namespace BottleSort.UI
{
    // Фон, который повторяется по высоте и едет за прокруткой медленнее списка, — длинная башня без швов.
    [RequireComponent(typeof(RawImage))]
    public sealed class ScrollingTile : MonoBehaviour
    {
        [SerializeField] RectTransform content;
        [SerializeField] float parallax = 0.5f;

        RawImage _image;

        void Awake() => _image = GetComponent<RawImage>();

        void LateUpdate()
        {
            var texture = _image.texture;
            var rect = ((RectTransform)transform).rect;
            if (texture == null || rect.width <= 0f)
                return;
            // Картинка по ширине экрана, по высоте сколько поместится повторов
            float tileHeight = rect.width * texture.height / texture.width;
            float repeats = rect.height / tileHeight;
            float shift = content != null ? content.anchoredPosition.y * parallax / tileHeight : 0f;
            _image.uvRect = new Rect(0f, -shift, 1f, repeats);
        }
    }
}

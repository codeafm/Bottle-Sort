using UnityEngine;

namespace BottleSort.Gameplay
{
    // Нарисованный фон поля в мире камеры: накрывает весь экран без растяжения, стоит сразу перед
    // шейдерным фоном и позади бутылок.
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class FieldPainting : MonoBehaviour
    {
        [SerializeField] Camera targetCamera;

        SpriteRenderer _renderer;

        void Awake()
        {
            _renderer = GetComponent<SpriteRenderer>();
            _renderer.sortingOrder = BackgroundView.SortingOrderBehindAll + 1;
        }

        void LateUpdate()
        {
            var cam = targetCamera != null ? targetCamera : Camera.main;
            if (cam == null || _renderer.sprite == null)
                return;
            float height = cam.orthographic ? cam.orthographicSize * 2f : 20f;
            float width = height * cam.aspect;
            var size = _renderer.sprite.bounds.size;
            float scale = Mathf.Max(width / size.x, height / size.y);
            var camPos = cam.transform.position;
            transform.position = new Vector3(camPos.x, camPos.y, camPos.z + cam.farClipPlane * 0.85f);
            transform.rotation = cam.transform.rotation;
            var parentScale = transform.parent != null ? transform.parent.lossyScale : Vector3.one;
            transform.localScale = new Vector3(scale / parentScale.x, scale / parentScale.y, 1f);
        }
    }
}

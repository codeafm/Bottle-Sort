using BottleSort.Services;
using UnityEngine;
using UnityEngine.UI;

namespace BottleSort.UI
{
    // Котёнок-волшебник в игровой комнате: дышит, покачивается, моргает, водит хвостом, с палочки сыплются искры.
    // Время от времени колдует: взмах палочкой, веер искр, довольный прищур. По нажатию и когда игрок
    // что-то получил — прыгает с приседанием и мягким приземлением.
    public sealed class RoomKitten : MonoBehaviour
    {
        const int SparkCount = 20;
        const float HopSeconds = 0.62f;
        const float CastSeconds = 0.7f;

        [SerializeField] Image body;
        [SerializeField] Sprite eyesOpen;
        [SerializeField] Sprite eyesClosed;
        [SerializeField] RectTransform tail;
        [SerializeField] RectTransform wandTip;
        [SerializeField] Sprite spark;
        [SerializeField] Button button;
        // Сияние на звезде палочки: мягкий ореол и вращающаяся искра поверх
        [SerializeField] Image tipGlow;
        [SerializeField] Image tipHalo;

        Image[] _sparks;
        float[] _sparkAge;
        Vector2[] _sparkDrift;
        float[] _sparkSize;
        int _nextSpark;
        float _sparkTimer;
        float _blinkAt;
        float _blinkUntil;
        float _hopStart = -10f;
        float _castStart = -10f;
        float _castAt;
        float _happyUntil;
        Vector2 _rest;

        void Awake()
        {
            _rest = ((RectTransform)transform).anchoredPosition;
            button.onClick.AddListener(Hop);
            _sparks = new Image[SparkCount];
            _sparkAge = new float[SparkCount];
            _sparkDrift = new Vector2[SparkCount];
            _sparkSize = new float[SparkCount];
            for (int i = 0; i < SparkCount; i++)
            {
                var image = new GameObject("Spark", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                image.rectTransform.SetParent(wandTip.parent, false);
                image.sprite = spark;
                image.raycastTarget = false;
                image.enabled = false;
                _sparks[i] = image;
                _sparkAge[i] = 99f;
            }
            _blinkAt = Time.unscaledTime + Random.Range(1.5f, 3.5f);
            _castAt = Time.unscaledTime + Random.Range(3f, 5f);
        }

        void OnEnable() => Economy.Granted += Cheer;
        void OnDisable() => Economy.Granted -= Cheer;

        void Cheer(RewardBundle reward)
        {
            _happyUntil = Time.unscaledTime + 2.5f;
            Hop();
        }

        void Update()
        {
            float time = Time.unscaledTime;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            bool happy = time < _happyUntil;

            // Дыхание и лёгкое покачивание всем телом от пола
            float breath = Mathf.Sin(time * 2.1f);
            var scale = new Vector2(1f - breath * 0.01f, 1f + breath * 0.022f);
            float lean = Mathf.Sin(time * 0.75f) * 2.2f + Mathf.Sin(time * 1.9f) * 0.6f;

            // Прыжок: присел, вытянулся в воздухе, приземлился с пружинкой
            float hop = (time - _hopStart) / HopSeconds;
            float lift = 0f;
            if (hop < 1f)
            {
                if (hop < 0.14f)
                    scale = Vector2.Lerp(scale, new Vector2(1.12f, 0.86f), hop / 0.14f);
                else if (hop < 0.72f)
                {
                    float air = (hop - 0.14f) / 0.58f;
                    lift = Mathf.Sin(air * Mathf.PI) * 58f;
                    scale = Vector2.Lerp(new Vector2(0.92f, 1.1f), Vector2.one, air);
                }
                else
                {
                    float land = (hop - 0.72f) / 0.28f;
                    float squash = Mathf.Sin(land * Mathf.PI) * (1f - land);
                    scale = new Vector2(1f + squash * 0.16f, 1f - squash * 0.14f);
                }
            }

            // Колдовство: замах назад, взмах вперёд, искры веером
            if (time >= _castAt && hop >= 1f)
            {
                _castStart = time;
                _castAt = time + Random.Range(5.5f, 9f);
            }
            float cast = (time - _castStart) / CastSeconds;
            if (cast < 1f)
            {
                lean += cast < 0.3f ? Mathf.Lerp(0f, 7f, cast / 0.3f) : Mathf.Lerp(7f, -5f, Mathf.Min(1f, (cast - 0.3f) / 0.25f)) * (1f - Mathf.Clamp01((cast - 0.55f) / 0.45f));
                if (cast >= 0.38f && cast - dt / CastSeconds < 0.38f)
                    for (int i = 0; i < 9; i++)
                        Emit(new Vector2(Mathf.Lerp(-150f, 40f, i / 8f), Mathf.Lerp(150f, 60f, Mathf.Abs(i - 4) / 4f)), 34f);
            }

            float flash = cast > 0.25f && cast < 1f ? Mathf.Sin((cast - 0.25f) / 0.75f * Mathf.PI) : 0f;
            float shimmer = 0.5f + 0.5f * Mathf.Sin(time * 3.3f) * Mathf.Sin(time * 1.7f + 1f);
            tipGlow.rectTransform.sizeDelta = Vector2.one * (180f + shimmer * 40f + flash * 170f);
            tipGlow.color = new Color(1f, 0.3f, 0.85f, Mathf.Min(1f, 0.8f + shimmer * 0.2f + flash * 0.2f));
            tipHalo.rectTransform.sizeDelta = Vector2.one * (72f + shimmer * 18f + flash * 80f);
            tipHalo.rectTransform.localRotation = Quaternion.Euler(0f, 0f, time * 70f);
            tipHalo.color = new Color(1f, 0.92f, 1f, 0.7f + shimmer * 0.3f);
            // Сияние держится на звезде, пока котёнок наклоняется
            var tipPosition = (Vector2)(Quaternion.Euler(0f, 0f, lean) * new Vector3(wandTip.anchoredPosition.x * scale.x, wandTip.anchoredPosition.y * scale.y, 0f));
            tipGlow.rectTransform.anchoredPosition = tipHalo.rectTransform.anchoredPosition = tipPosition;

            body.rectTransform.localScale = new Vector3(scale.x, scale.y, 1f);
            body.rectTransform.localRotation = Quaternion.Euler(0f, 0f, lean);
            ((RectTransform)transform).anchoredPosition = _rest + new Vector2(0f, lift);

            float wag = happy ? 3.4f : 1.6f;
            tail.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(time * wag) * (happy ? 16f : 10f) + Mathf.Sin(time * 3.7f) * 2f);

            // Моргает сам по себе, щурится от удовольствия, когда колдует или радуется
            if (time >= _blinkAt)
            {
                _blinkUntil = time + 0.13f;
                _blinkAt = time + (Random.value < 0.25f ? 0.3f : Random.Range(2.5f, 5f));
            }
            bool squint = time < _blinkUntil || cast > 0.3f && cast < 1f || hop > 0.1f && hop < 0.9f;
            body.sprite = squint ? eyesClosed : eyesOpen;

            _sparkTimer -= dt;
            if (_sparkTimer <= 0f)
            {
                _sparkTimer = hop < 1f || happy ? 0.07f : Random.Range(0.25f, 0.45f);
                Emit(new Vector2(Random.Range(-40f, 25f), Random.Range(40f, 90f)), 26f);
            }
            for (int i = 0; i < SparkCount; i++)
                MoveSpark(i, dt);
        }

        void Emit(Vector2 drift, float size)
        {
            int i = _nextSpark;
            _nextSpark = (_nextSpark + 1) % SparkCount;
            _sparkAge[i] = 0f;
            _sparkDrift[i] = drift;
            _sparkSize[i] = size;
            _sparks[i].enabled = true;
            _sparks[i].rectTransform.anchoredPosition = tipGlow.rectTransform.anchoredPosition;
        }

        void MoveSpark(int i, float dt)
        {
            if (_sparkAge[i] > 1.2f)
            {
                _sparks[i].enabled = false;
                return;
            }
            _sparkAge[i] += dt;
            float k = _sparkAge[i] / 1.2f;
            var rect = _sparks[i].rectTransform;
            rect.anchoredPosition += _sparkDrift[i] * dt;
            rect.sizeDelta = Vector2.one * Mathf.Lerp(_sparkSize[i], 8f, k);
            rect.localRotation = Quaternion.Euler(0f, 0f, _sparkAge[i] * 180f);
            _sparks[i].color = new Color(1f, 1f, 1f, Mathf.Sin(Mathf.Min(1f, k * 1.4f) * Mathf.PI) * 0.95f);
        }

        void Hop()
        {
            if (Time.unscaledTime - _hopStart < HopSeconds)
                return;
            _hopStart = Time.unscaledTime;
            _castStart = Time.unscaledTime + HopSeconds * 0.3f;
            UiFeedback.Play(UiSound.Popup, 1.2f);
            Haptics.Light();
        }
    }
}

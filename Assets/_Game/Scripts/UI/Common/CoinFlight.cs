using System;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace BottleSort.UI
{
    // Монеты сначала брызгают из награды веером, на миг зависают, а потом, вращаясь и с золотым ореолом,
    // слетаются в счётчик. Счётчик на каждую монету чуть подпрыгивает, на первой вспыхивает и рассыпает искры.
    // Всё создаётся на время полёта и удаляется, держать в сцене ничего не нужно.
    public static class CoinFlight
    {
        const float BurstTime = 0.3f;
        const float HangTime = 0.08f;
        const float FlightTime = 0.55f;
        const float Stagger = 0.05f;
        const int ArrivalSparks = 6;

        static readonly Color Gold = new Color(1f, 0.82f, 0.32f, 1f);

        static Sprite _glow;
        static Sprite _spark;
        static Sprite Glow => _glow != null ? _glow : _glow = Resources.Load<Sprite>("Fx/coin_glow");
        static Sprite Spark => _spark != null ? _spark : _spark = Resources.Load<Sprite>("Fx/coin_sparkle");

        public static void Fly(RectTransform layer, Image template, Vector3 fromWorld, Vector3 toWorld, int count,
            Action<int> coinArrived) => Fly(layer, template, fromWorld, toWorld, null, count, coinArrived);

        public static void Fly(RectTransform layer, Image template, Vector3 fromWorld, Vector3 toWorld, RectTransform counter,
            int count, Action<int> coinArrived)
        {
            Vector2 from = layer.InverseTransformPoint(fromWorld);
            Vector2 to = layer.InverseTransformPoint(toWorld);
            var size = template.rectTransform.rect.size;
            for (int i = 0; i < count; i++)
            {
                var coin = Make(layer, "FlyingCoin", template.sprite, size, Color.white);
                var halo = Make(coin, "Halo", Glow, size * 2.2f, new Color(Gold.r, Gold.g, Gold.b, 0f));
                halo.SetAsFirstSibling();
                coin.anchoredPosition = from;
                coin.localScale = Vector3.zero;

                // Веер вокруг награды: монеты расходятся по кругу с разной силой.
                float angle = (i + Random.Range(-0.3f, 0.3f)) / count * Mathf.PI * 2f;
                var spread = from + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(110f, 210f);
                var bend = new Vector2(Random.Range(-160f, 160f), Random.Range(60f, 220f));
                float spin = Random.Range(2.2f, 3.4f) * (Random.value < 0.5f ? -1f : 1f);
                int index = i;
                float delay = i * Stagger;
                var haloImage = halo.GetComponent<Image>();

                Tweens.Run(coin, "burst", BurstTime, t =>
                {
                    coin.anchoredPosition = Vector2.LerpUnclamped(from, spread, t);
                    float pop = t < 0.6f ? Mathf.Lerp(0f, 1.2f, t / 0.6f) : Mathf.Lerp(1.2f, 1f, (t - 0.6f) / 0.4f);
                    coin.localScale = new Vector3(pop * Mathf.Cos(t * spin), pop, 1f);
                }, Ease.OutCubic, () => Tweens.Run(coin, "fly", FlightTime, t =>
                {
                    var mid = (spread + to) / 2f + bend;
                    coin.anchoredPosition = Vector2.Lerp(Vector2.Lerp(spread, mid, t), Vector2.Lerp(mid, to, t), t);
                    float scale = Mathf.Lerp(1f, 0.55f, t);
                    // Монета крутится вокруг вертикальной оси, к концу быстрее — как будто её втягивает.
                    coin.localScale = new Vector3(scale * Mathf.Cos(spin + (1f + t * 2.5f) * spin * Mathf.PI * t), scale, 1f);
                    haloImage.color = new Color(Gold.r, Gold.g, Gold.b, 0.55f * Mathf.Sin(t * Mathf.PI));
                }, Ease.InCubic, () =>
                {
                    var at = coin.anchoredPosition;
                    UnityEngine.Object.Destroy(coin.gameObject);
                    if (counter != null)
                        Punch(counter);
                    if (index == 0)
                        Flash(layer, at, size);
                    coinArrived?.Invoke(index);
                }, HangTime), delay);
            }
        }

        // Счётчик пружинит от каждой прилетевшей монеты.
        static void Punch(RectTransform counter)
        {
            Tweens.Run(counter, "coin punch", 0.22f, t =>
            {
                float k = Mathf.Sin(t * Mathf.PI);
                counter.localScale = new Vector3(1f + 0.12f * k, 1f + 0.12f * k, 1f);
            }, Ease.Linear, () => counter.localScale = Vector3.one);
        }

        // Вспышка и искры там, куда влетела первая монета.
        static void Flash(RectTransform layer, Vector2 at, Vector2 coinSize)
        {
            var flash = Make(layer, "CoinFlash", Glow, coinSize * 1.2f, Gold);
            flash.anchoredPosition = at;
            var flashImage = flash.GetComponent<Image>();
            Tweens.Run(flash, "flash", 0.45f, t =>
            {
                flash.localScale = Vector3.one * Mathf.Lerp(0.6f, 2.6f, t);
                flashImage.color = new Color(Gold.r, Gold.g, Gold.b, 0.85f * (1f - t));
            }, Ease.OutCubic, () => UnityEngine.Object.Destroy(flash.gameObject));

            for (int i = 0; i < ArrivalSparks; i++)
            {
                var spark = Make(layer, "CoinSpark", Spark, coinSize * 0.7f, Color.white);
                spark.anchoredPosition = at;
                var sparkImage = spark.GetComponent<Image>();
                float angle = (i + Random.Range(-0.25f, 0.25f)) / ArrivalSparks * Mathf.PI * 2f;
                var end = at + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(90f, 150f);
                Tweens.Run(spark, "spark", 0.5f, t =>
                {
                    spark.anchoredPosition = Vector2.Lerp(at, end, t);
                    spark.localScale = Vector3.one * Mathf.Lerp(1.1f, 0.2f, t);
                    spark.localRotation = Quaternion.Euler(0f, 0f, t * 90f);
                    sparkImage.color = new Color(1f, 0.95f, 0.7f, 1f - t * t);
                }, Ease.OutCubic, () => UnityEngine.Object.Destroy(spark.gameObject));
            }
        }

        static RectTransform Make(Transform parent, string name, Sprite sprite, Vector2 size, Color color)
        {
            var rect = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.sizeDelta = size;
            var image = rect.GetComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return rect;
        }
    }
}

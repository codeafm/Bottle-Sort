using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace BottleSort.Gameplay
{
    // Фишки уровней 2001+: каменные слои на дне, бомба с таймером и цепь вокруг бутылки.
    // Камни нарисованы цветными кристаллами: видно и цвет слоя, и что он застыл и не выливается.
    public sealed partial class BottleView
    {
        const int BombPulseFrom = 3;

        static readonly Color SteelTint = new Color(1f, 1f, 1f);
        static readonly Color GoldTint = new Color(1f, 0.8f, 0.35f);

        readonly List<SpriteRenderer> stoneRenderers = new List<SpriteRenderer>();
        readonly List<SpriteRenderer> lockLinks = new List<SpriteRenderer>();
        int stones;
        int fuse;
        bool chained;
        SpriteRenderer bombRenderer;
        SpriteRenderer bombBadge;
        TextMeshPro fuseLabel;
        int chainPair;
        readonly List<SpriteRenderer> chainLinks = new List<SpriteRenderer>();
        SpriteRenderer chainBadge;
        const int ChainLinkCount = 12;

        // Цвет значка у каждой пары свой: так видно, какие бутылки связаны, даже если они не рядом
        static readonly Color[] PairColors =
        {
            new Color(1f, 0.82f, 0.3f), new Color(0.45f, 0.9f, 1f), new Color(1f, 0.5f, 0.8f), new Color(0.6f, 1f, 0.45f)
        };

        public void SetStones(int count)
        {
            stones = Mathf.Max(0, count);
            ApplyHardTraps(1f - CoveredByTrap());
        }

        public void SetFuse(int movesLeft)
        {
            fuse = Mathf.Max(0, movesLeft);
            ApplyHardTraps(1f - CoveredByTrap());
        }

        public void SetChained(bool isChained, int pair = 0)
        {
            chained = isChained;
            chainPair = pair;
            ApplyHardTraps(1f - CoveredByTrap());
        }

        public void PlayBombDefused()
        {
            if (TrapArt.BombDefused != null && shapeArt != null)
                StartCoroutine(Burst(TrapArt.BombDefused, BombPosition(), BottleWidth() * 0.9f, 0.7f, false));
        }

        public void PlayBombExploded()
        {
            if (TrapArt.BombBoom != null && shapeArt != null)
                StartCoroutine(Burst(TrapArt.BombBoom, BombPosition(), BottleWidth() * 2.2f, 0.8f));
        }

        public void PlayChainBroken()
        {
            if (TrapArt.ChainBroken != null && shapeArt != null)
                StartCoroutine(Burst(TrapArt.ChainBroken, ChainPosition(), BottleWidth() * 1.3f, 0.6f, false));
        }

        float BottleWidth()
        {
            var span = shapeArt.liquidSpan.y > shapeArt.liquidSpan.x ? shapeArt.liquidSpan : new Vector2(16f, 84f);
            return (span.y - span.x) * BottleGeometry.UnitSize;
        }

        // Бомба привязана к середине бутылки: сразу видно, какую бутылку надо собрать
        Vector3 BombPosition() => ChainPosition() + new Vector3(0f, BottleWidth() * 0.15f, 0f);

        Vector3 ChainPosition() => new Vector3(0f, BottleGeometry.ToLocalY((shapeArt.liquidTop + shapeArt.liquidBottom) * 0.5f), 0f);

        // Красный контур бутылки с бомбой, пульсирует быстрее, когда ходов почти не осталось
        Color BombGlow()
        {
            float speed = fuse <= BombPulseFrom ? 9f : 3f;
            float strength = Application.isPlaying ? 0.65f + 0.3f * Mathf.Sin(Time.time * speed) : 0.8f;
            return new Color(1f, 0.15f, 0.1f, strength);
        }

        void ApplyHardTraps(float shown)
        {
            if (body == null || shapeArt == null)
                return;
            float visible = alpha * shown;
            ApplyStones(visible);
            ApplyBomb(visible);
            ApplyChain(visible);
        }

        void ApplyStones(float visible)
        {
            int count = shapeArt.isFigure ? 0 : Mathf.Min(stones, colors.Count);
            while (stoneRenderers.Count < count)
            {
                var sprite = stoneRenderers.Count % 2 == 0 ? TrapArt.Crystal : TrapArt.CrystalAlt;
                if (sprite == null)
                    return;
                stoneRenderers.Add(CreateSprite("Stone " + stoneRenderers.Count, sprite, Application.isPlaying ? HideFlags.None : HideFlags.DontSave));
            }
            float width = BottleWidth() * 0.98f;
            for (int i = 0; i < stoneRenderers.Count; i++)
            {
                var stone = stoneRenderers[i];
                stone.enabled = i < count;
                if (i >= count)
                    continue;
                float bottom = LevelHeight(i);
                float top = LevelHeight(i + 1);
                float y = BottleGeometry.ToLocalY(shapeArt.liquidBottom - (bottom + top) * 0.5f);
                float height = (top - bottom) * BottleGeometry.UnitSize * 0.96f;
                var size = stone.sprite.bounds.size;
                stone.transform.localPosition = new Vector3(0f, y, 0f);
                stone.transform.localScale = new Vector3(width / size.x, height / size.y, 1f);
                stone.sortingOrder = sortingOrder + 2;
                // Белые грани кристалла чуть светлее самого цвета, чтобы блестели
                var tint = Color.Lerp(LiquidPalette.Get(colors[i]), Color.white, 0.18f);
                stone.color = new Color(tint.r * 1.15f, tint.g * 1.15f, tint.b * 1.15f, visible);
            }
        }

        void ApplyBomb(float visible)
        {
            bool show = fuse > 0 && TrapArt.Bomb != null && !shapeArt.isFigure && state != BottleVisualState.Completed;
            if (!show)
            {
                if (bombRenderer != null)
                    bombRenderer.enabled = bombBadge.enabled = fuseLabel.enabled = false;
                return;
            }
            if (bombRenderer == null)
            {
                var hide = Application.isPlaying ? HideFlags.None : HideFlags.DontSave;
                bombRenderer = CreateSprite("Bomb", TrapArt.Bomb, hide);
                bombBadge = CreateSprite("BombBadge", TrapArt.BombBadge, hide);
                var label = new GameObject("BombFuse") { hideFlags = hide };
                label.transform.SetParent(body, false);
                fuseLabel = label.AddComponent<TextMeshPro>();
                fuseLabel.alignment = TextAlignmentOptions.Center;
                fuseLabel.fontStyle = FontStyles.Bold;
                fuseLabel.color = Color.white;
                fuseLabel.outlineColor = new Color32(110, 0, 0, 255);
                fuseLabel.outlineWidth = 0.3f;
                fuseLabel.rectTransform.sizeDelta = new Vector2(2f, 1f);
            }

            // Последние ходы бомба пульсирует, чтобы игрок заметил
            float pulse = fuse <= BombPulseFrom && Application.isPlaying ? 1f + Mathf.Abs(Mathf.Sin(Time.time * 6f)) * 0.08f : 1f;
            float width = BottleWidth() * 0.95f * pulse;

            var position = BombPosition();
            bombRenderer.transform.localPosition = position;
            bombRenderer.transform.localScale = Vector3.one * width / Mathf.Max(0.01f, TrapArt.Bomb.bounds.size.x);
            bombRenderer.sortingOrder = sortingOrder + 7;
            bombRenderer.color = new Color(1f, 1f, 1f, visible);
            bombRenderer.enabled = true;

            float badgeWidth = width * 0.58f;
            float badgeScale = badgeWidth / Mathf.Max(0.01f, TrapArt.BombBadge.bounds.size.x);
            var badgePosition = position + new Vector3(width * 0.36f, -width * 0.34f, 0f);
            bombBadge.transform.localPosition = badgePosition;
            bombBadge.transform.localScale = Vector3.one * badgeScale;
            bombBadge.sortingOrder = sortingOrder + 8;
            bombBadge.color = new Color(1f, 1f, 1f, visible);
            bombBadge.enabled = true;

            fuseLabel.text = fuse.ToString();
            fuseLabel.fontSize = 6f * badgeWidth / 1.4f;
            fuseLabel.transform.localPosition = badgePosition;
            fuseLabel.sortingOrder = sortingOrder + 9;
            fuseLabel.color = new Color(1f, 1f, 1f, visible);
            fuseLabel.enabled = true;
        }

        // Цепь кольцом вокруг бутылки из отдельных звеньев: звенья чередуются плашмя и ребром, как у настоящей цепи.
        // Передняя половина лежит поверх стекла, задняя — за бутылкой, темнее, и за жидкостью её не видно.
        void ApplyChain(float visible)
        {
            bool show = chained && TrapArt.ChainLink != null && !shapeArt.isFigure;
            if (!show)
            {
                foreach (var link in chainLinks)
                    link.enabled = false;
                if (chainBadge != null)
                    chainBadge.enabled = false;
                return;
            }
            var hide = Application.isPlaying ? HideFlags.None : HideFlags.DontSave;
            if (chainBadge == null)
                chainBadge = CreateSprite("ChainBadge", TrapArt.ChainBadge, hide);

            var center = ChainPosition();
            float radiusX = BottleWidth() * 0.58f;
            float radiusY = BottleWidth() * 0.2f;
            float bandGap = BottleWidth() * 0.55f;
            while (chainLinks.Count < ChainLinkCount * 2)
                chainLinks.Add(CreateSprite("ChainLink " + chainLinks.Count, TrapArt.ChainLink, hide));
            PlaceBand(chainLinks, 0, center + new Vector3(0f, bandGap * 0.5f, 0f), radiusX, radiusY, visible, SteelTint);
            PlaceBand(chainLinks, ChainLinkCount, center - new Vector3(0f, bandGap * 0.5f, 0f), radiusX, radiusY, visible, SteelTint);

            float badgeWidth = BottleWidth() * 0.55f;
            chainBadge.transform.localPosition = center - new Vector3(0f, bandGap * 0.5f + radiusY, 0f);
            chainBadge.transform.localScale = Vector3.one * badgeWidth / Mathf.Max(0.01f, TrapArt.ChainBadge.bounds.size.x);
            chainBadge.sortingOrder = sortingOrder + 8;
            var pairColor = Color.Lerp(Color.white, PairColors[Mathf.Abs(chainPair) % PairColors.Length], 0.45f);
            chainBadge.color = new Color(pairColor.r, pairColor.g, pairColor.b, visible);
            chainBadge.enabled = true;
        }

        // Замок: те же объёмные цепи, только золотые и крест-накрест, а навесной замок висит спереди
        void ApplyLockChains(bool show, float visible)
        {
            if (!show || TrapArt.ChainLink == null)
            {
                foreach (var link in lockLinks)
                    link.enabled = false;
                return;
            }
            var hide = Application.isPlaying ? HideFlags.None : HideFlags.DontSave;
            while (lockLinks.Count < ChainLinkCount * 2)
                lockLinks.Add(CreateSprite("LockLink " + lockLinks.Count, TrapArt.ChainLink, hide));
            var center = ChainPosition();
            float radiusX = BottleWidth() * 0.6f;
            float radiusY = BottleWidth() * 0.22f;
            PlaceBand(lockLinks, 0, center + new Vector3(0f, BottleWidth() * 0.35f, 0f), radiusX, radiusY, visible, GoldTint, 14f);
            PlaceBand(lockLinks, ChainLinkCount, center - new Vector3(0f, BottleWidth() * 0.35f, 0f), radiusX, radiusY, visible, GoldTint, -14f);
        }

        void PlaceBand(List<SpriteRenderer> links, int first, Vector3 center, float radiusX, float radiusY, float visible, Color tint, float tilt = 0f)
        {
            float step = 2f * Mathf.PI * Mathf.Sqrt((radiusX * radiusX + radiusY * radiusY) * 0.5f) / ChainLinkCount;
            var size = TrapArt.ChainLink.bounds.size;
            float lengthScale = step * 1.9f / Mathf.Max(0.01f, size.y);
            for (int i = 0; i < ChainLinkCount; i++)
            {
                float t = (i + 0.5f) / ChainLinkCount * Mathf.PI * 2f;
                // sin < 0 — ближняя к зрителю нижняя дуга эллипса
                float depth = -Mathf.Sin(t);
                var tangent = new Vector2(-Mathf.Sin(t) * radiusX, Mathf.Cos(t) * radiusY);
                float angle = Mathf.Atan2(tangent.y, tangent.x) * Mathf.Rad2Deg - 90f;
                // Звенья у боков видны сбоку и сжимаются по ширине
                float side = Mathf.Lerp(0.4f, 1f, Mathf.Abs(depth));
                bool edgeOn = i % 2 == 1;
                var link = links[first + i];
                var turn = Quaternion.Euler(0f, 0f, tilt);
                link.transform.localPosition = center + turn * new Vector3(Mathf.Cos(t) * radiusX, Mathf.Sin(t) * radiusY, 0f);
                link.transform.localRotation = Quaternion.Euler(0f, 0f, angle + tilt);
                link.transform.localScale = new Vector3(lengthScale * (edgeOn ? 0.55f : 1.15f) * side, lengthScale, 1f);
                bool front = depth >= 0f;
                link.sortingOrder = front ? sortingOrder + 6 + (edgeOn ? 1 : 0) : sortingOrder - 1;
                float shade = front ? Mathf.Lerp(0.92f, 1f, depth) : 0.6f;
                link.color = new Color(shade * tint.r, shade * tint.g, shade * tint.b, visible);
                link.enabled = true;
            }
        }
    }
}

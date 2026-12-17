using System.Collections;
using BottleSort.Services;
using UnityEngine;
using UnityEngine.UI;

namespace BottleSort.UI
{
    // Капля падает сквозь штырьки: на каждом ряду отскакивает влево или вправо и попадает в одну из пяти лунок.
    public sealed class DropBoard : MiniGameBoard
    {
        // Доска нарисована: 5 арок-лунок через 144 px, поле от 180 до 1190 по высоте. Рисуем её в масштабе 0.68,
        // штырьки и лунки ставим по её разметке.
        const float BoardScale = 0.68f;
        const float Step = 144f * BoardScale;
        const float TopRow = 285f;
        const float RowGap = 136f;
        const float SlotY = -375f;
        const float DropSize = 62f;

        Image _drop;
        Image _glow;
        readonly RectTransform[] _slots = new RectTransform[5];

        public override MiniGame Game => MiniGame.Drop;

        protected override void Build()
        {
            var back = Piece("Board", Art.board, Vector2.zero, Art.board.rect.height * BoardScale);
            back.color = Color.white;
            for (int row = 0; row < MiniGames.DropRows; row++)
                for (int k = 0; k <= row; k++)
                    Piece("Peg", Art.peg, PegPosition(row, k), 52f);
            for (int i = 0; i < _slots.Length; i++)
            {
                _slots[i] = PrizeRow(Area, MiniGames.DropSlots[i], 58f);
                _slots[i].anchoredPosition = new Vector2((i - 2) * Step, SlotY);
                _slots[i].localScale = Vector3.one * (_slots[i].sizeDelta.x > 70f ? 0.8f : 1f);
            }
            _glow = Piece("Drop Glow", Art.glow, new Vector2(0f, TopRow + 90f), DropSize * 3f);
            _glow.color = new Color(1f, 0.35f, 0.85f, 0.7f);
            _drop = Piece("Drop", Art.drop, new Vector2(0f, TopRow + 90f), DropSize);
        }

        void LateUpdate()
        {
            if (_glow != null)
                _glow.rectTransform.anchoredPosition = _drop.rectTransform.anchoredPosition;
        }

        static Vector2 PegPosition(int row, int k) => new Vector2((k - row * 0.5f) * Step, TopRow - row * RowGap);

        public override void ShowIdle()
        {
            StopAllCoroutines();
            _drop.rectTransform.anchoredPosition = new Vector2(0f, TopRow + 90f);
        }

        public override void Play() => StartCoroutine(Fall(MiniGames.DropPath(Dice)));

        IEnumerator Fall(bool[] path)
        {
            var rect = _drop.rectTransform;
            float x = 0f;
            float y = TopRow + 90f;
            for (int row = 0; row < path.Length; row++)
            {
                float hitY = TopRow - row * RowGap + DropSize * 0.55f;
                float fromY = y;
                yield return Animate(0.18f, t => rect.anchoredPosition = new Vector2(x, Mathf.Lerp(fromY, hitY, t * t)));
                UiFeedback.Play(UiSound.Tap, 1f + row * 0.08f);
                Haptics.Light();
                float fromX = x;
                float toX = x + (path[row] ? 0.5f : -0.5f) * Step;
                yield return Animate(0.22f, t =>
                    rect.anchoredPosition = new Vector2(Mathf.Lerp(fromX, toX, t), hitY + Mathf.Sin(t * Mathf.PI) * 34f - t * 20f));
                x = toX;
                y = hitY - 20f;
            }
            float startY = y;
            yield return Animate(0.22f, t => rect.anchoredPosition = new Vector2(x, Mathf.Lerp(startY, SlotY + 40f, t * t)));
            int slot = MiniGames.SlotOf(path);
            UiFeedback.Play(UiSound.Reward);
            Burst(new Vector2(x, SlotY), slot == 0 || slot == 4 ? 20 : 10, new Color(1f, 0.8f, 0.3f));
            var prize = _slots[slot];
            float scale = prize.localScale.x;
            yield return Animate(0.35f, t => prize.localScale = Vector3.one * scale * (1f + Mathf.Sin(t * Mathf.PI) * 0.35f));
            Finish(MiniGames.DropSlots[slot], slot == 0 || slot == 4);
        }
    }
}

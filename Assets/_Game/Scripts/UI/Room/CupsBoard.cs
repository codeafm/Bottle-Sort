using System.Collections;
using BottleSort.Services;
using UnityEngine;
using UnityEngine.UI;

namespace BottleSort.UI
{
    // Три кубка: капля прячется под одним, кубки меняются местами, игрок угадывает.
    public sealed class CupsBoard : MiniGameBoard
    {
        const float Spacing = 270f;
        const float CupHeight = 260f;
        const float GroundY = -120f;
        const int Swaps = 11;

        readonly Image[] _cups = new Image[3];
        readonly Image[] _shadows = new Image[3];
        Image _dropGlow;
        readonly int[] _slotOf = new int[3];
        Image _drop;
        int _dropCup;
        bool _choosing;

        public override MiniGame Game => MiniGame.Cups;

        protected override void Build()
        {
            for (int i = 0; i < _shadows.Length; i++)
                _shadows[i] = ShadowUnder(new Vector2(SlotPosition(i).x, GroundY), 230f);
            _dropGlow = Piece("Drop Glow", Art.glow, new Vector2(0f, GroundY + 50f), 260f);
            _dropGlow.color = new Color(1f, 0.35f, 0.85f, 0.75f);
            _drop = Piece("Drop", Art.drop, new Vector2(0f, GroundY + 50f), 110f);
            for (int i = 0; i < _cups.Length; i++)
            {
                int cup = i;
                _cups[i] = Piece("Cup " + i, Art.cup, SlotPosition(i), CupHeight);
                Tappable(_cups[i], () => Choose(cup));
            }
        }

        // Тени и свечение капли идут за кубками и каплей
        void LateUpdate()
        {
            if (_cups[0] == null)
                return;
            for (int i = 0; i < _cups.Length; i++)
            {
                var cup = _cups[i].rectTransform.anchoredPosition;
                float lift = Mathf.Clamp01((cup.y - SlotPosition(0).y) / 150f);
                _shadows[i].rectTransform.anchoredPosition = new Vector2(cup.x, GroundY);
                _shadows[i].rectTransform.localScale = Vector3.one * (1f - lift * 0.35f);
            }
            _dropGlow.enabled = _drop.enabled;
            _dropGlow.rectTransform.anchoredPosition = _drop.rectTransform.anchoredPosition;
            _dropGlow.rectTransform.localScale = Vector3.one * (1f + Mathf.Sin(Time.unscaledTime * 4f) * 0.08f);
        }

        static Vector2 SlotPosition(int slot) => new Vector2((slot - 1) * Spacing, GroundY + CupHeight * 0.5f);

        public override void ShowIdle()
        {
            StopAllCoroutines();
            _choosing = false;
            for (int i = 0; i < _cups.Length; i++)
            {
                _slotOf[i] = i;
                _cups[i].rectTransform.anchoredPosition = SlotPosition(i);
            }
            _drop.enabled = false;
        }

        public override void Play() => StartCoroutine(Round());

        IEnumerator Round()
        {
            _dropCup = Dice.Next(3);
            yield return Reveal(_dropCup, true);
            yield return Wait(0.5f);
            yield return Lift(_dropCup, false);
            _drop.enabled = false;

            float swapSeconds = 0.36f;
            for (int i = 0; i < Swaps; i++)
            {
                int a = Dice.Next(3);
                int b = (a + 1 + Dice.Next(2)) % 3;
                UiFeedback.Play(UiSound.Whoosh, 1.1f);
                yield return Swap(a, b, swapSeconds);
                swapSeconds = Mathf.Max(0.17f, swapSeconds - 0.025f);
            }
            _choosing = true;
        }

        void Choose(int cup)
        {
            if (!_choosing)
                return;
            _choosing = false;
            UiFeedback.Tap();
            StartCoroutine(Answer(cup));
        }

        IEnumerator Answer(int cup)
        {
            bool found = cup == _dropCup;
            yield return Reveal(cup, found);
            if (!found)
            {
                yield return Wait(0.25f);
                yield return Reveal(_dropCup, true);
            }
            if (found)
                Burst(_drop.rectTransform.anchoredPosition, 16, new Color(1f, 0.5f, 0.9f));
            yield return Wait(0.35f);
            Finish(found ? MiniGames.CupsWin : default, found);
        }

        // Кубок поднимается; если под ним капля — она видна
        IEnumerator Reveal(int cup, bool withDrop)
        {
            if (withDrop)
            {
                _drop.enabled = true;
                _drop.rectTransform.anchoredPosition = new Vector2(SlotPosition(_slotOf[cup]).x, GroundY + 50f);
            }
            yield return Lift(cup, true);
        }

        IEnumerator Lift(int cup, bool up)
        {
            var rect = _cups[cup].rectTransform;
            float rest = SlotPosition(_slotOf[cup]).y;
            float from = rect.anchoredPosition.y;
            float to = up ? rest + 150f : rest;
            yield return Animate(0.28f, t => rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, Mathf.Lerp(from, to, SmoothStep(t))));
        }

        // Кубки меняются по дуге: один проходит сверху, другой снизу
        IEnumerator Swap(int a, int b, float seconds)
        {
            var rectA = _cups[a].rectTransform;
            var rectB = _cups[b].rectTransform;
            Vector2 fromA = SlotPosition(_slotOf[a]), fromB = SlotPosition(_slotOf[b]);
            rectA.SetAsLastSibling();
            yield return Animate(seconds, t =>
            {
                float k = SmoothStep(t);
                float arc = Mathf.Sin(t * Mathf.PI) * 45f;
                rectA.anchoredPosition = Vector2.Lerp(fromA, fromB, k) + new Vector2(0f, arc);
                rectB.anchoredPosition = Vector2.Lerp(fromB, fromA, k) - new Vector2(0f, arc * 0.6f);
            });
            (_slotOf[a], _slotOf[b]) = (_slotOf[b], _slotOf[a]);
        }
    }
}

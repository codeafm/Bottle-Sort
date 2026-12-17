using System.Collections;
using BottleSort.Services;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BottleSort.UI
{
    // Восемь карт рубашкой вверх, четыре пары. Нашёл пару — её бустер твой. Ошибок можно сделать четыре.
    public sealed class PairsBoard : MiniGameBoard
    {
        const float CardHeight = 250f;
        const float ColumnStep = 190f;
        const float RowStep = 290f;

        sealed class Card
        {
            public Image Image;
            public Image Glow;
            public RectTransform Face;
            public int Pair;
            public bool Open;
        }

        readonly Card[] _cards = new Card[8];
        TextMeshProUGUI _mistakesLabel;
        int[] _deck;
        int _first = -1;
        int _mistakes;
        int _found;
        RewardBundle _won;
        bool _busy;
        bool _playing;

        public override MiniGame Game => MiniGame.Pairs;

        protected override void Build()
        {
            for (int i = 0; i < _cards.Length; i++)
            {
                int index = i;
                var position = new Vector2((i % 4 - 1.5f) * ColumnStep, (i < 4 ? 0.5f : -0.5f) * RowStep + 30f);
                var glow = Piece("Card Glow " + i, Art.glow, position, CardHeight * 1.6f);
                glow.color = new Color(1f, 0.82f, 0.3f, 0.85f);
                glow.enabled = false;
                var image = Piece("Card " + i, Art.cardBack, position, CardHeight);
                Tappable(image, () => Flip(index));
                _cards[i] = new Card { Image = image, Glow = glow };
            }
            _mistakesLabel = new GameObject("Mistakes", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            _mistakesLabel.rectTransform.SetParent(transform, false);
            _mistakesLabel.rectTransform.sizeDelta = new Vector2(700f, 60f);
            _mistakesLabel.rectTransform.anchoredPosition = new Vector2(0f, -RowStep - 30f);
            _mistakesLabel.font = Art.font;
            _mistakesLabel.fontSize = 42f;
            _mistakesLabel.alignment = TextAlignmentOptions.Center;
            _mistakesLabel.color = Color.white;
            _mistakesLabel.outlineWidth = 0.3f;
            _mistakesLabel.outlineColor = new Color32(40, 16, 90, 255);
            _mistakesLabel.raycastTarget = false;
        }

        public override void ShowIdle()
        {
            StopAllCoroutines();
            _playing = false;
            foreach (var card in _cards)
            {
                card.Open = false;
                card.Image.sprite = Art.cardBack;
                card.Image.color = Color.white;
                card.Image.rectTransform.localScale = Vector3.one;
                card.Glow.enabled = false;
                if (card.Face != null)
                    Destroy(card.Face.gameObject);
            }
            _mistakesLabel.text = "";
        }

        public override void Play()
        {
            _deck = MiniGames.PairsDeck(Dice);
            for (int i = 0; i < _cards.Length; i++)
                _cards[i].Pair = _deck[i];
            _first = -1;
            _mistakes = 0;
            _found = 0;
            _won = default;
            _busy = false;
            _playing = true;
            ShowMistakes();
        }

        void ShowMistakes() => _mistakesLabel.text = Loc.Format("room_mistakes", _mistakes, MiniGames.PairsMistakes);

        void Flip(int index)
        {
            var card = _cards[index];
            if (!_playing || _busy || card.Open)
                return;
            UiFeedback.Tap();
            StartCoroutine(Turn(index));
        }

        IEnumerator Turn(int index)
        {
            _busy = true;
            yield return Show(_cards[index], true);
            if (_first < 0)
            {
                _first = index;
                _busy = false;
                yield break;
            }

            var a = _cards[_first];
            var b = _cards[index];
            _first = -1;
            if (a.Pair == b.Pair)
            {
                _found++;
                var prize = MiniGames.PairPrizes[a.Pair];
                _won = Sum(_won, prize);
                UiFeedback.Play(UiSound.Reward);
                Haptics.Light();
                a.Glow.enabled = b.Glow.enabled = true;
                Burst(a.Image.rectTransform.anchoredPosition, 8, new Color(1f, 0.82f, 0.3f));
                Burst(b.Image.rectTransform.anchoredPosition, 8, new Color(1f, 0.82f, 0.3f));
                yield return Pulse(a, b);
            }
            else
            {
                _mistakes++;
                ShowMistakes();
                UiFeedback.Play(UiSound.Wrong, 0.8f);
                yield return Wait(0.55f);
                yield return Show(a, false);
                yield return Show(b, false);
            }
            _busy = false;

            bool allFound = _found == MiniGames.PairPrizes.Length;
            if (allFound || _mistakes >= MiniGames.PairsMistakes)
            {
                _playing = false;
                yield return Wait(0.4f);
                Finish(_won, allFound);
            }
        }

        // Карта переворачивается: сжимается по ширине, меняет сторону и разжимается обратно
        IEnumerator Show(Card card, bool open)
        {
            var rect = card.Image.rectTransform;
            yield return Animate(0.12f, t => rect.localScale = new Vector3(1f - t, 1f, 1f));
            card.Open = open;
            card.Image.sprite = open ? Art.cardFront : Art.cardBack;
            if (open)
            {
                card.Face = PrizeRow(rect, MiniGames.PairPrizes[card.Pair], 110f);
            }
            else if (card.Face != null)
            {
                Destroy(card.Face.gameObject);
                card.Face = null;
            }
            yield return Animate(0.12f, t => rect.localScale = new Vector3(t, 1f, 1f));
        }

        IEnumerator Pulse(Card a, Card b)
        {
            yield return Animate(0.3f, t =>
            {
                float scale = 1f + Mathf.Sin(t * Mathf.PI) * 0.12f;
                a.Image.rectTransform.localScale = b.Image.rectTransform.localScale = Vector3.one * scale;
            });
        }

        static RewardBundle Sum(RewardBundle a, RewardBundle b) =>
            new RewardBundle(a.Coins + b.Coins, a.Undo + b.Undo, a.Hints + b.Hints, a.Bottles + b.Bottles, a.Spins + b.Spins);
    }
}

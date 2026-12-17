using System.Collections;
using BottleSort.Services;
using UnityEngine;
using UnityEngine.UI;

namespace BottleSort.UI
{
    // Три сундука, в каждом свой приз. Игрок открывает один, остальные потом показываются бледно.
    public sealed class ChestsBoard : MiniGameBoard
    {
        const float Spacing = 280f;
        const float ChestHeight = 220f;

        readonly Image[] _chests = new Image[3];
        Image _rays;
        Image _glow;
        readonly RectTransform[] _prizes = new RectTransform[3];
        RewardBundle[] _contents;
        bool _choosing;

        public override MiniGame Game => MiniGame.Chests;

        protected override void Build()
        {
            _rays = Piece("Rays", Art.rays, Vector2.zero, 520f);
            _rays.color = new Color(1f, 0.85f, 0.4f, 0.6f);
            _glow = Piece("Glow", Art.glow, Vector2.zero, 420f);
            _glow.color = new Color(1f, 0.8f, 0.35f, 0.8f);
            for (int i = 0; i < _chests.Length; i++)
                ShadowUnder(new Vector2((i - 1) * Spacing, -60f - ChestHeight * 0.45f), 240f);
            for (int i = 0; i < _chests.Length; i++)
            {
                int chest = i;
                _chests[i] = Piece("Chest " + i, Art.chest, new Vector2((i - 1) * Spacing, -60f), ChestHeight);
                Tappable(_chests[i], () => Choose(chest));
            }
        }

        public override void ShowIdle()
        {
            StopAllCoroutines();
            _choosing = false;
            _rays.enabled = _glow.enabled = false;
            for (int i = 0; i < _chests.Length; i++)
            {
                _chests[i].sprite = Art.chest;
                _chests[i].color = Color.white;
                _chests[i].rectTransform.localScale = Vector3.one;
                if (_prizes[i] != null)
                    Destroy(_prizes[i].gameObject);
            }
        }

        public override void Play()
        {
            _contents = MiniGames.RollChests(Dice);
            _choosing = true;
            StartCoroutine(Wiggle());
        }

        void LateUpdate()
        {
            if (_rays != null && _rays.enabled)
                _rays.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -Time.unscaledTime * 25f);
        }

        // Пока игрок думает, сундуки по очереди подпрыгивают
        IEnumerator Wiggle()
        {
            for (int turn = 0; _choosing; turn++)
            {
                var rect = _chests[turn % 3].rectTransform;
                yield return Animate(0.3f, t => rect.localScale = Vector3.one * (1f + Mathf.Sin(t * Mathf.PI) * 0.08f));
                yield return Wait(0.25f);
            }
        }

        void Choose(int chest)
        {
            if (!_choosing)
                return;
            _choosing = false;
            UiFeedback.Tap();
            StopAllCoroutines();
            foreach (var image in _chests)
                image.rectTransform.localScale = Vector3.one;
            StartCoroutine(Open(chest));
        }

        IEnumerator Open(int chosen)
        {
            var rect = _chests[chosen].rectTransform;
            yield return Animate(0.18f, t => rect.localScale = new Vector3(1f + t * 0.12f, 1f - t * 0.1f, 1f));
            _chests[chosen].sprite = Art.chestOpen;
            UiFeedback.Play(UiSound.Reward);
            _rays.enabled = _glow.enabled = true;
            _rays.rectTransform.anchoredPosition = _glow.rectTransform.anchoredPosition = rect.anchoredPosition + new Vector2(0f, 30f);
            Burst(rect.anchoredPosition + new Vector2(0f, 60f), 18, new Color(1f, 0.82f, 0.3f));
            yield return Animate(0.2f, t => rect.localScale = Vector3.one * Mathf.Lerp(1.15f, 1f, t));
            yield return ShowPrize(chosen, 1f);
            yield return Wait(0.5f);
            for (int i = 0; i < _chests.Length; i++)
            {
                if (i == chosen)
                    continue;
                _chests[i].sprite = Art.chestOpen;
                _chests[i].color = new Color(0.65f, 0.6f, 0.75f);
                StartCoroutine(ShowPrize(i, 0.55f));
            }
            yield return Wait(0.4f);
            Finish(_contents[chosen], _contents[chosen].Bottles > 0 || _contents[chosen].Hints > 0 && _contents[chosen].Undo > 0);
        }

        IEnumerator ShowPrize(int chest, float alpha)
        {
            var row = PrizeRow(Area, _contents[chest], 110f);
            _prizes[chest] = row;
            var group = row.gameObject.AddComponent<CanvasGroup>();
            var start = _chests[chest].rectTransform.anchoredPosition + new Vector2(0f, 20f);
            yield return Animate(0.35f, t =>
            {
                row.anchoredPosition = start + new Vector2(0f, 170f * SmoothStep(t));
                group.alpha = t * alpha;
            });
        }
    }
}

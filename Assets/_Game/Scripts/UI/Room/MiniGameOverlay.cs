using System.Collections;
using BottleSort.Services;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Random = System.Random;

namespace BottleSort.UI
{
    // Окно мини-игры поверх комнаты: правило, поле, кнопка «Играть» с ценой, выигрыш.
    // Пока идёт партия, закрыть окно нельзя: монеты уже заплачены.
    public sealed class MiniGameOverlay : MonoBehaviour
    {
        [SerializeField] RoomArt art = new RoomArt();
        [SerializeField] CanvasGroup group;
        [SerializeField] RectTransform panel;
        [SerializeField] LocalizedText title;
        [SerializeField] LocalizedText rule;
        [SerializeField] TMP_Text result;
        [SerializeField] RectTransform prizeSlot;
        [SerializeField] Button playButton;
        [SerializeField] TMP_Text playLabel;
        [SerializeField] TMP_Text coinsLabel;
        [SerializeField] Button closeButton;
        [SerializeField] Toast toast;
        [SerializeField] MiniGameBoard[] boards;
        // У каждой игры своя комната: фон, место поля на нём (доля картинки, y снизу) и цвет волшебства
        [SerializeField] Image backdrop;
        [SerializeField] AspectRatioFitter backdropFit;
        [SerializeField] RectTransform boardArea;
        [SerializeField] Sprite[] backgrounds;
        [SerializeField] Vector2[] boardAnchors;
        [SerializeField] Color[] magic;
        [SerializeField] MagicMotes motes;
        [SerializeField] Image aura;

        readonly Random _dice = new Random();
        MiniGameBoard _board;
        RectTransform _prize;
        bool _playing;
        bool _played;
        bool _celebrating;
        RectTransform _stage;

        void Awake()
        {
            playButton.onClick.AddListener(Play);
            closeButton.onClick.AddListener(Close);
            foreach (var board in boards)
                board.Finished += OnFinished;
            PlayerData.Changed += RefreshCoins;
        }

        void OnDestroy() => PlayerData.Changed -= RefreshCoins;

        // Мягкое свечение под полем дышит
        void Update()
        {
            if (aura == null)
                return;
            float pulse = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 1.6f);
            aura.rectTransform.localScale = Vector3.one * (0.95f + 0.08f * pulse);
            var color = aura.color;
            color.a = 0.35f * pulse;
            aura.color = color;
        }

        // Ушли с вкладки посреди партии: игра пропала, монеты возвращаем
        void OnDisable()
        {
            if (!_playing || _board == null)
                return;
            _playing = false;
            var data = PlayerData.Current;
            data.coins += MiniGames.Price(_board.Game);
            data.Save();
        }

        public void Open(MiniGame game)
        {
            gameObject.SetActive(true);
            _board = null;
            foreach (var board in boards)
            {
                bool current = board.Game == game;
                board.gameObject.SetActive(current);
                if (current)
                    _board = board;
            }
            int index = (int)game;
            if (backdrop != null && index < backgrounds.Length)
            {
                backdrop.sprite = backgrounds[index];
                backdropFit.aspectRatio = backgrounds[index].rect.width / backgrounds[index].rect.height;
                boardArea.anchorMin = boardArea.anchorMax = boardAnchors[index];
                boardArea.anchoredPosition = Vector2.zero;
                motes.SetTint(magic[index]);
                aura.color = magic[index];
            }
            _board.Setup(art, _dice);
            _board.ShowIdle();
            title.SetKey("room_game_" + game.ToString().ToLowerInvariant());
            rule.SetKey("room_rule_" + game.ToString().ToLowerInvariant());
            _played = false;
            SetPlaying(false);
            ClearPrize();
            RefreshCoins();
            group.alpha = 0f;
            panel.localScale = Vector3.one * 0.85f;
            Tweens.Fade(group, 1f, 0.22f);
            Tweens.Scale(panel, Vector3.one, 0.3f, Ease.OutBack);
            UiFeedback.Play(UiSound.Popup);
        }

        public void Close()
        {
            if (_playing)
                return;
            UiFeedback.Tap();
            Tweens.Fade(group, 0f, 0.18f, Ease.OutCubic, () => gameObject.SetActive(false));
        }

        void Play()
        {
            if (_playing || _celebrating)
                return;
            if (!MiniGames.TryPay(PlayerData.Current, _board.Game))
            {
                UiFeedback.Play(UiSound.Wrong);
                toast.Show(Loc.Get("toast_no_coins"));
                return;
            }
            UiFeedback.Play(UiSound.Coin);
            if (_played)
                _board.ShowIdle();
            ClearPrize();
            SetPlaying(true);
            _board.Play();
        }

        void OnFinished(RewardBundle prize, bool lucky)
        {
            MiniGames.Grant(PlayerData.Current, _board.Game, prize);
            _played = true;
            SetPlaying(false);
            if (prize.IsEmpty)
            {
                result.text = Loc.Get("room_result_none");
                return;
            }
            result.text = Loc.Get(lucky ? "room_result_win" : "room_result_small");
            StartCoroutine(Celebrate(prize, lucky));
        }

        // Приз вырастает в центре на фоне лучей и свечения, ценный — крупнее и с салютом,
        // потом уменьшается и садится на своё место под полем
        IEnumerator Celebrate(RewardBundle prize, bool lucky)
        {
            _celebrating = true;
            _stage = new GameObject("Reveal", typeof(RectTransform)).GetComponent<RectTransform>();
            _stage.SetParent(panel, false);
            _stage.anchoredPosition = new Vector2(0f, 120f);
            var rays = Layer(_stage, art.rays, lucky ? 1100f : 820f, new Color(1f, 0.85f, 0.4f, 0.65f));
            var glow = Layer(_stage, art.glow, lucky ? 900f : 650f, new Color(1f, 0.9f, 0.55f, 0.9f));
            var row = MiniGameBoard.BuildPrizeRow(_stage, prize, 170f, art);
            UiFeedback.Play(UiSound.Reward);
            if (lucky)
                Haptics.Success();
            else
                Haptics.Light();

            float peak = lucky ? 1.6f : 1.2f;
            yield return Run(0.45f, t =>
            {
                float back = 1f + 2.2f * Mathf.Pow(t - 1f, 3f) + 1.2f * Mathf.Pow(t - 1f, 2f);
                _stage.localScale = Vector3.one * peak * back;
                rays.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -Time.unscaledTime * 30f);
            });

            if (lucky)
            {
                Color[] colors = { new Color(1f, 0.4f, 0.85f), new Color(1f, 0.85f, 0.3f), new Color(0.5f, 0.85f, 1f), new Color(0.6f, 1f, 0.5f) };
                for (int i = 0; i < 5; i++)
                {
                    var at = new Vector2(UnityEngine.Random.Range(-330f, 330f), UnityEngine.Random.Range(-80f, 520f));
                    StartCoroutine(MiniGameBoard.BurstRoutine(panel, at, 24, colors[i % colors.Length], art));
                    UiFeedback.Play(UiSound.Star1 + i % 3, 1f + i * 0.06f);
                    Haptics.Light();
                    yield return Hold(0.22f, rays);
                }
            }
            yield return Hold(lucky ? 0.8f : 0.6f, rays);

            Vector2 from = _stage.anchoredPosition;
            Vector2 to = (Vector2)panel.InverseTransformPoint(prizeSlot.position) - panel.rect.center;
            float fromScale = _stage.localScale.x;
            yield return Run(0.4f, t =>
            {
                float k = t * t * (3f - 2f * t);
                _stage.anchoredPosition = Vector2.Lerp(from, to, k);
                _stage.localScale = Vector3.one * Mathf.Lerp(fromScale, 120f / 170f, k);
                rays.color = new Color(1f, 0.85f, 0.4f, 0.65f * (1f - k));
                glow.color = new Color(1f, 0.9f, 0.55f, 0.9f * (1f - k));
            });
            Destroy(_stage.gameObject);
            _stage = null;
            _prize = MiniGameBoard.BuildPrizeRow(prizeSlot, prize, 120f, art);
            UiFeedback.Play(UiSound.Coin);
            _celebrating = false;
        }

        static Image Layer(RectTransform parent, Sprite sprite, float size, Color color)
        {
            var image = new GameObject(sprite != null ? sprite.name : "Layer", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.rectTransform.SetParent(parent, false);
            image.rectTransform.sizeDelta = new Vector2(size, size);
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        static IEnumerator Run(float seconds, System.Action<float> step)
        {
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                step(t / seconds);
                yield return null;
            }
            step(1f);
        }

        static IEnumerator Hold(float seconds, Image rays)
        {
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                rays.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -Time.unscaledTime * 30f);
                yield return null;
            }
        }

        void SetPlaying(bool playing)
        {
            _playing = playing;
            playButton.gameObject.SetActive(!playing);
            closeButton.gameObject.SetActive(!playing);
            int price = MiniGames.Price(_board.Game);
            playLabel.text = Loc.Format(_played ? "room_again" : "room_play", Loc.Number(price));
            if (playing)
                result.text = "";
        }

        void ClearPrize()
        {
            result.text = "";
            if (_stage != null)
                Destroy(_stage.gameObject);
            _stage = null;
            _celebrating = false;
            if (_prize != null)
                Destroy(_prize.gameObject);
            _prize = null;
        }

        void RefreshCoins()
        {
            if (coinsLabel != null)
                coinsLabel.text = Loc.Number(PlayerData.Current.coins);
        }
    }
}

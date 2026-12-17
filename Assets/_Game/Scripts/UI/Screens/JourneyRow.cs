using System;
using BottleSort.Services;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BottleSort.UI
{
    // Строка «Путешествия»: одна плашка, слева номер уровня, справа награда. Трубка прогресса идёт через середину.
    public sealed class JourneyRow : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] TMP_Text number;
        [SerializeField] Image icon;
        [SerializeField] Image glyph;
        [SerializeField] TMP_Text amount;
        [SerializeField] GameObject check;
        // Закрытые уровни — замок вместо отметки (может не быть в старом префабе)
        [SerializeField] GameObject lockMark;
        [SerializeField] Sprite coinsSprite;
        [SerializeField] Sprite undoSprite;
        [SerializeField] Sprite hintBase;
        [SerializeField] Sprite hintGlyph;
        [SerializeField] Sprite bottleSprite;
        [SerializeField] Sprite spinSprite;
        [SerializeField] Sprite chestSprite;

        int _level;

        public int Level => _level;
        public RectTransform Rect => (RectTransform)transform;
        public event Action<JourneyRow> Pressed;

        void Awake() => button.onClick.AddListener(() => Pressed?.Invoke(this));

        public void Bind(int level, Journey.State state, RewardBundle reward, bool chest)
        {
            _level = level;
            number.text = level.ToString();

            glyph.gameObject.SetActive(false);
            string count = "";
            if (chest)
                icon.sprite = chestSprite;
            else if (reward.Spins > 0)
            {
                icon.sprite = spinSprite;
                count = "×" + reward.Spins;
            }
            else if (reward.Undo > 0)
            {
                icon.sprite = undoSprite;
                count = "×" + reward.Undo;
            }
            else if (reward.Hints > 0)
            {
                icon.sprite = hintBase;
                glyph.sprite = hintGlyph;
                glyph.gameObject.SetActive(hintGlyph != null);
                count = "×" + reward.Hints;
            }
            else if (reward.Bottles > 0)
            {
                icon.sprite = bottleSprite;
                count = "×" + reward.Bottles;
            }
            else
            {
                icon.sprite = coinsSprite;
                count = Loc.Number(reward.Coins);
            }
            amount.text = count;
            amount.gameObject.SetActive(count.Length > 0);

            bool passed = state != Journey.State.Ahead;
            check.SetActive(passed);
            if (lockMark != null)
                lockMark.SetActive(!passed);
            var faded = new Color(1f, 1f, 1f, passed ? 0.6f : 1f);
            icon.color = faded;
            glyph.color = faded;
        }
    }
}

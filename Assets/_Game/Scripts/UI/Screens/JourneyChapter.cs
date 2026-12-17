using UnityEngine;
using UnityEngine.UI;

namespace BottleSort.UI
{
    // Карточка главы на карте: картинка темы, название и диапазон уровней. Закрытая — под замком и в тени.
    public sealed class JourneyChapter : MonoBehaviour
    {
        public enum State
        {
            Done,
            Current,
            Locked
        }

        [SerializeField] Image art;
        [SerializeField] GameObject shade;
        [SerializeField] GameObject lockIcon;
        [SerializeField] GameObject doneBadge;
        [SerializeField] LocalizedText title;
        [SerializeField] LocalizedText range;
        // По одной картинке на тему, порядок как в enum Theme
        [SerializeField] Sprite[] themeArt;

        public RectTransform Rect => (RectTransform)transform;

        public void Bind(int chapter, int first, int last, State state)
        {
            var theme = LevelPlan.ThemeOf(first);
            if (themeArt != null && (int)theme < themeArt.Length)
                art.sprite = themeArt[(int)theme];
            title.SetKey(LevelPlan.ChapterNameKey(chapter));
            range.SetKey("map_range", first, last);
            shade.SetActive(state == State.Locked);
            lockIcon.SetActive(state == State.Locked);
            doneBadge.SetActive(state == State.Done);
        }
    }
}

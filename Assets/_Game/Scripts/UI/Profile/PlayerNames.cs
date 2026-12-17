using System;

namespace BottleSort.UI
{
    // Имя игрока до первой правки: «Ловкий Дельфин 4827». Раньше число бралось из пути к сохранению,
    // а он на Android у всех одинаковый, и все были «Игрок 8542». Теперь у каждого случайное зерно в сохранении.
    // Слова стоят парами по индексу, имя одинаково на обоих языках и не меняется при смене языка.
    public static class PlayerNames
    {
        static readonly string[] AdjectivesRu =
        {
            "Ловкий", "Быстрый", "Хитрый", "Смелый", "Весёлый", "Мудрый", "Тихий", "Яркий", "Звёздный", "Солнечный",
            "Лунный", "Морской", "Лесной", "Горный", "Огненный", "Ледяной", "Золотой", "Серебряный", "Изумрудный", "Рубиновый",
            "Сапфировый", "Янтарный", "Бархатный", "Шустрый", "Добрый", "Отважный", "Ясный", "Пушистый", "Сонный", "Озорной",
            "Волшебный", "Кристальный", "Радужный", "Северный", "Южный", "Ночной", "Дерзкий", "Гордый", "Знатный", "Юный"
        };

        static readonly string[] AdjectivesEn =
        {
            "Nimble", "Swift", "Clever", "Brave", "Jolly", "Wise", "Quiet", "Bright", "Starry", "Sunny",
            "Lunar", "Sea", "Forest", "Mountain", "Fiery", "Icy", "Golden", "Silver", "Emerald", "Ruby",
            "Sapphire", "Amber", "Velvet", "Speedy", "Kind", "Bold", "Clear", "Fluffy", "Sleepy", "Cheeky",
            "Magic", "Crystal", "Rainbow", "Northern", "Southern", "Night", "Daring", "Proud", "Noble", "Young"
        };

        static readonly string[] NounsRu =
        {
            "Дельфин", "Кит", "Лис", "Волк", "Медведь", "Филин", "Сокол", "Тигр", "Лев", "Енот",
            "Барсук", "Ёж", "Кот", "Пингвин", "Краб", "Осьминог", "Дракон", "Единорог", "Феникс", "Грифон",
            "Алхимик", "Маг", "Капитан", "Странник", "Мастер", "Пират", "Рыцарь", "Чародей", "Изобретатель", "Химик",
            "Кристалл", "Метеор", "Вулкан", "Ураган", "Комета", "Айсберг", "Водопад", "Гейзер", "Родник", "Шторм"
        };

        static readonly string[] NounsEn =
        {
            "Dolphin", "Whale", "Fox", "Wolf", "Bear", "Owl", "Falcon", "Tiger", "Lion", "Raccoon",
            "Badger", "Hedgehog", "Cat", "Penguin", "Crab", "Octopus", "Dragon", "Unicorn", "Phoenix", "Griffin",
            "Alchemist", "Wizard", "Captain", "Wanderer", "Master", "Pirate", "Knight", "Sorcerer", "Inventor", "Chemist",
            "Crystal", "Meteor", "Volcano", "Hurricane", "Comet", "Iceberg", "Waterfall", "Geyser", "Spring", "Storm"
        };

        public static int NewSeed()
        {
            int seed = Guid.NewGuid().GetHashCode() & int.MaxValue;
            return seed == 0 ? 1 : seed;
        }

        public static string For(int seed)
        {
            int adjectives = AdjectivesRu.Length;
            int nouns = NounsRu.Length;
            int adjective = seed % adjectives;
            int noun = seed / adjectives % nouns;
            int number = 1000 + seed / (adjectives * nouns) % 9000;
            bool ru = Loc.Current == Language.Ru;
            return $"{(ru ? AdjectivesRu : AdjectivesEn)[adjective]} {(ru ? NounsRu : NounsEn)[noun]} {number}";
        }
    }
}

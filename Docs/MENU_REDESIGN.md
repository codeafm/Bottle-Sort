# Разбор референса (Magic Sort) и план нового меню Bottle Sort

Видео: `~/Desktop/ScreenRecording_12-11-2026 18-23-25_1.mp4`, 49 с, 880×1920, 58 fps.
Кадры: 2 в секунду (98 шт.) + 10 к/с на переходах между вкладками. Ключевые кадры лежат рядом, в `ref_frames/`.

![Ключевые кадры](ref_frames/key_frames.jpg)

Таймлайн: 0–2 с главная → 2–5 профиль → 5–8 редактирование профиля → 8–10 профиль → 10–14 главная →
14–25 магазин (пролистан до низа и обратно) → 25–27 таблица лидеров (закрыта) → 27–28 главная →
28–31 команды (закрыто) → 31–33 коллекция (закрыто) → 34–37 главная → 37–47 уровень 7 + меню настроек → центр управления iOS.

## 1. Разбор по экранам

### Главная
- Фон — полноэкранная иллюстрация-сцена с персонажами (комната алхимика, котёл со слизью). Никаких плашек поверх — сцена и есть меню.
- Сверху одна строка HUD: аватар игрока в квадратной рамке с красным «!» (есть что посмотреть в профиле) →
  плашка монет (монета 3D + зелёный «+» на монете + светлая плашка с числом) → плашка жизней (сердце с цифрой 5 + «Полный») →
  круглая шестерёнка настроек справа. Все элементы объёмные: толстая обводка, внутренний блик, тень снизу.
- Внизу по центру — одна большая зелёная кнопка «Уровень 7» (кнопка = номер уровня, слова «Играть» нет).
  Кнопка «дышит» (лёгкое пульсирование масштаба).
- Больше на главной ничего нет: всё остальное убрано в нижнюю навигацию. Очень чисто.
- При входе — системный тост Game Center «Вы вошли как …».

### Нижняя навигация (главная фишка)
![Главная активна](ref_frames/nav_home_active.png)
![Магазин активен](ref_frames/nav_shop_active.png)
- 5 вкладок: Магазин · Таблица лидеров · **Главная (по центру)** · Команды · Коллекция.
- Панель — фиолетовая плита во всю ширину, высота ≈ 12% экрана, золотая кромка сверху, ячейки разделены тонкими тёмными линиями.
- Иконки — объёмные цветные предметы (лавка с навесом, кубок, замок, щит-флаг, карточки), не линейные значки.
  Неактивные — только иконка, без подписи.
- Активная вкладка: ячейка шире остальных (~1.4×), поднимается выше панели скруглённой «башней» с золотой обводкой,
  фон светлее; иконка увеличена (~1.25×) и поднята, под ней появляется подпись белым жирным шрифтом с тёмной обводкой.
- Переход: экраны — это горизонтальная лента страниц, листается свайпом или тапом по вкладке, слайд ≈ 0.25–0.3 с
  с замедлением в конце; подсветка вкладки переезжает и растягивается одновременно. Промежуточные вкладки при быстром
  переходе пролетают (виден кадр «Таблица лидеров» по пути на «Магазин»).
- Закрытые вкладки не скрыты: открываются, показывают иллюстрацию + «Открывается на уровне 40 / 39 / 95» — тизер на будущее.

### Заголовок внутренних экранов
- Вкладка-«язычок», свисающая сверху по центру: фиолетовая с золотой обводкой и крупным белым названием («Магазин», «Профиль»).
- Слева сверху — маленькая плашка монет, справа — красная круглая кнопка «×» (в попапах).
- Фон внутренних экранов — тёмно-фиолетовые обои с узором из звёзд.

### Профиль
- Карточка игрока: аватар (с карандашом редактирования), имя, «Нет команды», бейдж уровня справа.
- Под ней панель «Общая статистика» — сетка 2×4 светлых карточек: иконка + значение
  (победы с первой попытки, коллекции, помощь команде, победы в мини-событиях…). Сверху счётчик «Достижения: 8».
- Попап «Редактировать профиль»: поле имени с карандашом, вкладки Аватар / Рамка / Имя / Жетон, сетка 3×3 аватаров,
  выбранный — зелёная рамка и галочка, большая зелёная «Сохранить».

### Магазин
- Длинная прокрутка секций, у каждой — лента-заголовок:
  1. «Специальные предложения» — золотая карточка «Стартовый набор» 0.99 $, бейдж «90% скидка», таймер.
  2. «Магические наборы» — 6 карточек от 4.99 до 99.99 $: слева иллюстрация (мешок → сундук → сейф с монетами),
     число монет; справа значки «без рекламы на N ч», «бесконечные жизни N ч» и три бустера ×N; внизу название + зелёная цена.
     Угловая лента «Популярное» на некоторых.
  3. «Монеты» — баннер с персонажем в куче монет, сетка 3×2: 1 000 … 100 000 монет.
- Нижняя навигация остаётся видимой.

### Закрытые вкладки (Лидеры, Команды, Коллекция)
- Полноэкранная иллюстрация с персонажами, плашка «Открывается на уровне N», карточка выгод («Бесплатные жизни», «Бесплатные награды»).

### Игровой экран
- Тёмно-синий звёздный фон (очень похоже на нашу тему), монеты слева, шестерёнка справа, плашка «Уровень 7».
- 8 бутылок 4+4, скрытые слои «?», бустеры внизу: отмена, перемешать, +бутылка с красными счётчиками.
- Шестерёнка раскрывает столбик кнопок вниз (звук, музыка, вибрация, выход) с затемнением экрана — без отдельного попапа.
- Нижней навигации в игре нет.

## 2. Сравнение с нашим меню

Сейчас (`MainMenuScreen`, `Docs/Screens/devices/*_menu.jpg`): фон-мастерская `Art/Menu/menu_workshop.png` с логотипом и
аквариумом, слева сверху шестерёнка и подарок с бейджем, справа плашка монет с «+»; большая «ИГРАТЬ / Уровень 24»;
ряд из 4 круглых кнопок с линейными иконками (Магазин, Удача, Бонус, Уровни 24/2000); снизу баннер Yandex.

| | Референс | У нас |
|---|---|---|
| Нижняя навигация с переключением экранов | 5 вкладок, свайп-лента | нет, ряд круглых кнопок открывает экраны/попапы |
| Иконки | объёмные цветные предметы | линейные белые значки |
| HUD сверху | аватар · монеты · жизни · настройки | настройки · подарок · монеты |
| Кнопка игры | «Уровень 7» | «ИГРАТЬ / Уровень 24» — есть |
| Профиль, аватары, статистика | есть | нет |
| Магазин | наборы за деньги, монеты, бустеры, без рекламы | скины бутылок и фоны за монеты (2 вкладки) |
| Покупки за деньги (IAP) | есть | нет |
| Жизни | есть | нет (и не нужны — см. ниже) |
| Лидеры / команды / коллекция | тизеры с уровнем открытия | нет |
| Колесо, бонус недели, подарок дня | не видно в записи | **есть** (наше преимущество) |
| Карта уровней | не видно | есть |
| Заголовок-язычок внутренних экранов | есть | нет |
| Меню настроек в игре | раскрывающийся столбик | попап `SettingsPopup` |

Важно для нас: внизу меню стоит баннер Yandex. Навигацию ставим **над** баннером (панель привязана к низу SafeArea,
баннер под ней), иначе баннер перекроет вкладки или мы нарушим правила размещения.

## 3. Наша нижняя навигация — предложение

5 вкладок, Главная в центре:
**Магазин · Уровни (карта) · Главная · Награды · Коллекция**
- «Награды» — один экран вместо трёх кнопок: подарок дня, бонус недели, колесо удачи (бейдж с числом доступных).
- «Коллекция» — наши скины бутылок, фоны и фигурки из уровней-спасений; пока мало контента — тизер «Открывается на уровне N».
- Лидеров позже можно поставить вместо «Уровней», а карту отдать в Главную.

Анимация (повторяем приём, не картинки): активная ячейка расширяется до 1.4×, «башня» поднимается на 24 pt,
иконка 1.0 → 1.25 с пружиной 0.25 с, подпись проявляется 0.15 с; страницы — горизонтальная лента со свайпом, 0.28 с ease-out;
при тапе иконка «подпрыгивает». Неактивные иконки чуть приглушены (85% яркости).

## 4. Картинки для генерации

Общий стиль — дописывать к каждому промпту:
`mobile casual game UI asset, glossy 3D cartoon render, clean thick silhouette, deep navy and indigo palette,
transparent glass with glowing cyan-blue rim light, juicy saturated liquid colors (red, blue, yellow, green, purple, orange),
tiny star sparkles, soft top-left light, no text, no letters, centered, isolated on transparent background, PNG`

Размеры — для референса 1080×1920 (Canvas 390 pt → ×2.77). Генерировать можно крупнее (1024/2048) и ужимать.
Слово «9-slice» — значит углы не тянутся, центр однородный; границы задаём в Sprite Editor.

### Нижняя навигация
| Файл | Размер | Альфа | Где | Промпт |
|---|---|---|---|---|
| `nav_bar_bg.png` | 1080×240 (9-slice) | да | плита навигации | `wide horizontal game navigation bar panel, dark indigo glass slab with subtle vertical gradient, bright thin cyan-blue glowing rim along the top edge, soft inner highlight, rounded top corners, flat uniform center` |
| `nav_tab_active.png` | 300×330 (9-slice) | да | поднятая активная вкладка | `rounded tall tab shape rising above a bar, lighter indigo-violet glass with glowing cyan-blue outline and golden-white highlight on top edge, soft outer glow, uniform center` |
| `nav_divider.png` | 8×180 | да | разделители ячеек | `thin vertical separator line, dark navy with faint cyan glow in the middle, fading to transparent at both ends` |
| `nav_icon_shop.png` | 256×256 | да | Магазин | `small magic potion shop stall with striped indigo-and-cyan awning, glass bottles with colorful liquids on the counter` |
| `nav_icon_levels.png` | 256×256 | да | Уровни | `rolled-out parchment map with a dotted glowing path and a tiny glass flask marker, star sparkles` |
| `nav_icon_home.png` | 256×256 | да | Главная | `cozy alchemist tower house shaped like a big round glass flask with a cork roof, warm lit windows, colorful liquid inside` |
| `nav_icon_rewards.png` | 256×256 | да | Награды | `open treasure chest made of navy wood with golden trim, glowing coins and a small colorful potion inside, sparkles` |
| `nav_icon_collection.png` | 256×256 | да | Коллекция | `three fanned collectible cards with a glass bottle emblem, indigo card backs with cyan glowing borders` |
| `nav_icon_leaderboard.png` | 256×256 | да | Лидеры (позже) | `golden trophy cup with a glass flask emblem and a small star, cyan rim light` |
| `nav_lock_badge.png` | 96×96 | да | замок на закрытой вкладке | `small golden padlock badge with dark navy outline` |

### Шапка (HUD) и общие элементы
| Файл | Размер | Альфа | Где | Промпт |
|---|---|---|---|---|
| `hud_avatar_frame.png` | 200×200 | да | рамка аватара в шапке | `square rounded avatar frame, thick glass border with cyan-blue glowing rim and small golden corner studs, empty transparent center` |
| `hud_pill_bg.png` | 360×110 (9-slice) | да | плашки монет/уровня | `horizontal capsule counter plate, light cream inner field inside a dark navy glass border with cyan rim, glossy top highlight` |
| `icon_coin_3d.png` | 160×160 | да | монета в шапке и магазине | `shiny golden coin with an embossed liquid drop symbol, thick rim, tilted slightly, specular highlight` |
| `btn_plus_small.png` | 80×80 | да | «+» у монет | `small round green glossy plus button, white plus sign shape, dark outline` (знак плюс тут не текст — ок) |
| `btn_round_settings.png` | 160×160 | да | шестерёнка | `round glossy indigo button with a white-and-cyan 3D gear icon, glass rim` |
| `btn_close_red.png` | 130×130 | да | закрыть попап | `round glossy red button with a white X cross shape, dark outline, top highlight` |
| `badge_alert.png` | 64×64 | да | «!» / счётчик | `small round red notification badge, glossy, white outline, empty center` |
| `header_tab.png` | 560×200 (9-slice) | да | язычок-заголовок экрана | `hanging title tab banner coming down from the top edge, indigo glass with glowing cyan border and rounded bottom corners, empty center` |
| `ribbon_section.png` | 620×100 (9-slice) | да | ленты секций магазина/наград | `horizontal ribbon banner with folded ends, deep blue with cyan rim light, empty center` |
| `btn_play_big.png` | 700×210 (9-slice) | да | «Уровень N» | `large rounded pill button, juicy lime-green glossy surface, darker green bottom bevel, white top highlight, empty center` |
| `popup_panel.png` | 900×1200 (9-slice) | да | фон попапов | `large rounded game popup panel, dark indigo glass with glowing cyan-blue border, inner lighter field, empty` |
| `card_light.png` | 300×300 (9-slice) | да | светлые карточки статистики/товаров | `rounded square card, soft cream-white with subtle inner shadow and thin cyan outline, empty` |
| `bg_pattern_stars.png` | 512×512 тайл | нет | фон внутренних экранов | `seamless tileable dark navy-indigo pattern of faint embossed stars and tiny bubbles, subtle, low contrast` |

### Главная
| Файл | Размер | Альфа | Где | Промпт |
|---|---|---|---|---|
| `menu_hero_lab.png` | 1080×1920 (запас по краям до 1290×2796) | нет | фон главной (замена/вариант `menu_workshop.png`) | `cozy night alchemist laboratory interior, big arched window with starry sky, wooden shelves with glowing glass bottles of colorful layered liquids, a large central glass flask on a table pouring a rainbow stream, warm lamps, empty space at top 15% and bottom 30% for UI, vertical mobile composition` |
| `menu_mascot.png` | 700×900 | да | персонаж над кнопкой (наш аналог котов) | `cute mascot character: a small round glass flask with big friendly eyes and tiny arms, filled with layered colorful liquid, cork hat, waving` |

### Магазин и награды
| Файл | Размер | Альфа | Где | Промпт |
|---|---|---|---|---|
| `shop_coins_1..6.png` | 320×320 | да | наборы монет по возрастанию | 1 `small stack of golden coins`; 2 `three coin stacks`; 3 `pouch of coins`; 4 `glass jar full of coins`; 5 `open chest overflowing with coins`; 6 `huge pile of coins with a giant glowing flask on top` |
| `shop_booster_undo.png` / `_shuffle.png` / `_bottle.png` | 160×160 | да | бустеры в наборах | `round indigo glass token with glowing cyan rim and a white 3D curved undo arrow` / `… two crossing shuffle arrows` / `… a small empty glass bottle with a plus` |
| `shop_noads.png` | 160×160 | да | «Без рекламы» (если будет IAP) | `round red-rimmed token with a crossed-out play-video symbol, glossy` |
| `shop_card_gold.png` / `shop_card_blue.png` | 1000×420 (9-slice) | да | карточки спецпредложения / наборов | `wide rounded offer card, warm golden-orange glossy frame` / `… deep blue glass frame with cyan rim, cream inner panel` |
| `corner_ribbon_popular.png` | 200×200 | да | угловая лента «Популярное» | `diagonal corner ribbon, magenta-pink with darker folds, empty band for text` |
| `badge_discount.png` | 150×150 | да | «−90%» | `red starburst sale badge, glossy, empty center` |
| `rewards_wheel_icon.png`, `rewards_calendar_icon.png`, `rewards_gift_icon.png` | 256×256 | да | карточки на вкладке «Награды» вместо линейных иконок | `wheel of fortune with colorful liquid-colored segments and golden frame` / `calendar page with a glowing check and coins` / `gift box wrapped in navy paper with a cyan ribbon` |

### Профиль и тизеры
| Файл | Размер | Альфа | Где | Промпт |
|---|---|---|---|---|
| `avatar_01..12.png` | 256×256 | нет (квадрат) | аватары | `portrait of a cute glass-bottle mascot character with big eyes, filled with {red/blue/yellow/green/purple/orange/pink/cyan} liquid, {cork hat / wizard hat / crown / headphones / goggles / bow / pirate hat …}, plain dark indigo starry background` |
| `avatar_frame_01..04.png` | 256×256 | да | рамки на выбор | `ornate square avatar frame: {silver glass / golden / crystal ice / rainbow liquid}, empty transparent center` |
| `stat_icon_*.png` (8 шт.) | 128×128 | да | карточки статистики | `first-try star medal`, `completed bottle with cork`, `lightning streak`, `hourglass`, `trophy`, `rainbow flask`, `crown`, `calendar with check` |
| `locked_collection_art.png`, `locked_leaders_art.png` | 1080×1100 | да | тизеры закрытых вкладок | `group of cute glass-bottle mascots gathered around a glowing album of bottle cards` / `… standing on a podium with medals, confetti of colorful drops` |

Монеты сейчас — `Art/UI/coin.png`; иконки бустеров — `icon_undo/hint/add_bottle.png`; их можно оставить и заменить позже.
Своих персонажей (флаконы-маскоты) делаем, чтобы не повторять котов референса: компоновку и подачу берём, образы — свои.

## 5. Фичи референса, которых у нас нет

| # | Фича | Сложность | Комментарий |
|---|---|---|---|
| 1 | Нижняя навигация + лента страниц со свайпом, перенос Магазина/Карты/Наград во вкладки | M (3–5 дней) | новый `BottomNav` + `TabPager` в Menu, `ScreenRouter` знает о вкладках; учесть баннер и Safe Area |
| 2 | Единая шапка: аватар · монеты · настройки, язычок-заголовок внутренних экранов | S (1–2 дня) | |
| 3 | Вкладка «Награды» (подарок дня, бонус недели, колесо в одном экране) | S–M | логика уже есть, нужен экран |
| 4 | Тизеры закрытых вкладок «Открывается на уровне N» | S | дешёвая мотивация |
| 5 | Профиль: аватар, имя, рамка, статистика, «Достижения: N» | M (4–6 дней) | нужен учёт статистики в сохранении |
| 6 | Магазин по секциям: наборы бустеров за монеты, монеты за рекламу, спецпредложение с таймером | M | без IAP |
| 7 | Раскрывающиеся настройки в игре (звук/музыка/вибрация/выход) | S | |
| 8 | Коллекция (скины, фоны, фигурки из уровней, альбом) | M–L | |
| 9 | Покупки за деньги (Unity IAP): стартовый набор, наборы, отключение рекламы | L (1–2 недели с настройкой сторов, RuStore) | |
| 10 | Таблица лидеров (Game Center / Google Play Games) | L | нужен бэкенд или сервисы платформ |
| 11 | Мини-события (гонки, фестивали — по статистике референса) | XL | отдельный проект |
| 12 | Команды/кланы | XL | нужен сервер, в последнюю очередь |
| — | Жизни | — | не рекомендую: в сортировке у нас бесплатная переигровка, жизни ухудшат удержание |

Порядок: 1 → 2 → 3 → 4 → 7 (быстрые победы, одна версия) → 5 → 6 → 8 → 9 → 10 → 11 → 12.
Картинки нужны в порядке: навигация и шапка → награды → профиль/аватары → магазин → тизеры.

# Рейтинг игроков (Firebase)

Рейтинг по звёздам: топ-100 и место игрока. Код — `Scripts/Services/Leaderboard.cs` (REST, без SDK Firestore),
ключ и проект берутся из конфига Firebase (`Integrations/Firebase/FirebaseLeaderboardKeys.cs`).
В редакторе рейтинг выключен, экран показывает только карточку игрока.

Каждый игрок — документ `leaderboard/{uid}`: `name`, `avatar`, `frame`, `country` (код страны устройства),
`score` (звёзды), `level`. Отправляется через 4 с после изменения данных игрока.

## Что включить в консоли Firebase (проект bottle-sort-23297)

1. **Authentication → Sign-in method → Anonymous → Enable.** Игрок входит анонимно, без регистрации.
2. **Firestore Database → Create database**: режим Production, регион `eur3` (или ближайший).
3. **Firestore → Rules** — вставить и опубликовать:

```
rules_version = '2';
service cloud.firestore {
  match /databases/{database}/documents {
    match /leaderboard/{uid} {
      allow read: if request.auth != null;
      allow write: if request.auth != null && request.auth.uid == uid
        && request.resource.data.keys().hasOnly(['name', 'avatar', 'frame', 'country', 'score', 'level'])
        && request.resource.data.name is string && request.resource.data.name.size() <= 16
        && request.resource.data.country is string && request.resource.data.country.size() <= 2
        && request.resource.data.score is int && request.resource.data.score >= 0 && request.resource.data.score <= 300000
        && request.resource.data.level is int && request.resource.data.level >= 1 && request.resource.data.level <= 100001;
    }
  }
}
```

Индексы создавать не нужно: сортировка и подсчёт идут по одному полю `score`.

Включено 12.12.2026: Anonymous, Firestore `eur3`, правила выше. Пределы счёта и уровня с запасом: уровни идут дальше 2000.

## Как проверить

Поставить сборку на телефон, пройти уровень, открыть вкладку «Рейтинг». В консоли Firestore
в коллекции `leaderboard` появится документ игрока. Если вкладка пишет «Рейтинг пока недоступен»,
в логах устройства будет `[Leaderboard] sign-in failed` с причиной (чаще всего не включён Anonymous).

## Сохранение прогресса (вход через Google и Game Center)

- **iPhone:** Game Center (`Plugins/iOS/BSGameCenter.mm`), прогресс в iCloud игрока через GKSavedGame. В сборку добавляются
  Game Center и iCloud Documents (`IosPostBuild`).
- **Android:** обычный аккаунт Google (Gmail), без Play Console: системное окно выбора аккаунта
  (`Plugins/Android/BSGoogleSignIn.java`, Credential Manager) → ID-токен → вход в Firebase (`GoogleAccount.cs`) →
  документ Firestore `saves/{uid}` с полями `data` (JSON прогресса) и `updated`.
- Включено 12.12.2026: провайдер Google в Firebase Authentication (публичное имя проекта — «Bottle Sort»),
  SHA-1 ключа подписи `B0:EC:65:…:FA:19` у Android-приложения, правило Firestore:
  `match /saves/{uid} { allow read, write: if request.auth.uid == uid }` (+ проверка полей).
- Если игру ставят из Google Play с подписью Google (Play App Signing), туда же нужно добавить SHA-1 ключа Google Play.
- Слияние прогресса — `ProgressMerge`: звёзды по максимуму, покупки объединяются, монеты — из более далёкого сохранения.

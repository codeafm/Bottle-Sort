namespace BottleSort.Services
{
    // Переключатели для тестовых сборок на телефон заказчика. Перед выпуском в магазин всё — false.
    public static class DevSettings
    {
        // Все уровни открыты, путешествие можно пролистать до конца. В редакторе не действует, чтобы не ломать тесты
        public const bool UnlockAllLevels = true;
    }
}

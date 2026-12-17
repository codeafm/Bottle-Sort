using System.Collections.Generic;

namespace BottleSort.Core
{
    // Куда ставить фишку: на бутылку со слоями или на пустую (LEVEL_DESIGN.md §5: мягкая и жёсткая формы).
    public enum FeaturePlacement
    {
        Full,
        Empty
    }

    public sealed class IceFeature
    {
        public FeaturePlacement Placement = FeaturePlacement.Full;
        public int Turns = 3;
        // Гипс: та же заморозка, но слои под ней скрыты все, кроме верхнего.
        public bool Plaster;
    }

    public sealed class LockFeature
    {
        public FeaturePlacement Placement = FeaturePlacement.Full;
        // false — открывается любым собранным цветом, true — только своим (цветной замок, L401).
        public bool Colored;
        // Кокон: цветной замок, под которым скрыты все слои, кроме верхнего.
        public bool Cocoon;
    }

    // Ткань на полной бутылке: слетает, когда собрано Bottles бутылок (1–3)
    public sealed class ClothFeature
    {
        public int Bottles = 1;
    }

    public sealed class TintFeature
    {
        // На пустой — случайный цвет; на полной — цвет её нижнего слоя.
        public FeaturePlacement Placement = FeaturePlacement.Empty;
    }

    // Камни на дне полной бутылки: нижние Layers слоёв одного цвета не выливаются (1–2).
    public sealed class StoneFeature
    {
        public int Layers = 1;
    }

    // Бомба ставится после решения: на бутылку, которую решение собирает, и запал — ход сборки плюс запас.
    public sealed class BombFeature
    {
        // Запас в долях от хода, на котором решение собирает бутылку (не меньше MinSlack ходов).
        public double Slack = 0.5;
        public int MinSlack = 3;
        // true — бомба на бутылке, которую решение собирает раньше всех (обучение), иначе ближе к середине решения.
        public bool Early;
    }

    // Описание уровня для генератора. Какие параметры у какого номера, решает LevelParams
    // (LEVEL_DESIGN.md §2–3, §5), здесь только то, что нужно для раскладки и отбора.
    public sealed class LevelSpec
    {
        public int Number = 1;
        public int GenVersion = LevelGenerator.CurrentGenVersion;
        public LevelType Type = LevelType.Normal;
        public LevelTier Tier = LevelTier.Medium;
        // Какую фишку вводит этот уровень (карточка с правилом), иначе null.
        public string Introduces;

        public int Colors = 4;
        public int Unit = 4;
        public int EmptyBottles = 2;
        // Из скольких первых цветов палитры выбирать: 10 до L1100, 11 до L1600, потом 12.
        public int PaletteSize = 10;
        public bool BigFlask;

        // Фигурка уровня-спасения: 1 — рецепт из U слоёв одного цвета, 2 — снизу X, сверху Y (с L328).
        public int RescueRecipeColors;
        public string RescueShape = "hippo";

        public int HiddenLayers;
        // В скольких бутылках со слоями прятать низ; -1 — во всех.
        public int HiddenBottles = -1;
        // «Лесенка»: у каждой выбранной бутылки своё число скрытых слоёв, от 1 до HiddenLayers.
        public bool HiddenVaried;

        public List<IceFeature> Ice = new List<IceFeature>();
        public List<LockFeature> Locks = new List<LockFeature>();
        public List<TintFeature> Tints = new List<TintFeature>();
        public List<ClothFeature> Cloths = new List<ClothFeature>();
        public List<StoneFeature> Stones = new List<StoneFeature>();
        public List<BombFeature> Bombs = new List<BombFeature>();
        // Сколько пар бутылок скованы цепью.
        public int Chains;
        public int Pipettes;
        public int HourglassFlips;

        // k из формулы лимита ходов: limit = par + max(8, ceil(k·par)). 0 — без лимита.
        public double MoveLimitSlack;
        // Обучающий уровень лимита (L501): limit = par + MoveLimitExtra.
        public int MoveLimitExtra;

        // Формы для особых уровней. Пусто — все бутылки classic.
        public List<string> ShapePool = new List<string>();

        public int Candidates = 64;
        // Как выбрать кандидата: null и null — первый подходящий (так быстрее всего, для игры на лету);
        // TargetDifficulty — ближайший к DS; TargetPercentile — кандидат на этом месте по DS среди прошедших.
        public double? TargetDifficulty;
        public double? TargetPercentile;
        public bool ComputeMetrics;

        // Требования к обучающему отрезку 1–30 (§3.3): доля побед случайного игрока, предел OPT, без ловушек в начале.
        public double MinRandomWinRate;
        public int MaxPar;
        public bool NoEarlyTrap;

        public SolverOptions Solver = SolverOptions.Default;
        public AnalyzerOptions Analyzer = AnalyzerOptions.Default;

        public bool AllowsExtraBottle => !BigFlask;
        public bool HasHidden => HiddenLayers > 0 && HiddenBottles != 0;
        public bool HasRescue => RescueRecipeColors > 0;
        public bool HasMoveLimit => MoveLimitSlack > 0 || MoveLimitExtra > 0;

        public bool NeedsMetrics => ComputeMetrics || TargetDifficulty != null || TargetPercentile != null
            || HasMoveLimit || MinRandomWinRate > 0;
    }
}

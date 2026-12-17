using System;
using System.Collections.Generic;

namespace BottleSort.Core
{
    public sealed class GeneratedLevel
    {
        public LevelSpec Spec;
        public ulong Seed;
        public int Candidate;
        public LevelState State;
        public int Par;
        public bool ParExact;
        public List<Move> Solution;
        public int MoveLimit;
        // false — ни один кандидат не прошёл фильтры, взят лучший из решаемых.
        public bool PassedAllFilters;
        public LevelMetrics Metrics;
        // Уровень задан вручную (override по номеру), генератор его не строил.
        public bool IsHandmade;
        public bool IsTutorial;
        // Сколько раз уровень пересобирали с другим seed, чтобы он не повторял соседей (LevelAudit).
        public int Retry;

        public GameSession CreateSession() =>
            new GameSession(State, Par, MoveLimit, Spec.AllowsExtraBottle && !IsTutorial, IsTutorial);
    }

    // Перемешать слои → нарезать по бутылкам → расставить фишки → отфильтровать → проверить солвером.
    // Всё случайное идёт только из Rng с seed уровня, так что один seed — один и тот же уровень везде.
    public static class LevelGenerator
    {
        // Любое изменение, влияющее на раскладки, — новая версия. Иначе у игроков поменяются уже выпущенные уровни.
        public const int CurrentGenVersion = 4;

        public const string ClassicShape = Bottle.DefaultShape;
        public const string FlaskShape = "roundflask";
        public const string HourglassShape = "hourglass";
        // Колба и фигурка спасения стоят второй, как колба в макете; раскладку в центр делает ui.
        public const int BigFlaskIndex = 1;

        public static GeneratedLevel Generate(LevelSpec spec) =>
            Generate(spec, Seeds.ForLevel(spec.GenVersion, spec.Number));

        public static GeneratedLevel Generate(LevelSpec spec, ulong seed)
        {
            Validate(spec);

            var passed = new List<GeneratedLevel>();
            GeneratedLevel fallback = null;
            bool pickFirst = spec.TargetDifficulty == null && spec.TargetPercentile == null;

            for (int k = 0; k < spec.Candidates; k++)
            {
                var rng = new Rng(Seeds.ForCandidate(seed, k));
                var state = BuildCandidate(spec, rng);
                // Собранная бутылка на старте не годится даже в запасные.
                if (state.CompletedCount > 0)
                    continue;
                bool passes = PassesLayoutFilters(spec, state);
                if (!passes && fallback != null)
                    continue;

                var level = TrySolve(spec, state, seed, k, ref passes);
                if (level == null)
                    continue;
                level.PassedAllFilters = passes;

                if (!passes)
                {
                    fallback = fallback ?? level;
                    continue;
                }
                if (pickFirst && (!spec.NoEarlyTrap || !DifficultyAnalyzer.HasEarlyTrap(level.State, level.Solution)))
                    return level;
                passed.Add(level);
            }

            var chosen = Choose(spec, passed) ?? fallback;
            if (chosen == null)
                throw new InvalidOperationException(
                    $"No solvable layout for level {spec.Number} in {spec.Candidates} candidates");
            return chosen;
        }

        // Кандидаты по возрастанию DS; начинаем с нужного места и расходимся в стороны, пока не найдём без ловушки.
        private static GeneratedLevel Choose(LevelSpec spec, List<GeneratedLevel> passed)
        {
            if (passed.Count == 0)
                return null;

            int target;
            if (spec.TargetDifficulty != null || spec.TargetPercentile != null)
            {
                passed.Sort((a, b) => a.Metrics.Difficulty != b.Metrics.Difficulty
                    ? a.Metrics.Difficulty.CompareTo(b.Metrics.Difficulty)
                    : a.Candidate.CompareTo(b.Candidate));
                target = spec.TargetPercentile != null
                    ? (int)Math.Round(spec.TargetPercentile.Value * (passed.Count - 1))
                    : ClosestTo(passed, spec.TargetDifficulty.Value);
            }
            else
                target = 0;

            for (int offset = 0; offset < passed.Count * 2; offset++)
            {
                int index = target + (offset % 2 == 0 ? offset / 2 : -(offset / 2 + 1));
                if (index < 0 || index >= passed.Count)
                    continue;
                var level = passed[index];
                if (!spec.NoEarlyTrap || !DifficultyAnalyzer.HasEarlyTrap(level.State, level.Solution))
                    return level;
            }

            var trapped = passed[target];
            trapped.PassedAllFilters = false;
            return trapped;
        }

        private static int ClosestTo(List<GeneratedLevel> sorted, double difficulty)
        {
            int best = 0;
            for (int i = 1; i < sorted.Count; i++)
                if (Math.Abs(sorted[i].Metrics.Difficulty - difficulty) < Math.Abs(sorted[best].Metrics.Difficulty - difficulty))
                    best = i;
            return best;
        }

        private static GeneratedLevel TrySolve(LevelSpec spec, LevelState state, ulong seed, int k, ref bool passes)
        {
            var solve = Solver.Solve(state, spec.Solver);
            if (!solve.IsSolved || solve.Length == 0)
                return null;
            if (spec.Bombs.Count > 0 && !PlaceBombs(spec, state, solve.Moves))
                return null;

            if (passes)
                passes = FeaturesMatter(spec, state, solve) && (spec.MaxPar <= 0 || solve.Length <= spec.MaxPar);

            var level = new GeneratedLevel
            {
                Spec = spec,
                Seed = seed,
                Candidate = k,
                State = state,
                Par = solve.Length,
                ParExact = solve.IsOptimal,
                Solution = solve.Moves,
                MoveLimit = MoveLimitFor(spec, solve.Length)
            };

            // Метрики дорогие: считаем их только для тех, кто прошёл остальные фильтры.
            if (spec.NeedsMetrics && (passes || spec.ComputeMetrics))
            {
                level.Metrics = DifficultyAnalyzer.Analyze(state, solve, level.MoveLimit, spec.Analyzer);
                if (passes)
                    passes = PassesMetricFilters(spec, level.Metrics);
            }
            return level;
        }

        // Бомбы ставятся на бутылки, которые найденное решение собирает, с запасом ходов сверх этого.
        // Решение остаётся допустимым и кратчайшим: бомбы только отнимают варианты.
        private static bool PlaceBombs(LevelSpec spec, LevelState state, List<Move> solution)
        {
            var completedAt = new int[state.BottleCount];
            var replay = state.Clone();
            for (int step = 0; step < solution.Count; step++)
            {
                replay.Apply(solution[step]);
                for (int b = 0; b < replay.BottleCount; b++)
                    if (completedAt[b] == 0 && replay[b].IsCompleted(replay.Unit))
                        completedAt[b] = step + 1;
            }

            var candidates = new List<int>();
            for (int b = 0; b < state.BottleCount; b++)
            {
                var bottle = state[b];
                if (completedAt[b] > 0 && completedAt[b] < StateCodec.MaxFuse && bottle.Recipe == null
                    && bottle.Capacity == state.Unit && bottle.ClothLeft == 0 && !bottle.IsSealed)
                    candidates.Add(b);
            }
            if (candidates.Count < spec.Bombs.Count)
                return false;
            candidates.Sort((a, b) => completedAt[a] != completedAt[b] ? completedAt[a].CompareTo(completedAt[b]) : a.CompareTo(b));

            for (int i = 0; i < spec.Bombs.Count; i++)
            {
                var bomb = spec.Bombs[i];
                int pick = bomb.Early ? 0 : Math.Min(candidates.Count - 1, candidates.Count / 2);
                int bottle = candidates[pick];
                candidates.RemoveAt(pick);
                int at = completedAt[bottle];
                state[bottle].Fuse = Math.Min(StateCodec.MaxFuse, at + Math.Max(bomb.MinSlack, (int)Math.Ceiling(bomb.Slack * at)));
            }

            var check = state.Clone();
            foreach (var move in solution)
                check.Apply(move);
            return check.IsWon && !check.IsLost;
        }

        public static int MoveLimitFor(LevelSpec spec, int par)
        {
            // Лимит не строже порога 2★ (§4), поэтому любая победа с лимитом — минимум две звезды.
            if (spec.MoveLimitExtra > 0)
                return Math.Min(par + spec.MoveLimitExtra, StarRating.TwoStarLimit(par));
            if (spec.MoveLimitSlack <= 0)
                return 0;
            return par + Math.Max(8, (int)Math.Ceiling(spec.MoveLimitSlack * par));
        }

        private static void Validate(LevelSpec spec)
        {
            if (spec.Colors < 1 || spec.Colors > Math.Min(spec.PaletteSize, Palette.MaxColors))
                throw new ArgumentException($"Colors must be 1..{spec.PaletteSize}");
            if (spec.Unit < 2 || spec.Unit * (spec.BigFlask || spec.RescueRecipeColors > 1 ? 2 : 1) > Bottle.MaxCapacity)
                throw new ArgumentException("Unit doesn't fit into a bottle");
            if (spec.Candidates < 1)
                throw new ArgumentException("Need at least one candidate");
            if (spec.RescueRecipeColors < 0 || spec.RescueRecipeColors > Math.Min(2, spec.Colors))
                throw new ArgumentException("Rescue recipe takes one or two colors");

            int onFull = spec.Pipettes + (spec.HourglassFlips > 0 ? 1 : 0) + spec.Cloths.Count + spec.Stones.Count + spec.Chains;
            int onEmpty = spec.Chains;
            foreach (var ice in spec.Ice)
                if (ice.Placement == FeaturePlacement.Full) onFull++; else onEmpty++;
            foreach (var lockFeature in spec.Locks)
                if (lockFeature.Placement == FeaturePlacement.Full) onFull++; else onEmpty++;
            foreach (var tint in spec.Tints)
                if (tint.Placement == FeaturePlacement.Full) onFull++; else onEmpty++;

            if (onFull > spec.Colors || onEmpty > spec.EmptyBottles)
                throw new ArgumentException("Not enough bottles for the requested features");
        }

        private sealed class Slot
        {
            public readonly List<byte> Layers = new List<byte>();
            public int Capacity;
            public string Shape = ClassicShape;
            public int AcceptColor = Palette.AnyColor;
            public int LockColor = Palette.AnyColor;
            public int PourLimit;
            public bool CanPourOut = true;
            public byte[] Recipe;
            public int Frozen;
            public bool Locked;
            public int Cloth;
            public int Flips;
            public int Hidden;
            public bool HasFeature;
            public bool Sealed;
            public int Stones;
            public int Chain;
        }

        private static LevelState BuildCandidate(LevelSpec spec, Rng rng)
        {
            var colors = PickColors(spec, rng);

            var units = new List<byte>(spec.Colors * spec.Unit);
            foreach (byte color in colors)
                for (int i = 0; i < spec.Unit; i++)
                    units.Add(color);
            rng.Shuffle(units);

            var slots = new List<Slot>();
            for (int b = 0; b < spec.Colors; b++)
            {
                var slot = new Slot { Capacity = spec.Unit };
                slot.Layers.AddRange(units.GetRange(b * spec.Unit, spec.Unit));
                slots.Add(slot);
            }
            for (int e = 0; e < spec.EmptyBottles; e++)
                slots.Add(new Slot { Capacity = spec.Unit });
            rng.Shuffle(slots);

            if (spec.ShapePool.Count > 0)
                foreach (var slot in slots)
                    slot.Shape = rng.Pick(spec.ShapePool);

            PlaceFeatures(spec, slots, colors, rng);

            if (spec.BigFlask)
                slots.Insert(Math.Min(BigFlaskIndex, slots.Count), new Slot { Capacity = spec.Unit * 2, Shape = FlaskShape });
            if (spec.HasRescue)
                slots.Insert(Math.Min(BigFlaskIndex, slots.Count), RescueSlot(spec, colors, rng));

            var bottles = new List<Bottle>(slots.Count);
            foreach (var slot in slots)
            {
                var bottle = new Bottle(slot.Capacity, slot.Shape, slot.AcceptColor, slot.LockColor, slot.PourLimit,
                    slot.CanPourOut, slot.Recipe, slot.Stones, slot.Chain);
                foreach (byte layer in slot.Layers)
                    bottle.Push(layer);
                bottle.FrozenTurns = slot.Frozen;
                bottle.IsLocked = slot.Locked;
                bottle.ClothLeft = slot.Cloth;
                bottle.FlipsLeft = slot.Flips;
                bottle.HiddenCount = slot.Hidden;
                bottles.Add(bottle);
            }
            return new LevelState(spec.Unit, bottles);
        }

        // Фигурка принимает только цвета рецепта по порядку и ничего не отдаёт обратно.
        private static Slot RescueSlot(LevelSpec spec, List<byte> colors, Rng rng)
        {
            var recipeColors = new List<byte>(colors);
            rng.Shuffle(recipeColors);
            var recipe = new byte[spec.Unit * spec.RescueRecipeColors];
            for (int i = 0; i < recipe.Length; i++)
                recipe[i] = recipeColors[i / spec.Unit];
            return new Slot { Capacity = recipe.Length, Shape = spec.RescueShape, Recipe = recipe, CanPourOut = false };
        }

        // При C ≤ 6 цвета берутся из seed, но без похожих пар (K/R, L/G, C/B, D/B).
        private static List<byte> PickColors(LevelSpec spec, Rng rng)
        {
            var pool = new List<byte>();
            for (int c = 0; c < spec.PaletteSize; c++)
                pool.Add((byte)c);

            if (spec.Colors == pool.Count)
                return pool;

            List<byte> picked = null;
            for (int attempt = 0; attempt < 50; attempt++)
            {
                rng.Shuffle(pool);
                picked = pool.GetRange(0, spec.Colors);
                if (spec.Colors > 6 || !HasLookalikes(picked))
                    break;
            }
            picked.Sort();
            return picked;
        }

        private static bool HasLookalikes(List<byte> colors)
        {
            for (int i = 0; i < colors.Count; i++)
                for (int j = i + 1; j < colors.Count; j++)
                    if (Palette.AreLookalikes(colors[i], colors[j]))
                        return true;
            return false;
        }

        private static void PlaceFeatures(LevelSpec spec, List<Slot> slots, List<byte> colors, Rng rng)
        {
            // Камни первыми: они меняют нижние слои, а цветной замок потом выбирает ключ по слоям.
            foreach (var stone in spec.Stones)
                PlaceStones(slots, TakeSlot(slots, FeaturePlacement.Full, rng), Math.Min(stone.Layers, spec.Unit - 1));

            foreach (var ice in spec.Ice)
            {
                var slot = TakeSlot(slots, ice.Placement, rng);
                slot.Frozen = ice.Turns;
                slot.Sealed = ice.Plaster;
            }

            foreach (var lockFeature in spec.Locks)
            {
                var slot = TakeSlot(slots, lockFeature.Placement, rng);
                slot.Locked = true;
                if (lockFeature.Colored)
                    slot.LockColor = PickLockColor(slot, colors, rng);
                slot.Sealed = lockFeature.Cocoon;
            }

            foreach (var cloth in spec.Cloths)
                TakeSlot(slots, FeaturePlacement.Full, rng).Cloth = cloth.Bottles;

            foreach (var tint in spec.Tints)
            {
                var slot = TakeSlot(slots, tint.Placement, rng);
                slot.AcceptColor = tint.Placement == FeaturePlacement.Full ? slot.Layers[0] : rng.Pick(colors);
            }

            for (int i = 0; i < spec.Pipettes; i++)
                TakeSlot(slots, FeaturePlacement.Full, rng).PourLimit = 1;

            if (spec.HourglassFlips > 0)
            {
                var slot = TakeSlot(slots, FeaturePlacement.Full, rng);
                slot.Shape = HourglassShape;
                slot.Flips = spec.HourglassFlips;
            }

            // Цепь — полная бутылка и пустая: две полных не собрать никогда, а пустую собирают доливом, и цепь рвётся.
            for (int chain = 1; chain <= spec.Chains; chain++)
            {
                TakeSlot(slots, FeaturePlacement.Full, rng).Chain = chain;
                TakeSlot(slots, FeaturePlacement.Empty, rng).Chain = chain;
            }

            if (spec.HiddenLayers > 0 && spec.HiddenBottles != 0)
            {
                // Камни всегда на виду: под «?» не понять, где кончается камень.
                var full = slots.FindAll(s => s.Layers.Count > 0 && s.Stones == 0);
                rng.Shuffle(full);
                int count = spec.HiddenBottles < 0 ? full.Count : Math.Min(spec.HiddenBottles, full.Count);
                for (int i = 0; i < count; i++)
                {
                    int layers = spec.HiddenVaried ? 1 + rng.NextInt(spec.HiddenLayers) : spec.HiddenLayers;
                    full[i].Hidden = Math.Min(layers, full[i].Layers.Count - 1);
                }
            }

            // Гипс и кокон закрывают бутылку целиком: под ними видно только верхний слой, когда они спадут.
            // Обычный лёд и цветной замок не должны случайно закрыться целиком — иначе выглядят как гипс или кокон.
            foreach (var slot in slots)
            {
                if (slot.Sealed && slot.Layers.Count > 1)
                    slot.Hidden = slot.Layers.Count - 1;
                else if ((slot.Frozen > 0 || (slot.Locked && slot.LockColor != Palette.AnyColor)) && slot.Hidden >= slot.Layers.Count - 1)
                    slot.Hidden = Math.Max(0, slot.Layers.Count - 2);
            }
        }

        // Камни — нижние слои одного цвета. Недостающие слои этого цвета забираем у других бутылок обменом.
        private static void PlaceStones(List<Slot> slots, Slot slot, int count)
        {
            byte color = slot.Layers[0];
            for (int i = 1; i < count; i++)
            {
                if (slot.Layers[i] == color)
                    continue;
                foreach (var other in slots)
                {
                    int at = other == slot ? -1 : other.Layers.IndexOf(color);
                    if (at < 0)
                        continue;
                    other.Layers[at] = slot.Layers[i];
                    slot.Layers[i] = color;
                    break;
                }
            }
            slot.Stones = count;
        }

        // Ключ цветного замка не должен лежать под этим же замком (§5.7), иначе открыть его нечем.
        private static int PickLockColor(Slot locked, List<byte> colors, Rng rng)
        {
            var outside = colors.FindAll(c => !locked.Layers.Contains(c));
            return outside.Count > 0 ? rng.Pick(outside) : rng.Pick(colors);
        }

        private static Slot TakeSlot(List<Slot> slots, FeaturePlacement placement, Rng rng)
        {
            var free = slots.FindAll(s => !s.HasFeature && (placement == FeaturePlacement.Full) == (s.Layers.Count > 0));
            var slot = rng.Pick(free);
            slot.HasFeature = true;
            return slot;
        }

        // LEVEL_DESIGN.md §9.4.3: без собранных бутылок, не больше одной почти собранной,
        // хотя бы один «хороший» стартовый ход, но не больше 40 % от всех допустимых.
        public static bool PassesLayoutFilters(LevelSpec spec, LevelState state)
        {
            int nearlyDone = 0;
            foreach (var bottle in state.Bottles)
            {
                if (bottle.IsCompleted(state.Unit))
                    return false;
                if (LongestRun(bottle) >= state.Unit - 1)
                    nearlyDone++;
            }
            if (nearlyDone > 1)
                return false;

            var legal = new List<Move>();
            state.GetLegalMoves(legal);
            int good = DifficultyAnalyzer.CountGoodMoves(state, legal);
            // С одной пустой ходов на старте мало, и доля хороших среди них естественно выше.
            int share = spec.EmptyBottles == 1 ? 6 : 4;
            return good >= 1 && good * 10 <= legal.Count * share;
        }

        private static int LongestRun(Bottle bottle)
        {
            int longest = 0, run = 0;
            for (int i = 0; i < bottle.Count; i++)
            {
                run = i > 0 && bottle[i] == bottle[i - 1] ? run + 1 : 1;
                longest = Math.Max(longest, run);
            }
            return longest;
        }

        // Фишка должна работать, а не стоять для красоты: в тонированную льют, замок мешает,
        // переворот нужен для победы или сокращает решение хотя бы на 2 хода.
        private static bool FeaturesMatter(LevelSpec spec, LevelState state, SolveResult solve)
        {
            // Мягкая форма — фишка на третьей пустой (§5.2, §5.6): она облегчает уровень, и решению может быть не нужна.
            bool softForm = spec.EmptyBottles >= 3;
            for (int i = 0; i < state.BottleCount && !softForm; i++)
            {
                var bottle = state[i];
                if (bottle.AcceptColor != Palette.AnyColor && !SolutionTouches(solve.Moves, i, asTarget: true))
                    return false;
                if (bottle.IsLocked && !SolutionTouches(solve.Moves, i, asTarget: false))
                    return false;
            }

            if (spec.HourglassFlips > 0)
            {
                var withoutFlips = state.Clone();
                foreach (var bottle in withoutFlips.Bottles)
                    bottle.FlipsLeft = 0;
                var plain = Solver.Solve(withoutFlips, spec.Solver);
                if (plain.IsSolved && plain.Length - solve.Length < 2)
                    return false;
            }
            return true;
        }

        private static bool SolutionTouches(List<Move> moves, int bottle, bool asTarget)
        {
            foreach (var move in moves)
                if (move.To == bottle || (!asTarget && move.From == bottle))
                    return true;
            return false;
        }

        private static bool PassesMetricFilters(LevelSpec spec, LevelMetrics metrics)
        {
            if (spec.HasHidden && metrics.BlindWinRate < 0.6 * metrics.RandomWinRate)
                return false;
            if (spec.HasMoveLimit && metrics.GreedyWinRateWithinLimit < 0.4)
                return false;
            // Случайный игрок сливает в колбу всё подряд и почти всегда застревает; для колбы мерило — жадный игрок.
            double winRate = spec.BigFlask ? metrics.GreedyWinRate : metrics.RandomWinRate;
            if (winRate < spec.MinRandomWinRate)
                return false;
            return true;
        }
    }
}

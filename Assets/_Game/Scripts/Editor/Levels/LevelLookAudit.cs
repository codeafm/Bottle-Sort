using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using BottleSort.Core;
using UnityEditor;
using UnityEngine;

namespace BottleSort.Editor
{
    // Как уровни выглядят подряд: размер поля, цвета, пустые, фишки, формы и где соседние уровни
    // повторяют друг друга. Отчёт в Logs/level_look.md, по нему правим однообразие.
    // Из batchmode: -executeMethod BottleSort.Editor.LevelLookAudit.Run
    public static class LevelLookAudit
    {
        [MenuItem("BottleSort/Levels/Look Audit (repeats, sizes, traps)")]
        public static void Run()
        {
            var text = File.ReadAllText("Assets/_Game/Levels/Resources/LevelDatabase.txt");
            var database = LevelDatabase.Parse(text);
            var rows = new List<(int level, int bottles, int colors, int empty, int unit, string features, string shapes, string hash)>();
            for (int level = 1; level <= LevelParams.LastPrebuiltLevel; level++)
            {
                var generated = database.Get(level);
                if (generated == null)
                    continue;
                var state = generated.State;
                int empty = state.Bottles.Count(b => b.Count == 0);
                int colors = state.Bottles.SelectMany(b => Enumerable.Range(0, b.Count).Select(i => b[i])).Distinct().Count();
                var features = LevelAudit.FeaturesIn(generated);
                features.Sort();
                var shapes = state.Bottles.Select(b => b.Shape).Distinct().OrderBy(s => s).ToList();
                rows.Add((level, state.BottleCount, colors, empty, state.Unit, string.Join("+", features), string.Join("/", shapes),
                    LevelAudit.CanonicalHash(state)));
            }

            var report = new StringBuilder("# Как выглядят уровни (база)\n\n");
            report.AppendLine($"Уровней в базе: {rows.Count}\n");

            report.AppendLine("## Сколько бутылок на поле\n");
            foreach (var group in rows.GroupBy(r => r.bottles).OrderBy(g => g.Key))
                report.AppendLine($"- {group.Key}: {group.Count()}");

            report.AppendLine("\n## Пустых на старте\n");
            foreach (var group in rows.GroupBy(r => r.empty).OrderBy(g => g.Key))
                report.AppendLine($"- {group.Key}: {group.Count()}");

            report.AppendLine("\n## Фишки (как часто)\n");
            foreach (var group in rows.SelectMany(r => r.features.Split('+')).Where(f => f.Length > 0).GroupBy(f => f).OrderByDescending(g => g.Count()))
                report.AppendLine($"- {group.Key}: {group.Count()}");
            report.AppendLine($"- без фишек: {rows.Count(r => r.features.Length == 0)}");

            report.AppendLine("\n## Где встречаются фишки (первые уровни)\n");
            foreach (var group in rows.SelectMany(r => r.features.Split('+').Where(f => f.Length > 0).Select(f => (f, r.level))).GroupBy(x => x.f).OrderBy(g => g.Key))
                report.AppendLine($"- {group.Key}: {string.Join(", ", group.Take(8).Select(x => x.level))}");

            report.AppendLine("\n## Уровни со смесью форм\n");
            var mixed = rows.Where(r => r.shapes.Split('/').Count(s => s != Bottle.DefaultShape && s != LevelGenerator.FlaskShape) > 1).ToList();
            report.AppendLine($"{mixed.Count} уровней (теперь показываются одной формой). Примеры: " +
                              string.Join(", ", mixed.Take(15).Select(r => $"{r.level} ({r.shapes})")));

            // Однообразие: соседние уровни с тем же размером поля, цветами, пустыми и тем же набором фишек.
            report.AppendLine("\n## Серии одинаковых по виду уровней подряд (3 и больше)\n");
            int runs = 0;
            for (int i = 0; i < rows.Count;)
            {
                int j = i + 1;
                while (j < rows.Count && Same(rows[i], rows[j]))
                    j++;
                if (j - i >= 3)
                {
                    runs++;
                    var r = rows[i];
                    report.AppendLine($"- {r.level}–{rows[j - 1].level}: {j - i} подряд, {r.bottles} бут., {r.colors} цв., пустых {r.empty}, " +
                                      $"фишки «{(r.features.Length > 0 ? r.features : "нет")}»");
                }
                i = j;
            }
            report.AppendLine($"\nВсего серий: {runs}");

            var duplicates = rows.GroupBy(r => r.hash).Where(g => g.Count() > 1).ToList();
            report.AppendLine($"\n## Полные дубли раскладки: {duplicates.Count}\n");
            foreach (var group in duplicates.Take(20))
                report.AppendLine("- " + string.Join(", ", group.Select(r => r.level)));

            report.AppendLine("\n## По диапазонам\n");
            report.AppendLine("| Уровни | Бутылок (мин–макс, среднее) | Цветов | Пустых | Доля с фишками | Доля «?» |");
            report.AppendLine("|---|---|---|---|---|---|");
            foreach (var band in rows.GroupBy(r => (r.level - 1) / 100))
            {
                var list = band.ToList();
                report.AppendLine($"| {band.Key * 100 + 1}–{band.Key * 100 + 100} | {list.Min(r => r.bottles)}–{list.Max(r => r.bottles)}, {list.Average(r => r.bottles):0.0} | " +
                                  $"{list.Min(r => r.colors)}–{list.Max(r => r.colors)} | {list.Min(r => r.empty)}–{list.Max(r => r.empty)} | " +
                                  $"{list.Count(r => r.features.Length > 0) * 100 / list.Count}% | {list.Count(r => r.features.Contains(LevelParams.Hidden)) * 100 / list.Count}% |");
            }

            Directory.CreateDirectory("Logs");
            File.WriteAllText("Logs/level_look.md", report.ToString());
            Debug.Log("[LevelLook] done, series " + runs + ", mixed " + mixed.Count + ", duplicates " + duplicates.Count);
        }

        static bool Same((int level, int bottles, int colors, int empty, int unit, string features, string shapes, string hash) a,
            (int level, int bottles, int colors, int empty, int unit, string features, string shapes, string hash) b) =>
            a.bottles == b.bottles && a.colors == b.colors && a.empty == b.empty && a.unit == b.unit && a.features == b.features;
    }
}

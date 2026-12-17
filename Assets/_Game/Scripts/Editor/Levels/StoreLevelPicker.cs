using System.Collections.Generic;
using System.IO;
using System.Linq;
using BottleSort.Core;
using UnityEngine;

namespace BottleSort.Editor
{
    // Подбор уровней для слайдов магазина: где на одном поле видно сразу несколько ловушек.
    // Из batchmode: -executeMethod BottleSort.Editor.StoreLevelPicker.Run
    public static class StoreLevelPicker
    {
        public static void Run()
        {
            var database = LevelDatabase.Parse(File.ReadAllText("Assets/_Game/Levels/Resources/LevelDatabase.txt"));
            var found = new Dictionary<string, List<string>>
            {
                ["plaster+cocoon"] = new List<string>(), ["stone+chains"] = new List<string>(),
                ["velvet"] = new List<string>(), ["crate+pipette"] = new List<string>(), ["hidden classic"] = new List<string>(),
            };
            for (int level = 30; level <= LevelParams.LastPrebuiltLevel; level++)
            {
                var generated = database.Get(level);
                if (generated == null)
                    continue;
                var state = generated.State;
                var bottles = Enumerable.Range(0, state.BottleCount).Select(i => state[i]).ToList();
                if (bottles.Count > 10)
                    continue;
                int plaster = bottles.Count(b => b.IsPlaster), cocoon = bottles.Count(b => b.IsCocoon);
                int ice = bottles.Count(b => b.FrozenTurns > 0 && !b.IsPlaster);
                int chains = bottles.Count(b => b.IsLocked && !b.IsCocoon);
                int cloth = bottles.Count(b => b.ClothLeft > 0), pipette = bottles.Count(b => b.PourLimit > 0);
                string note = $"L{level} ({bottles.Count} b, plaster {plaster}, cocoon {cocoon}, ice {ice}, chains {chains}, cloth {cloth}, pipette {pipette})";
                if (plaster > 0 && cocoon > 0) found["plaster+cocoon"].Add(note);
                if (level % 3 == 0 && ice > 0 && chains > 0) found["stone+chains"].Add(note);
                if (level % 2 == 1 && cloth > 0) found["velvet"].Add(note);
                if (level % 2 == 0 && cloth > 0 && pipette > 0) found["crate+pipette"].Add(note);
                int hidden = bottles.Count(b => b.HiddenCount > 0);
                bool classic = bottles.All(b => b.Shape == Bottle.DefaultShape);
                if (hidden >= 4 && classic && plaster + cocoon + ice + chains + cloth + pipette == 0 && bottles.Count >= 8)
                    found["hidden classic"].Add(note + $" hidden {hidden}");
            }
            foreach (var pair in found)
                Debug.Log($"[Picker] {pair.Key}: {pair.Value.Count}\n  " + string.Join("\n  ", pair.Value.Take(8)));
        }
    }
}

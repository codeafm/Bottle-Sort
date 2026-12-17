using System.Collections.Generic;
using UnityEngine;

namespace BottleSort.Gameplay
{
    // Картинки ловушек из Art/Resources/Traps (лист из генератора, нарезан на отдельные PNG).
    // Цвет в PNG умножен на альфу: материал спрайтов бутылки смешивает premultiplied, иначе по краю кайма.
    // Размеры — в локальных единицах бутылки: классическая бутылка шириной около 2.
    public static class TrapArt
    {
        public const float LockWidth = 2.9f;
        public const float IceWidth = 2.5f;
        public const float GemWidth = 0.8f;
        // Камень стоит в замке чуть ниже середины картинки цепей.
        public const float GemDrop = 0.19f;

        // Ловушка «ткань» на этом уровне выглядит как ящик, «лёд» — как каменное кольцо. Ставит экран игры перед раскладкой.
        public static bool CrateMode;
        public static bool StoneMode;

        static Sprite _velvet, _velvetLift, _velvetFly, _velvetAway, _velvetMedal, _velvetSparkles;
        static Sprite _stone, _stoneCracked, _stoneCrumbled, _stoneBurst, _plasterBurst;

        public static Sprite Velvet => Load(ref _velvet, "trap_velvet");
        public static Sprite VelvetLift => Load(ref _velvetLift, "trap_velvet_lift");
        public static Sprite VelvetFly => Load(ref _velvetFly, "trap_velvet_fly");
        public static Sprite VelvetAway => Load(ref _velvetAway, "trap_velvet_away");
        public static Sprite VelvetMedal => Load(ref _velvetMedal, "trap_velvet_medal");
        public static Sprite VelvetSparkles => Load(ref _velvetSparkles, "trap_velvet_sparkles");
        public static Sprite Stone => Load(ref _stone, "trap_stone");
        public static Sprite StoneCracked => Load(ref _stoneCracked, "trap_stone_cracked");
        public static Sprite StoneCrumbled => Load(ref _stoneCrumbled, "trap_stone_crumbled");
        public static Sprite StoneBurst => Load(ref _stoneBurst, "trap_stone_burst");
        public static Sprite IceBurst => Load(ref _plasterBurst, "trap_plaster_burst");

        static Sprite _plaster, _plasterCracked, _plasterBroken, _cocoon, _cocoonCracked, _cocoonBurst, _cocoonEmblem;
        public static Sprite Plaster => Load(ref _plaster, "trap_plaster");
        public static Sprite PlasterCracked => Load(ref _plasterCracked, "trap_plaster_cracked");
        public static Sprite PlasterBroken => Load(ref _plasterBroken, "trap_plaster_broken");
        public static Sprite Cocoon => Load(ref _cocoon, "trap_cocoon");
        public static Sprite CocoonCracked => Load(ref _cocoonCracked, "trap_cocoon_cracked");
        public static Sprite CocoonBurst => Load(ref _cocoonBurst, "trap_cocoon_burst");
        public static Sprite CocoonEmblem => Load(ref _cocoonEmblem, "trap_cocoon_emblem");

        static Sprite _chains, _chainsGem, _ice, _iceCracked, _iceShards, _ring, _crate, _crateBreak, _gem;

        // Камень цветного замка: белый шар с бликом, красится цветом замка.
        public static Sprite Gem => Load(ref _gem, "trap_gem");

        public static Sprite Crate => Load(ref _crate, "trap_crate");
        public static Sprite CrateBreak => Load(ref _crateBreak, "trap_crate_break");
        static Sprite _crateCracked, _crateBurst, _pipetteCap, _pipetteSqueezed, _drop, _dropSplash, _badge;
        public static Sprite PipetteCap => Load(ref _pipetteCap, "trap_pipette_cap");

        // Бомба, камень и цепь уровней 2001+
        static Sprite _bomb, _bombBadge, _bombBoom, _bombDefused, _crystal, _crystalAlt, _chainBroken, _chainBadge, _chainLink, _padlock;
        public static Sprite Bomb => Load(ref _bomb, "trap_bomb");
        public static Sprite BombBadge => Load(ref _bombBadge, "trap_bomb_badge");
        public static Sprite BombBoom => Load(ref _bombBoom, "trap_bomb_boom");
        public static Sprite BombDefused => Load(ref _bombDefused, "trap_bomb_defused");
        // Белые кристаллы, красятся в цвет слоя
        public static Sprite Crystal => Load(ref _crystal, "trap_crystal");
        public static Sprite CrystalAlt => Load(ref _crystalAlt, "trap_crystal_alt");
        public static Sprite ChainBroken => Load(ref _chainBroken, "trap_chain_broken");
        public static Sprite ChainBadge => Load(ref _chainBadge, "trap_chain_badge");
        public static Sprite ChainLink => Load(ref _chainLink, "trap_chain_link");
        public static Sprite Padlock => Load(ref _padlock, "trap_padlock");
        public static Sprite PipetteSqueezed => Load(ref _pipetteSqueezed, "trap_pipette_squeezed");
        public static Sprite Drop => Load(ref _drop, "trap_drop");
        public static Sprite DropSplash => Load(ref _dropSplash, "trap_drop_splash");
        public static Sprite Badge => Load(ref _badge, "trap_badge");
        public static Sprite CrateCracked => Load(ref _crateCracked, "trap_crate_cracked");
        public static Sprite CrateBurst => Load(ref _crateBurst, "trap_crate_burst");

        public static Sprite Chains => Load(ref _chains, "trap_chains");
        public static Sprite ChainsGem => Load(ref _chainsGem, "trap_chains_gem");
        public static Sprite Ice => Load(ref _ice, "trap_ice");
        public static Sprite IceCracked => Load(ref _iceCracked, "trap_ice_cracked");
        public static Sprite IceShards => Load(ref _iceShards, "trap_ice_shards");
        public static Sprite SparkleRing => Load(ref _ring, "trap_sparkle_ring");

        static readonly Dictionary<Sprite, (Sprite back, Sprite front)> _halves = new Dictionary<Sprite, (Sprite, Sprite)>();

        // Кольцо делится по высоте: верх рисуем за бутылкой, низ — перед ней, тогда бутылка стоит внутри камней.
        // Опорная точка обеих частей — центр целой картинки, поэтому их можно ставить как одну.
        public static (Sprite back, Sprite front) Halves(Sprite sprite, float frontShare)
        {
            if (_halves.TryGetValue(sprite, out var pair) && pair.back != null)
                return pair;
            var rect = sprite.rect;
            float cut = Mathf.Round(rect.height * frontShare);
            float middle = rect.height * 0.5f;
            var front = Sprite.Create(sprite.texture, new Rect(rect.x, rect.y, rect.width, cut),
                new Vector2(0.5f, middle / cut), sprite.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            var back = Sprite.Create(sprite.texture, new Rect(rect.x, rect.y + cut, rect.width, rect.height - cut),
                new Vector2(0.5f, (middle - cut) / (rect.height - cut)), sprite.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            pair = (back, front);
            _halves[sprite] = pair;
            return pair;
        }

        static Sprite Load(ref Sprite cache, string name)
        {
            if (cache == null)
                cache = Resources.Load<Sprite>("Traps/" + name);
            return cache;
        }
    }
}

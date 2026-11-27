using System.Collections.Generic;
using ClanBattleLab1.Models;

namespace ClanBattleLab1.Structural.Flyweight
{
    /// <summary>
    ///  Патерн Flyweight (Легковаговик) — роль: ConcreteFlyweight]
    /// Зберігає спільний (внутрішній / intrinsic) візуальний стан для гравців одного типу:
    /// шляхи до спрайтів портрета, аватара, зброї, анімації атаки та базовий колір герба.
    /// Завдяки цьому сотні клонованих бійців не дублюють важкі графічні метадані в пам'яті.
    /// </summary>
    public sealed class AppearanceFlyweight
    {
        public ClanMemberType RaceType { get; }
        public string RaceTitle { get; }
        public string PortraitAssetPath { get; }
        public string AvatarAssetPath { get; }
        public string AttackSpriteAssetPath { get; }
        public string BaseHexColor { get; }
        public char MapSymbol { get; }

        public AppearanceFlyweight(
            ClanMemberType raceType,
            string raceTitle,
            string portraitAssetPath,
            string avatarAssetPath,
            string attackSpriteAssetPath,
            string baseHexColor,
            char mapSymbol)
        {
            RaceType = raceType;
            RaceTitle = raceTitle;
            PortraitAssetPath = portraitAssetPath;
            AvatarAssetPath = avatarAssetPath;
            AttackSpriteAssetPath = attackSpriteAssetPath;
            BaseHexColor = baseHexColor;
            MapSymbol = mapSymbol;
        }
    }

    /// <summary>
    ///  Патерн Flyweight (Легковаговик) — роль: FlyweightFactory]
    /// Фабрика-кеш, яка гарантує створення лише одного екземпляра AppearanceFlyweight
    /// для кожної раси та повертає готовий спільний об'єкт при повторних запитах.
    /// </summary>
    public static class AppearanceFlyweightFactory
    {
        private static readonly Dictionary<ClanMemberType, AppearanceFlyweight> _cache = new();

        public static AppearanceFlyweight GetFlyweight(ClanMemberType type)
        {
            if (!_cache.TryGetValue(type, out var flyweight))
            {
                flyweight = type switch
                {
                    ClanMemberType.Warrior => new AppearanceFlyweight(
                        ClanMemberType.Warrior,
                        "Воїн",
                        "Assets/WarriorPortrait.png",
                        "Assets/WarriorAvatar.png",
                        "Assets/WarriorAttack.png",
                        "#CD5C5C",
                        'W'),

                    ClanMemberType.Elf => new AppearanceFlyweight(
                        ClanMemberType.Elf,
                        "Ельф",
                        "Assets/ElfPortrait.png",
                        "Assets/ElfAvatar.png",
                        "Assets/ElfAttack.png",
                        "#3CB371",
                        'E'),

                    ClanMemberType.Dwarf => new AppearanceFlyweight(
                        ClanMemberType.Dwarf,
                        "Гном",
                        "Assets/DwarfPortrait.png",
                        "Assets/DwarfAvatar.png",
                        "Assets/DwarfAttack.png",
                        "#4682B4",
                        'D'),

                    _ => new AppearanceFlyweight(
                        type,
                        "Боєць",
                        "Assets/WarriorPortrait.png",
                        "Assets/WarriorAvatar.png",
                        "Assets/WarriorAttack.png",
                        "#808080",
                        '?')
                };

                _cache[type] = flyweight;
            }

            return flyweight;
        }

        public static int CachedFlyweightsCount => _cache.Count;
    }
}

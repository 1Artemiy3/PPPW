using System;
using System.Collections.Generic;
using ClanBattleLab1.Models.Movement;
using ClanBattleLab1.Models.Weapons;
using ClanBattleLab1.Structural.Bridge;
using ClanBattleLab1.Structural.Composite;
using ClanBattleLab1.Structural.Flyweight;

namespace ClanBattleLab1.Models
{
    /// <summary>
    /// Тип рельєфу клітинки на тактичній карті (24 x 14).
    /// Ліс дає бонус захисту Ельфам, Гори — бонус Гномам і сповільнюють інших, Річка потребує Мосту.
    /// </summary>
    public enum TerrainType
    {
        Plains,   // Рівнина (стандартна прохідність)
        Forest,   // Ліс (+6 захисту та +1 дальності Ельфам)
        Mountain, // Гори (+8 захисту Гномам, крок руху не більше 1)
        River,    // Глибока річка (обхід через міст)
        Bridge    // Кам'яний міст через річку
    }

    /// <summary>
    /// Генератор і карта рельєфу поля бою (24 x 14).
    /// </summary>
    public static class BattlefieldTerrain
    {
        public static TerrainType GetTerrainAt(int x, int y)
        {
            // Горизонтальна річка на рубежі Y = 7 із трьома мостами (X = 4..5, 11..12, 18..19)
            if (y == 7)
            {
                if ((x >= 4 && x <= 5) || (x >= 11 && x <= 12) || (x >= 18 && x <= 19))
                    return TerrainType.Bridge;
                return TerrainType.River;
            }

            // Лісові масиви
            if ((x >= 2 && x <= 5 && y >= 3 && y <= 5) ||
                (x >= 16 && x <= 20 && y >= 8 && y <= 10) ||
                (x >= 8 && x <= 10 && y >= 10 && y <= 11))
            {
                return TerrainType.Forest;
            }

            // Гірські хребти
            if ((x >= 7 && x <= 9 && y >= 3 && y <= 4) ||
                (x >= 14 && x <= 15 && y >= 9 && y <= 10))
            {
                return TerrainType.Mountain;
            }

            return TerrainType.Plains;
        }

        public static string GetTerrainName(TerrainType terrain) => terrain switch
        {
            TerrainType.Forest => "🌲 Ліс (+захист Ельфам)",
            TerrainType.Mountain => "⛰ Гори (+захист Гномам)",
            TerrainType.River => "🌊 Річка (переправа через міст)",
            TerrainType.Bridge => "🌉 Міст",
            _ => "Рівнина"
        };
    }

    /// <summary>
    /// Приналежність мирного села на тактичній карті.
    /// </summary>
    public enum VillageAllegiance
    {
        Neutral,    // Мирне нейтральне село
        PlayerClan, // Під захистом клану гравця
        EnemyClan   // Захоплене ворожим кланом
    }

    /// <summary>
    /// Визначає поведінку села залежно від того, хто його контролює:
    /// NeutralVillageState, PlayerControlledVillageState, EnemyControlledVillageState.
    /// </summary>
    public interface IVillageState
    {
        VillageAllegiance Allegiance { get; }
        string StatusTitle { get; }
        int CalculateGoldIncome(PeacefulVillage village);
        int CalculateAllyHeal(PeacefulVillage village);
    }

    public sealed class NeutralVillageState : IVillageState
    {
        public static readonly NeutralVillageState Instance = new();
        public VillageAllegiance Allegiance => VillageAllegiance.Neutral;
        public string StatusTitle => "Мирне нейтральне село";
        public int CalculateGoldIncome(PeacefulVillage village) => 0;
        public int CalculateAllyHeal(PeacefulVillage village) => 0;
    }

    public sealed class PlayerControlledVillageState : IVillageState
    {
        public static readonly PlayerControlledVillageState Instance = new();
        public VillageAllegiance Allegiance => VillageAllegiance.PlayerClan;
        public string StatusTitle => "Під захистом вашого клану";
        public int CalculateGoldIncome(PeacefulVillage village) => village.GoldPerTurn;
        public int CalculateAllyHeal(PeacefulVillage village) => village.HealAmount;
    }

    public sealed class EnemyControlledVillageState : IVillageState
    {
        public static readonly EnemyControlledVillageState Instance = new();
        public VillageAllegiance Allegiance => VillageAllegiance.EnemyClan;
        public string StatusTitle => "Захоплене ворогом";
        public int CalculateGoldIncome(PeacefulVillage village) => 0;
        public int CalculateAllyHeal(PeacefulVillage village) => village.HealAmount / 2;
    }

    /// <summary>
    /// Мирне село на карті поля бою (реалізує IClanComponent та використовує патерн State — IVillageState).
    /// </summary>
    public class PeacefulVillage : IClanComponent
    { 
        public string Name { get; }
        public int X { get; }
        public int Y { get; }
        public int Population { get; private set; }
        public int GoldPerTurn { get; }
        public int HealAmount { get; }

        public IVillageState CurrentState { get; private set; } = NeutralVillageState.Instance;

        public VillageAllegiance Allegiance
        {
            get => CurrentState.Allegiance;
            set => CurrentState = value switch
            {
                VillageAllegiance.PlayerClan => PlayerControlledVillageState.Instance,
                VillageAllegiance.EnemyClan => EnemyControlledVillageState.Instance,
                _ => NeutralVillageState.Instance
            };
        }

        public string AllegianceText => CurrentState.StatusTitle;

        public PeacefulVillage(string name, int x, int y, int population = 120, int goldPerTurn = 20, int healAmount = 12)
        {
            Name = name;
            X = x;
            Y = y;
            Population = population;
            GoldPerTurn = goldPerTurn;
            HealAmount = healAmount;
            CurrentState = NeutralVillageState.Instance;
        }

        public void SetState(IVillageState newState)
        {
            CurrentState = newState ?? NeutralVillageState.Instance;
        }

        public string GetDetails(int indentLevel = 0)
        {
            string indent = new string(' ', indentLevel * 2);
            return $"{indent}🏘 Село «{Name}» @ ({X}; {Y}) | Статус: {AllegianceText} | Жителів: {Population} | Дохід: +{GoldPerTurn} золота/хід, Лікування: +{HealAmount} HP";
        }

        public string Render(IRenderer renderer) => GetDetails();

        public void Add(IClanComponent component) =>
            throw new NotSupportedException("Мирне село є листовим об'єктом карти.");

        public void Remove(IClanComponent component) =>
            throw new NotSupportedException("Мирне село є листовим об'єктом карти.");

        public IReadOnlyList<IClanComponent> GetChildren() => Array.Empty<IClanComponent>();
    }

    public enum UnitStateKind
    {
        Healthy,   // Повністю боєздатний (HP >= 32%)
        Wounded,   // Поранений (HP < 32%): ослаблений удар (75%) та автоматичний відступ
        Defending, // В глухій обороні: подвійний захист (Defense * 2 + 8)
        Captured,  // Взятий у полон (при HP <= 22 у режимі полону) — не діє до перевербування
        Dead       // Полеглий у бою (HP <= 0) — не діє
    }

    /// <summary>
    /// Інкапсулює поведінку персонажа залежно від його поточного стану здоров'я та бою:
    /// HealthyUnitState -> WoundedUnitState (HP < 32%) -> DefendingUnitState -> CapturedUnitState (HP <= 22) -> DeadUnitState.
    /// Пороги відступу (32%) і взяття в полон (<= 22 HP) винесені з розрізнених if у класи станів.
    /// </summary>
    public interface IUnitState
    {
        UnitStateKind Kind { get; }
        string StateTag { get; }
        bool CanAct { get; }
        double DamageMultiplier { get; }
        int GetEffectiveDefense(IClanMember unit);

        int HandleIncomingDamage(
            IClanMember unit,
            int rawDamage,
            bool captureInsteadOfKill,
            out bool wasCaptured,
            out bool wasKilled);

        string HandleTacticalBehavior(
            IClanMember unit,
            IReadOnlyList<IClanMember> opposingMembers,
            IReadOnlyList<PeacefulVillage> villages,
            int maxX,
            int maxY,
            bool captureMode,
            out IClanMember? capturedEnemy,
            out IClanMember? killedEnemy);
    }

    /// <summary>
    /// Базова абстракція гравця клану (Player / Unit).
    /// Поєднує ролі у лабораторних роботах №1–6:
    /// SOLID, Prototype, Composite Leaf, Decorator Component, Mediator Colleague, State Context, Memento Originator.
    /// </summary>
    public interface IClanMember : IClanComponent, ICloneable
    {
        string Id { get; }
        ClanMemberType Type { get; }
        IWeapon WeaponObject { get; }
        string Weapon { get; }
        IMovementStrategy MovementStrategy { get; }
        string MovementType { get; }
        AppearanceFlyweight FlyweightVisual { get; }

        string Color { get; }
        int Height { get; }
        string ClothingType { get; }

        int Level { get; set; }
        int Experience { get; set; }
        int MaxHealth { get; }
        int Health { get; set; }
        int Defense { get; }
        int SpecialCooldown { get; set; }
        int LastDamageTaken { get; set; }

        IUnitState CurrentState { get; }
        void TransitionToState(IUnitState newState);
        void EvaluateHealthState();

        bool IsEnemy { get; set; }
        bool IsDefending { get; set; }
        bool IsRetreating { get; set; }
        bool IsCaptured { get; set; }
        bool IsAlive { get; }

        string LastActionLog { get; set; }
        bool IsAttacking { get; set; }

        void SetCoordinates(int x, int y);
        void Heal(int amount);
        void GainExperience(int xpAmount);
        int TakeDamage(int rawDamage, bool captureInsteadOfKill, out bool wasCaptured, out bool wasKilled);

        string MoveForward(int maxX, int maxY);
        string MoveBackward(int maxX, int maxY);
        string MoveLeft(int maxX, int maxY);
        string MoveRight(int maxX, int maxY);
        string EnterDefenseStance();
        string Retreat(int maxX, int maxY);
        string Fight();

        string PerformTacticalAction(
            IReadOnlyList<IClanMember> opposingMembers,
            IReadOnlyList<PeacefulVillage> villages,
            int maxX,
            int maxY,
            bool captureMode,
            out IClanMember? capturedEnemy,
            out IClanMember? killedEnemy);

        string ExecuteStandardCombatOrMove(
            IReadOnlyList<IClanMember> opposingMembers,
            IReadOnlyList<PeacefulVillage> villages,
            int maxX,
            int maxY,
            bool captureMode,
            double stateDamageMultiplier,
            out IClanMember? capturedEnemy,
            out IClanMember? killedEnemy);

        void RestoreFromSnapshot(
            int x,
            int y,
            int health,
            int level,
            int experience,
            UnitStateKind stateKind,
            bool isEnemy,
            string lastActionLog);

        string Describe();

        IClanMember Clone(string newName, int x = 0, int y = 0);
        IClanMember Clone(string newName);
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using ClanBattleLab1.Models.Movement;
using ClanBattleLab1.Models.Weapons;
using ClanBattleLab1.Structural.Bridge;
using ClanBattleLab1.Structural.Composite;
using ClanBattleLab1.Structural.Flyweight;

namespace ClanBattleLab1.Models
{
    // =========================================================================
    // HealthyUnitState -> WoundedUnitState (HP < 32%) -> DefendingUnitState -> CapturedUnitState (HP <= 22) -> DeadUnitState
    // =========================================================================

    /// <summary>
    /// Базовий абстрактний стан активного бійця, що інкапсулює поріг полону (<= 22 HP)
    /// та поріг переходу у стан пораненого (< 32% MaxHealth).
    /// </summary>
    public abstract class ActiveUnitStateBase : IUnitState
    {
        public const int CaptureHealthThreshold = 22;
        public const double WoundedHealthRatio = 0.32;

        public abstract UnitStateKind Kind { get; }
        public abstract string StateTag { get; }
        public virtual bool CanAct => true;
        public abstract double DamageMultiplier { get; }

        public virtual int GetEffectiveDefense(IClanMember unit)
        {
            int terrainBonus = 0;
            TerrainType terrain = BattlefieldTerrain.GetTerrainAt(unit.X, unit.Y);
            if (terrain == TerrainType.Forest && unit.Type == ClanMemberType.Elf)
                terrainBonus = 6;
            else if (terrain == TerrainType.Mountain && unit.Type == ClanMemberType.Dwarf)
                terrainBonus = 8;

            return unit.Defense + terrainBonus;
        }

        public virtual int HandleIncomingDamage(
            IClanMember unit,
            int rawDamage,
            bool captureInsteadOfKill,
            out bool wasCaptured,
            out bool wasKilled)
        {
            wasCaptured = false;
            wasKilled = false;

            int effectiveDefense = GetEffectiveDefense(unit);
            int actualDamage = Math.Max(6, rawDamage - effectiveDefense);

            unit.Health -= actualDamage;
            unit.LastDamageTaken = actualDamage;

            if (captureInsteadOfKill && unit.Health <= CaptureHealthThreshold)
            {
                unit.Health = Math.Max(15, unit.Health);
                unit.TransitionToState(CapturedUnitState.Instance);
                wasCaptured = true;
                unit.LastActionLog = "⛓ Взятий у полон (CapturedState)!";
                return actualDamage;
            }

            if (unit.Health <= 0)
            {
                unit.Health = 0;
                unit.TransitionToState(DeadUnitState.Instance);
                wasKilled = true;
                unit.LastActionLog = "💀 Полеглий у бою (DeadState)";
                return actualDamage;
            }

            if (unit.Health < unit.MaxHealth * WoundedHealthRatio && unit.CurrentState.Kind != UnitStateKind.Defending)
            {
                unit.TransitionToState(WoundedUnitState.Instance);
            }

            return actualDamage;
        }

        public abstract string HandleTacticalBehavior(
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
    /// Повна сила удару (100%) та активне переслідування ворогів і захист сіл.
    /// </summary>
    public sealed class HealthyUnitState : ActiveUnitStateBase
    {
        public static readonly HealthyUnitState Instance = new();
        public override UnitStateKind Kind => UnitStateKind.Healthy;
        public override string StateTag => "";
        public override double DamageMultiplier => 1.0;

        public override string HandleTacticalBehavior(
            IClanMember unit,
            IReadOnlyList<IClanMember> opposingMembers,
            IReadOnlyList<PeacefulVillage> villages,
            int maxX,
            int maxY,
            bool captureMode,
            out IClanMember? capturedEnemy,
            out IClanMember? killedEnemy)
        {
            return unit.ExecuteStandardCombatOrMove(
                opposingMembers, villages, maxX, maxY, captureMode, DamageMultiplier, out capturedEnemy, out killedEnemy);
        }
    }

    /// <summary>
    /// Удар ослаблений (75% шкоди), а при тактичній дії боєць автоматично відступає в тил або стає в оборону.
    /// </summary>
    public sealed class WoundedUnitState : ActiveUnitStateBase
    {
        public static readonly WoundedUnitState Instance = new();
        public override UnitStateKind Kind => UnitStateKind.Wounded;
        public override string StateTag => " [🩸 ПОРАНЕНИЙ <32%]";
        public override double DamageMultiplier => 0.75;

        public override string HandleTacticalBehavior(
            IClanMember unit,
            IReadOnlyList<IClanMember> opposingMembers,
            IReadOnlyList<PeacefulVillage> villages,
            int maxX,
            int maxY,
            bool captureMode,
            out IClanMember? capturedEnemy,
            out IClanMember? killedEnemy)
        {
            capturedEnemy = null;
            killedEnemy = null;

            // Поранений боєць автоматично відступає в тил або переходить у стан оборони (DefendingState)
            if ((unit.IsEnemy && unit.Y < maxY - 1) || (!unit.IsEnemy && unit.Y > 1))
                return unit.Retreat(maxX, maxY);

            return unit.EnterDefenseStance();
        }
    }

    /// <summary>
    /// Подвійний захист (Defense * 2 + 8), при тактичній дії веде бій з укріпленої позиції.
    /// </summary>
    public sealed class DefendingUnitState : ActiveUnitStateBase
    {
        public static readonly DefendingUnitState Instance = new();
        public override UnitStateKind Kind => UnitStateKind.Defending;
        public override string StateTag => " [🛡 ОБОРОНА x2]";
        public override double DamageMultiplier => 0.90;

        public override int GetEffectiveDefense(IClanMember unit) =>
            base.GetEffectiveDefense(unit) * 2 + 8;

        public override string HandleTacticalBehavior(
            IClanMember unit,
            IReadOnlyList<IClanMember> opposingMembers,
            IReadOnlyList<PeacefulVillage> villages,
            int maxX,
            int maxY,
            bool captureMode,
            out IClanMember? capturedEnemy,
            out IClanMember? killedEnemy)
        {
            return unit.ExecuteStandardCombatOrMove(
                opposingMembers, villages, maxX, maxY, captureMode, DamageMultiplier, out capturedEnemy, out killedEnemy);
        }
    }

    /// <summary>
    /// Боєць роззброєний і перебуває в таборі полонених (не діє до моменту вербування).
    /// </summary>
    public sealed class CapturedUnitState : IUnitState
    {
        public static readonly CapturedUnitState Instance = new();
        public UnitStateKind Kind => UnitStateKind.Captured;
        public string StateTag => " [⛓ У ПОЛОНІ]";
        public bool CanAct => false;
        public double DamageMultiplier => 0.0;
        public int GetEffectiveDefense(IClanMember unit) => 0;

        public int HandleIncomingDamage(IClanMember unit, int rawDamage, bool captureInsteadOfKill, out bool wasCaptured, out bool wasKilled)
        {
            wasCaptured = false;
            wasKilled = false;
            return 0;
        }

        public string HandleTacticalBehavior(
            IClanMember unit,
            IReadOnlyList<IClanMember> opposingMembers,
            IReadOnlyList<PeacefulVillage> villages,
            int maxX,
            int maxY,
            bool captureMode,
            out IClanMember? capturedEnemy,
            out IClanMember? killedEnemy)
        {
            capturedEnemy = null;
            killedEnemy = null;
            return $"{unit.Name} перебуває в таборі полонених і не може діяти.";
        }
    }

    /// <summary>
    /// Боєць вибув із битви назавжди (якщо не буде відновлений через Undo або Memento).
    /// </summary>
    public sealed class DeadUnitState : IUnitState
    {
        public static readonly DeadUnitState Instance = new();
        public UnitStateKind Kind => UnitStateKind.Dead;
        public string StateTag => " [💀 ПОЛЕГЛИЙ]";
        public bool CanAct => false;
        public double DamageMultiplier => 0.0;
        public int GetEffectiveDefense(IClanMember unit) => 0;

        public int HandleIncomingDamage(IClanMember unit, int rawDamage, bool captureInsteadOfKill, out bool wasCaptured, out bool wasKilled)
        {
            wasCaptured = false;
            wasKilled = false;
            return 0;
        }

        public string HandleTacticalBehavior(
            IClanMember unit,
            IReadOnlyList<IClanMember> opposingMembers,
            IReadOnlyList<PeacefulVillage> villages,
            int maxX,
            int maxY,
            bool captureMode,
            out IClanMember? capturedEnemy,
            out IClanMember? killedEnemy)
        {
            capturedEnemy = null;
            killedEnemy = null;
            return $"{unit.Name} поліг у бою.";
        }
    }

    /// <summary>
    /// Спільна базова реалізація для всіх типів бійців (Воїн, Ельф, Гном).
    /// State Context (IUnitState) та Memento Originator, а також систему рівнів (XP/Level) і рельєфу.
    /// </summary>
    public abstract class ClanMemberBase : IClanMember
    {
        private static int _globalCounter = 1;

        public string Id { get; protected set; }
        public string Name { get; protected set; }
        public ClanMemberType Type { get; }
        public IWeapon WeaponObject { get; protected set; }
        public IMovementStrategy MovementStrategy { get; protected set; }
        public AppearanceFlyweight FlyweightVisual { get; }

        public virtual string Weapon => WeaponObject.Name;
        public virtual string MovementType => MovementStrategy.Description;

        public int X { get; protected set; }
        public int Y { get; protected set; }

        public virtual string Color => IsEnemy ? "Темно-багряний" : "Стандартний";
        public virtual int Height => Type switch
        {
            ClanMemberType.Warrior => 182,
            ClanMemberType.Elf => 190,
            ClanMemberType.Dwarf => 142,
            _ => 175
        };
        public virtual string ClothingType => "Базове спорядження";

        // Система рівнів та досвіду (XP -> Level Up)
        public int Level { get; set; } = 1;
        public int Experience { get; set; } = 0;
        public int SpecialCooldown { get; set; } = 0;
        public int LastDamageTaken { get; set; } = 0;

        public virtual int MaxHealth
        {
            get
            {
                int baseHp = Type switch
                {
                    ClanMemberType.Warrior => 135,
                    ClanMemberType.Elf => 105,
                    ClanMemberType.Dwarf => 165,
                    _ => 120
                };
                return baseHp + (Level - 1) * 18;
            }
        }

        public int Health { get; set; }

        public virtual int Defense
        {
            get
            {
                int baseDef = Type switch
                {
                    ClanMemberType.Warrior => 10,
                    ClanMemberType.Elf => 6,
                    ClanMemberType.Dwarf => 14,
                    _ => 8
                };
                return baseDef + (Level - 1) * 2;
            }
        }

        public IUnitState CurrentState { get; private set; } = HealthyUnitState.Instance;

        public bool IsEnemy { get; set; }

        public bool IsDefending
        {
            get => CurrentState.Kind == UnitStateKind.Defending;
            set
            {
                if (value && IsAlive)
                    TransitionToState(DefendingUnitState.Instance);
                else if (!value && CurrentState.Kind == UnitStateKind.Defending)
                    EvaluateHealthState();
            }
        }

        public bool IsRetreating { get; set; }

        public bool IsCaptured
        {
            get => CurrentState.Kind == UnitStateKind.Captured;
            set
            {
                if (value)
                    TransitionToState(CapturedUnitState.Instance);
                else if (CurrentState.Kind == UnitStateKind.Captured)
                    EvaluateHealthState();
            }
        }

        public bool IsAlive => CurrentState.CanAct && Health > 0;

        public string LastActionLog { get; set; } = "Готовий до бою";
        public bool IsAttacking { get; set; }

        protected ClanMemberBase(
            string name,
            ClanMemberType type,
            IWeapon weapon,
            IMovementStrategy movementStrategy,
            int x = 0,
            int y = 0)
        {
            Id = $"{type.ToString()[0]}-{_globalCounter++:D3}";
            Name = name;
            Type = type;
            WeaponObject = weapon;
            MovementStrategy = movementStrategy;
            FlyweightVisual = AppearanceFlyweightFactory.GetFlyweight(type);
            X = x;
            Y = y;
            Health = MaxHealth;
            CurrentState = HealthyUnitState.Instance;
        }

        public void TransitionToState(IUnitState newState)
        {
            CurrentState = newState ?? HealthyUnitState.Instance;
        }

        public void EvaluateHealthState()
        {
            if (CurrentState.Kind == UnitStateKind.Captured)
                return;
            if (Health <= 0)
            {
                TransitionToState(DeadUnitState.Instance);
                return;
            }
            if (Health < MaxHealth * ActiveUnitStateBase.WoundedHealthRatio)
                TransitionToState(WoundedUnitState.Instance);
            else
                TransitionToState(HealthyUnitState.Instance);
        }

        public void SetCoordinates(int x, int y)
        {
            X = x;
            Y = y;
        }

        public void Heal(int amount)
        {
            if (!IsAlive) return;
            Health = Math.Min(MaxHealth, Health + Math.Max(0, amount));
            if (CurrentState.Kind == UnitStateKind.Wounded && Health >= MaxHealth * ActiveUnitStateBase.WoundedHealthRatio)
            {
                TransitionToState(HealthyUnitState.Instance);
            }
        }

        public void GainExperience(int xpAmount)
        {
            if (!IsAlive || xpAmount <= 0) return;
            Experience += xpAmount;
            while (Experience >= 100)
            {
                Experience -= 100;
                Level++;
                Health = Math.Min(MaxHealth, Health + 22);
                EvaluateHealthState();
            }
        }

        public int TakeDamage(int rawDamage, bool captureInsteadOfKill, out bool wasCaptured, out bool wasKilled)
        {
            return CurrentState.HandleIncomingDamage(this, rawDamage, captureInsteadOfKill, out wasCaptured, out wasKilled);
        }

        private int AdjustStepForTerrain(int desiredStep)
        {
            TerrainType currentTerrain = BattlefieldTerrain.GetTerrainAt(X, Y);
            if (currentTerrain == TerrainType.Mountain && Type != ClanMemberType.Dwarf)
                return 1;
            return desiredStep;
        }

        private (int ValidX, int ValidY) AvoidRiverWithoutBridge(int oldX, int oldY, int targetX, int targetY, int maxX)
        {
            if (BattlefieldTerrain.GetTerrainAt(targetX, targetY) == TerrainType.River)
            {
                // Автоматично зміщуємо рух до найближчого мосту через річку (X = 5, 11, 18)
                int[] bridges = { 5, 11, 18 };
                int nearestBridgeX = bridges.OrderBy(b => Math.Abs(b - oldX)).First();
                int stepX = Math.Clamp(nearestBridgeX - oldX, -1, 1);
                int newX = Math.Clamp(oldX + stepX, 0, maxX);
                if (BattlefieldTerrain.GetTerrainAt(newX, targetY) == TerrainType.Bridge)
                    return (newX, targetY);
                return (newX, oldY);
            }
            return (targetX, targetY);
        }

        public virtual string MoveForward(int maxX, int maxY)
        {
            if (!IsAlive) return $"{Name} не може рухатись ({CurrentState.StateTag}).";
            IsAttacking = false;
            IsRetreating = false;
            EvaluateHealthState();

            int dir = IsEnemy ? -1 : +1;
            var (rawX, rawY, log) = MovementStrategy.Move(Name, X, Y, dir, maxX, maxY);
            var (validX, validY) = AvoidRiverWithoutBridge(X, Y, rawX, rawY, maxX);
            X = validX;
            Y = validY;
            LastActionLog = log;
            return log;
        }

        public virtual string MoveBackward(int maxX, int maxY)
        {
            if (!IsAlive) return $"{Name} не може рухатись ({CurrentState.StateTag}).";
            IsAttacking = false;
            EvaluateHealthState();

            int dir = IsEnemy ? +1 : -1;
            var (rawX, rawY, log) = MovementStrategy.Move(Name, X, Y, dir, maxX, maxY);
            var (validX, validY) = AvoidRiverWithoutBridge(X, Y, rawX, rawY, maxX);
            X = validX;
            Y = validY;
            LastActionLog = log;
            return log;
        }

        public virtual string MoveLeft(int maxX, int maxY)
        {
            if (!IsAlive) return $"{Name} не може рухатись.";
            IsAttacking = false;
            EvaluateHealthState();
            int step = AdjustStepForTerrain(Math.Max(1, MovementStrategy.StepSize));
            int newX = Math.Clamp(X - step, 0, maxX);
            var (validX, validY) = AvoidRiverWithoutBridge(X, Y, newX, Y, maxX);
            string log = $"{Name} зміщується ВЛІВО: ({X}; {Y}) -> ({validX}; {validY})";
            X = validX;
            Y = validY;
            LastActionLog = log;
            return log;
        }

        public virtual string MoveRight(int maxX, int maxY)
        {
            if (!IsAlive) return $"{Name} не може рухатись.";
            IsAttacking = false;
            EvaluateHealthState();
            int step = AdjustStepForTerrain(Math.Max(1, MovementStrategy.StepSize));
            int newX = Math.Clamp(X + step, 0, maxX);
            var (validX, validY) = AvoidRiverWithoutBridge(X, Y, newX, Y, maxX);
            string log = $"{Name} зміщується ВПРАВО: ({X}; {Y}) -> ({validX}; {validY})";
            X = validX;
            Y = validY;
            LastActionLog = log;
            return log;
        }

        public virtual string EnterDefenseStance()
        {
            if (!IsAlive) return $"{Name} вибув із бою.";
            IsAttacking = false;
            IsRetreating = false;
            Heal(15);
            TransitionToState(DefendingUnitState.Instance);
            string log = $"🛡 {Name} переходить у стан DefendingState (броня x2, +15 HP -> {Health}/{MaxHealth} HP)";
            LastActionLog = log;
            return log;
        }

        public virtual string Retreat(int maxX, int maxY)
        {
            if (!IsAlive) return $"{Name} вибув із бою.";
            IsAttacking = false;
            IsRetreating = true;

            int retreatDir = IsEnemy ? +1 : -1;
            int step = Math.Max(2, MovementStrategy.StepSize + 1);
            int oldY = Y;
            int rawY = Math.Clamp(Y + retreatDir * step, 0, maxY);
            var (validX, validY) = AvoidRiverWithoutBridge(X, Y, X, rawY, maxX);
            X = validX;
            Y = validY;
            Heal(12);
            TransitionToState(DefendingUnitState.Instance);

            string log = $"🏳 {Name} здійснює ТАКТИЧНИЙ ВІДСТУП: Y {oldY} -> {Y} [({X}; {Y})], +12 HP ({Health}/{MaxHealth})";
            LastActionLog = log;
            return log;
        }

        public virtual string Fight()
        {
            if (!IsAlive) return $"{Name} не може битися.";
            IsAttacking = true;
            IsRetreating = false;
            string attackLog = WeaponObject.UseAttack(Name);
            LastActionLog = attackLog;
            return attackLog;
        }

        public virtual string PerformTacticalAction(
            IReadOnlyList<IClanMember> opposingMembers,
            IReadOnlyList<PeacefulVillage> villages,
            int maxX,
            int maxY,
            bool captureMode,
            out IClanMember? capturedEnemy,
            out IClanMember? killedEnemy)
        {
            return CurrentState.HandleTacticalBehavior(
                this, opposingMembers, villages, maxX, maxY, captureMode, out capturedEnemy, out killedEnemy);
        }

        public virtual string ExecuteStandardCombatOrMove(
            IReadOnlyList<IClanMember> opposingMembers,
            IReadOnlyList<PeacefulVillage> villages,
            int maxX,
            int maxY,
            bool captureMode,
            double stateDamageMultiplier,
            out IClanMember? capturedEnemy,
            out IClanMember? killedEnemy)
        {
            capturedEnemy = null;
            killedEnemy = null;

            var aliveEnemies = opposingMembers.Where(e => e.IsAlive).ToList();
            if (aliveEnemies.Count == 0)
                return $"{Name} святкує перемогу — ворогів не залишилось!";

            var nearestEnemy = aliveEnemies
                .OrderBy(e => Math.Abs(e.X - X) + Math.Abs(e.Y - Y))
                .ThenBy(e => e.Health)
                .First();

            int dist = Math.Max(Math.Abs(nearestEnemy.X - X), Math.Abs(nearestEnemy.Y - Y));
            TerrainType myTerrain = BattlefieldTerrain.GetTerrainAt(X, Y);
            int forestRangeBonus = (myTerrain == TerrainType.Forest && Type == ClanMemberType.Elf) ? 1 : 0;
            int effectiveRange = Math.Max(1, WeaponObject.Range + (Type == ClanMemberType.Elf ? 1 : 0) + forestRangeBonus);

            int levelDamageBonus = (Level - 1) * 5;

            if (dist <= effectiveRange)
            {
                IsAttacking = true;
                IsRetreating = false;
                EvaluateHealthState();

                int bonusDamage = (captureMode ? 0 : 8) + levelDamageBonus;
                if (ClanLeader.Instance.IsLeader(this))
                    bonusDamage += 10;

                int rawPower = (int)Math.Round((WeaponObject.BaseDamage + bonusDamage) * stateDamageMultiplier);
                int dealt = nearestEnemy.TakeDamage(rawPower, captureMode, out bool cap, out bool killed);
                GainExperience(cap || killed ? 60 : 30);

                if (cap) capturedEnemy = nearestEnemy;
                if (killed) killedEnemy = nearestEnemy;

                string statusSuffix = cap
                    ? $" -> ⛓ {nearestEnemy.Name} ВЗЯТО В ПОЛОН!"
                    : (killed ? $" -> 💀 {nearestEnemy.Name} ЗНИЩЕНО!" : $" (у {nearestEnemy.Name} залишилось {nearestEnemy.Health}/{nearestEnemy.MaxHealth} HP)");

                string actionText = $"⚔ {Name} [Рів.{Level}] ({X};{Y}) атакує {nearestEnemy.Name} ({nearestEnemy.X};{nearestEnemy.Y}) на -{dealt} HP{statusSuffix}";
                LastActionLog = actionText;
                return actionText;
            }

            var targetAssignmentVillage = villages
                .Where(v => (IsEnemy && v.Allegiance != VillageAllegiance.EnemyClan) || (!IsEnemy && v.Allegiance != VillageAllegiance.PlayerClan))
                .OrderBy(v => Math.Abs(v.X - X) + Math.Abs(v.Y - Y))
                .FirstOrDefault();

            int targetX = nearestEnemy.X;
            int targetY = nearestEnemy.Y;
            string destinationLabel = $"ворога {nearestEnemy.Name}";

            if (targetAssignmentVillage != null)
            {
                int distToVillage = Math.Abs(targetAssignmentVillage.X - X) + Math.Abs(targetAssignmentVillage.Y - Y);
                int distToEnemy = Math.Abs(nearestEnemy.X - X) + Math.Abs(nearestEnemy.Y - Y);
                if (distToVillage + 2 < distToEnemy)
                {
                    targetX = targetAssignmentVillage.X;
                    targetY = targetAssignmentVillage.Y;
                    destinationLabel = $"мирного села «{targetAssignmentVillage.Name}»";
                }
            }

            int step = AdjustStepForTerrain(Math.Max(1, MovementStrategy.StepSize));
            int dx = Math.Clamp(targetX - X, -step, step);
            int dy = Math.Clamp(targetY - Y, -step, step);

            int oldX = X, oldY = Y;
            int rawNewX = Math.Clamp(X + dx, 0, maxX);
            int rawNewY = Math.Clamp(Y + dy, 0, maxY);
            var (validX, validY) = AvoidRiverWithoutBridge(oldX, oldY, rawNewX, rawNewY, maxX);
            X = validX;
            Y = validY;
            IsRetreating = false;
            EvaluateHealthState();

            int newDistToEnemy = Math.Max(Math.Abs(nearestEnemy.X - X), Math.Abs(nearestEnemy.Y - Y));
            if (newDistToEnemy <= effectiveRange)
            {
                IsAttacking = true;
                int rawPower = (int)Math.Round((WeaponObject.BaseDamage + levelDamageBonus) * stateDamageMultiplier);
                int dealt = nearestEnemy.TakeDamage(rawPower, captureMode, out bool cap, out bool killed);
                GainExperience(cap || killed ? 60 : 30);

                if (cap) capturedEnemy = nearestEnemy;
                if (killed) killedEnemy = nearestEnemy;

                string outcome = cap ? $" і бере {nearestEnemy.Name} У ПОЛОН ⛓!" : (killed ? $" і ЗНИЩУЄ {nearestEnemy.Name} 💀!" : $" та наносить -{dealt} HP!");
                string chargeLog = $"⚡ {Name} [Рів.{Level}] зближується ({oldX};{oldY})->({X};{Y}) та з ходу атакує {nearestEnemy.Name}{outcome}";
                LastActionLog = chargeLog;
                return chargeLog;
            }

            IsAttacking = false;
            string moveLog = $"➡ {Name} [Рів.{Level}] маневрує ({oldX};{oldY}) -> ({X};{Y}) у напрямку {destinationLabel}";
            LastActionLog = moveLog;
            return moveLog;
        }

        public virtual void RestoreFromSnapshot(
            int x,
            int y,
            int health,
            int level,
            int experience,
            UnitStateKind stateKind,
            bool isEnemy,
            string lastActionLog)
        {
            X = x;
            Y = y;
            Level = Math.Max(1, level);
            Experience = Math.Max(0, experience);
            Health = Math.Clamp(health, 0, MaxHealth);
            IsEnemy = isEnemy;
            IsAttacking = false;
            IsRetreating = false;
            LastDamageTaken = 0;
            LastActionLog = lastActionLog;

            TransitionToState(stateKind switch
            {
                UnitStateKind.Wounded => WoundedUnitState.Instance,
                UnitStateKind.Defending => DefendingUnitState.Instance,
                UnitStateKind.Captured => CapturedUnitState.Instance,
                UnitStateKind.Dead => DeadUnitState.Instance,
                _ => HealthyUnitState.Instance
            });
        }

        public virtual string Describe()
        {
            string terrainInfo = BattlefieldTerrain.GetTerrainName(BattlefieldTerrain.GetTerrainAt(X, Y));
            return $"[{Id}] {Name} ({FlyweightVisual.RaceTitle}, Рів.{Level}, XP:{Experience}/100) | HP: {Health}/{MaxHealth} | Захист: {CurrentState.GetEffectiveDefense(this)} | Коорд: ({X}; {Y}) [{terrainInfo}] | Зброя: {Weapon} | Колір: {Color}, Зріст: {Height} см, Одяг: {ClothingType}{CurrentState.StateTag}";
        }

        public virtual string GetDetails(int indentLevel = 0)
        {
            string indent = new string(' ', indentLevel * 2);
            return $"{indent}• {Describe()}";
        }

        public virtual string Render(IRenderer renderer)
        {
            bool isLeader = ClanLeader.Instance.IsLeader(this);
            return renderer.RenderPlayer(this, isLeader);
        }

        public void Add(IClanComponent component) =>
            throw new NotSupportedException("Гравець (Leaf) не може містити дочірніх компонентів у патерні Composite.");

        public void Remove(IClanComponent component) =>
            throw new NotSupportedException("Гравець (Leaf) не може містити дочірніх компонентів у патерні Composite.");

        public IReadOnlyList<IClanComponent> GetChildren() => Array.Empty<IClanComponent>();

        public abstract IClanMember Clone(string newName, int x = 0, int y = 0);
        public IClanMember Clone(string newName) => Clone(newName, X, Y);
        public object Clone() => Clone($"{Name}_Copy", X, Y);
    }
}

using System;
using System.Collections.Generic;
using ClanBattleLab1.Models;
using ClanBattleLab1.Models.Movement;
using ClanBattleLab1.Models.Weapons;
using ClanBattleLab1.Structural.Bridge;
using ClanBattleLab1.Structural.Composite;
using ClanBattleLab1.Structural.Flyweight;

namespace ClanBattleLab1.Structural.Decorator
{
    /// <summary>
    /// [ Патерн Decorator (Декоратор) — роль: Base Decorator]
    /// Обгортає гравця (IClanMember), динамічно модифікуючи його індивідуальні риси (Колір, Зріст, Одяг/Броню),
    /// посилюючи бойові характеристики (+6 захисту) та прозоро делегуючи стани і знімки Memento.
    /// </summary>
    public abstract class PlayerDecorator : IClanMember
    {
        protected readonly IClanMember WrappedPlayer;

        protected PlayerDecorator(IClanMember wrappedPlayer)
        {
            WrappedPlayer = wrappedPlayer ?? throw new ArgumentNullException(nameof(wrappedPlayer));
        }

        public IClanMember InnerPlayer => WrappedPlayer;

        public virtual string Id => WrappedPlayer.Id;
        public virtual string Name => WrappedPlayer.Name;
        public virtual ClanMemberType Type => WrappedPlayer.Type;
        public virtual IWeapon WeaponObject => WrappedPlayer.WeaponObject;
        public virtual string Weapon => WrappedPlayer.Weapon;
        public virtual IMovementStrategy MovementStrategy => WrappedPlayer.MovementStrategy;
        public virtual string MovementType => WrappedPlayer.MovementType;
        public virtual AppearanceFlyweight FlyweightVisual => WrappedPlayer.FlyweightVisual;

        public virtual int X => WrappedPlayer.X;
        public virtual int Y => WrappedPlayer.Y;

        public virtual string Color => WrappedPlayer.Color;
        public virtual int Height => WrappedPlayer.Height;
        public virtual string ClothingType => WrappedPlayer.ClothingType;

        public virtual int Level
        {
            get => WrappedPlayer.Level;
            set => WrappedPlayer.Level = value;
        }

        public virtual int Experience
        {
            get => WrappedPlayer.Experience;
            set => WrappedPlayer.Experience = value;
        }

        public virtual int MaxHealth => WrappedPlayer.MaxHealth;

        public virtual int Health
        {
            get => WrappedPlayer.Health;
            set => WrappedPlayer.Health = value;
        }

        public virtual int Defense => WrappedPlayer.Defense;

        public virtual int SpecialCooldown
        {
            get => WrappedPlayer.SpecialCooldown;
            set => WrappedPlayer.SpecialCooldown = value;
        }

        public virtual int LastDamageTaken
        {
            get => WrappedPlayer.LastDamageTaken;
            set => WrappedPlayer.LastDamageTaken = value;
        }

        public virtual IUnitState CurrentState => WrappedPlayer.CurrentState;
        public virtual void TransitionToState(IUnitState newState) => WrappedPlayer.TransitionToState(newState);
        public virtual void EvaluateHealthState() => WrappedPlayer.EvaluateHealthState();

        public virtual bool IsEnemy
        {
            get => WrappedPlayer.IsEnemy;
            set => WrappedPlayer.IsEnemy = value;
        }

        public virtual bool IsDefending
        {
            get => WrappedPlayer.IsDefending;
            set => WrappedPlayer.IsDefending = value;
        }

        public virtual bool IsRetreating
        {
            get => WrappedPlayer.IsRetreating;
            set => WrappedPlayer.IsRetreating = value;
        }

        public virtual bool IsCaptured
        {
            get => WrappedPlayer.IsCaptured;
            set => WrappedPlayer.IsCaptured = value;
        }

        public virtual bool IsAlive => WrappedPlayer.IsAlive;

        public virtual string LastActionLog
        {
            get => WrappedPlayer.LastActionLog;
            set => WrappedPlayer.LastActionLog = value;
        }

        public virtual bool IsAttacking
        {
            get => WrappedPlayer.IsAttacking;
            set => WrappedPlayer.IsAttacking = value;
        }

        public virtual void SetCoordinates(int x, int y) => WrappedPlayer.SetCoordinates(x, y);
        public virtual void Heal(int amount) => WrappedPlayer.Heal(amount);
        public virtual void GainExperience(int xpAmount) => WrappedPlayer.GainExperience(xpAmount);

        public virtual int TakeDamage(int rawDamage, bool captureInsteadOfKill, out bool wasCaptured, out bool wasKilled) =>
            CurrentState.HandleIncomingDamage(this, rawDamage, captureInsteadOfKill, out wasCaptured, out wasKilled);

        public virtual string MoveForward(int maxX, int maxY) => WrappedPlayer.MoveForward(maxX, maxY);
        public virtual string MoveBackward(int maxX, int maxY) => WrappedPlayer.MoveBackward(maxX, maxY);
        public virtual string MoveLeft(int maxX, int maxY) => WrappedPlayer.MoveLeft(maxX, maxY);
        public virtual string MoveRight(int maxX, int maxY) => WrappedPlayer.MoveRight(maxX, maxY);
        public virtual string EnterDefenseStance() => WrappedPlayer.EnterDefenseStance();
        public virtual string Retreat(int maxX, int maxY) => WrappedPlayer.Retreat(maxX, maxY);
        public virtual string Fight() => WrappedPlayer.Fight();

        public virtual string PerformTacticalAction(
            IReadOnlyList<IClanMember> opposingMembers,
            IReadOnlyList<PeacefulVillage> villages,
            int maxX,
            int maxY,
            bool captureMode,
            out IClanMember? capturedEnemy,
            out IClanMember? killedEnemy) =>
            CurrentState.HandleTacticalBehavior(this, opposingMembers, villages, maxX, maxY, captureMode, out capturedEnemy, out killedEnemy);

        public virtual string ExecuteStandardCombatOrMove(
            IReadOnlyList<IClanMember> opposingMembers,
            IReadOnlyList<PeacefulVillage> villages,
            int maxX,
            int maxY,
            bool captureMode,
            double stateDamageMultiplier,
            out IClanMember? capturedEnemy,
            out IClanMember? killedEnemy) =>
            WrappedPlayer.ExecuteStandardCombatOrMove(opposingMembers, villages, maxX, maxY, captureMode, stateDamageMultiplier, out capturedEnemy, out killedEnemy);

        public virtual void RestoreFromSnapshot(
            int x,
            int y,
            int health,
            int level,
            int experience,
            UnitStateKind stateKind,
            bool isEnemy,
            string lastActionLog) =>
            WrappedPlayer.RestoreFromSnapshot(x, y, health, level, experience, stateKind, isEnemy, lastActionLog);

        public virtual string Describe()
        {
            return $"[{Id}] {Name} ({FlyweightVisual.RaceTitle}, Рів.{Level}, XP:{Experience}/100) | HP: {Health}/{MaxHealth} | Захист: {CurrentState.GetEffectiveDefense(this)} | Коорд: ({X}; {Y}) | Зброя: {Weapon} | ★ Риси [Колір: {Color}, Зріст: {Height} см, Одяг: {ClothingType}]{CurrentState.StateTag}";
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

        public void Add(IClanComponent component) => WrappedPlayer.Add(component);
        public void Remove(IClanComponent component) => WrappedPlayer.Remove(component);
        public IReadOnlyList<IClanComponent> GetChildren() => WrappedPlayer.GetChildren();

        public abstract IClanMember Clone(string newName, int x = 0, int y = 0);
        public IClanMember Clone(string newName) => Clone(newName, X, Y);
        public object Clone() => Clone($"{Name}_Copy", X, Y);
    }

    public class AppearanceDecorator : PlayerDecorator
    {
        private readonly string _customColor;
        private readonly int _customHeight;

        public AppearanceDecorator(IClanMember wrappedPlayer, string customColor, int customHeight)
            : base(wrappedPlayer)
        {
            _customColor = string.IsNullOrWhiteSpace(customColor) ? wrappedPlayer.Color : customColor;
            _customHeight = customHeight > 0 ? customHeight : wrappedPlayer.Height;
        }

        public override string Color => _customColor;
        public override int Height => _customHeight;

        public override IClanMember Clone(string newName, int x = 0, int y = 0) =>
            new AppearanceDecorator(WrappedPlayer.Clone(newName, x, y), _customColor, _customHeight);
    }

    public class ClothingDecorator : PlayerDecorator
    {
        private readonly string _clothingType;

        public ClothingDecorator(IClanMember wrappedPlayer, string clothingType)
            : base(wrappedPlayer)
        {
            _clothingType = string.IsNullOrWhiteSpace(clothingType) ? wrappedPlayer.ClothingType : clothingType;
        }

        public override string ClothingType => _clothingType;
        public override int Defense => WrappedPlayer.Defense + 6; // Додаткова броня від обладунків!

        public override IClanMember Clone(string newName, int x = 0, int y = 0) =>
            new ClothingDecorator(WrappedPlayer.Clone(newName, x, y), _clothingType);
    }

    public class ColorDecorator : PlayerDecorator
    {
        private readonly string _color;

        public ColorDecorator(IClanMember wrappedPlayer, string color)
            : base(wrappedPlayer)
        {
            _color = color;
        }

        public override string Color => _color;

        public override IClanMember Clone(string newName, int x = 0, int y = 0) =>
            new ColorDecorator(WrappedPlayer.Clone(newName, x, y), _color);
    }

    public class HeightDecorator : PlayerDecorator
    {
        private readonly int _height;

        public HeightDecorator(IClanMember wrappedPlayer, int height)
            : base(wrappedPlayer)
        {
            _height = height;
        }

        public override int Height => _height;

        public override IClanMember Clone(string newName, int x = 0, int y = 0) =>
            new HeightDecorator(WrappedPlayer.Clone(newName, x, y), _height);
    }
}

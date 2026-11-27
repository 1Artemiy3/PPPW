using ClanBattleLab1.Models;
using ClanBattleLab1.Models.Movement;
using ClanBattleLab1.Models.Weapons;

namespace ClanBattleLab1.Generation
{
    /// <summary>
    /// Створює сімейство взаємопов'язаних об'єктів для відповідної раси:
    /// 1) Базового бійця (IClanMember),
    /// 2) Специфічну зброю (IWeapon),
    /// 3) Специфічний спосіб пересування (IMovementStrategy).
    /// </summary>
    public interface ICharacterFactory
    {
        ClanMemberType RaceType { get; }
        IWeapon CreateWeapon();
        IMovementStrategy CreateMovementStrategy();
        IClanMember CreateCharacter(string name, int x = 0, int y = 0);
    }

    /// <summary>
    /// [Abstract Factory — ConcreteFactory 1 (Фабрика Воїнів)]
    /// </summary>
    public class WarriorFactory : ICharacterFactory
    {
        public ClanMemberType RaceType => ClanMemberType.Warrior;

        public IWeapon CreateWeapon() => new SwordWeapon();

        public IMovementStrategy CreateMovementStrategy() => new FootRunMovement();

        public IClanMember CreateCharacter(string name, int x = 0, int y = 0) =>
            new Warrior(name, CreateWeapon(), CreateMovementStrategy(), x, y);
    }

    /// <summary>
    /// [Abstract Factory — ConcreteFactory 2 (Фабрика Ельфів)]
    /// </summary>
    public class ElfFactory : ICharacterFactory
    {
        public ClanMemberType RaceType => ClanMemberType.Elf;

        public IWeapon CreateWeapon() => new BowWeapon();

        public IMovementStrategy CreateMovementStrategy() => new TreeJumpMovement();

        public IClanMember CreateCharacter(string name, int x = 0, int y = 0) =>
            new Elf(name, CreateWeapon(), CreateMovementStrategy(), x, y);
    }

    /// <summary>
    /// [Abstract Factory — ConcreteFactory 3 (Фабрика Гномів)]
    /// </summary>
    public class DwarfFactory : ICharacterFactory
    {
        public ClanMemberType RaceType => ClanMemberType.Dwarf;

        public IWeapon CreateWeapon() => new BattleAxeWeapon();

        public IMovementStrategy CreateMovementStrategy() => new HeavyMarchMovement();

        public IClanMember CreateCharacter(string name, int x = 0, int y = 0) =>
            new Dwarf(name, CreateWeapon(), CreateMovementStrategy(), x, y);
    }
}

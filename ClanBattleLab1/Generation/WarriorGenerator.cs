using ClanBattleLab1.Models;

namespace ClanBattleLab1.Generation
{
    /// <summary>
    /// Генератор гравців типу «Воїн» (Factory + Prototype)
    /// </summary>
    public class WarriorGenerator : ClanMemberGeneratorBase
    {
        public override ClanMemberType Type => ClanMemberType.Warrior;
        public override ICharacterFactory CharacterFactory { get; } = new WarriorFactory();
        protected override string NamePrefix => "Воїн";
    }

    /// <summary>
    /// Генератор гравців типу «Ельф» (Factory + Prototype)
    /// </summary>
    public class ElfGenerator : ClanMemberGeneratorBase
    {
        public override ClanMemberType Type => ClanMemberType.Elf;
        public override ICharacterFactory CharacterFactory { get; } = new ElfFactory();
        protected override string NamePrefix => "Ельф";
    }

    /// <summary>
    /// Генератор гравців типу «Гном» (Factory + Prototype)
    /// </summary>
    public class DwarfGenerator : ClanMemberGeneratorBase
    {
        public override ClanMemberType Type => ClanMemberType.Dwarf;
        public override ICharacterFactory CharacterFactory { get; } = new DwarfFactory();
        protected override string NamePrefix => "Гном";
    }
}

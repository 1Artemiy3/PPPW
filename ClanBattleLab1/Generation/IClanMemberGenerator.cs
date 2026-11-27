using ClanBattleLab1.Models;

namespace ClanBattleLab1.Generation
{
    /// <summary>
    /// Відповідає за створення одного гравця конкретного типу з використанням Factory + Prototype.
    /// </summary>
    public interface IClanMemberGenerator
    {
        ClanMemberType Type { get; }
        ICharacterFactory CharacterFactory { get; }
        IClanMember Generate(int indexInSquad, int x = 0, int y = 0);
    }
}

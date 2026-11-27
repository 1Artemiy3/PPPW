using ClanBattleLab1.Models.Movement;
using ClanBattleLab1.Models.Weapons;

namespace ClanBattleLab1.Models
{
    /// <summary>
    /// Ельф — стріляє з магічного лука, пересувається стрибками по деревах / левітацією.
    /// </summary>
    public class Elf : ClanMemberBase
    {
        public Elf(string name, IWeapon? weapon = null, IMovementStrategy? movement = null, int x = 0, int y = 0)
            : base(name, ClanMemberType.Elf, weapon ?? new BowWeapon(), movement ?? new TreeJumpMovement(), x, y)
        {
        }

        public override IClanMember Clone(string newName, int x = 0, int y = 0)
        {
            return new Elf(newName, WeaponObject.CloneWeapon(), MovementStrategy.CloneStrategy(), x, y);
        }
    }
}

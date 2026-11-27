using ClanBattleLab1.Models.Movement;
using ClanBattleLab1.Models.Weapons;

namespace ClanBattleLab1.Models
{
    /// <summary>
    /// Гном — б'ється бойовою рунічною сокирою-молотом, пересувається підземним ходом / важким маршем.
    /// </summary>
    public class Dwarf : ClanMemberBase
    {
        public Dwarf(string name, IWeapon? weapon = null, IMovementStrategy? movement = null, int x = 0, int y = 0)
            : base(name, ClanMemberType.Dwarf, weapon ?? new BattleAxeWeapon(), movement ?? new HeavyMarchMovement(), x, y)
        {
        }

        public override IClanMember Clone(string newName, int x = 0, int y = 0)
        {
            return new Dwarf(newName, WeaponObject.CloneWeapon(), MovementStrategy.CloneStrategy(), x, y);
        }
    }
}

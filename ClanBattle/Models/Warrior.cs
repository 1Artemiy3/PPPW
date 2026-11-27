using ClanBattle.Models.Movement;
using ClanBattle.Models.Weapons;

namespace ClanBattle.Models
{
    /// <summary>
    /// Воїн — б'ється дворучним мечем, пересувається пішки (стройовим марш-кидком).
    /// </summary>
    public class Warrior : ClanMemberBase
    {
        public Warrior(string name, IWeapon? weapon = null, IMovementStrategy? movement = null, int x = 0, int y = 0)
            : base(name, ClanMemberType.Warrior, weapon ?? new SwordWeapon(), movement ?? new FootRunMovement(), x, y)
        {
        }

        public override IClanMember Clone(string newName, int x = 0, int y = 0)
        {
            // Глибоке клонування об'єкта зброї та стратегії пересування
            return new Warrior(newName, WeaponObject.CloneWeapon(), MovementStrategy.CloneStrategy(), x, y);
        }
    }
}

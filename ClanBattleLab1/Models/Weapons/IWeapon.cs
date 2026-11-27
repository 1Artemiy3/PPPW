namespace ClanBattleLab1.Models.Weapons
{
    /// <summary>
    /// Інтерфейс зброї гравця клану. Використовується фабриками під час створення
    /// бійців та застосовується під час виконання команди «Битися».
    /// </summary>
    public interface IWeapon
    {
        string Name { get; }
        int BaseDamage { get; }
        int Range { get; }
        string IconAsset { get; }
        string UseAttack(string attackerName);
        IWeapon CloneWeapon();
    }

    /// <summary>
    /// Дворучний лицарський меч для загону Воїнів.
    /// </summary>
    public class SwordWeapon : IWeapon
    {
        public string Name => "Дворучний меч";
        public int BaseDamage => 35;
        public int Range => 1;
        public string IconAsset => "Assets/WeaponSword.png";

        public string UseAttack(string attackerName) =>
            $"{attackerName} наносить розсікаючий удар зброєю «{Name}» (шкода: {BaseDamage}, дистанція: {Range} кл.)!";

        public IWeapon CloneWeapon() => new SwordWeapon();
    }

    /// <summary>
    /// Ельфійський магічний лук для загону Ельфів.
    /// </summary>
    public class BowWeapon : IWeapon
    {
        public string Name => "Магічний лук Духа Лісу";
        public int BaseDamage => 28;
        public int Range => 4;
        public string IconAsset => "Assets/WeaponBow.png";

        public string UseAttack(string attackerName) =>
            $"{attackerName} випускає залп смарагдових стріл із «{Name}» (шкода: {BaseDamage}, дистанція: {Range} кл.)!";

        public IWeapon CloneWeapon() => new BowWeapon();
    }

    /// <summary>
    /// Бойова рунічна сокира-молот для загону Гномів.
    /// </summary>
    public class BattleAxeWeapon : IWeapon
    {
        public string Name => "Бойова рунічна сокира-молот";
        public int BaseDamage => 45;
        public int Range => 1;
        public string IconAsset => "Assets/WeaponAxe.png";

        public string UseAttack(string attackerName) =>
            $"{attackerName} обрушує землетрусний удар «{Name}» (шкода: {BaseDamage}, бронебійність: висока)!";

        public IWeapon CloneWeapon() => new BattleAxeWeapon();
    }
}

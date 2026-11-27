using ClanBattleLab1.Models;

namespace ClanBattleLab1.Repository
{
    public interface IClanRepository
    {
        void Save(Clan clan);
        Clan? GetLast();
    }

    /// <summary>
    /// Зберігає поточний сформований клан у пам'яті.
    /// </summary>
    public class InMemoryClanRepository : IClanRepository
    {
        private Clan? _lastSavedClan;

        public void Save(Clan clan) => _lastSavedClan = clan;

        public Clan? GetLast() => _lastSavedClan;
    }
}

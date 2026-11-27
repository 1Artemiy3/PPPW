using System;
using System.Collections.Generic;
using ClanBattleLab1.Models;

namespace ClanBattleLab1.Generation
{
    /// <summary>
    /// Відповідає за вибір Глави клану серед усіх створених гравців.
    /// </summary>
    public interface ILeaderSelector
    {
        IClanMember SelectLeader(IReadOnlyList<IClanMember> allMembers);
    }

    public class RandomLeaderSelector : ILeaderSelector
    {
        private readonly Random _random;

        public RandomLeaderSelector(Random? random = null)
        {
            _random = random ?? new Random();
        }

        public IClanMember SelectLeader(IReadOnlyList<IClanMember> allMembers)
        {
            if (allMembers.Count == 0)
                throw new InvalidOperationException("Неможливо обрати главу клану: клан порожній.");

            int index = _random.Next(0, allMembers.Count);
            IClanMember chosen = allMembers[index];

            // Ініціалізуємо Singleton ClanLeader обраним гравцем
            ClanLeader.Instance.SetLeader(chosen);
            return chosen;
        }
    }
}

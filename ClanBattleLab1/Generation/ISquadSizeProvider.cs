using System;
using System.Collections.Generic;
using ClanBattleLab1.Models;

namespace ClanBattleLab1.Generation
{
    /// <summary>
    /// Джерело даних про кількість гравців у загоні.
    /// </summary>
    public interface ISquadSizeProvider
    {
        int GetSize(ClanMemberType type);
    }

    /// <summary>
    /// Визначає кількість гравців у загоні випадковим чином у межах [MinSize; MaxSize] (напр. від 3 до 7).
    /// </summary>
    public class RandomSquadSizeProvider : ISquadSizeProvider
    {
        private readonly Random _random;
        private readonly int _minSize;
        private readonly int _maxSize;

        public RandomSquadSizeProvider(int minSize = 3, int maxSize = 7, Random? random = null)
        {
            if (minSize < 1 || maxSize < minSize)
                throw new ArgumentException("Некоректні межі розміру загону.");

            _minSize = minSize;
            _maxSize = maxSize;
            _random = random ?? new Random();
        }

        public int GetSize(ClanMemberType type) => _random.Next(_minSize, _maxSize + 1);
    }

    /// <summary>
    /// Альтернативна реалізація ISquadSizeProvider — фіксована кількість бійців (принцип L).
    /// </summary>
    public class FixedSquadSizeProvider : ISquadSizeProvider
    {
        private readonly IReadOnlyDictionary<ClanMemberType, int> _sizes;
        private readonly int _defaultSize;

        public FixedSquadSizeProvider(IReadOnlyDictionary<ClanMemberType, int> sizes, int defaultSize = 5)
        {
            _sizes = sizes;
            _defaultSize = defaultSize;
        }

        public int GetSize(ClanMemberType type) =>
            _sizes.TryGetValue(type, out var size) ? size : _defaultSize;
    }
}

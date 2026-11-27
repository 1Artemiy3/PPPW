using System;
using ClanBattleLab1.Models;

namespace ClanBattleLab1.Generation
{
    /// <summary>
    /// Відповідає за генерацію координат загонів та бійців на розширеній сітці поля бою (24 x 14).
    /// </summary>
    public interface ISquadPositionGenerator
    {
        int FrontWidth { get; }
        int FrontDepth { get; }
        SquadPosition GeneratePosition(ClanMemberType type, int squadIndex, bool isEnemy = false);
        SquadPosition GenerateMemberPosition(SquadPosition squadBasePosition, int memberIndex, int totalMembers);
    }

    public class RandomSquadPositionGenerator : ISquadPositionGenerator
    {
        private readonly Random _random;

        public int FrontWidth { get; }
        public int FrontDepth { get; }

        public RandomSquadPositionGenerator(int frontWidth = 23, int frontDepth = 13, Random? random = null)
        {
            FrontWidth = frontWidth;
            FrontDepth = frontDepth;
            _random = random ?? new Random();
        }

        public SquadPosition GeneratePosition(ClanMemberType type, int squadIndex, bool isEnemy = false)
        {
            int sectorWidth = Math.Max(4, FrontWidth / 3);
            int minX = Math.Clamp(squadIndex * sectorWidth + 2, 1, FrontWidth - 3);
            int maxX = Math.Clamp((squadIndex + 1) * sectorWidth - 2, minX + 1, FrontWidth - 1);

            int x = _random.Next(minX, maxX + 1);
            // Гравець розташовується у південній частині карти (Y: 1..3), ворог — у північній (Y: FrontDepth-3..FrontDepth-1)
            int y = isEnemy
                ? _random.Next(Math.Max(6, FrontDepth - 3), FrontDepth)
                : _random.Next(1, Math.Min(4, FrontDepth / 2));

            return new SquadPosition(x, y);
        }

        public SquadPosition GenerateMemberPosition(SquadPosition squadBasePosition, int memberIndex, int totalMembers)
        {
            int offsetX = (memberIndex % 3) - 1 + _random.Next(-1, 2);
            int offsetY = (memberIndex / 3) - 1;

            int x = Math.Clamp(squadBasePosition.X + offsetX, 0, FrontWidth);
            int y = Math.Clamp(squadBasePosition.Y + offsetY, 0, FrontDepth);
            return new SquadPosition(x, y);
        }
    }
}

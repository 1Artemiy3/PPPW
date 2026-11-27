using System;

namespace ClanBattleLab1.Models
{
    /// <summary>
    /// Координата розташування загону або бійця на фронті клану.
    /// X — позиція вздовж фронту (горизонталь), Y — глибина висування вперед (вертикаль).
    /// </summary>
    public readonly struct SquadPosition
    {
        public int X { get; }
        public int Y { get; }

        public SquadPosition(int x, int y)
        {
            X = x;
            Y = y;
        }

        public SquadPosition ClampMove(int deltaX, int deltaY, int maxX, int maxY)
        {
            int newX = Math.Clamp(X + deltaX, 0, maxX);
            int newY = Math.Clamp(Y + deltaY, 0, maxY);
            return new SquadPosition(newX, newY);
        }

        public override string ToString() => $"({X}; {Y})";
    }
}

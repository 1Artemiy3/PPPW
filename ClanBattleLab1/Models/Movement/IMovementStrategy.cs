using System;

namespace ClanBattleLab1.Models.Movement
{
    /// <summary>
    /// Визначає специфічний спосіб пересування кожного типу бійців та крок зміни координат.
    /// </summary>
    public interface IMovementStrategy
    {
        string Description { get; }
        int StepSize { get; }
        (int NewX, int NewY, string LogMessage) Move(string memberName, int currentX, int currentY, int direction, int maxX, int maxY);
        IMovementStrategy CloneStrategy();
    }

    /// <summary>
    /// Пересування Воїна: пішки / швидкий стройовий марш-кидок (крок 1 клітинка по глибині фронту Y).
    /// </summary>
    public class FootRunMovement : IMovementStrategy
    {
        public string Description => "пішки (стройовий марш-кидок)";
        public int StepSize => 1;

        public (int NewX, int NewY, string LogMessage) Move(string memberName, int currentX, int currentY, int direction, int maxX, int maxY)
        {
            int targetY = Math.Clamp(currentY + direction * StepSize, 0, maxY);
            string dirText = direction > 0 ? "ВПЕРЕД" : "НАЗАД";
            return (currentX, targetY, $"{memberName} рухається {dirText} ({Description}): Y {currentY} -> {targetY} [координати ({currentX}; {targetY})]");
        }

        public IMovementStrategy CloneStrategy() => new FootRunMovement();
    }

    /// <summary>
    /// Пересування Ельфа: стрибки по деревах / стрімка левітація (крок 2 клітинки по Y або маневр по X).
    /// </summary>
    public class TreeJumpMovement : IMovementStrategy
    {
        public string Description => "стрибки по деревах / левітація";
        public int StepSize => 2;

        public (int NewX, int NewY, string LogMessage) Move(string memberName, int currentX, int currentY, int direction, int maxX, int maxY)
        {
            int targetY = Math.Clamp(currentY + direction * StepSize, 0, maxY);
            int targetX = Math.Clamp(currentX + direction, 0, maxX);
            string dirText = direction > 0 ? "ВПЕРЕД" : "НАЗАД";
            return (targetX, targetY, $"{memberName} здійснює маневр {dirText} ({Description}, крок {StepSize}): ({currentX}; {currentY}) -> ({targetX}; {targetY})");
        }

        public IMovementStrategy CloneStrategy() => new TreeJumpMovement();
    }

    /// <summary>
    /// Пересування Гнома: підземний хід / важкий броньований марш (крок 1 клітинка по Y).
    /// </summary>
    public class HeavyMarchMovement : IMovementStrategy
    {
        public string Description => "підземний хід / важкий марш";
        public int StepSize => 1;

        public (int NewX, int NewY, string LogMessage) Move(string memberName, int currentX, int currentY, int direction, int maxX, int maxY)
        {
            int targetY = Math.Clamp(currentY + direction * StepSize, 0, maxY);
            string dirText = direction > 0 ? "ВПЕРЕД" : "НАЗАД";
            return (currentX, targetY, $"{memberName} просувається {dirText} ({Description}): Y {currentY} -> {targetY} [координати ({currentX}; {targetY})]");
        }

        public IMovementStrategy CloneStrategy() => new HeavyMarchMovement();
    }
}

using System;
using System.Text;
using ClanBattleLab1.Behavioral;
using ClanBattleLab1.Behavioral.ChainOfResponsibility;

namespace ClanBattleLab1.Models
{
    /// <summary>
    /// Патерн Singleton (Одинак) — Клас Глави клану (ClanLeader).
    /// Гарантує, що у клану є лише один лідер, який ініціалізується випадковим гравцем
    /// зі складу клану і надає глобальну точку доступу до себе (ClanLeader.Instance).
    /// </summary>
    public sealed class ClanLeader
    {
        private static readonly Lazy<ClanLeader> _instance = new(() => new ClanLeader());

        /// <summary>Глобальна точка доступу до єдиного екземпляра Глави клану.</summary>
        public static ClanLeader Instance => _instance.Value;

        private ClanLeader()
        {
        }

        private IClanMember? _currentLeader;
        public DateTime AppointedAt { get; private set; }
        public int CommandsIssuedCount { get; private set; }

        /// <summary>Поточний глава — посилання на обраного гравця з поточного клану.</summary>
        public IClanMember? CurrentLeader => _currentLeader;

        /// <summary>Призначити або оновити главу клану (наприклад, при генерації чи обгортанні декоратором).</summary>
        public void SetLeader(IClanMember leader)
        {
            _currentLeader = leader ?? throw new ArgumentNullException(nameof(leader));
            AppointedAt = DateTime.Now;
        }

        /// <summary>Перевіряє, чи є вказаний боєць (або його декорована обгортка) поточним Главою клану.</summary>
        public bool IsLeader(IClanMember? member)
        {
            if (member == null || _currentLeader == null)
                return false;

            return ReferenceEquals(member, _currentLeader) || string.Equals(member.Id, _currentLeader.Id, StringComparison.Ordinal);
        }

        /// <summary>Формує детальне текстове досьє Глави клану з усіма його актуальними характеристиками.</summary>
        public string GetLeaderFullDossier()
        {
            if (_currentLeader == null)
                return "Главу клану ще не обрано.";

            int effectiveDef = _currentLeader.CurrentState.GetEffectiveDefense(_currentLeader);
            int totalDamage = _currentLeader.WeaponObject.BaseDamage + (_currentLeader.Level - 1) * 5 + 10;
            string terrainName = BattlefieldTerrain.GetTerrainName(BattlefieldTerrain.GetTerrainAt(_currentLeader.X, _currentLeader.Y));

            var sb = new StringBuilder();
            sb.AppendLine("★ ДОСЬЄ ГЛАВИ КЛАНУ ★");
            sb.AppendLine($"• Ім'я та ID лідера : {_currentLeader.Name} [{_currentLeader.Id}]");
            sb.AppendLine($"• Раса / Загін      : {_currentLeader.FlyweightVisual.RaceTitle} ({_currentLeader.Type})");
            sb.AppendLine($"• Рівень та Досвід  : Рівень {_currentLeader.Level} (XP: {_currentLeader.Experience}/100)");
            sb.AppendLine($"• Здоров'я та Стан  : {_currentLeader.Health} / {_currentLeader.MaxHealth} HP ({_currentLeader.CurrentState.Kind})");
            sb.AppendLine($"• Захист (Броня)    : {effectiveDef} од.");
            sb.AppendLine($"• Координати фронту : ({_currentLeader.X}; {_currentLeader.Y}) — {terrainName}");
            sb.AppendLine($"• Іменна зброя      : {_currentLeader.Weapon} (шкода: {totalDamage} з бонусом лідера, дальність: {_currentLeader.WeaponObject.Range} кл.)");
            sb.AppendLine($"• Спосіб пересування: {_currentLeader.MovementType}");
            sb.AppendLine($"• Зовнішність       : Колір — {_currentLeader.Color} | Зріст — {_currentLeader.Height} см");
            sb.AppendLine($"• Екіпірування      : {_currentLeader.ClothingType}");
            sb.AppendLine($"• Віддано наказів   : {CommandsIssuedCount}");
            return sb.ToString();
        }

        /// <summary>
        /// Віддача наказу Главою клану через Ланцюжок обов'язків (Chain of Responsibility).
        /// </summary>
        public string IssueCommand(CommandType commandType, ClanMemberType? targetSquadType, SquadCommandHandler chainRoot)
        {
            if (_currentLeader == null)
                return "Помилка: Глава клану не призначений і не може віддати наказ.";

            CommandsIssuedCount++;
            var command = new ClanCommand(
                commandType,
                targetSquadType,
                issuedByLeaderName: $"{_currentLeader.Name} [{_currentLeader.Id}]");

            return chainRoot.HandleCommand(command);
        }
    }
}

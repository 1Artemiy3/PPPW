using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using ClanBattleLab1.Models;

namespace ClanBattleLab1.Behavioral
{
    /// <summary>
    /// Типи бойових і тактичних команд, які можуть виконувати загони Гравця та Ворога.
    /// </summary>
    public enum CommandType
    {
        Forward,        // «Вперед» — просування до ворога
        Backward,       // «Назад» — крок назад
        Left,           // «Вліво» — фланговий маневр ліворуч
        Right,          // «Вправо» — фланговий маневр праворуч
        Fight,          // «Битися / Штурм» — зближення та атака ворога зброєю
        Defend,         // «Оборонятися» — стіна щитів (броня x2 + лікування +15 HP)
        Retreat,        // «Відступити» — швидкий відхід у тил із перев'язкою поранених (+12 HP)
        AutoAct,        // «Тактичний ІІ» — кожен боєць сам обирає дію за ситуацією на карті
        SpecialAbility  // «Спецздібність раси» — Крик воїна / Залп ельфів / Землетрус гномів
    }

    /// <summary>
    /// Директива бою: що робити з переможеними ворогами.
    /// </summary>
    public enum BattleDirective
    {
        CaptureEnemy, // Брати в полон живими (для подальшого вербування у своє військо)
        DestroyEnemy  // Повне знищення без пощади (+бонус до шкоди та золото за трофеї)
    }

    /// <summary>
    /// Статус завершення битви.
    /// </summary>
    public enum BattleOutcome
    {
        Ongoing,       // Битва триває
        PlayerVictory, // Перемога клану гравця!
        PlayerDefeat   // Поразка клану гравця
    }

    public enum GamePhase
    {
        Menu,       // Головне меню
        PlayerTurn, // Хід гравця
        EnemyTurn,  // Хід ШІ ворога
        Victory,    // Перемога гравця
        Defeat      // Поразка гравця
    }

    public enum EnemyAiPersonality
    {
        Aggressive, // Агресивний (Складний): фокус на слабких цілях, +15% шкоди
        Cautious,   // Обережний (Середній): ранній відступ і глуха оборона при пораненні
        Economic    // Економічний (Тактичний): пріоритет захоплення мирних сіл і найму підкріплень
    }

    public interface IEnemyAiStrategy
    {
        EnemyAiPersonality Personality { get; }
        string Title { get; }
        string ExecuteEnemyUnitAction(
            IClanMember enemy,
            IReadOnlyList<IClanMember> playerAlive,
            IReadOnlyList<PeacefulVillage> villages,
            int maxX,
            int maxY,
            out IClanMember? killedPlayerUnit);
    }

    /// <summary>
   
    /// Цілеспрямовано фокусується на найбільш ослаблених бійцях гравця та атакує з бонусом люті (+15% шкоди).
    /// </summary>
    public sealed class AggressiveAiStrategy : IEnemyAiStrategy
    {
        public EnemyAiPersonality Personality => EnemyAiPersonality.Aggressive;
        public string Title => " (Фокус на слабких цілях, +15% шкоди)";

        public string ExecuteEnemyUnitAction(
            IClanMember enemy,
            IReadOnlyList<IClanMember> playerAlive,
            IReadOnlyList<PeacefulVillage> villages,
            int maxX,
            int maxY,
            out IClanMember? killedPlayerUnit)
        {
            killedPlayerUnit = null;
            if (!enemy.IsAlive || playerAlive.Count == 0)
                return $"{enemy.Name} очікує.";

            // Шукаємо найслабшу доступну ціль поблизу
            var weakestTarget = playerAlive
                .OrderBy(p => p.Health + (Math.Abs(p.X - enemy.X) + Math.Abs(p.Y - enemy.Y)) * 8)
                .First();

            int dist = Math.Max(Math.Abs(weakestTarget.X - enemy.X), Math.Abs(weakestTarget.Y - enemy.Y));
            int range = Math.Max(1, enemy.WeaponObject.Range + (enemy.Type == ClanMemberType.Elf ? 1 : 0));

            if (dist <= range)
            {
                enemy.IsAttacking = true;
                int furyDamage = (int)Math.Round(enemy.WeaponObject.BaseDamage * 1.15) + (enemy.Level - 1) * 5;
                int dealt = weakestTarget.TakeDamage(furyDamage, false, out _, out bool killed);
                enemy.GainExperience(killed ? 60 : 30);
                if (killed) killedPlayerUnit = weakestTarget;
                string log = $"🔥 [Агресивний ШІ] {enemy.Name} атакує слабку ціль {weakestTarget.Name} на -{dealt} HP!";
                enemy.LastActionLog = log;
                return log;
            }

            return enemy.PerformTacticalAction(playerAlive, villages, maxX, maxY, false, out _, out killedPlayerUnit);
        }
    }

    /// <summary>
    /// Береже життя бійців: вже при HP < 48% стає в оборону або відступає.
    /// </summary>
    public sealed class CautiousAiStrategy : IEnemyAiStrategy
    {
        public EnemyAiPersonality Personality => EnemyAiPersonality.Cautious;
        public string Title => " Обережний ШІ (Утримання позицій та ранній захист)";

        public string ExecuteEnemyUnitAction(
            IClanMember enemy,
            IReadOnlyList<IClanMember> playerAlive,
            IReadOnlyList<PeacefulVillage> villages,
            int maxX,
            int maxY,
            out IClanMember? killedPlayerUnit)
        {
            killedPlayerUnit = null;
            if (!enemy.IsAlive)
                return $"{enemy.Name} поза грою.";

            if (enemy.Health < enemy.MaxHealth * 0.48 && !enemy.IsDefending)
            {
                if (enemy.Y < maxY - 1)
                    return enemy.Retreat(maxX, maxY);
                return enemy.EnterDefenseStance();
            }

            return enemy.PerformTacticalAction(playerAlive, villages, maxX, maxY, false, out _, out killedPlayerUnit);
        }
    }

    /// <summary>
    /// Першочергово захоплює мирні села для отримання переваги та ресурсів.
    /// </summary>
    public sealed class EconomicAiStrategy : IEnemyAiStrategy
    {
        public EnemyAiPersonality Personality => EnemyAiPersonality.Economic;
        public string Title => "🏘 Економічний ШІ (Захоплення сіл та контроль карти)";

        public string ExecuteEnemyUnitAction(
            IClanMember enemy,
            IReadOnlyList<IClanMember> playerAlive,
            IReadOnlyList<PeacefulVillage> villages,
            int maxX,
            int maxY,
            out IClanMember? killedPlayerUnit)
        {
            killedPlayerUnit = null;
            if (!enemy.IsAlive)
                return $"{enemy.Name} поза грою.";

            var targetVillage = villages
                .Where(v => v.Allegiance != VillageAllegiance.EnemyClan)
                .OrderBy(v => Math.Abs(v.X - enemy.X) + Math.Abs(v.Y - enemy.Y))
                .FirstOrDefault();

            if (targetVillage != null)
            {
                int distToVillage = Math.Abs(targetVillage.X - enemy.X) + Math.Abs(targetVillage.Y - enemy.Y);
                if (distToVillage > 1)
                {
                    int step = Math.Max(1, enemy.MovementStrategy.StepSize);
                    int nx = Math.Clamp(enemy.X + Math.Clamp(targetVillage.X - enemy.X, -step, step), 0, maxX);
                    int ny = Math.Clamp(enemy.Y + Math.Clamp(targetVillage.Y - enemy.Y, -step, step), 0, maxY);
                    if (BattlefieldTerrain.GetTerrainAt(nx, ny) != TerrainType.River)
                    {
                        enemy.SetCoordinates(nx, ny);
                        string log = $"🏘 [Економічний ШІ] {enemy.Name} просувається до села «{targetVillage.Name}» -> ({nx}; {ny})";
                        enemy.LastActionLog = log;
                        return log;
                    }
                }
            }

            return enemy.PerformTacticalAction(playerAlive, villages, maxX, maxY, false, out _, out killedPlayerUnit);
        }
    }

 

    public interface IBattleObserver
    {
        void OnBattleEvent(string category, string message);
    }

    /// <summary>
    /// Конкретний спостерігач, який веде реактивний журнал бою на основі історії команд та ігрових подій.
    /// </summary>
    public sealed class BattleLogObserver : IBattleObserver
    {
        private readonly List<string> _entries = new();
        public event Action<string>? EntryAdded;

        public IReadOnlyList<string> Entries => _entries;

        public void OnBattleEvent(string category, string message)
        {
            string entry = $"[{DateTime.Now:HH:mm:ss}] [{category}] {message}";
            _entries.Insert(0, entry);
            if (_entries.Count > 120)
                _entries.RemoveAt(_entries.Count - 1);

            EntryAdded?.Invoke(entry);
        }

        public void Clear() => _entries.Clear();

        public string GetFormattedLog() => string.Join("\n\n", _entries);
    }

    /// <summary>
    /// Об'єкт-повідомлення команди, який передається по ланцюжку обов'язків (Chain of Responsibility) 
    /// </summary>
    public class ClanCommand
    {
        public CommandType CommandType { get; }
        public ClanMemberType? TargetSquadType { get; }
        public string IssuedByLeaderName { get; }
        public DateTime Timestamp { get; }

        public string CommandTitle => CommandType switch
        {
            CommandType.Forward => "ВПЕРЕД",
            CommandType.Backward => "НАЗАД",
            CommandType.Left => "ВЛІВО",
            CommandType.Right => "ВПРАВО",
            CommandType.Fight => "АТАКУВАТИ",
            CommandType.Defend => "ОБОРОНЯТИСЯ",
            CommandType.Retreat => "ВІДСТУПИТИ",
            CommandType.AutoAct => "АВТО-ДІЯ БІЙЦІВ",
            CommandType.SpecialAbility => "СПЕЦЗДІБНІСТЬ РАСИ",
            _ => CommandType.ToString()
        };

        public string TargetTitle => TargetSquadType switch
        {
            ClanMemberType.Warrior => "Загін Воїнів",
            ClanMemberType.Elf => "Загін Ельфів",
            ClanMemberType.Dwarf => "Загін Гномів",
            null => "Усі загони клану",
            _ => TargetSquadType.Value.ToString()
        };

        public ClanCommand(CommandType commandType, ClanMemberType? targetSquadType, string issuedByLeaderName)
        {
            CommandType = commandType;
            TargetSquadType = targetSquadType;
            IssuedByLeaderName = issuedByLeaderName;
            Timestamp = DateTime.Now;
        }
    }

  

    /// <summary>
    /// Серіалізований знімок одного бійця (включно з координатами, HP, станом State, рівнем XP та декораторами).
    /// </summary>
    public class UnitMementoDto
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public ClanMemberType Type { get; set; }
        public int X { get; set; }
        public int Y { get; set; }
        public int Health { get; set; }
        public int Level { get; set; } = 1;
        public int Experience { get; set; }
        public UnitStateKind StateKind { get; set; }
        public bool IsEnemy { get; set; }
        public bool IsLeader { get; set; }
        public string Color { get; set; } = "Стандартний";
        public int Height { get; set; } = 180;
        public string ClothingType { get; set; } = "Базове спорядження";
        public string LastActionLog { get; set; } = "";
    }

    /// <summary>
    /// Серіалізований знімок мирного села.
    /// </summary>
    public class VillageMementoDto
    {
        public string Name { get; set; } = "";
        public int X { get; set; }
        public int Y { get; set; }
        public VillageAllegiance Allegiance { get; set; }
    }

    /// <summary>
    /// Повний знімок стану битви: позиції, HP, стани бійців, золото, полонені, села, хід та декоратори.
    /// Підтримує серіалізацію у JSON-файл для продовження гри після перезапуску.
    /// </summary>
    public class BattlefieldMemento
    {
        public string SnapshotTitle { get; set; } = "Чекпоінт";
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public string PlayerClanName { get; set; } = "Залізний Легіон";
        public int TurnNumber { get; set; } = 1;
        public int PlayerGold { get; set; } = 120;
        public BattleDirective CurrentDirective { get; set; }
        public BattleOutcome CurrentOutcome { get; set; }
        public GamePhase CurrentPhase { get; set; }
        public int EnemiesDestroyedCount { get; set; }
        public int EnemiesCapturedCount { get; set; }
        public int PrisonersRecruitedCount { get; set; }

        public List<UnitMementoDto> PlayerUnits { get; set; } = new();
        public List<UnitMementoDto> EnemyUnits { get; set; } = new();
        public List<UnitMementoDto> PrisonerUnits { get; set; } = new();
        public List<VillageMementoDto> Villages { get; set; } = new();

        public string DisplaySummary =>
            $"[{CreatedAt:HH:mm:ss}] {SnapshotTitle} — Хід #{TurnNumber}, Золото: {PlayerGold}, Війська: {PlayerUnits.Count(u => u.Health > 0 && u.StateKind != UnitStateKind.Captured)}";
    }

    /// <summary>
   
    /// Керує чекпоінтами битви: швидке збереження/завантаження (F5/F9), автозбереження перед ходом ворога,
    /// список слотів у пам'яті та збереження/завантаження у JSON-файл на диску.
    /// </summary>
    public class BattleCaretaker
    {
        private readonly List<BattlefieldMemento> _slots = new();
        public BattlefieldMemento? QuickSaveSlot { get; private set; }
        public BattlefieldMemento? LastAutoSaveSlot { get; private set; }

        public IReadOnlyList<BattlefieldMemento> Slots => _slots;

        public string DefaultJsonFilePath =>
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "battle_checkpoint.json");

        public void SaveQuick(BattlefieldMemento memento)
        {
            memento.SnapshotTitle = "Швидке збереження (F5)";
            QuickSaveSlot = memento;
            AddSlot(memento);
        }

        public void SaveAutoBeforeEnemyTurn(BattlefieldMemento memento)
        {
            memento.SnapshotTitle = $"Автозбереження (Хід #{memento.TurnNumber})";
            LastAutoSaveSlot = memento;
            if (_slots.Count > 0 && _slots[0].SnapshotTitle.StartsWith("Автозбереження"))
                _slots[0] = memento;
            else
                AddSlot(memento);
        }

        public void AddSlot(BattlefieldMemento memento)
        {
            _slots.Insert(0, memento);
            if (_slots.Count > 15)
                _slots.RemoveAt(_slots.Count - 1);
        }

        public void SaveToJsonFile(BattlefieldMemento memento, string? customFilePath = null)
        {
            string path = customFilePath ?? DefaultJsonFilePath;
            var options = new JsonSerializerOptions { WriteIndented = true };
            string json = JsonSerializer.Serialize(memento, options);
            File.WriteAllText(path, json, Encoding.UTF8);
        }

        public BattlefieldMemento? LoadFromJsonFile(string? customFilePath = null)
        {
            string path = customFilePath ?? DefaultJsonFilePath;
            if (!File.Exists(path))
                return null;

            string json = File.ReadAllText(path, Encoding.UTF8);
            var memento = JsonSerializer.Deserialize<BattlefieldMemento>(json);
            if (memento != null)
            {
                QuickSaveSlot = memento;
                AddSlot(memento);
            }
            return memento;
        }
    }

    public interface IBattleCommand
    {
        string Description { get; }
        DateTime Timestamp { get; }
        string Execute();
        string Undo();
    }
}

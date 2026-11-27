using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using ClanBattleLab1.Behavioral;
using ClanBattleLab1.Behavioral.ChainOfResponsibility;
using ClanBattleLab1.Behavioral.Mediator;
using ClanBattleLab1.Generation;
using ClanBattleLab1.Models;
using ClanBattleLab1.Reporting;
using ClanBattleLab1.Repository;
using ClanBattleLab1.Structural.Bridge;
using ClanBattleLab1.Structural.Decorator;
using ClanBattleLab1.Validation;

namespace ClanBattleLab1.Services
{
    /// <summary>
    /// Базова оборотна команда бою, яка перед виконанням зберігає стан у Memento
    /// та дозволяє 100% точно скасувати (Undo) або повторити (Redo) будь-який хід.
    /// </summary>
    public abstract class UndoableBattleCommandBase : IBattleCommand
    {
        protected readonly ClanBattleService Service;
        private BattlefieldMemento? _beforeMemento;

        public abstract string Description { get; }
        public DateTime Timestamp { get; private set; } = DateTime.Now;

        protected UndoableBattleCommandBase(ClanBattleService service)
        {
            Service = service ?? throw new ArgumentNullException(nameof(service));
        }

        public string Execute()
        {
            Timestamp = DateTime.Now;
            _beforeMemento = Service.Mediator.CreateMemento($"Перед: {Description}");
            string result = ExecuteCore();
            Service.Mediator.NotifyObservers("Command Execute", $"{Description}");
            return result;
        }

        public virtual string Undo()
        {
            if (_beforeMemento == null)
                return "Неможливо скасувати команду: знімок стану відсутній.";

            Service.Mediator.RestoreMemento(_beforeMemento);
            Service.Mediator.NotifyObservers("Command Undo (Ctrl+Z)", $"Скасовано: {Description}");
            return $"↩ Скасовано наказ: «{Description}»";
        }

        protected abstract string ExecuteCore();
    }

    /// <summary>
    /// Команда тактичного наказу загону («Вперед», «Назад», «Вліво», «Вправо», «Атакувати», «Оборонятися», «Відступити», «Авто-дія», «Спецздібність»).
    /// </summary>
    public sealed class SquadOrderCommand : UndoableBattleCommandBase
    {
        public CommandType OrderType { get; }
        public ClanMemberType? TargetSquad { get; }
        public bool AutoEnemyTurn { get; }

        public override string Description
        {
            get
            {
                string squadStr = TargetSquad switch
                {
                    ClanMemberType.Warrior => "Воїни",
                    ClanMemberType.Elf => "Ельфи",
                    ClanMemberType.Dwarf => "Гноми",
                    _ => "Усі загони"
                };
                return $"Наказ «{OrderType}» ({squadStr})";
            }
        }

        public SquadOrderCommand(
            ClanBattleService service,
            CommandType orderType,
            ClanMemberType? targetSquad,
            bool autoEnemyTurn) : base(service)
        {
            OrderType = orderType;
            TargetSquad = targetSquad;
            AutoEnemyTurn = autoEnemyTurn;
        }

        protected override string ExecuteCore()
        {
            var (_, log) = Service.ExecuteLeaderCommandDirect(OrderType, TargetSquad, AutoEnemyTurn);
            return log;
        }
    }

    /// <summary>
    /// Оборотна команда найму полоненого у військо.
    /// </summary>
    public sealed class RecruitPrisonerCommand : UndoableBattleCommandBase
    {
        private readonly int _prisonerIndex;
        private readonly bool _recruitAll;

        public override string Description => _recruitAll ? "Найм усіх полонених" : $"Найм полоненого #{_prisonerIndex + 1}";

        public RecruitPrisonerCommand(ClanBattleService service, int prisonerIndex, bool recruitAll = false)
            : base(service)
        {
            _prisonerIndex = prisonerIndex;
            _recruitAll = recruitAll;
        }

        protected override string ExecuteCore() =>
            _recruitAll ? Service.Mediator.RecruitAllPrisoners() : Service.Mediator.RecruitPrisoner(_prisonerIndex);
    }

    /// <summary>
    /// Оборотна команда найму добровольця з мирного села.
    /// </summary>
    public sealed class RecruitMilitiaCommand : UndoableBattleCommandBase
    {
        private readonly ClanMemberType _preferredType;

        public override string Description => $"Найм ополченця з села ({_preferredType})";

        public RecruitMilitiaCommand(ClanBattleService service, ClanMemberType preferredType)
            : base(service)
        {
            _preferredType = preferredType;
        }

        protected override string ExecuteCore() =>
            Service.Mediator.RecruitVillageMilitia(_preferredType);
    }

    /// <summary>
    /// Виконує послідовність кількох команд як єдине ціле (наприклад, «Відступити + Оборонятися» або «Марш Вперед + Атакувати»)
    /// і скасовує їх у зворотному порядку при виклику Undo().
    /// </summary>
    public sealed class MacroBattleCommand : IBattleCommand
    {
        private readonly List<IBattleCommand> _commands;
        public string Description { get; }
        public DateTime Timestamp { get; private set; } = DateTime.Now;

        public MacroBattleCommand(string comboTitle, IEnumerable<IBattleCommand> commands)
        {
            Description = $"⚡ Комбо: {comboTitle}";
            _commands = commands.ToList();
        }

        public string Execute()
        {
            Timestamp = DateTime.Now;
            var sb = new StringBuilder();
            sb.AppendLine($"═══ ВИКОНАННЯ МАКРО-КОМАНДИ ({Description}) ═══");
            foreach (var cmd in _commands)
            {
                sb.AppendLine(cmd.Execute());
            }
            return sb.ToString().TrimEnd();
        }

        public string Undo()
        {
            var sb = new StringBuilder();
            for (int i = _commands.Count - 1; i >= 0; i--)
            {
                sb.AppendLine(_commands[i].Undo());
            }
            return $"↩ Скасовано комбо-наказ «{Description}»";
        }
    }

    /// <summary>
    /// Зберігає історію виконаних команд (Undo / Redo стек для Ctrl+Z / Ctrl+Y)
    /// та чергу запланованих гравцем наказів (Command Queue).
    /// </summary>
    public sealed class CommandHistoryManager
    {
        private readonly Stack<IBattleCommand> _undoStack = new();
        private readonly Stack<IBattleCommand> _redoStack = new();
        private readonly List<IBattleCommand> _plannedQueue = new();

        public int UndoCount => _undoStack.Count;
        public int RedoCount => _redoStack.Count;
        public IReadOnlyList<IBattleCommand> PlannedQueue => _plannedQueue;
        public IEnumerable<IBattleCommand> ExecutedHistory => _undoStack;

        public string ExecuteCommand(IBattleCommand command)
        {
            string log = command.Execute();
            _undoStack.Push(command);
            _redoStack.Clear();
            return log;
        }

        public string UndoLastCommand()
        {
            if (_undoStack.Count == 0)
                return "Історія ходів порожня — немає чого скасовувати (Ctrl+Z).";

            IBattleCommand cmd = _undoStack.Pop();
            string res = cmd.Undo();
            _redoStack.Push(cmd);
            return res;
        }

        public string RedoLastCommand()
        {
            if (_redoStack.Count == 0)
                return "Немає скасованих ходів для повтору (Ctrl+Y).";

            IBattleCommand cmd = _redoStack.Pop();
            string res = cmd.Execute();
            _undoStack.Push(cmd);
            return $"↪ Повторено хід: «{cmd.Description}»\n{res}";
        }

        public void EnqueueCommand(IBattleCommand command)
        {
            _plannedQueue.Add(command);
        }

        public void ClearQueue() => _plannedQueue.Clear();

        public string ExecutePlannedQueue()
        {
            if (_plannedQueue.Count == 0)
                return "Черга запланованих команд порожня! Додайте накази кнопкою «+ До черги».";

            var batch = new List<IBattleCommand>(_plannedQueue);
            _plannedQueue.Clear();

            var macro = new MacroBattleCommand($"Пакет із {batch.Count} запланованих наказів", batch);
            return ExecuteCommand(macro);
        }

        public void ClearHistory()
        {
            _undoStack.Clear();
            _redoStack.Clear();
            _plannedQueue.Clear();
        }
    }

    /// <summary>
    /// Головний сервіс-оркестратор гри «Бій кланів».
    /// Composite, Decorator, Flyweight, Bridge, Chain of Responsibility, Mediator,
    /// Command (Undo/Redo, MacroCommand, Queue), State, Strategy, Observer та Memento (JSON).
    /// </summary>
    public class ClanBattleService
    {
        private readonly IReadOnlyDictionary<ClanMemberType, IClanMemberGenerator> _memberGenerators;
        private readonly ISquadSizeProvider _squadSizeProvider;
        private readonly ISquadPositionGenerator _positionGenerator;
        private readonly ILeaderSelector _leaderSelector;
        private readonly IClanValidator _validator;
        private readonly IClanRepository _repository;
        private readonly IProgressReporter _progressReporter;
        private readonly IClanSummaryWriter _summaryWriter;
        private readonly ICommandMediator _commandMediator;
        private readonly Random _random = new();

        public int FrontWidth => _positionGenerator.FrontWidth;
        public int FrontDepth => _positionGenerator.FrontDepth;
        public ICommandMediator Mediator => _commandMediator;

        public CommandHistoryManager CommandHistory { get; } = new();
        public BattleCaretaker Caretaker { get; } = new();
        public BattleLogObserver LogObserver { get; } = new();

        public ClanBattleService(
            IEnumerable<IClanMemberGenerator> memberGenerators,
            ISquadSizeProvider squadSizeProvider,
            ISquadPositionGenerator positionGenerator,
            ILeaderSelector leaderSelector,
            IClanValidator validator,
            IClanRepository repository,
            IProgressReporter progressReporter,
            IClanSummaryWriter summaryWriter,
            ICommandMediator commandMediator)
        {
            _memberGenerators = memberGenerators.ToDictionary(g => g.Type);
            _squadSizeProvider = squadSizeProvider;
            _positionGenerator = positionGenerator;
            _leaderSelector = leaderSelector;
            _validator = validator;
            _repository = repository;
            _progressReporter = progressReporter;
            _summaryWriter = summaryWriter;
            _commandMediator = commandMediator;
            _summaryWriter.CurrentRenderer.BattlefieldContext = _commandMediator;
            _commandMediator.SubscribeObserver(LogObserver);
        }

        public string FormClan(string clanName, IReadOnlyList<ClanMemberType> squadTypes)
        {
            var stopwatch = Stopwatch.StartNew();
            var playerSquads = new List<Squad>();
            var enemySquads = new List<Squad>();

            for (int i = 0; i < squadTypes.Count; i++)
            {
                var type = squadTypes[i];
                _progressReporter.ReportProgress(
                    percentage: (int)((i / (double)squadTypes.Count) * 75),
                    stage: $"Формування загонів {type} (Factory + Prototype)...");

                playerSquads.Add(BuildSquad(type, i, isEnemy: false));
                enemySquads.Add(BuildSquad(type, i, isEnemy: true));
            }

            var allPlayerMembers = playerSquads.SelectMany(s => s.Members).ToList();
            var leader = _leaderSelector.SelectLeader(allPlayerMembers);
            leader.Heal(40);
            var playerClan = new Clan(clanName, playerSquads, leader);
            ClanLeader.Instance.SetLeader(leader);

            var allEnemyMembers = enemySquads.SelectMany(s => s.Members).ToList();
            var enemyLeader = allEnemyMembers[_random.Next(allEnemyMembers.Count)];
            var enemyClan = new Clan("Темний Легіон", enemySquads, enemyLeader);
            ClanLeader.Instance.SetLeader(leader);

            _validator.Validate(playerClan);
            _repository.Save(playerClan);

            CommandHistory.ClearHistory();
            _commandMediator.InitializeBattlefield(playerClan, enemyClan);
            _summaryWriter.CurrentRenderer.BattlefieldContext = _commandMediator;

            // Створюємо початковий чекпоінт Memento
            Caretaker.SaveQuick(_commandMediator.CreateMemento("Старт кампанії"));

            stopwatch.Stop();
            _progressReporter.ReportProgress(100, $"Клан «{clanName}» готовий до бою! Підтримується Undo/Redo (Ctrl+Z/Y) та Memento (F5/F9).");

            var result = new ClanFormationResult(playerClan, stopwatch.Elapsed);
            return _summaryWriter.WriteSummary(result);
        }

        private Squad BuildSquad(ClanMemberType type, int squadIndex, bool isEnemy)
        {
            if (!_memberGenerators.TryGetValue(type, out var generator))
                throw new InvalidOperationException($"Не зареєстровано генератор гравців для типу {type}.");

            int size = _squadSizeProvider.GetSize(type);
            SquadPosition squadPos = _positionGenerator.GeneratePosition(type, squadIndex, isEnemy);

            var members = new List<IClanMember>();
            for (int i = 0; i < size; i++)
            {
                SquadPosition memberPos = _positionGenerator.GenerateMemberPosition(squadPos, i, size);
                var unit = generator.Generate(i, memberPos.X, memberPos.Y);
                unit.IsEnemy = isEnemy;
                if (isEnemy)
                {
                    unit.LastActionLog = "Чатує на північному рубежі";
                }
                members.Add(unit);
            }

            return new Squad(type, squadPos, members);
        }

        public string ApplyCustomDecorators(ClanMemberType? targetSquad, string color, int height, string clothing)
        {
            var clan = _repository.GetLast();
            if (clan == null)
                return "Спочатку згенеруйте клан.";

            int decoratedCount = 0;
            foreach (var squad in clan.Squads)
            {
                if (targetSquad != null && squad.Type != targetSquad.Value)
                    continue;

                for (int i = 0; i < squad.Members.Count; i++)
                {
                    IClanMember current = squad.Members[i];
                    int variedHeight = height + _random.Next(-4, 5);
                    IClanMember decorated = new AppearanceDecorator(current, color, variedHeight);
                    decorated = new ClothingDecorator(decorated, clothing);

                    squad.ReplaceMember(i, decorated);
                    decoratedCount++;
                }
            }

            string msg = $"Оздоблено {decoratedCount} бійців (Колір: {color}, Зріст: ~{height} см, Одяг: {clothing}, +6 захисту).";
            _progressReporter.ReportProgress(100, msg);
            _commandMediator.NotifyObservers("Decorator", msg);
            return RefreshCurrentSummary();
        }

        public string ApplyRandomDecoratorsToAll()
        {
            var clan = _repository.GetLast();
            if (clan == null)
                return "Спочатку згенеруйте клан.";

            string[] warriorColors = { "Багряний", "Вогняно-золотий", "Темний обсидіан", "Сталево-синій" };
            string[] warriorArmors = { "Важка латна броня", "Королівський панцир", "Обладунок хрестоносця", "Драконяча луска" };

            string[] elfColors = { "Смарагдовий", "Сріблясто-місячний", "Бірюзовий", "Нефритовий" };
            string[] elfArmors = { "Плащ Духа Лісу", "Ельфійська шовкова туніка", "Легкий зоряний обладунок", "Мантія слідопита" };

            string[] dwarfColors = { "Бронзово-золотий", "Кобальтовий", "Мідно-рудий", "Гранітно-сірий" };
            string[] dwarfArmors = { "Міфрілова кольчуга", "Рунічний гірський панцир", "Важкий кований обладунок", "Броня Вартового Надр" };

            foreach (var squad in clan.Squads)
            {
                for (int i = 0; i < squad.Members.Count; i++)
                {
                    IClanMember current = squad.Members[i];
                    string color;
                    int height;
                    string armor;

                    switch (squad.Type)
                    {
                        case ClanMemberType.Warrior:
                            color = warriorColors[_random.Next(warriorColors.Length)];
                            height = _random.Next(178, 198);
                            armor = warriorArmors[_random.Next(warriorArmors.Length)];
                            break;
                        case ClanMemberType.Elf:
                            color = elfColors[_random.Next(elfColors.Length)];
                            height = _random.Next(185, 205);
                            armor = elfArmors[_random.Next(elfArmors.Length)];
                            break;
                        default:
                            color = dwarfColors[_random.Next(dwarfColors.Length)];
                            height = _random.Next(134, 154);
                            armor = dwarfArmors[_random.Next(dwarfArmors.Length)];
                            break;
                    }

                    IClanMember decorated = new ColorDecorator(current, color);
                    decorated = new HeightDecorator(decorated, height);
                    decorated = new ClothingDecorator(decorated, armor);

                    squad.ReplaceMember(i, decorated);
                }
            }

            string msg = "Усім бійцям динамічно додано індивідуальні риси (Колір, Зріст, Броня +6 захисту)!";
            _progressReporter.ReportProgress(100, msg);
            _commandMediator.NotifyObservers("Decorator", msg);
            return RefreshCurrentSummary();
        }

        public string SwitchRenderer(IRenderer newRenderer)
        {
            newRenderer.BattlefieldContext = _commandMediator;
            _summaryWriter.CurrentRenderer = newRenderer;
            _progressReporter.ReportProgress(100, $"Перемкнуто режим виводу: {newRenderer.RendererName}");
            return RefreshCurrentSummary();
        }

        public string RefreshCurrentSummary()
        {
            var clan = _repository.GetLast();
            if (clan == null)
                return "Клан ще не створено.";

            _summaryWriter.CurrentRenderer.BattlefieldContext = _commandMediator;
            return _summaryWriter.WriteSummary(new ClanFormationResult(clan, TimeSpan.Zero));
        }

        public (string UpdatedReport, string CommandExecutionLog) ExecuteLeaderCommand(
            CommandType commandType,
            ClanMemberType? targetSquadType,
            bool autoEnemyTurn = true)
        {
            var cmd = new SquadOrderCommand(this, commandType, targetSquadType, autoEnemyTurn);
            string log = CommandHistory.ExecuteCommand(cmd);
            return (RefreshCurrentSummary(), log);
        }

        public (string UpdatedReport, string CommandExecutionLog) ExecuteLeaderCommandDirect(
            CommandType commandType,
            ClanMemberType? targetSquadType,
            bool autoEnemyTurn = true)
        {
            var clan = _repository.GetLast();
            if (clan == null)
                return ("Клан ще не створено.", "Помилка: спочатку згенеруйте клан.");

            foreach (var member in clan.AllMembers)
                member.IsAttacking = false;

            var warriorSquad = clan.Squads.FirstOrDefault(s => s.Type == ClanMemberType.Warrior);
            var elfSquad = clan.Squads.FirstOrDefault(s => s.Type == ClanMemberType.Elf);
            var dwarfSquad = clan.Squads.FirstOrDefault(s => s.Type == ClanMemberType.Dwarf);

            if (warriorSquad == null || elfSquad == null || dwarfSquad == null)
                return (RefreshCurrentSummary(), "Не всі загони присутні для побудови ланцюжка.");

            var warriorHandler = new WarriorSquadHandler(warriorSquad, _commandMediator);
            var elfHandler = new ElfSquadHandler(elfSquad, _commandMediator);
            var dwarfHandler = new DwarfSquadHandler(dwarfSquad, _commandMediator);

            warriorHandler.SetNext(elfHandler).SetNext(dwarfHandler);

            var logBuilder = new StringBuilder();
            logBuilder.AppendLine($"═══ НАКАЗ ГЛАВИ КЛАНУ ({DateTime.Now:HH:mm:ss}) ═══");
            logBuilder.AppendLine($"★ Відправник: {ClanLeader.Instance.CurrentLeader?.Name} [{ClanLeader.Instance.CurrentLeader?.Id}]");
            logBuilder.AppendLine(ClanLeader.Instance.IssueCommand(commandType, targetSquadType, warriorHandler));

            if (autoEnemyTurn && _commandMediator.CurrentOutcome == BattleOutcome.Ongoing)
            {
                Caretaker.SaveAutoBeforeEnemyTurn(_commandMediator.CreateMemento());
                logBuilder.AppendLine();
                logBuilder.AppendLine(_commandMediator.ExecuteEnemyAiTurn());
            }

            _progressReporter.ReportProgress(100, $"Виконано «{commandType}» | Золото: {_commandMediator.PlayerGold} | Undo стек: {CommandHistory.UndoCount}");

            return (RefreshCurrentSummary(), logBuilder.ToString());
        }
    }
}

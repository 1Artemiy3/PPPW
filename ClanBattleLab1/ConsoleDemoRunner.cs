using System;
using System.Collections.Generic;
using System.Text;
using ClanBattleLab1.Behavioral;
using ClanBattleLab1.Behavioral.Mediator;
using ClanBattleLab1.Generation;
using ClanBattleLab1.Models;
using ClanBattleLab1.Reporting;
using ClanBattleLab1.Repository;
using ClanBattleLab1.Services;
using ClanBattleLab1.Structural.Bridge;
using ClanBattleLab1.Validation;

namespace ClanBattleLab1
{
    public static class ConsoleDemoRunner
    {
        private sealed class ConsoleProgressReporter : IProgressReporter
        {
            public void ReportProgress(int percentage, string stage) =>
                Console.WriteLine($"  [{percentage,3}%] {stage}");
        }

        public static void RunInteractiveConsoleMenu()
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.InputEncoding = Encoding.UTF8;

            const int gridW = 23;
            const int gridD = 13;

            var generators = new List<IClanMemberGenerator>
            {
                new WarriorGenerator(),
                new ElfGenerator(),
                new DwarfGenerator()
            };

            var repository = new InMemoryClanRepository();
            var textRenderer = new TextRenderer();
            var pseudoGraphicRenderer = new PseudoGraphicRenderer(gridW, gridD);
            var summaryWriter = new BridgeClanSummaryWriter(pseudoGraphicRenderer);
            var mediator = new BattlefieldMediator(gridW, gridD);

            var service = new ClanBattleService(
                generators,
                new RandomSquadSizeProvider(3, 6),
                new RandomSquadPositionGenerator(gridW, gridD),
                new RandomLeaderSelector(),
                new ClanValidator(),
                repository,
                new ConsoleProgressReporter(),
                summaryWriter,
                mediator);

            var allSquadTypes = new[] { ClanMemberType.Warrior, ClanMemberType.Elf, ClanMemberType.Dwarf };
            Console.WriteLine(service.FormClan("Залізний Легіон", allSquadTypes));

            bool running = true;
            while (running)
            {
                Console.WriteLine();
                Console.WriteLine("╔══════════════════════════════════════════════════════════════════════╗");
                Console.WriteLine("║        ІНТЕРАКТИВНЕ МЕНЮ КАМПАНІЇ «БІЙ КЛАНІВ» (КАРТА 24x14)         ║");
                Console.WriteLine("╠══════════════════════════════════════════════════════════════════════╣");
                Console.WriteLine("║ [1] Нова кампанія (Згенерувати клан, ворога та 4 мирні села)         ║");
                Console.WriteLine("║ [2] Досьє Глави клану (Singleton)                                    ║");
                Console.WriteLine("║ [3] Додати екіпірування бійцям (Decorator + Flyweight)               ║");
                Console.WriteLine("║ [4] Режим виводу 1: Детальний текстовий звіт (TextRenderer)          ║");
                Console.WriteLine("║ [5] Режим виводу 2: Псевдографічна 2D-карта (PseudoGraphicRenderer)  ║");
                Console.WriteLine("║ [6] Наказ: ВПЕРЕД     [7] Наказ: НАЗАД     [8] Наказ: АТАКУВАТИ      ║");
                Console.WriteLine("║ [9] Наказ: ОБОРОНА    [10] Наказ: ВІДСТУП  [11] Наказ: АВТО-ДІЯ      ║");
                Console.WriteLine("║ [12] Перемкнути директиву: Брати в полон / Повне знищення            ║");
                Console.WriteLine("║ [13] Найняти всіх полонених у своє військо                           ║");
                Console.WriteLine("║ [0] Вихід                                                            ║");
                Console.WriteLine("╚══════════════════════════════════════════════════════════════════════╝");
                Console.Write("Оберіть дію: ");

                string? choice = Console.ReadLine()?.Trim();
                Console.WriteLine();

                switch (choice)
                {
                    case "1":
                        Console.WriteLine(service.FormClan("Залізний Легіон", allSquadTypes));
                        break;
                    case "2":
                        Console.WriteLine(ClanLeader.Instance.GetLeaderFullDossier());
                        break;
                    case "3":
                        Console.WriteLine(service.ApplyRandomDecoratorsToAll());
                        break;
                    case "4":
                        Console.WriteLine(service.SwitchRenderer(textRenderer));
                        break;
                    case "5":
                        Console.WriteLine(service.SwitchRenderer(pseudoGraphicRenderer));
                        break;
                    case "6":
                        ExecuteConsoleCommand(service, pseudoGraphicRenderer, CommandType.Forward);
                        break;
                    case "7":
                        ExecuteConsoleCommand(service, pseudoGraphicRenderer, CommandType.Backward);
                        break;
                    case "8":
                        ExecuteConsoleCommand(service, pseudoGraphicRenderer, CommandType.Fight);
                        break;
                    case "9":
                        ExecuteConsoleCommand(service, pseudoGraphicRenderer, CommandType.Defend);
                        break;
                    case "10":
                        ExecuteConsoleCommand(service, pseudoGraphicRenderer, CommandType.Retreat);
                        break;
                    case "11":
                        ExecuteConsoleCommand(service, pseudoGraphicRenderer, CommandType.AutoAct);
                        break;
                    case "12":
                        service.Mediator.CurrentDirective = service.Mediator.CurrentDirective == BattleDirective.CaptureEnemy
                            ? BattleDirective.DestroyEnemy
                            : BattleDirective.CaptureEnemy;
                        Console.WriteLine($"Встановлено директиву: {service.Mediator.CurrentDirective}");
                        break;
                    case "13":
                        Console.WriteLine(service.Mediator.RecruitAllPrisoners());
                        break;
                    case "0":
                        running = false;
                        break;
                    default:
                        Console.WriteLine("Невідома команда.");
                        break;
                }
            }
        }

        private static void ExecuteConsoleCommand(
            ClanBattleService service,
            PseudoGraphicRenderer pseudoGraphicRenderer,
            CommandType cmdType)
        {
            Console.WriteLine("Оберіть загін: [0] Усі загони | [1] Воїни | [2] Ельфи | [3] Гноми");
            Console.Write("Ваш вибір: ");
            string? targetInput = Console.ReadLine()?.Trim();

            ClanMemberType? targetSquad = targetInput switch
            {
                "1" => ClanMemberType.Warrior,
                "2" => ClanMemberType.Elf,
                "3" => ClanMemberType.Dwarf,
                _ => null
            };

            service.SwitchRenderer(pseudoGraphicRenderer);
            var (updatedMap, log) = service.ExecuteLeaderCommand(cmdType, targetSquad, autoEnemyTurn: true);
            Console.WriteLine(log);
            Console.WriteLine();
            Console.WriteLine(updatedMap);
        }
    }
}

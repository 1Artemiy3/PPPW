using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using ClanBattleLab1.Behavioral.Mediator;
using ClanBattleLab1.Models;
using ClanBattleLab1.Structural.Flyweight;

namespace ClanBattleLab1.Structural.Bridge
{
    public interface IRenderer
    {
        string RendererName { get; }
        ICommandMediator? BattlefieldContext { get; set; }
        string RenderClan(Clan clan);
        string RenderSquad(Squad squad);
        string RenderPlayer(IClanMember player, bool isLeader);
    }

    /// <summary>
    /// Виводить детальний текстовий звіт: клан гравця, ворожий клан, мирні села, табір полонених та координати.
    /// </summary>
    public class TextRenderer : IRenderer
    {
        public string RendererName => "Режим 1: Детальний текстовий звіт (TextRenderer)";
        public ICommandMediator? BattlefieldContext { get; set; }

        public string RenderClan(Clan clan)
        {
            var sb = new StringBuilder();
            int aliveCount = clan.AllMembers.Count(m => m.IsAlive);
            sb.AppendLine("╔════════════════════════════════════════════════════════════════════════╗");
            sb.AppendLine($"║  ТЕКСТОВИЙ ЗВІТ ПО КЛАНУ «{clan.Name.ToUpperInvariant()}»");
            sb.AppendLine("╚════════════════════════════════════════════════════════════════════════╝");
            sb.AppendLine($"• Боєздатних бійців у строю : {aliveCount} із {clan.TotalMembersCount} (Загонів: {clan.Squads.Count})");
            if (BattlefieldContext != null)
            {
                sb.AppendLine($"• Скарбниця клану           : {BattlefieldContext.PlayerGold} золота | Хід битви: #{BattlefieldContext.TurnNumber}");
                sb.AppendLine($"• Трофеї та полон           : Знищено ворогів: {BattlefieldContext.EnemiesDestroyedCount} | У полоні: {BattlefieldContext.Prisoners.Count} | Завербовано: {BattlefieldContext.PrisonersRecruitedCount}");
            }
            sb.AppendLine();

            sb.AppendLine(ClanLeader.Instance.GetLeaderFullDossier());
            sb.AppendLine();

            sb.AppendLine("=== СКЛАД ВАШИХ ЗАГОНІВ (COMPOSITE) ===");
            foreach (var squad in clan.Squads)
            {
                sb.AppendLine(RenderSquad(squad));
                sb.AppendLine();
            }

            if (BattlefieldContext != null)
            {
                sb.AppendLine("=== МИРНІ СЕЛА НА КАРТІ ===");
                foreach (var v in BattlefieldContext.Villages)
                {
                    sb.AppendLine(v.GetDetails(1));
                }
                sb.AppendLine();

                if (BattlefieldContext.Prisoners.Count > 0)
                {
                    sb.AppendLine($"=== ТАБІР ПОЛОНЕНИХ ({BattlefieldContext.Prisoners.Count} чол. — доступні для найму) ===");
                    foreach (var p in BattlefieldContext.Prisoners)
                    {
                        sb.AppendLine($"  ⛓ [{p.Id}] {p.Name} ({p.FlyweightVisual.RaceTitle}) | Зброя: {p.Weapon}");
                    }
                    sb.AppendLine();
                }

                if (BattlefieldContext.EnemyClan != null)
                {
                    var enemyClan = BattlefieldContext.EnemyClan;
                    int enemyAlive = enemyClan.AllMembers.Count(e => e.IsAlive);
                    sb.AppendLine($"=== РОЗВІДКА: ВОРОЖИЙ КЛАН «{enemyClan.Name}» (В строю: {enemyAlive}/{enemyClan.TotalMembersCount}) ===");
                    foreach (var eq in enemyClan.Squads)
                    {
                        sb.AppendLine($"  ▸ Ворожий {eq.Name} (Центр: {eq.Position}, Живих: {eq.Members.Count(m => m.IsAlive)}/{eq.Members.Count})");
                    }
                }
            }

            return sb.ToString();
        }

        public string RenderSquad(Squad squad)
        {
            var sb = new StringBuilder();
            int alive = squad.Members.Count(m => m.IsAlive);
            sb.AppendLine($"┌── {squad.Name.ToUpperInvariant()} | Центр: {squad.Position} | Живих бійців: {alive}/{squad.Members.Count}");
            foreach (var member in squad.Members)
            {
                bool isLeader = ClanLeader.Instance.IsLeader(member);
                sb.AppendLine(RenderPlayer(member, isLeader));
            }
            sb.Append("└── Кінець списку загону");
            return sb.ToString();
        }

        public string RenderPlayer(IClanMember player, bool isLeader)
        {
            string crown = isLeader ? " ★ [ГЛАВА КЛАНУ]" : string.Empty;
            return $"│  • {player.Describe()}{crown}";
        }
    }

    /// <summary>
    /// Малює розширену 2D-карту (24 x 14) у псевдографіці:
    /// W/E/D — ваші бійці, ★ — Глава клану, w/e/d — вороги, V — мирні села.
    /// </summary>
    public class PseudoGraphicRenderer : IRenderer
    {
        private readonly int _gridWidth;
        private readonly int _gridDepth;

        public string RendererName => "Режим 2: Псевдографічна 2D-карта фронту (PseudoGraphicRenderer)";
        public ICommandMediator? BattlefieldContext { get; set; }

        public PseudoGraphicRenderer(int gridWidth = 23, int gridDepth = 13)
        {
            _gridWidth = gridWidth;
            _gridDepth = gridDepth;
        }

        public string RenderClan(Clan clan)
        {
            var sb = new StringBuilder();
            sb.AppendLine("╔══════════════════════════════════════════════════════════════════════════════════════════════╗");
            sb.AppendLine($"║  ПСЕВДОГРАФІЧНА 2D-КАРТА ПОЛЯ БОЮ ({_gridWidth + 1}x{_gridDepth + 1}) — КЛАН «{clan.Name.ToUpperInvariant()}»");
            sb.AppendLine("╚══════════════════════════════════════════════════════════════════════════════════════════════╝");
            sb.AppendLine("Умовні позначення: [★W/E/D] Глава | [W/E/D] Ваші війська | [w/e/d] Ворог | [🏘V] Мирне село | [ · ] Вільно");
            sb.AppendLine();

            int maxX = _gridWidth;
            int maxY = _gridDepth;

            var playerAlive = clan.AllMembers.Where(m => m.IsAlive).ToList();
            var enemyAlive = BattlefieldContext?.EnemyClan?.AllMembers.Where(m => m.IsAlive).ToList() ?? new List<IClanMember>();
            var villages = BattlefieldContext?.Villages ?? Array.Empty<PeacefulVillage>();

            sb.Append("     X:");
            for (int x = 0; x <= maxX; x++)
                sb.Append($"{x,3}");
            sb.AppendLine();

            sb.Append("      ╔");
            for (int x = 0; x <= maxX; x++)
                sb.Append(x == maxX ? "═══╗" : "═══");
            sb.AppendLine();

            for (int y = maxY; y >= 0; y--)
            {
                string rowTag = y == maxY ? "ПІВН" : (y == 0 ? "ПІВД" : "    ");
                sb.Append($"{rowTag}Y{y,2}║");

                for (int x = 0; x <= maxX; x++)
                {
                    var pHere = playerAlive.Where(m => m.X == x && m.Y == y).ToList();
                    var eHere = enemyAlive.Where(m => m.X == x && m.Y == y).ToList();
                    var vHere = villages.FirstOrDefault(v => v.X == x && v.Y == y);

                    if (pHere.Count > 0 && eHere.Count > 0)
                    {
                        sb.Append(" ⚔ ");
                    }
                    else if (pHere.Count > 0)
                    {
                        bool hasLeader = pHere.Any(m => ClanLeader.Instance.IsLeader(m));
                        char sym = pHere[0].FlyweightVisual.MapSymbol;
                        sb.Append(hasLeader ? $"★{sym} " : (pHere.Count > 1 ? $"{sym}{pHere.Count} " : $" {sym} "));
                    }
                    else if (eHere.Count > 0)
                    {
                        char sym = char.ToLowerInvariant(eHere[0].FlyweightVisual.MapSymbol);
                        sb.Append(eHere.Count > 1 ? $"!{sym}{eHere.Count}" : $" !{sym}");
                    }
                    else if (vHere != null)
                    {
                        char vTag = vHere.Allegiance switch
                        {
                            VillageAllegiance.PlayerClan => '+',
                            VillageAllegiance.EnemyClan => '-',
                            _ => 'V'
                        };
                        sb.Append($"[{vTag}]");
                    }
                    else
                    {
                        sb.Append(" · ");
                    }
                }
                sb.AppendLine("║");
            }

            sb.Append("      ╚");
            for (int x = 0; x <= maxX; x++)
                sb.Append(x == maxX ? "═══╝" : "═══");
            sb.AppendLine();
            sb.AppendLine();

            sb.AppendLine("ВАШІ ЗАГОНИ НА КАРТІ:");
            foreach (var squad in clan.Squads)
                sb.AppendLine(RenderSquad(squad));

            if (villages.Count > 0)
            {
                sb.AppendLine("\nМИРНІ СЕЛА:");
                foreach (var v in villages)
                    sb.AppendLine($"  🏘 {v.Name} ({v.X};{v.Y}) — {v.AllegianceText}");
            }

            return sb.ToString();
        }

        public string RenderSquad(Squad squad)
        {
            var alive = squad.Members.Where(m => m.IsAlive).ToList();
            string coordsList = alive.Count > 0
                ? string.Join(", ", alive.Select(m => ClanLeader.Instance.IsLeader(m) ? $"★{m.Name}({m.X};{m.Y})[{m.Health}HP]" : $"{m.Name}({m.X};{m.Y})[{m.Health}HP]"))
                : "усі вибули";
            return $"  [{squad.Type.ToString()[0]}] {squad.Name,-14} (Центр: {squad.Position}, Живих: {alive.Count}/{squad.Members.Count}) -> {coordsList}";
        }

        public string RenderPlayer(IClanMember player, bool isLeader)
        {
            string symbol = isLeader ? $"★{player.FlyweightVisual.MapSymbol}" : $" {player.FlyweightVisual.MapSymbol}";
            return $"[{symbol}] {player.Name} @ ({player.X}; {player.Y}) HP:{player.Health}/{player.MaxHealth}";
        }
    }

    public class ClanDisplayAbstraction
    {
        public IRenderer Renderer { get; set; }

        public ClanDisplayAbstraction(IRenderer initialRenderer)
        {
            Renderer = initialRenderer ?? throw new ArgumentNullException(nameof(initialRenderer));
        }

        public string DisplayClan(Clan clan) => clan.Render(Renderer);
    }
}

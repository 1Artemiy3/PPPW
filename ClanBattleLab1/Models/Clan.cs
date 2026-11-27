using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using ClanBattleLab1.Structural.Bridge;
using ClanBattleLab1.Structural.Composite;

namespace ClanBattleLab1.Models
{
    /// <summary>
    /// Клан — кореневий вузол дерева, який об'єднує загони (Воїнів, Ельфів, Гномів)
    /// на чолі з єдиним Главою клану (Singleton ClanLeader).
    /// </summary>
    public class Clan : IClanComponent
    {
        private readonly List<Squad> _squads;

        public string Name { get; }
        public IReadOnlyList<Squad> Squads => _squads;

        /// <summary>Глава клану — посилання на обраного гравця (узгоджене з ClanLeader.Instance).</summary>
        public IClanMember Leader => ClanLeader.Instance.CurrentLeader ?? _fallbackLeader;
        private IClanMember _fallbackLeader;

        public int X => _squads.Count > 0 ? (int)Math.Round(_squads.Average(s => s.X)) : 0;
        public int Y => _squads.Count > 0 ? (int)Math.Round(_squads.Average(s => s.Y)) : 0;

        public Clan(string name, IEnumerable<Squad> squads, IClanMember leader)
        {
            Name = name;
            _squads = squads.ToList();
            _fallbackLeader = leader;
            ClanLeader.Instance.SetLeader(leader);
        }

        /// <summary>Усі гравці клану плоским списком (усі загони разом).</summary>
        public IEnumerable<IClanMember> AllMembers => _squads.SelectMany(s => s.Members);

        public int TotalMembersCount => _squads.Sum(s => s.Members.Count);

        public void RefreshLeaderReference(IClanMember newLeaderRef)
        {
            _fallbackLeader = newLeaderRef;
            ClanLeader.Instance.SetLeader(newLeaderRef);
        }

        // --- [Composite — реалізація методів IClanComponent] ---
        public void Add(IClanComponent component)
        {
            if (component is Squad squad)
            {
                _squads.Add(squad);
            }
            else
            {
                throw new ArgumentException("До клану можна додавати лише загони (Squad).");
            }
        }

        public void Remove(IClanComponent component)
        {
            if (component is Squad squad)
            {
                _squads.Remove(squad);
            }
        }

        public IReadOnlyList<IClanComponent> GetChildren() => _squads;

        public string GetDetails(int indentLevel = 0)
        {
            string indent = new string(' ', indentLevel * 2);
            var sb = new StringBuilder();
            sb.AppendLine($"{indent}=== КЛАН «{Name}» (Загонів: {_squads.Count}, Бійців: {TotalMembersCount}) ===");
            sb.AppendLine($"{indent}★ Глава клану: {Leader.Describe()}");
            foreach (var squad in _squads)
            {
                sb.AppendLine(squad.GetDetails(indentLevel + 1));
            }
            return sb.ToString().TrimEnd();
        }

        public string Render(IRenderer renderer) => renderer.RenderClan(this);
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using ClanBattleLab1.Structural.Bridge;
using ClanBattleLab1.Structural.Composite;

namespace ClanBattleLab1.Models
{
    /// <summary>
    ///  Патерн Composite (Компонувальник) — роль: Composite (Загін)]
    /// Загін — група гравців одного типу (лише Воїни, лише Ельфи або лише Гноми)
    /// з власним розташуванням на фронті клану та списком підпорядкованих гравців (Leaf).
    /// </summary>
    public class Squad : IClanComponent
    {
        private readonly List<IClanMember> _members;

        public ClanMemberType Type { get; }
        public SquadPosition Position { get; private set; }
        public IReadOnlyList<IClanMember> Members => _members;

        public string Name => Type switch
        {
            ClanMemberType.Warrior => "Загін Воїнів",
            ClanMemberType.Elf => "Загін Ельфів",
            ClanMemberType.Dwarf => "Загін Гномів",
            _ => $"Загін {Type}"
        };

        public int X => Position.X;
        public int Y => Position.Y;

        public Squad(ClanMemberType type, SquadPosition position, IEnumerable<IClanMember> members)
        {
            Type = type;
            Position = position;
            _members = members.ToList();
        }

        public void UpdateSquadPosition(SquadPosition newPosition)
        {
            Position = newPosition;
        }

        public void ReplaceMember(int index, IClanMember decoratedMember)
        {
            if (index >= 0 && index < _members.Count)
            {
                bool wasLeader = ClanLeader.Instance.IsLeader(_members[index]);
                _members[index] = decoratedMember;
                if (wasLeader)
                {
                    ClanLeader.Instance.SetLeader(decoratedMember);
                }
            }
        }

        // --- [Composite — реалізація методів IClanComponent] ---
        public void Add(IClanComponent component)
        {
            if (component is IClanMember member)
            {
                _members.Add(member);
            }
            else
            {
                throw new ArgumentException("До загону можна додавати лише гравців (IClanMember).");
            }
        }

        public void Remove(IClanComponent component)
        {
            if (component is IClanMember member)
            {
                _members.Remove(member);
            }
        }

        public IReadOnlyList<IClanComponent> GetChildren() => _members;

        public string GetDetails(int indentLevel = 0)
        {
            string indent = new string(' ', indentLevel * 2);
            var sb = new StringBuilder();
            sb.AppendLine($"{indent}▸ {Name} [Базова позиція фронту: {Position}, Бійців: {_members.Count}]:");
            foreach (var member in _members)
            {
                string leaderTag = ClanLeader.Instance.IsLeader(member) ? " ★ [ГЛАВА КЛАНУ]" : string.Empty;
                sb.AppendLine($"{member.GetDetails(indentLevel + 1)}{leaderTag}");
            }
            return sb.ToString().TrimEnd();
        }

        public string Render(IRenderer renderer) => renderer.RenderSquad(this);
    }
}

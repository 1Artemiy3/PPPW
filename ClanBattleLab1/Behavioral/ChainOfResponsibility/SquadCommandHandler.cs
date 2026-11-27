using System.Text;
using ClanBattleLab1.Behavioral.Mediator;
using ClanBattleLab1.Models;

namespace ClanBattleLab1.Behavioral.ChainOfResponsibility
{
    /// <summary>
    ///  Патерн Chain of Responsibility (Ланцюжок обов'язків) — роль: Handler]
    /// Базовий обробник команд для загонів клану.
    /// Загони вишиковуються в ланцюжок:
    /// Загін Воїнів (WarriorSquadHandler) -> Загін Ельфів (ElfSquadHandler) -> Загін Гномів (DwarfSquadHandler).
    /// Команда передається по ланцюжку, поки цільовий загін не перехопить і не виконає її через BattlefieldMediator.
    /// </summary>
    public abstract class SquadCommandHandler
    {
        protected readonly Squad ManagedSquad;
        protected readonly ICommandMediator Mediator;
        protected SquadCommandHandler? NextHandler;

        protected SquadCommandHandler(Squad managedSquad, ICommandMediator mediator)
        {
            ManagedSquad = managedSquad;
            Mediator = mediator;
        }

        public SquadCommandHandler SetNext(SquadCommandHandler nextHandler)
        {
            NextHandler = nextHandler;
            return nextHandler;
        }

        protected abstract ClanMemberType HandledSquadType { get; }

        public virtual string HandleCommand(ClanCommand command)
        {
            var sb = new StringBuilder();

            bool isTargetedAtThisSquad = command.TargetSquadType == null || command.TargetSquadType == HandledSquadType;

            if (isTargetedAtThisSquad)
            {
                sb.AppendLine($"▶ [Chain of Responsibility: {ManagedSquad.Name}] ПЕРЕХОПИВ наказ «{command.CommandTitle}» від Глави {command.IssuedByLeaderName}!");
                sb.AppendLine(Mediator.ExecuteSquadCommand(ManagedSquad, command));

                // Якщо команда адресована ВСІМ загонам (TargetSquadType == null), передаємо її далі по ланцюжку
                if (command.TargetSquadType == null && NextHandler != null)
                {
                    sb.AppendLine($"  ↳ [Chain] Оскільки наказ загальний («Усі загони»), передаємо далі по ланцюжку...");
                    sb.AppendLine(NextHandler.HandleCommand(command));
                }
            }
            else
            {
                sb.AppendLine($"⏭ [Chain of Responsibility: {ManagedSquad.Name}] Наказ призначено для «{command.TargetTitle}» — пропускає та передає наступній ланці.");
                if (NextHandler != null)
                {
                    sb.AppendLine(NextHandler.HandleCommand(command));
                }
                else
                {
                    sb.AppendLine($"⚠ [Chain] Досягнуто кінця ланцюжка, цільовий загін не знайдено.");
                }
            }

            return sb.ToString().TrimEnd();
        }
    }

    /// <summary>
    ///  ConcreteHandler 1 — Обробник команд Загону Воїнів (1-ша ланка ланцюжка)]
    /// </summary>
    public class WarriorSquadHandler : SquadCommandHandler
    {
        public WarriorSquadHandler(Squad squad, ICommandMediator mediator)
            : base(squad, mediator)
        {
        }

        protected override ClanMemberType HandledSquadType => ClanMemberType.Warrior;
    }

    /// <summary>
    ///  ConcreteHandler 2 — Обробник команд Загону Ельфів (2-га ланка ланцюжка)]
    /// </summary>
    public class ElfSquadHandler : SquadCommandHandler
    {
        public ElfSquadHandler(Squad squad, ICommandMediator mediator)
            : base(squad, mediator)
        {
        }

        protected override ClanMemberType HandledSquadType => ClanMemberType.Elf;
    }

    /// <summary>
    ///  ConcreteHandler 3 — Обробник команд Загону Гномів (3-тя ланка ланцюжка)]
    /// </summary>
    public class DwarfSquadHandler : SquadCommandHandler
    {
        public DwarfSquadHandler(Squad squad, ICommandMediator mediator)
            : base(squad, mediator)
        {
        }

        protected override ClanMemberType HandledSquadType => ClanMemberType.Dwarf;
    }
}

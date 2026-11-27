using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using ClanBattleLab1.Generation;
using ClanBattleLab1.Models;
using ClanBattleLab1.Structural.Decorator;

namespace ClanBattleLab1.Behavioral.Mediator
{
    /// <summary>
    /// Координує взаємодію між кланом гравця, ворожим кланом, мирними селами
    /// та табором полонених на тактичній карті поля бою (24 x 14), підтримує створення
    /// та відновлення знімків стану битви (BattlefieldMemento).
    /// </summary>
    public interface ICommandMediator
    {
        int FrontWidth { get; }
        int FrontDepth { get; }

        Clan? PlayerClan { get; set; }
        Clan? EnemyClan { get; set; }
        IReadOnlyList<PeacefulVillage> Villages { get; }
        IReadOnlyList<IClanMember> Prisoners { get; }

        BattleDirective CurrentDirective { get; set; }
        BattleOutcome CurrentOutcome { get; }
        GamePhase CurrentPhase { get; set; }
        IEnemyAiStrategy EnemyAiStrategy { get; set; }

        int PlayerGold { get; set; }
        int TurnNumber { get; }
        int EnemiesDestroyedCount { get; }
        int EnemiesCapturedCount { get; }
        int PrisonersRecruitedCount { get; }

        void SubscribeObserver(IBattleObserver observer);
        void NotifyObservers(string category, string message);

        void InitializeBattlefield(Clan playerClan, Clan enemyClan);
        string ExecuteSquadCommand(Squad squad, ClanCommand command);
        string ExecuteSpecialAbility(ClanMemberType? targetSquadType);
        string ExecuteEnemyAiTurn();
        string RecruitPrisoner(int prisonerIndex);
        string RecruitAllPrisoners();
        string RecruitVillageMilitia(ClanMemberType preferredType);
        BattleOutcome CheckBattleOutcome();

   
        BattlefieldMemento CreateMemento(string snapshotTitle = "Чекпоінт");
        void RestoreMemento(BattlefieldMemento memento);
    }

  
    public class BattlefieldMediator : ICommandMediator
    {
        private readonly List<PeacefulVillage> _villages = new();
        private readonly List<IClanMember> _prisoners = new();
        private readonly List<IBattleObserver> _observers = new();
        private readonly Dictionary<ClanMemberType, ICharacterFactory> _factories = new()
        {
            { ClanMemberType.Warrior, new WarriorFactory() },
            { ClanMemberType.Elf, new ElfFactory() },
            { ClanMemberType.Dwarf, new DwarfFactory() }
        };

        public int FrontWidth { get; }
        public int FrontDepth { get; }

        public Clan? PlayerClan { get; set; }
        public Clan? EnemyClan { get; set; }
        public IReadOnlyList<PeacefulVillage> Villages => _villages;
        public IReadOnlyList<IClanMember> Prisoners => _prisoners;

        public BattleDirective CurrentDirective { get; set; } = BattleDirective.CaptureEnemy;
        public BattleOutcome CurrentOutcome { get; private set; } = BattleOutcome.Ongoing;
        public GamePhase CurrentPhase { get; set; } = GamePhase.PlayerTurn;
        public IEnemyAiStrategy EnemyAiStrategy { get; set; } = new AggressiveAiStrategy();

        public int PlayerGold { get; set; } = 120;
        public int TurnNumber { get; private set; } = 1;
        public int EnemiesDestroyedCount { get; private set; }
        public int EnemiesCapturedCount { get; private set; }
        public int PrisonersRecruitedCount { get; private set; }

        public BattlefieldMediator(int frontWidth = 23, int frontDepth = 13)
        {
            FrontWidth = frontWidth;
            FrontDepth = frontDepth;
        }

        public void SubscribeObserver(IBattleObserver observer)
        {
            if (observer != null && !_observers.Contains(observer))
                _observers.Add(observer);
        }

        public void NotifyObservers(string category, string message)
        {
            foreach (var obs in _observers)
                obs.OnBattleEvent(category, message);
        }

        public void InitializeBattlefield(Clan playerClan, Clan enemyClan)
        {
            PlayerClan = playerClan;
            EnemyClan = enemyClan;
            CurrentOutcome = BattleOutcome.Ongoing;
            CurrentPhase = GamePhase.PlayerTurn;
            PlayerGold = 120;
            TurnNumber = 1;
            EnemiesDestroyedCount = 0;
            EnemiesCapturedCount = 0;
            PrisonersRecruitedCount = 0;
            _prisoners.Clear();

            _villages.Clear();
            _villages.Add(new PeacefulVillage("Ясенева Долина", x: 4, y: 5, population: 140, goldPerTurn: 20, healAmount: 12));
            _villages.Add(new PeacefulVillage("Кам'яний Брід", x: 11, y: 6, population: 185, goldPerTurn: 25, healAmount: 15));
            _villages.Add(new PeacefulVillage("Золотий Колос", x: 18, y: 5, population: 150, goldPerTurn: 25, healAmount: 12));
            _villages.Add(new PeacefulVillage("Срібна Затока", x: 12, y: 9, population: 160, goldPerTurn: 30, healAmount: 15));

            UpdateVillagesControl(out _);
            NotifyObservers("Кампанія", $"Розпочато нову битву! Клан «{playerClan.Name}» проти «{enemyClan.Name}» ({EnemyAiStrategy.Title}).");
        }

        public string ExecuteSquadCommand(Squad squad, ClanCommand command)
        {
            if (squad == null)
                throw new ArgumentNullException(nameof(squad));

            CurrentPhase = GamePhase.PlayerTurn;

            var sb = new StringBuilder();
            var aliveMembers = squad.Members.Where(m => m.IsAlive).ToList();
            if (aliveMembers.Count == 0)
            {
                return $"  [Mediator] У загоні «{squad.Name}» не залишилось боєздатних бійців.";
            }

            if (EnemyClan != null)
            {
                foreach (var e in EnemyClan.AllMembers)
                    e.LastDamageTaken = 0;
            }

            sb.AppendLine($"  [Mediator -> {squad.Name}] Виконання наказу «{command.CommandTitle}»:");

            var enemies = (IReadOnlyList<IClanMember>?)EnemyClan?.AllMembers.Where(e => e.IsAlive).ToList()
                          ?? Array.Empty<IClanMember>();

            bool captureMode = CurrentDirective == BattleDirective.CaptureEnemy;

            switch (command.CommandType)
            {
                case CommandType.Forward:
                    foreach (var member in aliveMembers)
                        sb.AppendLine($"    • {member.MoveForward(FrontWidth, FrontDepth)}");
                    break;

                case CommandType.Backward:
                    foreach (var member in aliveMembers)
                        sb.AppendLine($"    • {member.MoveBackward(FrontWidth, FrontDepth)}");
                    break;

                case CommandType.Left:
                    foreach (var member in aliveMembers)
                        sb.AppendLine($"    • {member.MoveLeft(FrontWidth, FrontDepth)}");
                    break;

                case CommandType.Right:
                    foreach (var member in aliveMembers)
                        sb.AppendLine($"    • {member.MoveRight(FrontWidth, FrontDepth)}");
                    break;

                case CommandType.Defend:
                    foreach (var member in aliveMembers)
                        sb.AppendLine($"    • {member.EnterDefenseStance()}");
                    break;

                case CommandType.Retreat:
                    foreach (var member in aliveMembers)
                        sb.AppendLine($"    • {member.Retreat(FrontWidth, FrontDepth)}");
                    break;

                case CommandType.SpecialAbility:
                    sb.AppendLine(ExecuteSquadSpecialAbilityInternal(squad, enemies, captureMode));
                    break;

                case CommandType.Fight:
                case CommandType.AutoAct:
                    foreach (var member in aliveMembers)
                    {
                        string actLog = member.PerformTacticalAction(
                            enemies,
                            _villages,
                            FrontWidth,
                            FrontDepth,
                            captureMode,
                            out var capturedEnemy,
                            out var killedEnemy);

                        sb.AppendLine($"    {actLog}");
                        RegisterCombatTrophies(capturedEnemy, killedEnemy, sb);
                    }
                    break;
            }

            RecalculateSquadCenter(squad);

            if (UpdateVillagesControl(out string villageLog) && !string.IsNullOrWhiteSpace(villageLog))
            {
                sb.AppendLine(villageLog);
            }

            CheckBattleOutcome();
            return sb.ToString().TrimEnd();
        }

        /// <summary>
        /// Спеціальні вміння рас: «Крик воїна» (натхнення +20 HP і прорив), «Залп ельфів» (далекобійний обстріл на 6 кл.), «Землетрус гномів» (удар по площі).
        /// </summary>
        public string ExecuteSpecialAbility(ClanMemberType? targetSquadType)
        {
            if (PlayerClan == null)
                return "Спочатку створіть клан.";

            var enemies = (IReadOnlyList<IClanMember>?)EnemyClan?.AllMembers.Where(e => e.IsAlive).ToList()
                          ?? Array.Empty<IClanMember>();
            bool captureMode = CurrentDirective == BattleDirective.CaptureEnemy;

            var sb = new StringBuilder();
            foreach (var squad in PlayerClan.Squads)
            {
                if (targetSquadType != null && squad.Type != targetSquadType.Value)
                    continue;
                sb.AppendLine(ExecuteSquadSpecialAbilityInternal(squad, enemies, captureMode));
                RecalculateSquadCenter(squad);
            }

            CheckBattleOutcome();
            string res = sb.ToString().TrimEnd();
            NotifyObservers("Спецздібність", res);
            return res;
        }

        private string ExecuteSquadSpecialAbilityInternal(Squad squad, IReadOnlyList<IClanMember> enemies, bool captureMode)
        {
            var alive = squad.Members.Where(m => m.IsAlive).ToList();
            if (alive.Count == 0)
                return $"    • {squad.Name}: немає живих бійців.";

            var sb = new StringBuilder();
            switch (squad.Type)
            {
                case ClanMemberType.Warrior:
                    sb.AppendLine("    🔥 [СПЕЦЗДІБНІСТЬ ВОЇНІВ: «БОЙОВИЙ КРИК ЛЕГІОНУ»]");
                    foreach (var w in alive)
                    {
                        w.Heal(20);
                        w.GainExperience(25);
                        w.MoveForward(FrontWidth, FrontDepth);
                        var adjEnemy = enemies.FirstOrDefault(e => e.IsAlive && Math.Max(Math.Abs(e.X - w.X), Math.Abs(e.Y - w.Y)) <= 2);
                        if (adjEnemy != null)
                        {
                            int dmg = adjEnemy.TakeDamage(w.WeaponObject.BaseDamage + 15, captureMode, out bool cap, out bool kill);
                            w.IsAttacking = true;
                            sb.AppendLine($"      • {w.Name} (+20 HP) з криком проривається вперед і б'є {adjEnemy.Name} на -{dmg} HP!");
                            RegisterCombatTrophies(cap ? adjEnemy : null, kill ? adjEnemy : null, sb);
                        }
                    }
                    break;

                case ClanMemberType.Elf:
                    sb.AppendLine("    🏹 [СПЕЦЗДІБНІСТЬ ЕЛЬФІВ: «ЗОРЯНИЙ ЗАЛП СТРІЛ» (радіус 6 клітинок)]");
                    foreach (var elf in alive)
                    {
                        var target = enemies
                            .Where(e => e.IsAlive && Math.Max(Math.Abs(e.X - elf.X), Math.Abs(e.Y - elf.Y)) <= 6)
                            .OrderBy(e => e.Health)
                            .FirstOrDefault();

                        if (target != null)
                        {
                            elf.IsAttacking = true;
                            int dmg = target.TakeDamage(elf.WeaponObject.BaseDamage + 12, captureMode, out bool cap, out bool kill);
                            elf.GainExperience(40);
                            sb.AppendLine($"      • {elf.Name} накриває стрілами {target.Name} на дистанції -> -{dmg} HP!");
                            RegisterCombatTrophies(cap ? target : null, kill ? target : null, sb);
                        }
                    }
                    break;

                case ClanMemberType.Dwarf:
                    sb.AppendLine("    🔨 [СПЕЦЗДІБНІСТЬ ГНОМІВ: «ЗЕМЛЕТРУС МОЛОТІВ» (удар по площі + оборона)]");
                    foreach (var dwarf in alive)
                    {
                        dwarf.EnterDefenseStance();
                        var nearbyEnemies = enemies
                            .Where(e => e.IsAlive && Math.Max(Math.Abs(e.X - dwarf.X), Math.Abs(e.Y - dwarf.Y)) <= 2)
                            .ToList();

                        foreach (var ne in nearbyEnemies)
                        {
                            dwarf.IsAttacking = true;
                            int dmg = ne.TakeDamage(dwarf.WeaponObject.BaseDamage + 10, captureMode, out bool cap, out bool kill);
                            dwarf.GainExperience(45);
                            sb.AppendLine($"      • Землетрус {dwarf.Name} оглушує {ne.Name} на -{dmg} HP!");
                            RegisterCombatTrophies(cap ? ne : null, kill ? ne : null, sb);
                        }
                    }
                    break;
            }

            return sb.ToString().TrimEnd();
        }

        private void RegisterCombatTrophies(IClanMember? capturedEnemy, IClanMember? killedEnemy, StringBuilder sb)
        {
            if (capturedEnemy != null && !_prisoners.Contains(capturedEnemy))
            {
                _prisoners.Add(capturedEnemy);
                EnemiesCapturedCount++;
                PlayerGold += 15;
                string msg = $"⛓ Ворожий боєць {capturedEnemy.Name} [{capturedEnemy.Id}] взятий у полон (+15 золота)!";
                sb.AppendLine($"      {msg}");
                NotifyObservers("Полон", msg);
            }

            if (killedEnemy != null)
            {
                EnemiesDestroyedCount++;
                PlayerGold += 30;
                string msg = $"🔥 Ворожий боєць {killedEnemy.Name} [{killedEnemy.Id}] знищений (+30 золота)!";
                sb.AppendLine($"      {msg}");
                NotifyObservers("Знищення", msg);
            }
        }

        /// <summary>
        /// Виконує автономний хід Ворожого клану  за обраною стратегією (Aggressive / Cautious / Economic).
        /// </summary>
        public string ExecuteEnemyAiTurn()
        {
            if (EnemyClan == null || PlayerClan == null)
                return "Ворожий клан не ініціалізовано.";

            if (CurrentOutcome != BattleOutcome.Ongoing)
                return "Битву вже завершено.";

            CurrentPhase = GamePhase.EnemyTurn;
            TurnNumber++;

            var sb = new StringBuilder();
            sb.AppendLine($"═══ 👹 ХІД ВОРОЖОГО КЛАНУ «{EnemyClan.Name}» (Хід #{TurnNumber} | {EnemyAiStrategy.Title}) ═══");

            var playerAlive = PlayerClan.AllMembers.Where(m => m.IsAlive).ToList();
            foreach (var p in playerAlive)
                p.LastDamageTaken = 0;

            var enemyAlive = EnemyClan.AllMembers.Where(m => m.IsAlive).ToList();
            foreach (var m in enemyAlive)
            {
                m.IsAttacking = false;
                m.LastDamageTaken = 0;
            }

            foreach (var squad in EnemyClan.Squads)
            {
                var squadAlive = squad.Members.Where(m => m.IsAlive).ToList();
                if (squadAlive.Count == 0) continue;

                sb.AppendLine($"  ▸ Ворожий {squad.Name}:");
                foreach (var enemy in squadAlive)
                {
                    string aiAction = EnemyAiStrategy.ExecuteEnemyUnitAction(
                        enemy,
                        playerAlive,
                        _villages,
                        FrontWidth,
                        FrontDepth,
                        out var killedPlayerMember);

                    sb.AppendLine($"    • {aiAction}");
                    if (killedPlayerMember != null)
                    {
                        string fallenMsg = $"⚠ Наш боєць {killedPlayerMember.Name} [{killedPlayerMember.Id}] пав у бою!";
                        sb.AppendLine($"      {fallenMsg}");
                        NotifyObservers("Втрата", fallenMsg);
                    }
                }
                RecalculateSquadCenter(squad);
            }

            string economyLog = ProcessVillagesTurnSupport();
            if (!string.IsNullOrWhiteSpace(economyLog))
                sb.AppendLine(economyLog);

            var outcome = CheckBattleOutcome();
            if (outcome == BattleOutcome.PlayerVictory)
            {
                CurrentPhase = GamePhase.Victory;
                NotifyObservers("Перемога", "🏆 Усі сили ворога розгромлені або взяті в полон!");
            }
            else if (outcome == BattleOutcome.PlayerDefeat)
            {
                CurrentPhase = GamePhase.Defeat;
                NotifyObservers("Поразка", "💀 Війська вашого клану зазнали поразки.");
            }
            else
            {
                CurrentPhase = GamePhase.PlayerTurn;
            }

            return sb.ToString().TrimEnd();
        }

        private bool UpdateVillagesControl(out string logMessage)
        {
            var sb = new StringBuilder();
            bool changed = false;

            var playerUnits = PlayerClan?.AllMembers.Where(m => m.IsAlive).ToList() ?? new List<IClanMember>();
            var enemyUnits = EnemyClan?.AllMembers.Where(m => m.IsAlive).ToList() ?? new List<IClanMember>();

            foreach (var village in _villages)
            {
                bool playerNear = playerUnits.Any(u => Math.Abs(u.X - village.X) <= 2 && Math.Abs(u.Y - village.Y) <= 2);
                bool enemyNear = enemyUnits.Any(u => Math.Abs(u.X - village.X) <= 2 && Math.Abs(u.Y - village.Y) <= 2);

                if (playerNear && !enemyNear && village.Allegiance != VillageAllegiance.PlayerClan)
                {
                    village.SetState(PlayerControlledVillageState.Instance);
                    PlayerGold += village.GoldPerTurn;
                    changed = true;
                    string msg = $"🏘 Село «{village.Name}» ({village.X}; {village.Y}) перейшло під ваш захист (+{village.GoldPerTurn} золота)!";
                    sb.AppendLine($"  {msg}");
                    NotifyObservers("Село", msg);
                }
                else if (enemyNear && !playerNear && village.Allegiance != VillageAllegiance.EnemyClan)
                {
                    village.SetState(EnemyControlledVillageState.Instance);
                    changed = true;
                    string msg = $"⚠ Ворог захопив село «{village.Name}» ({village.X}; {village.Y})!";
                    sb.AppendLine($"  {msg}");
                    NotifyObservers("Село", msg);
                }
            }

            logMessage = sb.ToString().TrimEnd();
            return changed;
        }

        private string ProcessVillagesTurnSupport()
        {
            UpdateVillagesControl(out string captureLog);
            var sb = new StringBuilder();
            if (!string.IsNullOrWhiteSpace(captureLog))
                sb.AppendLine(captureLog);

            var playerUnits = PlayerClan?.AllMembers.Where(m => m.IsAlive).ToList() ?? new List<IClanMember>();
            int totalGoldAdded = 0;
            int healedUnits = 0;

            foreach (var village in _villages)
            {
                int income = village.CurrentState.CalculateGoldIncome(village);
                if (income > 0)
                {
                    totalGoldAdded += income;
                    int healAmt = village.CurrentState.CalculateAllyHeal(village);
                    foreach (var ally in playerUnits.Where(u => Math.Abs(u.X - village.X) <= 2 && Math.Abs(u.Y - village.Y) <= 2 && u.Health < u.MaxHealth))
                    {
                        ally.Heal(healAmt);
                        healedUnits++;
                    }
                }
            }

            if (totalGoldAdded > 0)
            {
                PlayerGold += totalGoldAdded;
                string econMsg = $"💰 Мирні села принесли +{totalGoldAdded} золота (Скарбниця: {PlayerGold}) та підлікували {healedUnits} бійців.";
                sb.AppendLine($"  {econMsg}");
                NotifyObservers("Економіка", econMsg);
            }

            return sb.ToString().TrimEnd();
        }

        public string RecruitPrisoner(int prisonerIndex)
        {
            if (PlayerClan == null)
                return "Спочатку створіть клан.";

            if (prisonerIndex < 0 || prisonerIndex >= _prisoners.Count)
                return "Оберіть полоненого зі списку табору полонених.";

            const int recruitCost = 25;
            if (PlayerGold < recruitCost)
                return $"Недостатньо золота для найму полоненого (потрібно {recruitCost} золота, у скарбниці: {PlayerGold}).";

            IClanMember prisoner = _prisoners[prisonerIndex];
            _prisoners.RemoveAt(prisonerIndex);

            PlayerGold -= recruitCost;
            PrisonersRecruitedCount++;

            if (EnemyClan != null)
            {
                foreach (var eq in EnemyClan.Squads)
                    eq.Remove(prisoner);
            }

            prisoner.IsEnemy = false;
            prisoner.Health = prisoner.MaxHealth;
            prisoner.TransitionToState(HealthyUnitState.Instance);

            var targetSquad = PlayerClan.Squads.FirstOrDefault(s => s.Type == prisoner.Type) ?? PlayerClan.Squads.First();
            int spawnX = Math.Clamp(targetSquad.Position.X + (targetSquad.Members.Count % 3) - 1, 0, FrontWidth);
            int spawnY = Math.Clamp(targetSquad.Position.Y, 0, FrontDepth);
            prisoner.SetCoordinates(spawnX, spawnY);
            prisoner.LastActionLog = "🤝 Перейшов на бік вашого клану!";

            targetSquad.Add(prisoner);
            RecalculateSquadCenter(targetSquad);

            string msg = $"🤝 Полонений {prisoner.Name} [{prisoner.Id}] приєднався до «{targetSquad.Name}» на ({spawnX}; {spawnY}) (-{recruitCost} золота)!";
            NotifyObservers("Вербування", msg);
            return msg;
        }

        public string RecruitAllPrisoners()
        {
            if (_prisoners.Count == 0)
                return "Табір полонених порожній.";

            var sb = new StringBuilder();
            int recruitedNow = 0;

            while (_prisoners.Count > 0 && PlayerGold >= 25)
            {
                sb.AppendLine(RecruitPrisoner(0));
                recruitedNow++;
            }

            if (recruitedNow == 0)
                return "Недостатньо золота (потрібно 25 золота за кожного полоненого).";

            return sb.ToString().TrimEnd();
        }

        public string RecruitVillageMilitia(ClanMemberType preferredType)
        {
            if (PlayerClan == null)
                return "Спочатку створіть клан.";

            var friendlyVillage = _villages.FirstOrDefault(v => v.Allegiance == VillageAllegiance.PlayerClan);
            if (friendlyVillage == null)
                return "Жодне мирне село ще не взято під захист вашого клану! Підведіть загін до села на карті (🏘).";

            const int militiaCost = 35;
            if (PlayerGold < militiaCost)
                return $"Для екіпірування добровольця потрібно {militiaCost} золота (у скарбниці: {PlayerGold}).";

            var targetSquad = PlayerClan.Squads.FirstOrDefault(s => s.Type == preferredType) ?? PlayerClan.Squads.First();
            var sampleMember = targetSquad.Members.FirstOrDefault();
            if (sampleMember == null)
                return "Не знайдено загін для приєднання добровольця.";

            PlayerGold -= militiaCost;
            string recruitName = $"Доброволець-{targetSquad.Members.Count + 1}";
            IClanMember newFighter = sampleMember.Clone(recruitName, friendlyVillage.X, friendlyVillage.Y);
            newFighter.IsEnemy = false;
            newFighter.Health = newFighter.MaxHealth;
            newFighter.TransitionToState(HealthyUnitState.Instance);
            newFighter.LastActionLog = $"🏘 Прибув із села «{friendlyVillage.Name}»";

            targetSquad.Add(newFighter);
            RecalculateSquadCenter(targetSquad);

            string msg = $"🏘 Житель села «{friendlyVillage.Name}» вступив у «{targetSquad.Name}» як {newFighter.Name} [{newFighter.Id}] (-{militiaCost} золота)!";
            NotifyObservers("Ополчення", msg);
            return msg;
        }

        private void RecalculateSquadCenter(Squad squad)
        {
            var alive = squad.Members.Where(m => m.IsAlive).ToList();
            if (alive.Count > 0)
            {
                int avgX = Math.Clamp((int)Math.Round(alive.Average(m => m.X)), 0, FrontWidth);
                int avgY = Math.Clamp((int)Math.Round(alive.Average(m => m.Y)), 0, FrontDepth);
                squad.UpdateSquadPosition(new SquadPosition(avgX, avgY));
            }
        }

        public BattleOutcome CheckBattleOutcome()
        {
            if (PlayerClan == null || EnemyClan == null)
                return BattleOutcome.Ongoing;

            int playerAlive = PlayerClan.AllMembers.Count(m => m.IsAlive);
            int enemyAlive = EnemyClan.AllMembers.Count(m => m.IsAlive);

            if (enemyAlive == 0 && playerAlive > 0)
                CurrentOutcome = BattleOutcome.PlayerVictory;
            else if (playerAlive == 0)
                CurrentOutcome = BattleOutcome.PlayerDefeat;
            else
                CurrentOutcome = BattleOutcome.Ongoing;

            return CurrentOutcome;
        }

       
        public BattlefieldMemento CreateMemento(string snapshotTitle = "Чекпоінт")
        {
            var memento = new BattlefieldMemento
            {
                SnapshotTitle = snapshotTitle,
                CreatedAt = DateTime.Now,
                PlayerClanName = PlayerClan?.Name ?? "Залізний Легіон",
                TurnNumber = TurnNumber,
                PlayerGold = PlayerGold,
                CurrentDirective = CurrentDirective,
                CurrentOutcome = CurrentOutcome,
                CurrentPhase = CurrentPhase,
                EnemiesDestroyedCount = EnemiesDestroyedCount,
                EnemiesCapturedCount = EnemiesCapturedCount,
                PrisonersRecruitedCount = PrisonersRecruitedCount
            };

            if (PlayerClan != null)
            {
                foreach (var u in PlayerClan.AllMembers)
                    memento.PlayerUnits.Add(ToUnitDto(u, ClanLeader.Instance.IsLeader(u)));
            }

            if (EnemyClan != null)
            {
                foreach (var e in EnemyClan.AllMembers)
                    memento.EnemyUnits.Add(ToUnitDto(e, false));
            }

            foreach (var p in _prisoners)
                memento.PrisonerUnits.Add(ToUnitDto(p, false));

            foreach (var v in _villages)
            {
                memento.Villages.Add(new VillageMementoDto
                {
                    Name = v.Name,
                    X = v.X,
                    Y = v.Y,
                    Allegiance = v.Allegiance
                });
            }

            return memento;
        }

        private static UnitMementoDto ToUnitDto(IClanMember unit, bool isLeader)
        {
            return new UnitMementoDto
            {
                Id = unit.Id,
                Name = unit.Name,
                Type = unit.Type,
                X = unit.X,
                Y = unit.Y,
                Health = unit.Health,
                Level = unit.Level,
                Experience = unit.Experience,
                StateKind = unit.CurrentState.Kind,
                IsEnemy = unit.IsEnemy,
                IsLeader = isLeader,
                Color = unit.Color,
                Height = unit.Height,
                ClothingType = unit.ClothingType,
                LastActionLog = unit.LastActionLog
            };
        }

        public void RestoreMemento(BattlefieldMemento memento)
        {
            if (memento == null || PlayerClan == null || EnemyClan == null)
                return;

            TurnNumber = memento.TurnNumber;
            PlayerGold = memento.PlayerGold;
            CurrentDirective = memento.CurrentDirective;
            CurrentOutcome = memento.CurrentOutcome;
            CurrentPhase = memento.CurrentPhase;
            EnemiesDestroyedCount = memento.EnemiesDestroyedCount;
            EnemiesCapturedCount = memento.EnemiesCapturedCount;
            PrisonersRecruitedCount = memento.PrisonersRecruitedCount;

            RestoreClanSquadsFromDtos(PlayerClan, memento.PlayerUnits, isEnemyClan: false);
            RestoreClanSquadsFromDtos(EnemyClan, memento.EnemyUnits, isEnemyClan: true);

            _prisoners.Clear();
            foreach (var pDto in memento.PrisonerUnits)
            {
                var existingInEnemy = EnemyClan.AllMembers.FirstOrDefault(e => e.Id == pDto.Id || e.Name == pDto.Name);
                if (existingInEnemy != null)
                {
                    existingInEnemy.RestoreFromSnapshot(pDto.X, pDto.Y, pDto.Health, pDto.Level, pDto.Experience, UnitStateKind.Captured, true, pDto.LastActionLog);
                    _prisoners.Add(existingInEnemy);
                }
                else
                {
                    var created = BuildUnitFromDto(pDto);
                    _prisoners.Add(created);
                }
            }

            foreach (var vDto in memento.Villages)
            {
                var village = _villages.FirstOrDefault(v => v.Name == vDto.Name);
                if (village != null)
                    village.Allegiance = vDto.Allegiance;
            }

            NotifyObservers("Memento", $"Відновлено станбитви: «{memento.SnapshotTitle}» (Хід #{TurnNumber}, Золото: {PlayerGold}).");
        }

        private void RestoreClanSquadsFromDtos(Clan clan, List<UnitMementoDto> unitDtos, bool isEnemyClan)
        {
            var existingPool = clan.AllMembers.ToDictionary(m => m.Name, m => m);

            foreach (var squad in clan.Squads)
            {
                var currentMembers = squad.Members.ToList();
                foreach (var m in currentMembers)
                    squad.Remove(m);

                var squadDtos = unitDtos.Where(d => d.Type == squad.Type).ToList();
                foreach (var dto in squadDtos)
                {
                    IClanMember unit;
                    if (existingPool.TryGetValue(dto.Name, out var found))
                    {
                        unit = found;
                        unit.RestoreFromSnapshot(dto.X, dto.Y, dto.Health, dto.Level, dto.Experience, dto.StateKind, dto.IsEnemy, dto.LastActionLog);
                    }
                    else
                    {
                        unit = BuildUnitFromDto(dto);
                    }

                    squad.Add(unit);
                    if (!isEnemyClan && dto.IsLeader)
                    {
                        ClanLeader.Instance.SetLeader(unit);
                    }
                }

                RecalculateSquadCenter(squad);
            }
        }

        private IClanMember BuildUnitFromDto(UnitMementoDto dto)
        {
            var factory = _factories[dto.Type];
            IClanMember unit = factory.CreateCharacter(dto.Name, dto.X, dto.Y);
            unit.RestoreFromSnapshot(dto.X, dto.Y, dto.Health, dto.Level, dto.Experience, dto.StateKind, dto.IsEnemy, dto.LastActionLog);

            if (!dto.IsEnemy && (dto.Color != "Стандартний" || dto.ClothingType != "Базове спорядження"))
            {
                unit = new AppearanceDecorator(unit, dto.Color, dto.Height);
                if (dto.ClothingType != "Базове спорядження")
                    unit = new ClothingDecorator(unit, dto.ClothingType);
            }

            return unit;
        }
    }
}

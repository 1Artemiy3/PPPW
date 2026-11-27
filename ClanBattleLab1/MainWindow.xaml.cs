using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using ClanBattleLab1.Behavioral;
using ClanBattleLab1.Behavioral.Mediator;
using ClanBattleLab1.Generation;
using ClanBattleLab1.Models;
using ClanBattleLab1.Reporting;
using ClanBattleLab1.Repository;
using ClanBattleLab1.Services;
using ClanBattleLab1.Structural.Bridge;
using ClanBattleLab1.Structural.Flyweight;
using ClanBattleLab1.Validation;

namespace ClanBattleLab1
{
    public class WpfProgressReporter : IProgressReporter
    {
        private readonly Action<int, string> _onProgress;

        public WpfProgressReporter(Action<int, string> onProgress)
        {
            _onProgress = onProgress;
        }

        public void ReportProgress(int percentage, string stage) => _onProgress(percentage, stage);
    }

    public partial class MainWindow : Window
    {
        // Великий масштаб тактичної карти: 24 колонки (0..23) x 14 рядків (0..13)
        private const int GridWidth = 23;
        private const int GridDepth = 13;

        private ClanBattleService _clanBattleService = null!;
        private IClanRepository _repository = null!;
        private PseudoGraphicRenderer _pseudoGraphicRenderer = null!;
        private bool _useLightMapTheme;
        private bool _fogOfWarEnabled;
        private BitmapImage? _villageIconBitmap;

        // Перетягування карти мишею (Pan) при збільшеному масштабі
        private bool _isPanningMap;
        private Point _panStartMousePos;
        private double _panStartOffsetX;
        private double _panStartOffsetY;

        private bool _isFullscreen = false;
        private WindowStyle _prevWindowStyle;
        private WindowState _prevWindowState;
        private ResizeMode _prevResizeMode;
        private bool _prevTopmost;

        public MainWindow()
        {
            InitializeComponent();
            InitializeCompositionRoot();
            LoadVisualAssets();
            FormInitialClan();
        }

        private void InitializeCompositionRoot()
        {
            var generators = new List<IClanMemberGenerator>
            {
                new WarriorGenerator(),
                new ElfGenerator(),
                new DwarfGenerator()
            };

            _repository = new InMemoryClanRepository();
            _pseudoGraphicRenderer = new PseudoGraphicRenderer(GridWidth, GridDepth);

            var progressReporter = new WpfProgressReporter((pct, stage) =>
            {
                StatusStageText.Text = $"[{pct}%] {stage}";
            });

            var summaryWriter = new BridgeClanSummaryWriter(_pseudoGraphicRenderer);
            var mediator = new BattlefieldMediator(GridWidth, GridDepth);

            _clanBattleService = new ClanBattleService(
                memberGenerators: generators,
                squadSizeProvider: new RandomSquadSizeProvider(minSize: 3, maxSize: 6),
                positionGenerator: new RandomSquadPositionGenerator(frontWidth: GridWidth, frontDepth: GridDepth),
                leaderSelector: new RandomLeaderSelector(),
                validator: new ClanValidator(),
                repository: _repository,
                progressReporter: progressReporter,
                summaryWriter: summaryWriter,
                commandMediator: mediator);

            // Підписуємо вікно на оновлення журналу подій бою (Observer)
            _clanBattleService.LogObserver.EntryAdded += _ =>
            {
                TxtBattleLog.Text = _clanBattleService.LogObserver.GetFormattedLog();
                BtnToggleLogDrawer.Content = $"📜 Журнал ({_clanBattleService.LogObserver.Entries.Count})";
            };
        }

        private void LoadVisualAssets()
        {
            TrySetImage(MainMenuBgImage, "Assets/MenuBackground.jpg");
            TrySetImage(MenuCrestLogoImage, "Assets/ClanLogo.png");
            TrySetImage(HeaderLogoImage, "Assets/ClanLogo.png");
            TrySetImage(LeaderCrestImage, "Assets/LeaderCrest.png");
            TrySetImage(DossierCrestImage, "Assets/LeaderCrest.png");

            if (!TrySetImage(BtnPlaySpriteImage, "Assets/BtnPlay.png"))
                BtnPlayFallbackText.Visibility = Visibility.Visible;

            if (!TrySetImage(BtnSettingsSpriteImage, "Assets/BtnSettings.png"))
                BtnSettingsFallbackText.Visibility = Visibility.Visible;

            if (!TrySetImage(BtnExitSpriteImage, "Assets/Exid.png") && !TrySetImage(BtnExitSpriteImage, "Assets/BtnExit.png"))
                BtnExitFallbackText.Visibility = Visibility.Visible;

            TrySetImage(BattlefieldMapImage, "Assets/BattlefieldMapDark.jpg");

            TrySetImage(ImgWarriorPortrait, "Assets/WarriorPortrait.png");
            TrySetImage(ImgElfPortrait, "Assets/ElfPortrait.png");
            TrySetImage(ImgDwarfPortrait, "Assets/DwarfPortrait.png");

            _villageIconBitmap = TryLoadBitmap("Assets/VillageIcon.png");
        }

        private static BitmapImage? TryLoadBitmap(string relativePath)
        {
            try
            {
                string fullPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, relativePath);
                if (!File.Exists(fullPath))
                    fullPath = System.IO.Path.GetFullPath(relativePath);

                if (File.Exists(fullPath))
                {
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.UriSource = new Uri(fullPath, UriKind.Absolute);
                    bitmap.EndInit();
                    return bitmap;
                }
            }
            catch
            {
            }
            return null;
        }

        private static bool TrySetImage(Image targetControl, string relativePath)
        {
            var bmp = TryLoadBitmap(relativePath);
            if (bmp != null)
            {
                targetControl.Source = bmp;
                return true;
            }
            return false;
        }

        private static string GetUkrainianUnitStateName(UnitStateKind kind) => kind switch
        {
            UnitStateKind.Healthy => "Боєздатний",
            UnitStateKind.Wounded => "Поранений (<32%)",
            UnitStateKind.Defending => "В обороні (Броня ×2)",
            UnitStateKind.Captured => "У полоні",
            UnitStateKind.Dead => "Полеглий",
            _ => kind.ToString()
        };

        private static string GetUkrainianPhaseName(GamePhase phase) => phase switch
        {
            GamePhase.Menu => "Меню",
            GamePhase.PlayerTurn => "Ваш хід",
            GamePhase.EnemyTurn => "Хід ворога",
            GamePhase.Victory => "Перемога",
            GamePhase.Defeat => "Поразка",
            _ => phase.ToString()
        };

        private void FormInitialClan()
        {
            string clanName = string.IsNullOrWhiteSpace(TxtClanName.Text) ? "Залізний Легіон" : TxtClanName.Text.Trim();
            var squadTypes = new[] { ClanMemberType.Warrior, ClanMemberType.Elf, ClanMemberType.Dwarf };

            _clanBattleService.FormClan(clanName, squadTypes);
            RefreshAllVisuals();
        }

        private void EnsureValidLeaderReference(Clan clan)
        {
            var currentLeader = ClanLeader.Instance.CurrentLeader;
            if (currentLeader != null)
            {
                var matchedInClan = clan.AllMembers.FirstOrDefault(m => m.Id == currentLeader.Id || m.Name == currentLeader.Name);
                if (matchedInClan != null && !ReferenceEquals(matchedInClan, currentLeader))
                {
                    ClanLeader.Instance.SetLeader(matchedInClan);
                    return;
                }
                if (matchedInClan != null)
                    return;
            }

            var fallback = clan.AllMembers.FirstOrDefault(m => m.IsAlive) ?? clan.AllMembers.FirstOrDefault();
            if (fallback != null)
                ClanLeader.Instance.SetLeader(fallback);
        }

        private void RefreshAllVisuals()
        {
            var clan = _repository.GetLast();
            if (clan == null)
                return;

            EnsureValidLeaderReference(clan);

            var mediator = _clanBattleService.Mediator;
            int playerAlive = clan.AllMembers.Count(m => m.IsAlive);
            int enemyAlive = mediator.EnemyClan?.AllMembers.Count(m => m.IsAlive) ?? 0;
            int playerVillages = mediator.Villages.Count(v => v.Allegiance == VillageAllegiance.PlayerClan);

            HeaderClanNameText.Text = $"КЛАН: {clan.Name.ToUpperInvariant()}";
            HeaderStatsText.Text = $"⚔ Бійці: {playerAlive}/{clan.TotalMembersCount} | 👹 Ворог: {enemyAlive} | 🏘 Села: {playerVillages}/{mediator.Villages.Count}";
            HeaderEconomyText.Text = $"💰 Золото: {mediator.PlayerGold} | ⛓ Полон: {mediator.Prisoners.Count} (Найм: {mediator.PrisonersRecruitedCount}) | 💀 Знищено: {mediator.EnemiesDestroyedCount} | Хід #{mediator.TurnNumber} [{GetUkrainianPhaseName(mediator.CurrentPhase)}]";

            var history = _clanBattleService.CommandHistory;
            BtnUndoCommand.Content = $"↩ Скасувати ({history.UndoCount})";
            BtnRedoCommand.Content = $"↪ Повторити ({history.RedoCount})";
            BtnExecuteQueue.Content = $"▶ Виконати чергу ({history.PlannedQueue.Count})";

            CmbMementoSlots.Items.Clear();
            foreach (var slot in _clanBattleService.Caretaker.Slots)
            {
                CmbMementoSlots.Items.Add(slot.DisplaySummary);
            }
            if (CmbMementoSlots.Items.Count > 0)
                CmbMementoSlots.SelectedIndex = 0;

            var leader = ClanLeader.Instance.CurrentLeader;
            if (leader != null)
            {
                string leaderStatus = leader.IsAlive
                    ? $"Рів.{leader.Level} | HP: {leader.Health}/{leader.MaxHealth} | {GetUkrainianUnitStateName(leader.CurrentState.Kind)}"
                    : "💀 ПОЛЕГЛИЙ";
                LeaderTitleText.Text = $"★ ГЛАВА: {leader.Name} [{leader.Id}] ({leader.FlyweightVisual.RaceTitle})";
                LeaderDetailsText.Text = $"{leaderStatus} | Коорд: ({leader.X}; {leader.Y}) | Захист: {leader.CurrentState.GetEffectiveDefense(leader)}";
                TrySetImage(LeaderAvatarImage, leader.FlyweightVisual.AvatarAssetPath);

                if (LeaderDossierOverlay.Visibility == Visibility.Visible)
                    PopulateLeaderDossierModal(leader);
            }

            foreach (var squad in clan.Squads)
            {
                int aliveCount = squad.Members.Count(m => m.IsAlive);
                int avgLevel = squad.Members.Count > 0 ? (int)Math.Round(squad.Members.Average(m => m.Level)) : 1;
                string summary = $"В строю: {aliveCount}/{squad.Members.Count} | Рів: {avgLevel} | Центр: {squad.Position}";
                var first = squad.Members.FirstOrDefault(m => m.IsAlive) ?? squad.Members.FirstOrDefault();
                string details = first != null
                    ? $"Зброя: {first.Weapon}\nЗахист: {first.CurrentState.GetEffectiveDefense(first)} | Стан: {GetUkrainianUnitStateName(first.CurrentState.Kind)}\nДія: {first.LastActionLog}"
                    : "Усі бійці вибули";
                string combined = $"{squad.Name.ToUpperInvariant()}\n{summary}\n{details}";

                switch (squad.Type)
                {
                    case ClanMemberType.Warrior:
                        TxtWarriorDescription.Text = combined;
                        break;
                    case ClanMemberType.Elf:
                        TxtElfDescription.Text = combined;
                        break;
                    case ClanMemberType.Dwarf:
                        TxtDwarfDescription.Text = combined;
                        break;
                }
            }

            TxtPrisonersCountLabel.Text = $"У таборі полонених: {mediator.Prisoners.Count} бійців (Найм: 25 золота)";
            LstPrisoners.Items.Clear();
            for (int i = 0; i < mediator.Prisoners.Count; i++)
            {
                var p = mediator.Prisoners[i];
                LstPrisoners.Items.Add($"{i + 1}. [{p.Id}] {p.Name} ({p.FlyweightVisual.RaceTitle}, Рів.{p.Level}) — {p.Weapon}");
            }
            if (LstPrisoners.Items.Count > 0)
                LstPrisoners.SelectedIndex = 0;

            DrawBattlefieldCanvas(clan);
            CheckAndAnnounceOutcome();
        }

        private void PopulateLeaderDossierModal(IClanMember leader)
        {
            var clan = _repository.GetLast();
            string clanTitle = clan != null ? $"Клан «{clan.Name}»" : "Ваш клан";
            DossierSubtitleText.Text = $"{clanTitle} — Верховний командувач війська";

            TrySetImage(DossierPortraitImage, leader.FlyweightVisual.PortraitAssetPath);

            int effectiveDef = leader.CurrentState.GetEffectiveDefense(leader);
            int totalDamage = leader.WeaponObject.BaseDamage + (leader.Level - 1) * 5 + 10;
            string terrainName = BattlefieldTerrain.GetTerrainName(BattlefieldTerrain.GetTerrainAt(leader.X, leader.Y));

            DossierNameValue.Text = $"{leader.Name} [{leader.Id}]";
            DossierRaceValue.Text = $"{leader.FlyweightVisual.RaceTitle} (Загін: {leader.Type})";
            DossierLevelValue.Text = $"Рівень {leader.Level} (Досвід: {leader.Experience} / 100 XP)";
            DossierDefenseValue.Text = $"{effectiveDef} од. (базовий: {leader.Defense})";
            DossierCoordsValue.Text = $"({leader.X}; {leader.Y}) — {terrainName}";
            DossierWeaponValue.Text = $"{leader.Weapon} (шкода: {totalDamage} з бонусом лідера, дальність: {leader.WeaponObject.Range} кл.)";
            DossierMovementValue.Text = leader.MovementType;
            DossierAppearanceValue.Text = $"Колір: {leader.Color} | Зріст: {leader.Height} см";
            DossierClothingValue.Text = leader.ClothingType;
            DossierCommandsValue.Text = $"{ClanLeader.Instance.CommandsIssuedCount} наказів за поточну битву";

            DossierHpBarLabel.Text = $"Здоров'я: {leader.Health} / {leader.MaxHealth} HP";
            DossierHpProgressBar.Maximum = Math.Max(1, leader.MaxHealth);
            DossierHpProgressBar.Value = Math.Clamp(leader.Health, 0, leader.MaxHealth);

            string stateText = GetUkrainianUnitStateName(leader.CurrentState.Kind).ToUpperInvariant();
            DossierStateBadgeText.Text = stateText;

            switch (leader.CurrentState.Kind)
            {
                case UnitStateKind.Healthy:
                    DossierStateBadgeBorder.Background = new SolidColorBrush(Color.FromRgb(20, 83, 45));
                    DossierStateBadgeBorder.BorderBrush = Brushes.LimeGreen;
                    DossierHpProgressBar.Foreground = Brushes.LimeGreen;
                    break;
                case UnitStateKind.Defending:
                    DossierStateBadgeBorder.Background = new SolidColorBrush(Color.FromRgb(30, 58, 138));
                    DossierStateBadgeBorder.BorderBrush = Brushes.Cyan;
                    DossierHpProgressBar.Foreground = Brushes.DeepSkyBlue;
                    break;
                case UnitStateKind.Wounded:
                    DossierStateBadgeBorder.Background = new SolidColorBrush(Color.FromRgb(124, 45, 18));
                    DossierStateBadgeBorder.BorderBrush = Brushes.Orange;
                    DossierHpProgressBar.Foreground = Brushes.Orange;
                    break;
                default:
                    DossierStateBadgeBorder.Background = new SolidColorBrush(Color.FromRgb(127, 29, 29));
                    DossierStateBadgeBorder.BorderBrush = Brushes.Crimson;
                    DossierHpProgressBar.Foreground = Brushes.Crimson;
                    break;
            }
        }

        private bool IsCellVisibleInFog(int x, int y, IReadOnlyList<IClanMember> playerAlive, IReadOnlyList<PeacefulVillage> villages)
        {
            if (!_fogOfWarEnabled)
                return true;

            if (playerAlive.Any(u => Math.Max(Math.Abs(u.X - x), Math.Abs(u.Y - y)) <= 4))
                return true;

            if (villages.Any(v => v.Allegiance == VillageAllegiance.PlayerClan && Math.Max(Math.Abs(v.X - x), Math.Abs(v.Y - y)) <= 3))
                return true;

            return false;
        }

        /// <summary>
        /// Малює велику тактичну карту (24 x 14) без жодного накладання фішок і тексту:
        /// Бійці в одній клітинці групуються в чіткий маркер зі значком кількості «×N»,
        /// а підписи сіл та числа шкоди рознесені за рівнями ZIndex та позиціями.
        /// </summary>
        private void DrawBattlefieldCanvas(Clan clan)
        {
            BattlefieldCanvas.Children.Clear();

            double width = Math.Max(980, BattlefieldContainer.ActualWidth);
            double height = Math.Max(540, BattlefieldContainer.ActualHeight);

            double marginLeft = 40;
            double marginTop = 26;
            double marginRight = 18;
            double marginBottom = 24;

            double gridPixelWidth = Math.Max(300, width - marginLeft - marginRight);
            double gridPixelHeight = Math.Max(260, height - marginTop - marginBottom);

            int cols = GridWidth + 1;
            int rows = GridDepth + 1;

            double cellW = gridPixelWidth / cols;
            double cellH = gridPixelHeight / rows;

            var mediator = _clanBattleService.Mediator;
            var playerAlive = clan.AllMembers.Where(m => m.IsAlive).ToList();

            // 0. Малюємо клітинки рельєфу (Ліс, Гори, Річка, Міст) та Туман війни
            for (int y = 0; y <= GridDepth; y++)
            {
                int rowFromTop = GridDepth - y;
                double cellTop = marginTop + rowFromTop * cellH;

                for (int x = 0; x <= GridWidth; x++)
                {
                    double cellLeft = marginLeft + x * cellW;
                    TerrainType terrain = BattlefieldTerrain.GetTerrainAt(x, y);

                    if (terrain != TerrainType.Plains)
                    {
                        Brush terrainFill = terrain switch
                        {
                            TerrainType.Forest => new SolidColorBrush(Color.FromArgb(65, 22, 163, 74)),
                            TerrainType.Mountain => new SolidColorBrush(Color.FromArgb(75, 120, 113, 108)),
                            TerrainType.River => new SolidColorBrush(Color.FromArgb(95, 14, 116, 144)),
                            TerrainType.Bridge => new SolidColorBrush(Color.FromArgb(115, 180, 130, 70)),
                            _ => Brushes.Transparent
                        };

                        var terrainRect = new Rectangle
                        {
                            Width = cellW,
                            Height = cellH,
                            Fill = terrainFill,
                            IsHitTestVisible = false
                        };
                        Canvas.SetLeft(terrainRect, cellLeft);
                        Canvas.SetTop(terrainRect, cellTop);
                        Panel.SetZIndex(terrainRect, 0);
                        BattlefieldCanvas.Children.Add(terrainRect);

                        string terrainIcon = terrain switch
                        {
                            TerrainType.Forest => "🌲",
                            TerrainType.Mountain => "⛰",
                            TerrainType.River => "🌊",
                            TerrainType.Bridge => "🌉",
                            _ => ""
                        };

                        var tIcon = new TextBlock
                        {
                            Text = terrainIcon,
                            FontSize = 9,
                            Opacity = 0.55,
                            IsHitTestVisible = false
                        };
                        Canvas.SetLeft(tIcon, cellLeft + 2);
                        Canvas.SetTop(tIcon, cellTop + 1);
                        Panel.SetZIndex(tIcon, 1);
                        BattlefieldCanvas.Children.Add(tIcon);
                    }

                    if (!IsCellVisibleInFog(x, y, playerAlive, mediator.Villages))
                    {
                        var fogRect = new Rectangle
                        {
                            Width = cellW + 0.5,
                            Height = cellH + 0.5,
                            Fill = new SolidColorBrush(Color.FromArgb(185, 8, 12, 22)),
                            IsHitTestVisible = false
                        };
                        Canvas.SetLeft(fogRect, cellLeft);
                        Canvas.SetTop(fogRect, cellTop);
                        Panel.SetZIndex(fogRect, 15);
                        BattlefieldCanvas.Children.Add(fogRect);
                    }
                }
            }

            var gridLineBrush = new SolidColorBrush(Color.FromArgb(75, 148, 163, 184));
            var labelBrush = new SolidColorBrush(Color.FromRgb(203, 213, 225));

            // Вертикальні лінії сітки X
            for (int x = 0; x <= cols; x++)
            {
                double px = marginLeft + x * cellW;
                var lineX = new Line
                {
                    X1 = px,
                    Y1 = marginTop,
                    X2 = px,
                    Y2 = marginTop + gridPixelHeight,
                    Stroke = gridLineBrush,
                    StrokeThickness = 1,
                    IsHitTestVisible = false
                };
                Panel.SetZIndex(lineX, 1);
                BattlefieldCanvas.Children.Add(lineX);

                if (x < cols)
                {
                    var lblX = new TextBlock
                    {
                        Text = $"{x}",
                        Foreground = labelBrush,
                        FontSize = 10,
                        FontWeight = FontWeights.SemiBold
                    };
                    Canvas.SetLeft(lblX, px + cellW / 2 - 5);
                    Canvas.SetTop(lblX, 5);
                    BattlefieldCanvas.Children.Add(lblX);
                }
            }

            // Горизонтальні лінії сітки Y
            for (int r = 0; r <= rows; r++)
            {
                double py = marginTop + r * cellH;
                var lineY = new Line
                {
                    X1 = marginLeft,
                    Y1 = py,
                    X2 = marginLeft + gridPixelWidth,
                    Y2 = py,
                    Stroke = gridLineBrush,
                    StrokeThickness = 1,
                    IsHitTestVisible = false
                };
                Panel.SetZIndex(lineY, 1);
                BattlefieldCanvas.Children.Add(lineY);

                if (r < rows)
                {
                    int logicalY = GridDepth - r;
                    var lblY = new TextBlock
                    {
                        Text = $"Y{logicalY}",
                        Foreground = labelBrush,
                        FontSize = 10,
                        FontWeight = FontWeights.SemiBold
                    };
                    Canvas.SetLeft(lblY, 6);
                    Canvas.SetTop(lblY, py + cellH / 2 - 7);
                    BattlefieldCanvas.Children.Add(lblY);
                }
            }

            // Збираємо всіх живих бійців для перевірки сусідства з селами
            var allMapUnits = new List<IClanMember>();
            allMapUnits.AddRange(playerAlive);
            if (mediator.EnemyClan != null)
            {
                allMapUnits.AddRange(mediator.EnemyClan.AllMembers.Where(m =>
                    m.IsAlive && IsCellVisibleInFog(m.X, m.Y, playerAlive, mediator.Villages)));
            }

            // 1. Малюємо МИРНІ СЕЛА на карті
            foreach (var village in mediator.Villages)
            {
                int vx = Math.Clamp(village.X, 0, GridWidth);
                int vy = Math.Clamp(village.Y, 0, GridDepth);
                int rowFromTop = GridDepth - vy;

                double cellLeft = marginLeft + vx * cellW;
                double cellTop = marginTop + rowFromTop * cellH;

                bool hasUnitOnVillage = allMapUnits.Any(u => u.X == vx && u.Y == vy);
                double vSize = Math.Clamp(Math.Min(cellW, cellH) * (hasUnitOnVillage ? 0.92 : 1.18), 26, 46);
                double left = hasUnitOnVillage ? cellLeft + 1 : cellLeft + (cellW - vSize) / 2;
                double top = hasUnitOnVillage ? cellTop + 1 : cellTop + (cellH - vSize) / 2;

                Brush borderColor = village.Allegiance switch
                {
                    VillageAllegiance.PlayerClan => Brushes.LimeGreen,
                    VillageAllegiance.EnemyClan => Brushes.Crimson,
                    _ => Brushes.Gold
                };

                var villageCard = new Border
                {
                    Width = vSize,
                    Height = vSize,
                    Background = new SolidColorBrush(Color.FromArgb(215, 30, 41, 59)),
                    BorderBrush = borderColor,
                    BorderThickness = new Thickness(2.0),
                    CornerRadius = new CornerRadius(vSize / 2),
                    ToolTip = village.GetDetails()
                };

                if (_villageIconBitmap != null)
                {
                    villageCard.Child = new Image
                    {
                        Source = _villageIconBitmap,
                        Stretch = Stretch.UniformToFill
                    };
                }
                else
                {
                    villageCard.Child = new TextBlock
                    {
                        Text = "🏘",
                        FontSize = 15,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center
                    };
                }

                Canvas.SetLeft(villageCard, left);
                Canvas.SetTop(villageCard, top);
                Panel.SetZIndex(villageCard, 3);
                BattlefieldCanvas.Children.Add(villageCard);

                var vNameBanner = new Border
                {
                    Background = new SolidColorBrush(Color.FromArgb(220, 15, 23, 42)),
                    BorderBrush = borderColor,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(3),
                    Padding = new Thickness(4, 1, 4, 1),
                    IsHitTestVisible = false,
                    Child = new TextBlock
                    {
                        Text = $"🏘 {village.Name}",
                        Foreground = Brushes.White,
                        FontSize = 8.5,
                        FontWeight = FontWeights.SemiBold
                    }
                };
                Canvas.SetLeft(vNameBanner, cellLeft - 10);
                Canvas.SetTop(vNameBanner, cellTop + cellH - 3);
                Panel.SetZIndex(vNameBanner, 4);
                BattlefieldCanvas.Children.Add(vNameBanner);
            }

            // 2. Малюємо БІЙЦІВ: групуємо за клітинкою (X, Y) та стороною (IsEnemy),
            // щоб у кожній клітинці був лише ОДИН чіткий маркер на сторону зі значком «×N» без накладання тексту!
            var groupedByCell = allMapUnits.GroupBy(m => (m.X, m.Y));

            foreach (var cellGroup in groupedByCell)
            {
                int cx = Math.Clamp(cellGroup.Key.X, 0, GridWidth);
                int cy = Math.Clamp(cellGroup.Key.Y, 0, GridDepth);
                int rowFromTop = GridDepth - cy;

                double cellLeft = marginLeft + cx * cellW;
                double cellTop = marginTop + rowFromTop * cellH;

                var factionStacks = cellGroup.GroupBy(m => m.IsEnemy).OrderBy(g => g.Key).ToList();
                bool bothFactionsPresent = factionStacks.Count > 1;

                for (int sIdx = 0; sIdx < factionStacks.Count; sIdx++)
                {
                    var stackUnits = factionStacks[sIdx].ToList();
                    int stackCount = stackUnits.Count;

                    // Пріоритетно показуємо Главу клану або бійця найвищого рівня в цій клітинці
                    var representative = stackUnits
                        .OrderByDescending(u => ClanLeader.Instance.IsLeader(u))
                        .ThenByDescending(u => u.Level)
                        .ThenByDescending(u => u.Health)
                        .First();

                    bool hasLeader = stackUnits.Any(u => ClanLeader.Instance.IsLeader(u));
                    bool anyDefending = stackUnits.Any(u => u.IsDefending);
                    bool anyAttacking = stackUnits.Any(u => u.IsAttacking);
                    bool anyWounded = stackUnits.Any(u => u.CurrentState.Kind == UnitStateKind.Wounded);

                    double badgeW = Math.Clamp(Math.Min(cellW, cellH) * 0.76, 24, 38);
                    double badgeH = badgeW;

                    double offsetX = bothFactionsPresent ? (sIdx == 0 ? -cellW * 0.20 : cellW * 0.20) : 0;
                    double left = cellLeft + (cellW - badgeW) / 2 + offsetX;
                    double top = cellTop + (cellH - badgeH) / 2;

                    Brush fillBrush = representative.IsEnemy ? GetEnemyBrush(representative.Type) : GetRaceBrush(representative.Type);
                    Brush borderBrush = hasLeader
                        ? Brushes.Gold
                        : (anyDefending ? Brushes.Cyan : (anyWounded ? Brushes.Orange : (representative.IsEnemy ? Brushes.OrangeRed : GetDecoratorAccentBrush(representative.Color))));

                    string tooltipHeader = stackCount > 1
                        ? $"📍 Клітинка ({cx}; {cy}) — {stackCount} бійців:\n" + string.Join("\n", stackUnits.Select(u => $"• {u.Describe()}"))
                        : $"{(representative.IsEnemy ? "👹 ВОРОГ: " : "🛡 ВАШ БОЄЦЬ: ")}{representative.Describe()}\nОстання дія: {representative.LastActionLog}";

                    var tokenBorder = new Border
                    {
                        Width = badgeW,
                        Height = badgeH,
                        Background = fillBrush,
                        BorderBrush = borderBrush,
                        BorderThickness = new Thickness(hasLeader ? 2.8 : 1.8),
                        CornerRadius = new CornerRadius(representative.IsEnemy ? 5 : (hasLeader ? 7 : 15)),
                        Cursor = Cursors.Hand,
                        Tag = representative,
                        ToolTip = tooltipHeader
                    };

                    tokenBorder.MouseLeftButtonDown += UnitToken_MouseLeftButtonDown;

                    string prefix = hasLeader ? "★" : (representative.IsEnemy ? "☠" : (anyDefending ? "🛡" : ""));
                    string mainLabel = $"{prefix}{representative.FlyweightVisual.MapSymbol}";
                    if (stackCount == 1 && representative.Level > 1)
                    {
                        mainLabel += representative.Level.ToString();
                    }

                    tokenBorder.Child = new TextBlock
                    {
                        Text = mainLabel,
                        Foreground = hasLeader ? Brushes.Gold : Brushes.White,
                        FontWeight = FontWeights.Bold,
                        FontSize = 10.5,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center
                    };

                    Canvas.SetLeft(tokenBorder, left);
                    Canvas.SetTop(tokenBorder, top);
                    Panel.SetZIndex(tokenBorder, 10);
                    BattlefieldCanvas.Children.Add(tokenBorder);

                    // Якщо в клітинці більше 1 бійця — малюємо чіткий золотистий бейдж кількості «×N» у кутку маркера
                    if (stackCount > 1)
                    {
                        var countBadge = new Border
                        {
                            Background = new SolidColorBrush(Color.FromRgb(15, 23, 42)),
                            BorderBrush = hasLeader ? Brushes.Gold : Brushes.LightSkyBlue,
                            BorderThickness = new Thickness(1),
                            CornerRadius = new CornerRadius(5),
                            Padding = new Thickness(3, 0, 3, 0),
                            IsHitTestVisible = false,
                            Child = new TextBlock
                            {
                                Text = $"×{stackCount}",
                                Foreground = Brushes.Gold,
                                FontSize = 8.5,
                                FontWeight = FontWeights.ExtraBold
                            }
                        };
                        Canvas.SetLeft(countBadge, left + badgeW - 11);
                        Canvas.SetTop(countBadge, top + badgeH - 10);
                        Panel.SetZIndex(countBadge, 12);
                        BattlefieldCanvas.Children.Add(countBadge);
                    }

                    // Смужка здоров'я (HP Bar) над маркером (усереднене HP групи в клітинці)
                    double totalHp = stackUnits.Sum(u => u.Health);
                    double totalMaxHp = Math.Max(1, stackUnits.Sum(u => u.MaxHealth));
                    double hpRatio = Math.Clamp(totalHp / totalMaxHp, 0.0, 1.0);

                    var hpBg = new Rectangle
                    {
                        Width = badgeW,
                        Height = 4,
                        Fill = new SolidColorBrush(Color.FromRgb(25, 28, 38)),
                        Stroke = Brushes.Black,
                        StrokeThickness = 0.5,
                        IsHitTestVisible = false
                    };
                    Canvas.SetLeft(hpBg, left);
                    Canvas.SetTop(hpBg, top - 5);
                    Panel.SetZIndex(hpBg, 11);
                    BattlefieldCanvas.Children.Add(hpBg);

                    var hpFg = new Rectangle
                    {
                        Width = Math.Max(2, badgeW * hpRatio),
                        Height = 4,
                        Fill = representative.IsEnemy
                            ? Brushes.OrangeRed
                            : (hpRatio > 0.5 ? Brushes.LimeGreen : (hpRatio > 0.32 ? Brushes.Gold : Brushes.Red)),
                        IsHitTestVisible = false
                    };
                    Canvas.SetLeft(hpFg, left);
                    Canvas.SetTop(hpFg, top - 5);
                    Panel.SetZIndex(hpFg, 11);
                    BattlefieldCanvas.Children.Add(hpFg);

                    // Єдине чітке спливаюче число сумарної шкоди над клітинкою (без накладання)
                    int totalDmgTaken = stackUnits.Sum(u => u.LastDamageTaken);
                    if (totalDmgTaken > 0)
                    {
                        var dmgBorder = new Border
                        {
                            Background = new SolidColorBrush(Color.FromArgb(220, 127, 29, 29)),
                            BorderBrush = Brushes.Gold,
                            BorderThickness = new Thickness(0.8),
                            CornerRadius = new CornerRadius(3),
                            Padding = new Thickness(3, 0.5, 3, 0.5),
                            IsHitTestVisible = false,
                            Child = new TextBlock
                            {
                                Text = $"-{totalDmgTaken} HP",
                                Foreground = Brushes.Yellow,
                                FontWeight = FontWeights.ExtraBold,
                                FontSize = 9
                            }
                        };
                        Canvas.SetLeft(dmgBorder, left - 2);
                        Canvas.SetTop(dmgBorder, top - 19);
                        Panel.SetZIndex(dmgBorder, 25);
                        BattlefieldCanvas.Children.Add(dmgBorder);
                    }

                    if (anyAttacking)
                    {
                        var pulse = new Ellipse
                        {
                            Width = badgeW + 8,
                            Height = badgeH + 8,
                            Stroke = representative.IsEnemy ? Brushes.Crimson : Brushes.Gold,
                            StrokeThickness = 2.0,
                            StrokeDashArray = new DoubleCollection { 2, 1 },
                            IsHitTestVisible = false
                        };
                        Canvas.SetLeft(pulse, left - 4);
                        Canvas.SetTop(pulse, top - 4);
                        Panel.SetZIndex(pulse, 9);
                        BattlefieldCanvas.Children.Add(pulse);
                    }
                }
            }
        }

        private void UnitToken_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is Border border && border.Tag is IClanMember clickedUnit)
            {
                e.Handled = true;
                if (!clickedUnit.IsEnemy)
                {
                    CmbCommandTargetSquad.SelectedIndex = clickedUnit.Type switch
                    {
                        ClanMemberType.Warrior => 1,
                        ClanMemberType.Elf => 2,
                        ClanMemberType.Dwarf => 3,
                        _ => 0
                    };
                }
                StatusStageText.Text = $"🎯 Обрано: {clickedUnit.Describe()}";
            }
        }

        private void CheckAndAnnounceOutcome()
        {
            var mediator = _clanBattleService.Mediator;
            var outcome = mediator.CheckBattleOutcome();

            if (outcome == BattleOutcome.PlayerVictory)
            {
                MapActionBannerText.Text = "🏆 ПЕРЕМОГА ВАШОГО КЛАНУ!";
                MapActionBannerText.Foreground = Brushes.Gold;
                MessageBox.Show(
                    this,
                    $"🏆 ВІТАЄМО З ПЕРЕМОГОЮ!\n\n" +
                    $"Клан «{_repository.GetLast()?.Name}» повністю розгромив сили ворога!\n" +
                    $"• Знищено ворогів: {mediator.EnemiesDestroyedCount}\n" +
                    $"• Взято в полон: {mediator.EnemiesCapturedCount}\n" +
                    $"• Завербовано до вашого війська: {mediator.PrisonersRecruitedCount}\n" +
                    $"• Скарбниця клану: {mediator.PlayerGold} золота",
                    "Перемога у Битві Кланів!",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            else if (outcome == BattleOutcome.PlayerDefeat)
            {
                MapActionBannerText.Text = "💀 ПОРАЗКА КЛАНУ...";
                MapActionBannerText.Foreground = Brushes.Crimson;
                MessageBox.Show(
                    this,
                    "💀 Ваші загони зазнали поразки у бою.\nСкористайтесь «Скасувати хід (Ctrl+Z)», «Завантажити (F9)» або почніть «Нову битву»!",
                    "Поразка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
        }

        private static Brush GetRaceBrush(ClanMemberType type) => type switch
        {
            ClanMemberType.Warrior => new SolidColorBrush(Color.FromRgb(185, 58, 58)),
            ClanMemberType.Elf => new SolidColorBrush(Color.FromRgb(42, 142, 92)),
            ClanMemberType.Dwarf => new SolidColorBrush(Color.FromRgb(54, 108, 170)),
            _ => Brushes.SlateGray
        };

        private static Brush GetEnemyBrush(ClanMemberType type) => type switch
        {
            ClanMemberType.Warrior => new SolidColorBrush(Color.FromRgb(115, 22, 48)),
            ClanMemberType.Elf => new SolidColorBrush(Color.FromRgb(88, 28, 135)),
            ClanMemberType.Dwarf => new SolidColorBrush(Color.FromRgb(68, 32, 82)),
            _ => Brushes.DarkSlateGray
        };

        private static Brush GetDecoratorAccentBrush(string colorName) => colorName switch
        {
            "Багряний" => Brushes.Crimson,
            "Смарагдовий" => Brushes.SpringGreen,
            "Вогняно-золотий" => Brushes.Orange,
            "Кобальтовий" => Brushes.DeepSkyBlue,
            "Сріблясто-місячний" => Brushes.LightCyan,
            "Темний обсидіан" => Brushes.MediumPurple,
            "Бронзово-золотий" => Brushes.Goldenrod,
            _ => Brushes.Black
        };

        private ClanMemberType? GetSelectedTargetSquad(ComboBox comboBox)
        {
            return comboBox.SelectedIndex switch
            {
                1 => ClanMemberType.Warrior,
                2 => ClanMemberType.Elf,
                3 => ClanMemberType.Dwarf,
                _ => null
            };
        }

        // ==================== ОБРОБНИКИ ПОДІЙ ТА ДОСЬЄ ГЛАВИ КЛАНУ ====================

        private void BtnGenerateClan_Click(object sender, RoutedEventArgs e)
        {
            FormInitialClan();
            MapActionBannerText.Text = "Нову кампанію розпочато!";
            MapActionBannerText.Foreground = Brushes.LightSkyBlue;
        }

        private void CmbEnemyAiStrategy_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_clanBattleService == null) return;
            _clanBattleService.Mediator.EnemyAiStrategy = CmbEnemyAiStrategy.SelectedIndex switch
            {
                1 => new CautiousAiStrategy(),
                2 => new EconomicAiStrategy(),
                _ => new AggressiveAiStrategy()
            };
            StatusStageText.Text = $"Встановлено стратегію ШІ ворога: {_clanBattleService.Mediator.EnemyAiStrategy.Title}";
            RefreshAllVisuals();
        }

        private void BtnShowLeaderDossier_Click(object sender, RoutedEventArgs e)
        {
            var clan = _repository?.GetLast();
            if (clan != null)
                EnsureValidLeaderReference(clan);

            var leader = ClanLeader.Instance.CurrentLeader;
            if (leader == null)
            {
                StatusStageText.Text = "Главу клану ще не обрано.";
                return;
            }

            PopulateLeaderDossierModal(leader);
            LeaderDossierOverlay.Visibility = Visibility.Visible;
        }

        private void BtnCloseLeaderDossier_Click(object sender, RoutedEventArgs e)
        {
            LeaderDossierOverlay.Visibility = Visibility.Collapsed;
        }

        private void LeaderDossierOverlay_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (ReferenceEquals(e.OriginalSource, LeaderDossierOverlay))
                LeaderDossierOverlay.Visibility = Visibility.Collapsed;
        }

        private void CmbBattleDirective_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_clanBattleService == null) return;
            _clanBattleService.Mediator.CurrentDirective = CmbBattleDirective.SelectedIndex == 0
                ? BattleDirective.CaptureEnemy
                : BattleDirective.DestroyEnemy;
        }

        private void ExecuteOrEnqueueCommand(IBattleCommand command, string bannerText)
        {
            if (ChkQueuePlanningMode.IsChecked == true)
            {
                _clanBattleService.CommandHistory.EnqueueCommand(command);
                StatusStageText.Text = $"📋 Додано до черги команд: «{command.Description}» (У черзі: {_clanBattleService.CommandHistory.PlannedQueue.Count})";
                MapActionBannerText.Text = $"📋 У черзі: {_clanBattleService.CommandHistory.PlannedQueue.Count} наказів";
                RefreshAllVisuals();
                return;
            }

            string log = _clanBattleService.CommandHistory.ExecuteCommand(command);
            MapActionBannerText.Text = bannerText;
            MapActionBannerText.Foreground = Brushes.LightSkyBlue;
            StatusStageText.Text = log.Split('\n').FirstOrDefault() ?? bannerText;
            RefreshAllVisuals();
        }

        private void ExecuteCommandFromUi(CommandType commandType)
        {
            ClanMemberType? targetSquad = GetSelectedTargetSquad(CmbCommandTargetSquad);
            bool autoEnemy = ChkAutoEnemyTurn.IsChecked == true;

            var cmd = new SquadOrderCommand(_clanBattleService, commandType, targetSquad, autoEnemy);

            string banner = commandType switch
            {
                CommandType.Forward => "⬆ Наступ уперед",
                CommandType.Backward => "⬇ Відхід назад",
                CommandType.Left => "⬅ Маневр вліво",
                CommandType.Right => "➡ Маневр вправо",
                CommandType.Fight => "⚔ Штурм та атака ворога!",
                CommandType.Defend => "🛡 Стіна щитів (+15 HP)",
                CommandType.Retreat => "🏳 Тактичний відступ (+12 HP)",
                CommandType.AutoAct => "🤖 Автономна дія бійців",
                CommandType.SpecialAbility => "✨ Спецздібність раси!",
                _ => commandType.ToString()
            };

            ExecuteOrEnqueueCommand(cmd, banner);
        }

        private void BtnCommandForward_Click(object sender, RoutedEventArgs e) => ExecuteCommandFromUi(CommandType.Forward);
        private void BtnCommandBackward_Click(object sender, RoutedEventArgs e) => ExecuteCommandFromUi(CommandType.Backward);
        private void BtnCommandLeft_Click(object sender, RoutedEventArgs e) => ExecuteCommandFromUi(CommandType.Left);
        private void BtnCommandRight_Click(object sender, RoutedEventArgs e) => ExecuteCommandFromUi(CommandType.Right);
        private void BtnCommandFight_Click(object sender, RoutedEventArgs e) => ExecuteCommandFromUi(CommandType.Fight);
        private void BtnCommandDefend_Click(object sender, RoutedEventArgs e) => ExecuteCommandFromUi(CommandType.Defend);
        private void BtnCommandRetreat_Click(object sender, RoutedEventArgs e) => ExecuteCommandFromUi(CommandType.Retreat);
        private void BtnCommandAutoAct_Click(object sender, RoutedEventArgs e) => ExecuteCommandFromUi(CommandType.AutoAct);
        private void BtnCommandSpecialAbility_Click(object sender, RoutedEventArgs e) => ExecuteCommandFromUi(CommandType.SpecialAbility);

        private void BtnMacroRetreatAndDefend_Click(object sender, RoutedEventArgs e)
        {
            ClanMemberType? targetSquad = GetSelectedTargetSquad(CmbCommandTargetSquad);
            bool autoEnemy = ChkAutoEnemyTurn.IsChecked == true;

            var macro = new MacroBattleCommand(
                "Відступити в тил + Глуха Оборона",
                new IBattleCommand[]
                {
                    new SquadOrderCommand(_clanBattleService, CommandType.Retreat, targetSquad, autoEnemyTurn: false),
                    new SquadOrderCommand(_clanBattleService, CommandType.Defend, targetSquad, autoEnemyTurn: autoEnemy)
                });

            ExecuteOrEnqueueCommand(macro, "⚡ Комбо: Відступ + Оборона!");
        }

        private void BtnMacroAdvanceAndFight_Click(object sender, RoutedEventArgs e)
        {
            ClanMemberType? targetSquad = GetSelectedTargetSquad(CmbCommandTargetSquad);
            bool autoEnemy = ChkAutoEnemyTurn.IsChecked == true;

            var macro = new MacroBattleCommand(
                "Марш Уперед + Штурмова Атака",
                new IBattleCommand[]
                {
                    new SquadOrderCommand(_clanBattleService, CommandType.Forward, targetSquad, autoEnemyTurn: false),
                    new SquadOrderCommand(_clanBattleService, CommandType.Fight, targetSquad, autoEnemyTurn: autoEnemy)
                });

            ExecuteOrEnqueueCommand(macro, "⚡ Комбо: Марш + Штурм!");
        }

        private void BtnUndoCommand_Click(object sender, RoutedEventArgs e)
        {
            string msg = _clanBattleService.CommandHistory.UndoLastCommand();
            StatusStageText.Text = msg;
            MapActionBannerText.Text = "↩ Хід скасовано (Undo)";
            RefreshAllVisuals();
        }

        private void BtnRedoCommand_Click(object sender, RoutedEventArgs e)
        {
            string msg = _clanBattleService.CommandHistory.RedoLastCommand();
            StatusStageText.Text = msg.Split('\n').FirstOrDefault() ?? "↪ Хід повторено (Redo)";
            MapActionBannerText.Text = "↪ Хід повторено (Redo)";
            RefreshAllVisuals();
        }

        private void BtnExecutePlannedQueue_Click(object sender, RoutedEventArgs e)
        {
            string msg = _clanBattleService.CommandHistory.ExecutePlannedQueue();
            StatusStageText.Text = msg.Split('\n').FirstOrDefault() ?? "Чергу команд виконано!";
            MapActionBannerText.Text = "▶ Виконано пакет команд!";
            ChkQueuePlanningMode.IsChecked = false;
            RefreshAllVisuals();
        }

        private void BtnClearPlannedQueue_Click(object sender, RoutedEventArgs e)
        {
            _clanBattleService.CommandHistory.ClearQueue();
            StatusStageText.Text = "Чергу запланованих команд очищено.";
            RefreshAllVisuals();
        }

        private void BtnEnemyTurn_Click(object sender, RoutedEventArgs e)
        {
            _clanBattleService.Caretaker.SaveAutoBeforeEnemyTurn(_clanBattleService.Mediator.CreateMemento());
            _clanBattleService.Mediator.ExecuteEnemyAiTurn();
            MapActionBannerText.Text = "👹 Ворожий клан завершив хід";
            RefreshAllVisuals();
        }

        private void BtnQuickSaveMemento_Click(object sender, RoutedEventArgs e)
        {
            var snap = _clanBattleService.Mediator.CreateMemento("Швидке збереження (F5)");
            _clanBattleService.Caretaker.SaveQuick(snap);
            StatusStageText.Text = $"💾 Збережено чекпоінт: {snap.DisplaySummary}";
            MapActionBannerText.Text = "💾 Чекпоінт збережено (F5)";
            RefreshAllVisuals();
        }

        private void BtnQuickLoadMemento_Click(object sender, RoutedEventArgs e)
        {
            var snap = _clanBattleService.Caretaker.QuickSaveSlot ?? _clanBattleService.Caretaker.Slots.FirstOrDefault();
            if (snap == null)
            {
                StatusStageText.Text = "Немає збережених чекпоінтів для завантаження.";
                return;
            }
            _clanBattleService.Mediator.RestoreMemento(snap);
            StatusStageText.Text = $"📂 Відновлено чекпоінт: {snap.DisplaySummary}";
            MapActionBannerText.Text = "📂 Стан битви відновлено (F9)";
            RefreshAllVisuals();
        }

        private void BtnSaveMementoJson_Click(object sender, RoutedEventArgs e)
        {
            var snap = _clanBattleService.Mediator.CreateMemento("JSON Збереження");
            _clanBattleService.Caretaker.SaveQuick(snap);
            _clanBattleService.Caretaker.SaveToJsonFile(snap);
            StatusStageText.Text = $"📄 Збережено стан битви у JSON: {_clanBattleService.Caretaker.DefaultJsonFilePath}";
            MapActionBannerText.Text = "📄 Збережено у JSON!";
            RefreshAllVisuals();
        }

        private void BtnLoadMementoJson_Click(object sender, RoutedEventArgs e)
        {
            var loaded = _clanBattleService.Caretaker.LoadFromJsonFile();
            if (loaded == null)
            {
                StatusStageText.Text = "JSON-файл збереження ще не створено. Спочатку натисніть «Експорт у JSON».";
                return;
            }
            _clanBattleService.Mediator.RestoreMemento(loaded);
            StatusStageText.Text = $"📥 Завантажено стан битви з JSON: {loaded.DisplaySummary}";
            MapActionBannerText.Text = "📥 Завантажено з JSON!";
            RefreshAllVisuals();
        }

        private void BtnRestoreSelectedSlot_Click(object sender, RoutedEventArgs e)
        {
            int idx = CmbMementoSlots.SelectedIndex;
            if (idx < 0 || idx >= _clanBattleService.Caretaker.Slots.Count)
                return;

            var slot = _clanBattleService.Caretaker.Slots[idx];
            _clanBattleService.Mediator.RestoreMemento(slot);
            StatusStageText.Text = $"⏪ Відновлено слот: {slot.DisplaySummary}";
            MapActionBannerText.Text = "⏪ Слот відновлено!";
            RefreshAllVisuals();
        }

        private void BtnRecruitSelectedPrisoner_Click(object sender, RoutedEventArgs e)
        {
            int idx = LstPrisoners.SelectedIndex;
            var cmd = new RecruitPrisonerCommand(_clanBattleService, idx, recruitAll: false);
            ExecuteOrEnqueueCommand(cmd, "🤝 Полоненого завербовано!");
        }

        private void BtnRecruitAllPrisoners_Click(object sender, RoutedEventArgs e)
        {
            var cmd = new RecruitPrisonerCommand(_clanBattleService, 0, recruitAll: true);
            ExecuteOrEnqueueCommand(cmd, "🤝 Усіх полонених мобілізовано!");
        }

        private void BtnRecruitVillageMilitia_Click(object sender, RoutedEventArgs e)
        {
            ClanMemberType preferred = GetSelectedTargetSquad(CmbCommandTargetSquad) ?? ClanMemberType.Warrior;
            var cmd = new RecruitMilitiaCommand(_clanBattleService, preferred);
            ExecuteOrEnqueueCommand(cmd, "🏘 Доброволець із села приєднався!");
        }

        private void BtnApplyCustomDecorator_Click(object sender, RoutedEventArgs e)
        {
            ClanMemberType? target = GetSelectedTargetSquad(CmbDecoratorTarget);
            string color = (CmbDecoratorColor.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Багряний";
            string clothing = (CmbDecoratorClothing.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Важка латна броня";

            if (!int.TryParse(TxtDecoratorHeight.Text, out int height) || height < 100 || height > 250)
                height = 185;

            _clanBattleService.ApplyCustomDecorators(target, color, height, clothing);
            MapActionBannerText.Text = $"🎨 Екіпірування оновлено ({color})";
            RefreshAllVisuals();
        }

        private void BtnApplyRandomDecorators_Click(object sender, RoutedEventArgs e)
        {
            _clanBattleService.ApplyRandomDecoratorsToAll();
            MapActionBannerText.Text = "✨ Екіпірування оновлено (+6 захисту)!";
            RefreshAllVisuals();
        }

        // ==================== ТУМАН ВІЙНИ, ЖУРНАЛ БОЮ ТА МАСШТАБУВАННЯ КАРТИ ====================

        private void BtnToggleFogOfWar_Click(object sender, RoutedEventArgs e)
        {
            _fogOfWarEnabled = !_fogOfWarEnabled;
            BtnToggleFog.Content = _fogOfWarEnabled ? "🌫 Туман: УВІМК" : "🌫 Туман: ВИМК";
            RefreshAllVisuals();
        }

        private void BtnToggleLogDrawer_Click(object sender, RoutedEventArgs e)
        {
            BattleLogDrawer.Visibility = BattleLogDrawer.Visibility == Visibility.Visible
                ? Visibility.Collapsed
                : Visibility.Visible;
        }

        private void BtnClearBattleLog_Click(object sender, RoutedEventArgs e)
        {
            _clanBattleService.LogObserver.Clear();
            TxtBattleLog.Clear();
            BtnToggleLogDrawer.Content = "📜 Журнал (0)";
        }

        private void ZoomSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (MapScaleTransform == null || TxtZoomPercent == null) return;
            MapScaleTransform.ScaleX = e.NewValue;
            MapScaleTransform.ScaleY = e.NewValue;
            TxtZoomPercent.Text = $"{(int)Math.Round(e.NewValue * 100)}%";
        }

        private void BtnZoomIn_Click(object sender, RoutedEventArgs e) =>
            ApplyMapZoom(ZoomSlider.Value + 0.15, null);

        private void BtnZoomOut_Click(object sender, RoutedEventArgs e) =>
            ApplyMapZoom(ZoomSlider.Value - 0.15, null);

        private void BtnZoomReset_Click(object sender, RoutedEventArgs e) =>
            ApplyMapZoom(1.0, null);

        private void MapScrollViewer_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {
            e.Handled = true;
            double step = e.Delta > 0 ? 0.12 : -0.12;
            Point mousePosInViewer = e.GetPosition(MapScrollViewer);
            ApplyMapZoom(ZoomSlider.Value + step, mousePosInViewer);
        }

        private void ApplyMapZoom(double targetZoom, Point? anchorInViewport)
        {
            double oldZoom = ZoomSlider.Value;
            double newZoom = Math.Clamp(Math.Round(targetZoom, 2), ZoomSlider.Minimum, ZoomSlider.Maximum);
            if (Math.Abs(newZoom - oldZoom) < 0.001)
                return;

            Point focusPoint = anchorInViewport ?? new Point(MapScrollViewer.ViewportWidth / 2.0, MapScrollViewer.ViewportHeight / 2.0);
            double absX = MapScrollViewer.HorizontalOffset + focusPoint.X;
            double absY = MapScrollViewer.VerticalOffset + focusPoint.Y;

            double scaleRatio = newZoom / oldZoom;
            ZoomSlider.Value = newZoom;
            MapScrollViewer.UpdateLayout();

            MapScrollViewer.ScrollToHorizontalOffset(Math.Max(0, absX * scaleRatio - focusPoint.X));
            MapScrollViewer.ScrollToVerticalOffset(Math.Max(0, absY * scaleRatio - focusPoint.Y));
        }

        private void MapScrollViewer_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            _isPanningMap = true;
            _panStartMousePos = e.GetPosition(MapScrollViewer);
            _panStartOffsetX = MapScrollViewer.HorizontalOffset;
            _panStartOffsetY = MapScrollViewer.VerticalOffset;
            MapScrollViewer.CaptureMouse();
        }

        private void MapScrollViewer_MouseMove(object sender, MouseEventArgs e)
        {
            if (!_isPanningMap)
                return;

            Point currentPos = e.GetPosition(MapScrollViewer);
            double deltaX = currentPos.X - _panStartMousePos.X;
            double deltaY = currentPos.Y - _panStartMousePos.Y;

            MapScrollViewer.ScrollToHorizontalOffset(Math.Max(0, _panStartOffsetX - deltaX));
            MapScrollViewer.ScrollToVerticalOffset(Math.Max(0, _panStartOffsetY - deltaY));
        }

        private void MapScrollViewer_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (_isPanningMap)
            {
                _isPanningMap = false;
                MapScrollViewer.ReleaseMouseCapture();
            }
        }

        private void BattlefieldContainer_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            var clan = _repository?.GetLast();
            if (clan != null)
                DrawBattlefieldCanvas(clan);
        }

        private void BtnToggleMapTheme_Click(object sender, RoutedEventArgs e)
        {
            _useLightMapTheme = !_useLightMapTheme;
            TrySetImage(BattlefieldMapImage, _useLightMapTheme ? "Assets/BattlefieldMapLight.jpg" : "Assets/BattlefieldMapDark.jpg");
        }

        private void BtnStartGame_Click(object sender, RoutedEventArgs e) => MainMenuOverlay.Visibility = Visibility.Collapsed;
        private void BtnOpenMainMenu_Click(object sender, RoutedEventArgs e) => MainMenuOverlay.Visibility = Visibility.Visible;

        private void BtnShowArchitectureHelp_Click(object sender, RoutedEventArgs e)
        {
            string help =
                "ПРАВИЛА ТА МОЖЛИВОСТІ «БІЙ КЛАНІВ»:\n\n" +
                "• Історія та Черга наказів: усі накази підтримують Скасування та Повтор (Ctrl+Z / Ctrl+Y), комбо-накази та планування у чергу.\n" +
                "• Стани бійців і сіл: бійці автоматично переходять між станами Боєздатний -> Поранений (<32% HP) -> В обороні -> У полоні (≤22 HP) -> Полеглий.\n" +
                "• Стратегії ШІ ворога та Журнал: обирайте характер ворога (Агресивний / Обережний / Економічний) і переглядайте події за кнопкою «📜 Журнал».\n" +
                "• Збереження битви: Швидке збереження/завантаження (F5 / F9), автозбереження перед ходом ворога та експорт/імпорт у JSON-файл!\n" +
                "• Геймплей: Рельєф карти (Ліс, Гори, Річка з мостами), Туман війни, Рівні та Досвід (XP), Спецздібності рас (Q).";

            MessageBox.Show(this, help, "Налаштування та Правила Гри", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void BtnExitApp_Click(object sender, RoutedEventArgs e) => Close();
        private void BtnToggleFullscreen_Click(object sender, RoutedEventArgs e) => ToggleFullscreen();

        private void ToggleFullscreen()
        {
            if (!_isFullscreen)
            {
                _prevWindowStyle = WindowStyle;
                _prevWindowState = WindowState;
                _prevResizeMode = ResizeMode;
                _prevTopmost = Topmost;

                WindowStyle = WindowStyle.None;
                ResizeMode = ResizeMode.NoResize;
                Topmost = true;
                WindowState = WindowState.Maximized;
                _isFullscreen = true;
            }
            else
            {
                WindowStyle = _prevWindowStyle;
                ResizeMode = _prevResizeMode;
                Topmost = _prevTopmost;
                WindowState = _prevWindowState;
                _isFullscreen = false;
            }
        }

        private void BtnMinimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

        private void BtnMaximizeRestore_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e) => Close();

        private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed && !_isFullscreen)
            {
                try { DragMove(); } catch { }
            }
        }

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (LeaderDossierOverlay.Visibility == Visibility.Visible)
            {
                if (e.Key == Key.Escape || e.Key == Key.Enter || e.Key == Key.Space)
                {
                    e.Handled = true;
                    LeaderDossierOverlay.Visibility = Visibility.Collapsed;
                }
                return;
            }

            if (e.Key == Key.Escape)
            {
                if (_isFullscreen)
                {
                    ToggleFullscreen();
                    return;
                }
                MainMenuOverlay.Visibility = MainMenuOverlay.Visibility == Visibility.Visible
                    ? Visibility.Collapsed
                    : Visibility.Visible;
                return;
            }

            if (MainMenuOverlay.Visibility == Visibility.Visible)
            {
                if (e.Key == Key.Enter || e.Key == Key.Space)
                    MainMenuOverlay.Visibility = Visibility.Collapsed;
                return;
            }

            if (Keyboard.FocusedElement is TextBox tb && !tb.IsReadOnly)
                return;

            if ((Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
            {
                if (e.Key == Key.Z)
                {
                    e.Handled = true;
                    BtnUndoCommand_Click(this, new RoutedEventArgs());
                    return;
                }
                if (e.Key == Key.Y)
                {
                    e.Handled = true;
                    BtnRedoCommand_Click(this, new RoutedEventArgs());
                    return;
                }
            }

            switch (e.Key)
            {
                case Key.F5:
                    BtnQuickSaveMemento_Click(this, new RoutedEventArgs());
                    break;
                case Key.F9:
                    BtnQuickLoadMemento_Click(this, new RoutedEventArgs());
                    break;
                case Key.Space:
                    BtnGenerateClan_Click(this, new RoutedEventArgs());
                    break;
                case Key.W:
                case Key.Up:
                    ExecuteCommandFromUi(CommandType.Forward);
                    break;
                case Key.S:
                case Key.Down:
                    ExecuteCommandFromUi(CommandType.Backward);
                    break;
                case Key.A:
                case Key.Left:
                    ExecuteCommandFromUi(CommandType.Left);
                    break;
                case Key.D:
                case Key.Right:
                    ExecuteCommandFromUi(CommandType.Right);
                    break;
                case Key.F:
                    ExecuteCommandFromUi(CommandType.Fight);
                    break;
                case Key.E:
                    ExecuteCommandFromUi(CommandType.Defend);
                    break;
                case Key.R:
                    ExecuteCommandFromUi(CommandType.Retreat);
                    break;
                case Key.Q:
                    ExecuteCommandFromUi(CommandType.SpecialAbility);
                    break;
                case Key.Add:
                case Key.OemPlus:
                    ApplyMapZoom(ZoomSlider.Value + 0.15, null);
                    break;
                case Key.Subtract:
                case Key.OemMinus:
                    ApplyMapZoom(ZoomSlider.Value - 0.15, null);
                    break;
                case Key.D0:
                case Key.NumPad0:
                    ApplyMapZoom(1.0, null);
                    break;
                case Key.F11:
                    ToggleFullscreen();
                    break;
            }
        }
    }
}

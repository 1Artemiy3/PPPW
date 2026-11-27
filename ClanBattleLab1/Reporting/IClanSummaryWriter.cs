using System;
using ClanBattleLab1.Models;
using ClanBattleLab1.Structural.Bridge;

namespace ClanBattleLab1.Reporting
{
    /// <summary>
    /// Вузький інтерфейс сповіщення про прогрес.
    /// </summary>
    public interface IProgressReporter
    {
        void ReportProgress(int percentage, string stage);
    }

    public class ClanFormationResult
    {
        public Clan Clan { get; }
        public TimeSpan Duration { get; }

        public ClanFormationResult(Clan clan, TimeSpan duration)
        {
            Clan = clan;
            Duration = duration;
        }
    }

    /// <summary>
    /// Інтеграція з патерном Bridge
    /// </summary>
    public interface IClanSummaryWriter
    {
        IRenderer CurrentRenderer { get; set; }
        string WriteSummary(ClanFormationResult result);
    }

    /// <summary>
    /// Реалізація генератора звіту, яка використовує патерн Bridge (ClanDisplayAbstraction + IRenderer)
    /// для перемикання між текстовим звітом (TextRenderer) та псевдографічною картою (PseudoGraphicRenderer).
    /// </summary>
    public class BridgeClanSummaryWriter : IClanSummaryWriter
    {
        private readonly ClanDisplayAbstraction _displayBridge;

        public IRenderer CurrentRenderer
        {
            get => _displayBridge.Renderer;
            set => _displayBridge.Renderer = value;
        }

        public BridgeClanSummaryWriter(IRenderer initialRenderer)
        {
            _displayBridge = new ClanDisplayAbstraction(initialRenderer);
        }

        public string WriteSummary(ClanFormationResult result)
        {
            return _displayBridge.DisplayClan(result.Clan);
        }
    }
}

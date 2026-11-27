using System;
using System.Linq;
using ClanBattleLab1.Models;

namespace ClanBattleLab1.Validation
{
    public class ClanValidationException : Exception
    {
        public ClanValidationException(string message) : base(message)
        {
        }
    }

    public interface IClanValidator
    {
        void Validate(Clan clan);
    }

    public class ClanValidator : IClanValidator
    {
        public void Validate(Clan clan)
        {
            if (clan.Squads.Count == 0)
                throw new ClanValidationException("Клан повинен містити хоча б один загін.");

            var emptySquad = clan.Squads.FirstOrDefault(s => s.Members.Count == 0);
            if (emptySquad != null)
                throw new ClanValidationException($"Загін типу {emptySquad.Type} не може бути порожнім.");

            if (!clan.AllMembers.Any(m => ClanLeader.Instance.IsLeader(m)))
                throw new ClanValidationException("Глава клану повинен бути одним із гравців клану.");
        }
    }
}

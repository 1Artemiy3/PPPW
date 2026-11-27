using ClanBattleLab1.Models;

namespace ClanBattleLab1.Generation
{
    /// <summary>
    /// Базовий генератор гравців:
    /// 1) За допомогою фабричного методу CreatePrototype() та ICharacterFactory створює еталонний прототип бійця.
    /// 2) У методі Generate() використовує патерн Prototype (Prototype.Clone(name, x, y))
    ///    для швидкого розмноження типових бійців під час формування загону з призначенням
    ///    індивідуального імені/ID та випадкових координат (X, Y).
    /// </summary>
    public abstract class ClanMemberGeneratorBase : IClanMemberGenerator
    {
        private IClanMember? _prototype;

        public abstract ClanMemberType Type { get; }

        public abstract ICharacterFactory CharacterFactory { get; }

        protected abstract string NamePrefix { get; }

        /// <summary>
        /// Створює еталонний екземпляр-прототип через відповідну фабрику раси.
        /// </summary>
        protected virtual IClanMember CreatePrototype()
        {
            return CharacterFactory.CreateCharacter($"Prototype_{NamePrefix}", 0, 0);
        }

        private IClanMember Prototype => _prototype ??= CreatePrototype();

        public IClanMember Generate(int indexInSquad, int x = 0, int y = 0)
        {
            string name = $"{NamePrefix}-{indexInSquad + 1}";
            // Клонуємо прототип і задаємо індивідуальні координати (X, Y) та ім'я
            return Prototype.Clone(name, x, y);
        }
    }
}

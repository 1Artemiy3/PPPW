using System.Collections.Generic;
using ClanBattleLab1.Structural.Bridge;

namespace ClanBattleLab1.Structural.Composite
{
    /// <summary>
    /// Єдиний інтерфейс для деревоподібної ієрархії:
    /// Клан (Clan) -> Загін (Squad) -> Гравець (IClanMember / ClanMemberBase).
    /// Дозволяє клієнтському коду та Bridge-рендерерам однаково працювати
    /// як з окремими бійцями (Leaf), так і з цілими загонами чи кланом (Composite).
    /// </summary>
    public interface IClanComponent
    {
        /// <summary>Назва або ім'я елемента ієрархії.</summary>
        string Name { get; }

        /// <summary>Координата X на сітці поля бою.</summary>
        int X { get; }

        /// <summary>Координата Y на сітці поля бою.</summary>
        int Y { get; }

        /// <summary>Отримати текстовий опис компонента та його дочірніх елементів.</summary>
        string GetDetails(int indentLevel = 0);

        /// <summary>Відобразити компонент через обрану реалізацію патерну Bridge.</summary>
        string Render(IRenderer renderer);

        /// <summary>Додати дочірній компонент (для Composite-вузлів Squad та Clan).</summary>
        void Add(IClanComponent component);

        /// <summary>Видалити дочірній компонент.</summary>
        void Remove(IClanComponent component);

        /// <summary>Отримати перелік дочірніх компонентів (порожній для Leaf-гравця).</summary>
        IReadOnlyList<IClanComponent> GetChildren();
    }
}

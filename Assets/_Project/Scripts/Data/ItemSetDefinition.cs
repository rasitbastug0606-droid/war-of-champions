using System.Collections.Generic;
using UnityEngine;
using WarOfChampions.Core.Combat;

namespace WarOfChampions.Data
{
    /// <summary>
    /// CP-23: Ein Ausrüstungs-Set. Die Teile verweisen in ihrem Feld „Set“ auf dieses Asset.
    /// Nur Gegenstände ab Legendär zählen. 2 Teile geben Bonus 2, 3 Teile zusätzlich Bonus 3.
    /// </summary>
    [CreateAssetMenu(menuName = "War of Champions/Ausrüstungs-Set", fileName = "Set_")]
    public class ItemSetDefinition : GameDefinition
    {
        [Tooltip("So viele Teile hat das Set (2 oder 3).")]
        [SerializeField, Range(2, 3)] private int pieces = 3;
        [SerializeField] private BattleBonus bonus2;
        [SerializeField] private BattleBonus bonus3;

        private ItemSet cached;

        public ItemSet ToCore() => cached ??= new ItemSet(Id, DisplayName, pieces, bonus2, bonus3);

        protected override void ValidateContent(List<string> errors)
        {
            cached = null;
            ToCore().Validate(errors);
        }
    }
}

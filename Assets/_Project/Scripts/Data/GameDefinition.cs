using System.Collections.Generic;
using UnityEngine;

namespace WarOfChampions.Data
{
    /// <summary>Basis für alle Spieldaten-Assets: feste ID, Anzeigename und Prüfung im Editor.</summary>
    public abstract class GameDefinition : ScriptableObject
    {
        [Tooltip("Feste ID für Spielstände und Multiplayer, z. B. „human“. Nur a-z, 0-9, _ und -. Später nicht mehr ändern.")]
        [SerializeField] private string id;
        [SerializeField] private string displayName;

        public string Id => id;
        public string DisplayName => displayName;

        /// <summary>Liefert alle Fehler. Eine leere Liste bedeutet: gültig.</summary>
        public List<string> Validate()
        {
            var errors = new List<string>();
            WarOfChampions.Core.DataValidation.ValidateId(id, name, errors);
            if (string.IsNullOrWhiteSpace(displayName)) errors.Add($"{name}: Anzeigename fehlt.");
            ValidateContent(errors);
            return errors;
        }

        protected abstract void ValidateContent(List<string> errors);

#if UNITY_EDITOR
        private void OnValidate()
        {
            // Nur Hinweise im Editor; leere Assets direkt nach „Create“ nicht anmeckern.
            if (string.IsNullOrEmpty(id) && string.IsNullOrEmpty(displayName)) return;
            foreach (var error in Validate()) Debug.LogWarning(error, this);
        }
#endif

        /// <summary>Für Tests und Editor-Werkzeuge.</summary>
        internal void SetIdentity(string newId, string newDisplayName)
        {
            id = newId;
            displayName = newDisplayName;
        }
    }
}

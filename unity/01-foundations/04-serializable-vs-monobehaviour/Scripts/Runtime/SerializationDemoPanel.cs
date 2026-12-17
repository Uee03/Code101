using System.Collections.Generic;
using UnityEngine;

namespace Code101.Serialization
{
    /// <summary>
    /// Tiny IMGUI overlay for the demo scene: a title, instructions and one button per demo action. The status
    /// lines are cached and only rebuilt after a click, so drawing the panel does not format strings.
    /// </summary>
    public sealed class SerializationDemoPanel : MonoBehaviour
    {
        private const float AreaMargin = 10f;
        private const float AreaWidth = 470f;
        private const float AreaHeight = 520f;

        [SerializeField] private string _title = "Serializable vs MonoBehaviour";
        [SerializeField] private string[] _instructions;
        [SerializeField] private float _amount = 10f;
        [SerializeField] private CharacterBehaviour _character;
        [SerializeField] private SerializableDictionaryDemo _dictionaryDemo;
        [SerializeField] private AbilityLoadout _loadout;
        [SerializeField] private ItemRecordInventory _recordInventory;
        [SerializeField] private ItemComponentInventory _componentInventory;

        private readonly HashSet<GameObject> _itemObjects = new();
        private string _healthText = string.Empty;
        private string _dictionaryText = string.Empty;
        private string _recordsText = string.Empty;
        private string _componentsText = string.Empty;
        private string _lastActionText = string.Empty;
        private GUIStyle _titleStyle;
        private GUIStyle _bodyStyle;
        private GUIStyle _buttonStyle;

        private void Start()
        {
            Refresh();
        }

        private void OnGUI()
        {
            EnsureStyles();
            GUILayout.BeginArea(new Rect(AreaMargin, AreaMargin, AreaWidth, AreaHeight), GUI.skin.box);
            GUILayout.Label(_title, _titleStyle);
            for (int i = 0; _instructions != null && i < _instructions.Length; i++)
            {
                GUILayout.Label(_instructions[i], _bodyStyle);
            }

            GUILayout.Space(8f);
            GUILayout.Label(_healthText, _bodyStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Damage", _buttonStyle))
            {
                ApplyToCharacter(true);
            }

            if (GUILayout.Button("Heal", _buttonStyle))
            {
                ApplyToCharacter(false);
            }

            if (GUILayout.Button("Use all abilities", _buttonStyle))
            {
                UseAllAbilities();
            }

            GUILayout.EndHorizontal();

            GUILayout.Space(8f);
            GUILayout.Label(_dictionaryText, _bodyStyle);
            if (GUILayout.Button("Print dictionary", _buttonStyle))
            {
                PrintDictionary();
            }

            GUILayout.Space(8f);
            GUILayout.Label(_recordsText, _bodyStyle);
            GUILayout.Label(_componentsText, _bodyStyle);
            if (GUILayout.Button("Recount items", _buttonStyle))
            {
                Refresh();
            }

            GUILayout.Space(8f);
            GUILayout.Label(_lastActionText, _bodyStyle);
            GUILayout.EndArea();
        }

        private void ApplyToCharacter(bool isDamage)
        {
            if (_character == null || _character.Stats == null)
            {
                _lastActionText = "No character stats. Enter Play Mode with a Character assigned.";
                return;
            }

            float applied = isDamage ? _character.ApplyDamage(_amount) : _character.ApplyHeal(_amount);
            _lastActionText = $"{(isDamage ? "Damage" : "Heal")} {_amount:0.#} changed health by {applied:0.#}.";
            Refresh();
        }

        private void UseAllAbilities()
        {
            if (_loadout == null || _character == null || _character.Stats == null)
            {
                _lastActionText = "No loadout or character stats.";
                return;
            }

            float total = _loadout.UseAll(_character.Stats, Random.value);
            _lastActionText = $"Abilities used: {_loadout.Abilities.Count}, summed effect {total:0.#}.";
            Debug.Log($"{name}: {_lastActionText}", this);
            Refresh();
        }

        private void PrintDictionary()
        {
            if (_dictionaryDemo == null)
            {
                _lastActionText = "No dictionary demo assigned.";
                return;
            }

            SerializableDictionary<string, int> scores = _dictionaryDemo.Scores;
            Debug.Log($"{name}: scores has {scores.Count} entries, rejected keys: {scores.RejectedKeys.Count}.", this);
            foreach (KeyValuePair<string, int> pair in scores.Items)
            {
                Debug.Log($"{name}: {pair.Key} = {pair.Value}", this);
            }

            _lastActionText = "Dictionary printed to the Console.";
        }

        private void Refresh()
        {
            CharacterStats stats = _character != null ? _character.Stats : null;
            _healthText = stats != null
                ? $"Character health: {stats.Health:0.#} / {stats.MaxHealth:0.#}"
                : "Character health: enter Play Mode";

            _dictionaryText = _dictionaryDemo != null
                ? $"Dictionary: {_dictionaryDemo.Scores.Count} live entries"
                : "Dictionary: not assigned";

            _recordsText = RecordsSummary();
            _componentsText = ComponentsSummary();
        }

        private string RecordsSummary()
        {
            if (_recordInventory == null)
            {
                return "Records: not assigned";
            }

            return $"Records: {_recordInventory.Items.Count} items stored inside 1 component, "
                + $"0 item GameObjects, total value {_recordInventory.TotalValue()}";
        }

        private string ComponentsSummary()
        {
            if (_componentInventory == null)
            {
                return "Components: not assigned";
            }

            _itemObjects.Clear();
            IReadOnlyList<ItemComponent> items = _componentInventory.Items;
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] != null)
                {
                    _itemObjects.Add(items[i].gameObject);
                }
            }

            return $"Components: {items.Count} ItemComponents on {_itemObjects.Count} item GameObjects, "
                + $"total value {_componentInventory.TotalValue()}";
        }

        private void EnsureStyles()
        {
            if (_titleStyle != null)
            {
                return;
            }

            _titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, wordWrap = true };
            _bodyStyle = new GUIStyle(GUI.skin.label) { fontSize = 13, wordWrap = true };
            _buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 13 };
        }
    }
}

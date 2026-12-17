using System.Collections.Generic;
using UnityEngine;

namespace Code101.Serialization
{
    /// <summary>
    /// Holds a polymorphic list of plain C# abilities. <c>[SerializeReference]</c> stores each element's concrete
    /// type next to its data; the custom Inspector in the Editor assembly adds entries.
    /// </summary>
    public sealed class AbilityLoadout : MonoBehaviour
    {
        [SerializeReference] private List<IAbility> _abilities = new();
        [SerializeField] private CharacterBehaviour _target;

        public IReadOnlyList<IAbility> Abilities => _abilities;

        public void Add(IAbility ability)
        {
            if (ability != null)
            {
                _abilities.Add(ability);
            }
        }

        /// <summary>Uses every ability on the target and returns the summed effect. Null entries are skipped.</summary>
        public float UseAll(CharacterStats target, float roll)
        {
            float total = 0f;
            for (int i = 0; i < _abilities.Count; i++)
            {
                IAbility ability = _abilities[i];
                if (ability != null)
                {
                    total += ability.Activate(target, roll);
                }
            }

            return total;
        }

        [ContextMenu("Use All On Target")]
        private void UseAllOnTarget()
        {
            if (_target == null || _target.Stats == null)
            {
                Debug.LogWarning("Assign a Target and enter Play Mode first.", this);
                return;
            }

            float total = UseAll(_target.Stats, Random.value);
            Debug.Log($"{name}: abilities changed health by {total}, now {_target.Stats.Health}.", this);
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Code101.Interfaces
{
    /// <summary>
    /// Thin adapter: puts the plain <see cref="Health"/> rules on a GameObject. It implements the two roles
    /// (<see cref="IDamageable"/>, <see cref="IHealth"/>) by forwarding, applies the damage modifiers and raises a UnityEvent.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HealthBehaviour : MonoBehaviour, IHealth, IDamageable
    {
        [SerializeField, Min(1f)] private float _maxHealth = 100f;
        [SerializeField, Min(0f)] private float _invulnerableSeconds;
        [SerializeField, Min(0f)] private float _regenerationPerSecond;
        [SerializeField] private bool _destroyOnDeath;
        [SerializeReference] private List<IDamageModifier> _modifiers = new() { new FlatArmor() };
        [SerializeField] private UnityEvent _died;

        private Health _model;
        private ITickable _regeneration;

        /// <summary>The plain C# rules object. Created on first use.</summary>
        public Health Model => EnsureModel();

        public IReadOnlyList<IDamageModifier> Modifiers => _modifiers;

        public float Current => EnsureModel().Current;

        public float Max => EnsureModel().Max;

        public bool IsDead => EnsureModel().IsDead;

        public event Action Changed
        {
            add { EnsureModel().Changed += value; }
            remove
            {
                if (_model != null)
                {
                    _model.Changed -= value;
                }
            }
        }

        public event Action<DamageInfo> Died
        {
            add { EnsureModel().Died += value; }
            remove
            {
                if (_model != null)
                {
                    _model.Died -= value;
                }
            }
        }

        private void Awake()
        {
            EnsureModel();
        }

        private void Update()
        {
            if (_regeneration != null)
            {
                _regeneration.Tick(Time.deltaTime);
            }
        }

        public void TakeDamage(DamageInfo info)
        {
            if (info == null)
            {
                throw new ArgumentNullException(nameof(info));
            }

            float amount = info.Amount;
            for (int i = 0; i < _modifiers.Count; i++)
            {
                IDamageModifier modifier = _modifiers[i];
                if (modifier != null)
                {
                    amount = modifier.Modify(info, amount);
                }
            }

            EnsureModel().TakeDamage(!Mathf.Approximately(amount, info.Amount) ? info.WithAmount(amount) : info);
        }

        /// <summary>Adds a modifier from code, for example from a buff system.</summary>
        public void AddModifier(IDamageModifier modifier)
        {
            if (modifier == null)
            {
                throw new ArgumentNullException(nameof(modifier));
            }

            _modifiers.Add(modifier);
        }

        private Health EnsureModel()
        {
            if (_model == null)
            {
                _model = new Health(_maxHealth, new UnityClock(), _invulnerableSeconds);
                _model.Died += OnModelDied;
                if (_regenerationPerSecond > 0f)
                {
                    _regeneration = new HealthRegeneration(_model, _regenerationPerSecond);
                }
            }

            return _model;
        }

        private void OnModelDied(DamageInfo info)
        {
            if (_died != null)
            {
                _died.Invoke();
            }

            if (_destroyOnDeath)
            {
                Destroy(gameObject);
            }
        }
    }
}

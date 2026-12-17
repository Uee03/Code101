using UnityEngine;

namespace Code101.ScriptableObjects
{
    /// <summary>
    /// Demo-scene glue: registers the panel buttons and refreshes the panel status when the shared assets change.
    /// The status string is built only on change events, never per frame.
    /// </summary>
    public sealed class ScriptableObjectsDemoController : MonoBehaviour
    {
        [SerializeField] private ScriptableObjectsDemoPanel _panel;
        [SerializeField] private GameEventChannel _toggleDoorChannel;
        [SerializeField] private Int32EventChannel _pressChannel;
        [SerializeField] private Int32Variable _pressCounter;
        [SerializeField] private TransformRuntimeSet _memberSet;
        [SerializeField] private ItemHolder _itemHolder;
        [SerializeField] private ItemDefinition _itemDefinition;
        [SerializeField] private int _useDamage = 10;

        private void OnEnable()
        {
            if (_pressCounter != null)
            {
                _pressCounter.Changed += OnPressCounterChanged;
            }

            if (_memberSet != null)
            {
                _memberSet.Changed += RefreshStatus;
            }
        }

        private void OnDisable()
        {
            if (_pressCounter != null)
            {
                _pressCounter.Changed -= OnPressCounterChanged;
            }

            if (_memberSet != null)
            {
                _memberSet.Changed -= RefreshStatus;
            }
        }

        private void Start()
        {
            if (_panel == null)
            {
                Debug.LogError("ScriptableObjectsDemoController needs a panel.", this);
                return;
            }

            _panel.AddButton("Toggle door (raise event channel)", ToggleDoor);
            _panel.AddButton("Count a press (raise Int32 channel with 1)", CountPress);
            _panel.AddButton("Destroy one set member", DestroyOneMember);
            _panel.AddButton($"Use item (-{_useDamage} durability)", UseItem);
            RefreshStatus();
        }

        private void ToggleDoor()
        {
            _toggleDoorChannel.Raise();
        }

        private void CountPress()
        {
            _pressChannel.Raise(1);
        }

        private void DestroyOneMember()
        {
            int count = _memberSet.Count;
            if (count == 0)
            {
                return;
            }

            // The member leaves the set in its OnDisable, which fires Changed and refreshes the status.
            Destroy(_memberSet.Items[count - 1].gameObject);
        }

        private void UseItem()
        {
            _itemHolder.Damage(_useDamage);
            RefreshStatus();
        }

        private void OnPressCounterChanged(int value)
        {
            RefreshStatus();
        }

        private void RefreshStatus()
        {
            if (_panel == null)
            {
                return;
            }

            int presses = _pressCounter != null ? _pressCounter.Value : 0;
            int members = _memberSet != null ? _memberSet.Count : 0;
            string item = "Item: not ready";
            ItemInstance instance = _itemHolder != null ? _itemHolder.Instance : null;
            if (instance != null && _itemDefinition != null)
            {
                string state = instance.IsBroken ? " (broken)" : string.Empty;
                item = $"Item: {_itemDefinition.DisplayName}\n"
                    + $"Definition asset MaxDurability: {_itemDefinition.MaxDurability} (never changes)\n"
                    + $"Instance Durability: {instance.Durability}{state}";
            }

            _panel.SetStatus($"Presses (Int32Variable): {presses}\nSet members (TransformRuntimeSet): {members}\n{item}");
        }
    }
}

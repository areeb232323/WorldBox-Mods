using UnityEngine;

namespace OceanBox.UI
{
    /// <summary>
    /// Custom tab in the god powers menu for OceanBox powers:
    /// Tsunami, Whirlpool, Summon Kraken, and Sea Floor manipulation.
    /// </summary>
    public class OceanBoxTab : MonoBehaviour
    {
        private bool _showTab;
        private int _selectedPower;
        private readonly string[] _powerNames = { "Tsunami", "Whirlpool", "Summon Kraken", "Raise Sea Floor", "Lower Sea Floor" };

        // TODO: Replace with actual PowerTab integration after dnSpy research
        // WorldBox uses PowerLibrary and custom tab registration

        public void OnGUI()
        {
            if (!_showTab) return;

            GUILayout.BeginArea(new Rect(10, 200, 180, 260));
            GUILayout.Box("Ocean Powers");

            for (int i = 0; i < _powerNames.Length; i++)
            {
                if (GUILayout.Button(_powerNames[i]))
                {
                    _selectedPower = i;
                    ActivatePower(i);
                }
            }

            GUILayout.EndArea();
        }

        public void ToggleTab()
        {
            _showTab = !_showTab;
        }

        private void ActivatePower(int index)
        {
            // TODO: Activate the selected god power tool
            // This should set the cursor mode and wait for tile click
            Debug.Log($"[OceanBox] Activated power: {_powerNames[index]}");
        }
    }
}

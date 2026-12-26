using UnityEngine;

namespace StudentGrowth
{
    // Keeps the existing editable StageHub canvas as the only copy.
    public sealed class StageHubTravelAssets : ScriptableObject
    {
        [SerializeField] private StageHubSelectionController selectionCanvas;
        internal StageHubSelectionController SelectionCanvas => selectionCanvas;
    }
}

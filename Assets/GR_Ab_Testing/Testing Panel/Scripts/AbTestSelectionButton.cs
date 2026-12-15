using Gr.Abtesting;
using GR.AbTesting;
using TMPro;
using UnityEngine;

public class AbTestSelectionButton : MonoBehaviour
{
    public GameObject selectionHighlighter;
    public TextMeshProUGUI testName;
    internal AbTestPanelHandler abTestPanelHandler;
    internal AbTestType type;
    public void OnSelection()
    {
        abTestPanelHandler.OnAbTestSelection(type);
    }
}

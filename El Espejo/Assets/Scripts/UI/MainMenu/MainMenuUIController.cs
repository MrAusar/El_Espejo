using UnityEngine;

public class MainMenuUIController : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField]
    private GameObject mainMenuPanel;

    [SerializeField]
    private GameObject assessmentPanel;

    [SerializeField]
    private GameObject comparisonPanel;
    [SerializeField] private AssessmentAccessUIController assessmentAccess;

    public GameObject MenuPanel => mainMenuPanel;

    private void Start()
    {
        ShowMainMenu();
    }

    public void ShowMainMenu()
    {
        if (assessmentAccess != null && assessmentAccess.RedirectMenuIfNeeded())
            return;

        if (mainMenuPanel != null)
            mainMenuPanel.SetActive(true);

        if (assessmentPanel != null)
            assessmentPanel.SetActive(false);

        if (comparisonPanel != null)
            comparisonPanel.SetActive(false);
    }
}

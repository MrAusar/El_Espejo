
using UnityEngine;

public class SessionPrivacyUIController : MonoBehaviour
{
    [Header("Session")]
    [SerializeField]
    private UserSessionManager sessionManager;

    [Header("Assessment Panels")]
    [SerializeField]
    private GameObject assessmentPanel;

    [SerializeField]
    private GameObject assessmentCompletionPanel;

    [Header("Results")]
    [SerializeField]
    private GameObject comparisonPanel;

    [Header("Development Panels")]
    [SerializeField]
    private GameObject developmentNavigationPanel;

    [SerializeField]
    private GameObject reflectionPanel;

    [SerializeField]
    private GameObject reflectionTransitionPanel;

    [SerializeField]
    private GameObject interpretationPanel;

    [SerializeField]
    private GameObject behaviorPanel;

    [SerializeField]
    private GameObject prioritizationPanel;

    [SerializeField]
    private GameObject personalDevelopmentPlanPanel;


    private void OnEnable()
    {
        if (sessionManager != null)
        {
            sessionManager.OnRoleChanged +=
                HandleRoleChanged;
        }
    }

    private void OnDisable()
    {
        if (sessionManager != null)
        {
            sessionManager.OnRoleChanged -=
                HandleRoleChanged;
        }
    }

    private void HandleRoleChanged(UserRole newRole)
    {
        ClosePrivatePanels();

        Debug.Log(
            $"Pantallas de la sesión anterior cerradas. " +
            $"Nuevo rol: {newRole}"
        );
    }

    private void ClosePrivatePanels()
    {
        ClosePanel(assessmentPanel);
        ClosePanel(assessmentCompletionPanel);

        ClosePanel(comparisonPanel);

        ClosePanel(developmentNavigationPanel);
        ClosePanel(reflectionPanel);
        ClosePanel(reflectionTransitionPanel);
        ClosePanel(interpretationPanel);
        ClosePanel(behaviorPanel);
        ClosePanel(prioritizationPanel);
        ClosePanel(personalDevelopmentPlanPanel);
    }

    private void ClosePanel(GameObject panel)
    {
        if (panel != null)
        {
            panel.SetActive(false);
        }
    }
}

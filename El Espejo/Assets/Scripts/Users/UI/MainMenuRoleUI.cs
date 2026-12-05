using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MainMenuRoleUI : MonoBehaviour
{
    [Header("Managers")]
    [SerializeField] private UserSessionManager sessionManager;
    [SerializeField] private RolePermissionManager permissionManager;

    [Header("Menu Buttons")]
    [SerializeField] private Button startAssessmentButton;
    [SerializeField] private Button openComparisonButton;
    [SerializeField] private Button openDevelopmentButton;
    [SerializeField] private Button manageAssessmentsButton;
    [SerializeField] private Button assessmentStatusButton;
    [SerializeField] private Button hrChangeRoleButton;
    [SerializeField] private Button changeRoleButton;
    [SerializeField] private Button changeAssessmentButton;

    private GameObject menuPanel;
    private GameObject primaryActionsGroup;
    private Button selectRoleButton;
    private Button continueAssessmentButton;
    private Button viewResultsButton;
    private TMP_Text feedbackText;
    private ComparisonUI comparisonUI;
    private DevelopmentNavigationUI developmentNavigation;
    private AssessmentManager_script assessmentManager;

    private void Awake()
    {
        Transform scriptsHolder = transform.parent;
        if (scriptsHolder == null)
            return;

        var menuController = scriptsHolder.GetComponentInChildren<MainMenuUIController>(true);
        menuPanel = menuController != null ? menuController.MenuPanel : null;
        if (menuPanel == null)
        {
            Debug.LogError("MainMenuRoleUI: falta el panel del menú principal.");
            return;
        }

        comparisonUI = scriptsHolder.GetComponentInChildren<ComparisonUI>(true);
        developmentNavigation = scriptsHolder.GetComponentInChildren<DevelopmentNavigationUI>(true);
        assessmentManager = scriptsHolder.GetComponentInChildren<AssessmentManager_script>(true);

        const string actionsPath = "MainContentContainer/LeftActionsContainer/";
        Transform primary = menuPanel.transform.Find(actionsPath + "PrimaryActionsGroup");
        primaryActionsGroup = primary != null ? primary.gameObject : null;
        continueAssessmentButton = FindButton(actionsPath + "PrimaryActionsGroup/ContinueAssesmentButton");
        viewResultsButton = FindButton(actionsPath + "PrimaryActionsGroup/ViewResultsButton");
        selectRoleButton = FindButton(actionsPath + "SecondaryActionsGroup/SelectRoleButton");
        Transform feedback = menuPanel.transform.Find("FooterContainer/MainMenuFeedbackText");
        feedbackText = feedback != null ? feedback.GetComponent<TMP_Text>() : null;

        SetButtonText(selectRoleButton, "Seleccionar perfil");
        SetButtonText(viewResultsButton, "Ver resultados");
        SetButtonText(changeRoleButton, "Cambiar de perfil");
    }

    private void OnEnable()
    {
        if (sessionManager != null)
            sessionManager.OnRoleChanged += HandleRoleChanged;
        if (viewResultsButton != null)
            viewResultsButton.onClick.AddListener(OpenResults);
        if (openDevelopmentButton != null)
            openDevelopmentButton.onClick.AddListener(OpenDevelopment);

        RefreshMenu();
    }

    private void OnDisable()
    {
        if (sessionManager != null)
            sessionManager.OnRoleChanged -= HandleRoleChanged;
        if (viewResultsButton != null)
            viewResultsButton.onClick.RemoveListener(OpenResults);
        if (openDevelopmentButton != null)
            openDevelopmentButton.onClick.RemoveListener(OpenDevelopment);
    }

    private void HandleRoleChanged(UserRole role)
    {
        if (feedbackText != null)
            feedbackText.text = "";
        RefreshMenu();
    }

    public void RefreshMenu()
    {
        UserRole role = sessionManager != null ? sessionManager.CurrentRole : UserRole.None;
        bool isManager = role == UserRole.Manager;
        bool ready = assessmentManager != null && assessmentManager.IsLoadedFor(ActiveAssessmentContext.ActiveID);
        bool canAnswer = ready && ((isManager && HasPermission(UserPermission.AnswerSelfAssessment))
            || (role == UserRole.Boss && HasPermission(UserPermission.AnswerBossAssessment)));
        bool canViewResults = ready && isManager && HasPermission(UserPermission.ViewComparison);
        bool canOpenDevelopment = ready && isManager && HasPermission(UserPermission.AccessDevelopment);

        SetButtonVisible(startAssessmentButton, canAnswer);
        SetButtonVisible(viewResultsButton, canViewResults);
        SetButtonVisible(openDevelopmentButton, canOpenDevelopment);
        SetButtonVisible(selectRoleButton, role == UserRole.None);
        SetButtonVisible(changeRoleButton, role != UserRole.None);
        SetButtonVisible(changeAssessmentButton, ready && (isManager || role == UserRole.Boss));
        SetButtonVisible(continueAssessmentButton, false);
        SetButtonVisible(openComparisonButton, false);
        SetButtonVisible(manageAssessmentsButton, false);
        SetButtonVisible(assessmentStatusButton, false);
        if (hrChangeRoleButton != changeRoleButton)
            SetButtonVisible(hrChangeRoleButton, false);

        if (primaryActionsGroup != null)
            primaryActionsGroup.SetActive(canAnswer || canViewResults || canOpenDevelopment);

        if (canAnswer)
            SetButtonText(startAssessmentButton, isManager ? "Mi autoevaluación" : "Evaluar al gerente");
    }

    private bool HasPermission(UserPermission permission)
    {
        return permissionManager != null && permissionManager.HasPermission(permission);
    }

    private bool PrepareCompletedAssessments(UserPermission permission)
    {
        if (sessionManager == null || !sessionManager.HasRole(UserRole.Manager) || !HasPermission(permission))
            return false;

        if (assessmentManager == null || !assessmentManager.IsLoadedFor(ActiveAssessmentContext.ActiveID))
        {
            if (feedbackText != null)
                feedbackText.text = "Abre una evaluación para continuar.";
            return false;
        }

        bool submitted = assessmentManager != null && assessmentManager.AreBothAssessmentsSubmitted();
        if (feedbackText != null)
            feedbackText.text = submitted ? "" : "Las dos evaluaciones deben estar enviadas.";
        return submitted;
    }

    private void OpenResults()
    {
        if (comparisonUI != null && PrepareCompletedAssessments(UserPermission.ViewComparison))
            comparisonUI.ShowComparisonFromMenu(menuPanel, feedbackText);
    }

    private void OpenDevelopment()
    {
        if (developmentNavigation != null && PrepareCompletedAssessments(UserPermission.AccessDevelopment))
            developmentNavigation.OpenDevelopmentNavigation(menuPanel);
    }

    private Button FindButton(string path)
    {
        Transform button = menuPanel.transform.Find(path);
        if (button == null || !button.TryGetComponent(out Button component))
        {
            Debug.LogError($"MainMenuRoleUI: falta el botón {path}.");
            return null;
        }
        return component;
    }

    private static void SetButtonText(Button button, string text)
    {
        if (button == null)
            return;
        TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
        if (label != null)
            label.text = text;
    }

    private static void SetButtonVisible(Button button, bool visible)
    {
        if (button != null)
            button.gameObject.SetActive(visible);
    }
}

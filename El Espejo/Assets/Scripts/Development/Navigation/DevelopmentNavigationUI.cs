using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public class DevelopmentNavigationUI : MonoBehaviour
{
    [Header("Managers")]
    [SerializeField]
    private PersonalDevelopmentPlanManager planManager;

    [SerializeField]
    private ReflectionUIController reflectionUI;

    [Header("Panels")]
    [SerializeField]
    private GameObject navigationPanel;

    [SerializeField]
    private GameObject reflectionPanel;

    [SerializeField]
    private GameObject transitionPanel;

    [SerializeField]
    private GameObject interpretationPanel;

    [Header("UI")]
    [SerializeField]
    private TMP_Dropdown topicDropdown;

    [SerializeField]
    private TMP_Text feedbackText;

    [SerializeField]
    private Button refreshButton;

    [SerializeField]
    private Button openButton;

    private readonly List<string> topicIDs = new List<string>();
    private int? topicContextVersion;
    internal bool UsesPlanManager(PersonalDevelopmentPlanManager manager) => planManager == manager;

    internal bool HasUnsavedDevelopmentChanges =>
        (reflectionUI != null && reflectionUI.HasUnsavedAnswer) ||
        (behaviorUI != null && behaviorUI.HasUnsavedAnswer) ||
        (planManager != null && planManager.HasUnsavedDevelopmentChanges);

    // The future coordinator must resolve edits before invalidating or changing the assessment.
    internal bool TryInvalidateAssessmentContext(bool discardUnsavedChanges = false)
    {
        if (!discardUnsavedChanges && HasUnsavedDevelopmentChanges)
            return false;

        topicContextVersion = null;
        topicIDs.Clear();
        returnMenuPanel = null;
        if (topicDropdown != null)
        {
            topicDropdown.Hide();
            topicDropdown.ClearOptions();
        }
        if (openButton != null) openButton.interactable = false;
        if (feedbackText != null) feedbackText.text = "";

        if (reflectionUI != null) reflectionUI.InvalidateAssessmentContext();
        if (interpretationUI != null) interpretationUI.InvalidateAssessmentContext();
        if (behaviorUI != null) behaviorUI.InvalidateAssessmentContext();
        if (prioritizationUI != null) prioritizationUI.InvalidateAssessmentContext();
        if (personalPlanUI != null) personalPlanUI.InvalidateAssessmentContext();
        if (planManager != null) planManager.InvalidateAssessmentContext();
        return true;
    }

    [Header("Previous Experience")]
    [SerializeField]
    private GameObject comparisonPanel;

    [Header("Interpretation")]
    [SerializeField]
    private InterpretationUIController interpretationUI;

    [Header("Behavior")]
    [SerializeField]
    private BehaviorUIController behaviorUI;

    [SerializeField]
    private GameObject behaviorPanel;

    [Header("Prioritization")]
    [SerializeField]
    private PrioritizationUIController prioritizationUI;

    [SerializeField] private PrioritizationManager prioritizationManager;

    [SerializeField]
    private GameObject prioritizationPanel;

    [SerializeField]
    private Button openPrioritizationButton;

    [Header("Personal Development Plan")]
    [SerializeField]
    private PersonalDevelopmentPlanUIController personalPlanUI;

    [SerializeField]
    private GameObject personalPlanPanel;

    [SerializeField]
    private Button openPersonalPlanButton;

    [Header("Role Permissions")]
    [SerializeField]
    private RolePermissionManager permissionManager;
    private GameObject mainMenuPanel;
    private GameObject returnMenuPanel;
    private Button backToMainMenuButton;
    private InputAction cancelAction;

    private void Awake()
    {
        var menuController = transform.parent != null
            ? transform.parent.GetComponentInChildren<MainMenuUIController>(true)
            : null;
        mainMenuPanel = menuController != null ? menuController.MenuPanel : null;
        Transform backButton = navigationPanel.transform.Find("BackToMainMenuButton");
        if (backButton != null)
            backToMainMenuButton = backButton.GetComponent<Button>();

        refreshButton.onClick.AddListener(RefreshTopics);
        openButton.onClick.AddListener(OpenSelectedTopic);
        topicDropdown.onValueChanged.AddListener(UpdateTopicAvailability);

        if (openPrioritizationButton != null)
        {
            openPrioritizationButton.onClick.AddListener( OpenPrioritization);
        }

        if (prioritizationUI != null)
        {
            prioritizationUI.OnPrioritiesConfirmed += HandlePrioritiesConfirmed;
        }

        if (openPersonalPlanButton != null)
        {
            openPersonalPlanButton.onClick.AddListener( OpenPersonalPlan);
        }
    }

    private void Start()
    {
        navigationPanel.SetActive(false);

        var inputModule = EventSystem.current != null
            ? EventSystem.current.GetComponent<InputSystemUIInputModule>()
            : null;
        cancelAction = inputModule != null ? inputModule.cancel?.action : null;
        if (cancelAction != null)
            cancelAction.performed += HandleCancel;

        if (interpretationUI != null)
        {
            interpretationUI.OnInterpretationCompleted += HandleInterpretationCompleted;
        }

        if (behaviorUI != null)
        {
            behaviorUI.OnBehaviorCompleted += HandleBehaviorCompleted;
        }
    }

    private void OnEnable()
    {
        if (backToMainMenuButton != null)
            backToMainMenuButton.onClick.AddListener(ReturnToMainMenu);
        if (cancelAction != null)
            cancelAction.performed += HandleCancel;
    }

    private void OnDisable()
    {
        if (backToMainMenuButton != null)
            backToMainMenuButton.onClick.RemoveListener(ReturnToMainMenu);
        if (cancelAction != null)
            cancelAction.performed -= HandleCancel;
    }
    
    public void RefreshTopics()
    {
        topicContextVersion = null;
        topicIDs.Clear();
        topicDropdown.ClearOptions();

        // Utilizar las evaluaciones existentes.
        if (planManager == null || !planManager.BuildAssessmentSummary())
        {
            feedbackText.text = "No se encontraron resultados disponibles.";

            openButton.interactable = false;
            return;
        }

        List<string> labels = new List<string>();

        foreach (DevelopmentTopicSummary topic in planManager.CurrentPlan.topicResults)
        {
            topicIDs.Add(topic.topicID);

            labels.Add( $"{topic.topicID} - {topic.topicTitle}");
        }

        topicDropdown.AddOptions(labels);
        topicContextVersion = ActiveAssessmentContext.Version;

        UpdateTopicAvailability(topicDropdown.value);
    }


    private bool CanOpenTopic(int index) =>
        topicContextVersion == ActiveAssessmentContext.Version &&
        index >= 0 && index < topicIDs.Count &&
        permissionManager != null && permissionManager.HasPermission(UserPermission.AccessDevelopment) &&
        prioritizationManager != null && prioritizationManager.CanDevelopTopic(topicIDs[index]);

    private void UpdateTopicAvailability(int index)
    {
        bool canOpen = CanOpenTopic(index);
        openButton.interactable = canOpen;
        if (topicContextVersion != ActiveAssessmentContext.Version)
            return;

        feedbackText.text = topicIDs.Count == 0 ? "No se encontraron resultados disponibles." :
            canOpen ? $"{topicIDs.Count} competencias evaluadas." : PrioritizationManager.PendingContentMessage;
    }

    public void OpenSelectedTopic()
    {
        if (topicContextVersion != ActiveAssessmentContext.Version)
            return;

        int index = topicDropdown.value;

        if (!CanOpenTopic(index))
        {
            UpdateTopicAvailability(index);
            return;
        }

        string topicID = topicIDs[index];

        bool opened = reflectionUI.OpenTopic(topicID);

        if (!opened)
        {
            feedbackText.text = $"No se pudo abrir {topicID}. " + "Revisa la consola.";
            return;
        }

        navigationPanel.SetActive(false);
    }


    public void SavePlanAndReturnToNavigation()
    {
        if (personalPlanUI == null || !personalPlanUI.TrySaveOpenPlan())
            return;

        ReturnToNavigation();
        if (feedbackText != null)
            feedbackText.text = "Tu progreso se guardó correctamente.";
    }

    private AssessmentAccessUIController reflectionDraftDialog;

    internal void BindReflectionDraftDialog(AssessmentAccessUIController controller) =>
        reflectionDraftDialog = controller;

    internal bool IsReflectionVisible => reflectionPanel != null && reflectionPanel.activeInHierarchy;

    public void ReturnToNavigation()
    {
        if (IsReflectionVisible && reflectionUI != null && reflectionUI.HasUnsavedAnswer)
        {
            if (reflectionDraftDialog != null)
                reflectionDraftDialog.ShowReflectionExitDraft(reflectionUI.CanSaveDraft);
            else
                Debug.LogError("No se ha asignado el diálogo de borradores de Reflexión.");

            return;
        }

        ShowNavigation();
    }

    internal bool ResolveReflectionExit(bool save)
    {
        if (!IsReflectionVisible || reflectionUI == null || (save && !reflectionUI.TrySaveDraft()))
            return false;

        reflectionUI.ClearDraft();
        ShowNavigation();
        return true;
    }

    private void ShowNavigation()
    {
        reflectionPanel.SetActive(false);
        transitionPanel.SetActive(false);
        interpretationPanel.SetActive(false);

        navigationPanel.SetActive(true);

        behaviorPanel.SetActive(false);

        if (prioritizationPanel != null)
        {
            prioritizationPanel.SetActive(false);
        }

        if (personalPlanPanel != null)
        {
            personalPlanPanel.SetActive(false);
        }
    }


    private void OnDestroy()
    {
        if (refreshButton != null)
            refreshButton.onClick.RemoveListener(RefreshTopics);

        if (openButton != null)
            openButton.onClick.RemoveListener(OpenSelectedTopic);

        if (topicDropdown != null)
            topicDropdown.onValueChanged.RemoveListener(UpdateTopicAvailability);

        if (interpretationUI != null)
        {
            interpretationUI.OnInterpretationCompleted -= HandleInterpretationCompleted;
        }

        if (behaviorUI != null)
        {
            behaviorUI.OnBehaviorCompleted -= HandleBehaviorCompleted;
        }

        if (openPrioritizationButton != null)
        {
            openPrioritizationButton.onClick.RemoveListener( OpenPrioritization);
        }

        if (prioritizationUI != null)
        {
            prioritizationUI.OnPrioritiesConfirmed -= HandlePrioritiesConfirmed;
        }

        if (openPersonalPlanButton != null)
        {
            openPersonalPlanButton.onClick.RemoveListener( OpenPersonalPlan);
        }
    }

    public void OpenDevelopmentNavigation()
    {
        OpenDevelopmentNavigation(null);
    }

    public void OpenDevelopmentNavigation(GameObject menuPanel)
    {

        if (permissionManager == null || !permissionManager.HasPermission(UserPermission.AccessDevelopment))
        {
            Debug.LogWarning( "Acceso denegado: el usuario no tiene " + "permiso para acceder a Mi desarrollo.");

            return;
        }
        if (planManager == null || planManager.assessmentManager == null)
        {
            Debug.LogWarning( "No hay un AssessmentManager configurado.");
            return;
        }

        // El desarrollo necesita las dos perspectivas.
        if (!planManager.assessmentManager
            .AreBothAssessmentsSubmitted())
        {
            Debug.LogWarning("Las dos evaluaciones deben estar enviadas.");

            return;
        }

        // Actualizar los resultados de las competencias.
        RefreshTopics();

        if (topicIDs.Count == 0)
        {
            Debug.LogWarning( "No hay competencias disponibles para desarrollo.");

            return;
        }

        if (comparisonPanel != null)
        {
            comparisonPanel.SetActive(false);
        }

        returnMenuPanel = menuPanel != null ? menuPanel : mainMenuPanel;
        if (returnMenuPanel != null)
            returnMenuPanel.SetActive(false);

        ReturnToNavigation();

        Debug.Log("Navegación de desarrollo abierta correctamente.");
    }

    private void HandleCancel(InputAction.CallbackContext context)
    {
        if (topicDropdown == null || !topicDropdown.IsExpanded)
            ReturnToMainMenu();
    }

    public void ReturnToMainMenu()
    {
        if (returnMenuPanel == null || !navigationPanel.activeInHierarchy)
            return;

        navigationPanel.SetActive(false);
        returnMenuPanel.SetActive(true);
        returnMenuPanel = null;
    }

    private void HandleInterpretationCompleted(string topicID)
    {
        if (behaviorUI == null)
        {
            Debug.LogWarning("BehaviorUIController no asignado.");
            return;
        }

        bool opened = behaviorUI.OpenTopic(topicID);

        if (!opened)
        {
            Debug.LogWarning($"No se pudo abrir Comportamiento para {topicID}.");
            return;
        }

        interpretationPanel.SetActive(false);
        navigationPanel.SetActive(false);

        Debug.Log($"Interpretación completada. " + $"Iniciando Comportamiento: {topicID}");
    }

    private void HandleBehaviorCompleted(string topicID)
    {
        ReturnToNavigation();

        feedbackText.text = $"Comportamiento de {topicID} completado correctamente.";
    }

    private void OpenPrioritization()
    {
        if (prioritizationUI == null)
            return;

        bool opened = prioritizationUI.OpenPrioritization();

        if (!opened)
        {
            feedbackText.text = "No se pudieron cargar las competencias.";
            return;
        }

        navigationPanel.SetActive(false);
    }

    private void HandlePrioritiesConfirmed()
    {
        if (planManager == null)
        {
            Debug.LogWarning("PersonalDevelopmentPlanManager no asignado.");
            return;
        }

        bool saved = planManager.SaveCurrentPlan();

        if (!saved)
        {
            feedbackText.text ="No se pudieron guardar las prioridades.";
            return;
        }

        ReturnToNavigation();

        feedbackText.text = "Prioridades guardadas correctamente.";
    }

    private void OpenPersonalPlan()
    {

        if (permissionManager == null ||!permissionManager.HasPermission( UserPermission.ViewPersonalPlan))
        {
            Debug.LogWarning("Acceso denegado al Plan Personal de Desarrollo.");

            return;
        }
        if (personalPlanUI == null)
        {
            Debug.LogWarning( "PersonalDevelopmentPlanUIController no asignado.");
            return;
        }

        bool opened = personalPlanUI.OpenPlan();

        if (!opened)
        {
            feedbackText.text ="No se pudo abrir el Plan Personal de Desarrollo.";
            return;
        }

        navigationPanel.SetActive(false);
    }
}

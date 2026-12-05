
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static AssessmentManager_script;

public class ComparisonUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private AssessmentManager_script assessmentManager;
    [SerializeField] private GameObject comparisonPanel;
    [SerializeField] private GameObject completionPanel;
    [SerializeField] private TMP_Text statusText;

    [Header("Competency List")]
    [SerializeField] private Transform contentContainer;
    [SerializeField] private GameObject competencyRowPrefab;

    [Header("Global Summary")]
    [SerializeField] private TMP_Text strengthsCountText;
    [SerializeField] private TMP_Text opportunitiesCountText;
    [SerializeField] private TMP_Text blindSpotsCountText;

    [SerializeField] private TMP_Text strengthsDescriptionText;
    [SerializeField] private TMP_Text opportunitiesDescriptionText;
    [SerializeField] private TMP_Text blindSpotsDescriptionText;

    [Header("Filter Buttons")]
    [SerializeField] private Button allButton;
    [SerializeField] private Button strengthsButton;
    [SerializeField] private Button opportunitiesButton;
    [SerializeField] private Button blindSpotsButton;

    [Header("Pagination")]
    [SerializeField] private Button previousButton;
    [SerializeField] private Button nextButton;
    [SerializeField] private TMP_Text pageText;

    [Header("List Settings")]
    private System.Collections.Generic.List<TopicComparisonResult> currentComparisons;
    private string comparisonAssessmentID;
    private int comparisonContextVersion;
    private AssesmentResponses comparisonManagerResponses;
    private AssesmentResponses comparisonBossResponses;
    private readonly List<CompetencyRowUI> generatedRows = new List<CompetencyRowUI>();
    private readonly List<GameObject> generatedChartRows = new List<GameObject>();
    private string evidenceTopicID;
    private Transform globalSummary;
    private Transform[] summaryCards;
    internal bool UsesAssessmentManager(AssessmentManager_script manager) => assessmentManager == manager;

    [Header("Filter Description")]
    [SerializeField] private TMP_Text filterDescriptionText;

    [Header("Empty State")]
    [SerializeField] private GameObject emptyStatePanel;
    [SerializeField] private TMP_Text emptyStateText;

    private string activeFilter = "All";
    private int currentPage = 0;

    private const int itemsPerPage = 5;

    [Header("Evidence Panel")]
    [SerializeField] private GameObject evidencePanel;
    [SerializeField] private TMP_Text evidenceCompetencyNameText;

    [SerializeField] private TMP_Text evidenceAScoreText;
    [SerializeField] private TMP_Text evidenceAText;

    [SerializeField] private TMP_Text evidenceBScoreText;
    [SerializeField] private TMP_Text evidenceBText;

    [SerializeField] private Button closeEvidenceButton;

    [Header("Competency Chart")]
    [SerializeField] private Transform chartContentContainer;
    [SerializeField] private GameObject competencyChartRowPrefab;

    [Header("Chart Panel")]
    [SerializeField] private GameObject chartPanel;
    [SerializeField] private Button viewChartButton;
    [SerializeField] private Button backToComparisonButton;

    [Header("Role Permissions")]
    [SerializeField]
    private RolePermissionManager permissionManager;
    private GameObject returnMenuPanel;
    private const string CompletionCardPath = "CompletionContentContainer/CompletionCard";

    private void Start()
    {
        BindGlobalSummary();
        var backButton = completionPanel.transform
            .Find(CompletionCardPath + "/CompletionActionsContainer/BackToMainMenuButton")
            ?.GetComponent<Button>();
        var menu = FindFirstObjectByType<MainMenuUIController>();
        if (backButton != null && menu != null)
            backButton.onClick.AddListener(menu.ShowMainMenu);

        evidencePanel.SetActive(false);

        closeEvidenceButton.onClick.AddListener(HideEvidence);

        if (comparisonPanel != null)
        {
            comparisonPanel.SetActive(false);
        }

        allButton.onClick.AddListener(FilterAll);
        strengthsButton.onClick.AddListener(FilterStrengths);
        opportunitiesButton.onClick.AddListener(FilterOpportunities);
        blindSpotsButton.onClick.AddListener(FilterBlindSpots);

        previousButton.onClick.AddListener(PreviousPage);
        nextButton.onClick.AddListener(NextPage);

        viewChartButton.onClick.AddListener(ShowChart);
        backToComparisonButton.onClick.AddListener(HideChart);

        chartPanel.SetActive(false);

        // The scene contains an authored example row. Hide it without deleting it.
        if (contentContainer != null)
        {
            foreach (Transform child in contentContainer)
            {
                if (child.GetComponent<CompetencyRowUI>() != null)
                    child.gameObject.SetActive(false);
            }
        }
    }

    private bool HasComparisonAccess(string id)
    {
        return id != null && assessmentManager != null && assessmentManager.IsLoadedFor(id) &&
            permissionManager != null && permissionManager.HasPermission(UserPermission.ViewComparison) &&
            assessmentManager.AreBothAssessmentsSubmitted() &&
            assessmentManager.managerResponses.assesmentID == id &&
            assessmentManager.managerResponses.participantRole == ManagerRole &&
            assessmentManager.bossResponses.assesmentID == id &&
            assessmentManager.bossResponses.participantRole == BossRole;
    }

    private bool RequireCurrentComparison()
    {
        if (currentComparisons != null && comparisonContextVersion == ActiveAssessmentContext.Version &&
            HasComparisonAccess(comparisonAssessmentID) &&
            comparisonManagerResponses == assessmentManager.managerResponses &&
            comparisonBossResponses == assessmentManager.bossResponses)
            return true;

        InvalidateAssessmentContext();
        return false;
    }

    internal void CloseResultPanels()
    {
        if (comparisonPanel != null) comparisonPanel.SetActive(false);
        if (chartPanel != null) chartPanel.SetActive(false);
        if (evidencePanel != null) evidencePanel.SetActive(false);
    }

    public void InvalidateAssessmentContext()
    {
        currentComparisons = null;
        comparisonAssessmentID = null;
        comparisonManagerResponses = null;
        comparisonBossResponses = null;
        returnMenuPanel = null;
        evidenceTopicID = null;
        activeFilter = "All";
        currentPage = 0;

        CloseResultPanels();
        if (globalSummary != null)
            globalSummary.gameObject.SetActive(false);
        ClearComparisonRows();
        ClearChartRows();

        ClearText(statusText);
        ClearText(strengthsCountText);
        ClearText(opportunitiesCountText);
        ClearText(blindSpotsCountText);
        ClearText(pageText);
        ClearText(filterDescriptionText);
        ClearText(emptyStateText);
        ClearText(evidenceCompetencyNameText);
        ClearText(evidenceAScoreText);
        ClearText(evidenceBScoreText);
        ClearText(evidenceAText);
        ClearText(evidenceBText);
        if (previousButton != null) previousButton.interactable = false;
        if (nextButton != null) nextButton.interactable = false;
    }

    private static void ClearText(TMP_Text target)
    {
        if (target != null) target.text = "";
    }

    public void ShowComparison()
    {
        ShowComparisonFromMenu(null, null);
    }

    public void ShowComparisonFromMenu(GameObject menuPanel, TMP_Text menuFeedback)
    {
        InvalidateAssessmentContext();
        if (assessmentManager == null || comparisonPanel == null || statusText == null)
        {
            Debug.LogError("ComparisonUI: faltan referencias en el Inspector.");
            return;
        }

        string id = ActiveAssessmentContext.ResponseID;
        if (!HasComparisonAccess(id) || !assessmentManager.TryCompareManagerAndBoss(out var comparisons))
        {
            if (menuFeedback != null)
                menuFeedback.text = "No hay resultados completos para comparar.";
            Debug.LogWarning("Comparación bloqueada: verifica el assessment activo, los permisos y ambos envíos.");
            return;
        }

        statusText.text = "Comparación disponible. Competencias analizadas: " + comparisons.Count;

        currentComparisons = comparisons;
        comparisonAssessmentID = id;
        comparisonContextVersion = ActiveAssessmentContext.Version;
        comparisonManagerResponses = assessmentManager.managerResponses;
        comparisonBossResponses = assessmentManager.bossResponses;
        GenerateChartRows(currentComparisons);

        UpdateGlobalSummary(comparisons);

        currentPage = 0;
        activeFilter = "All";

        RefreshCompetencyList();

        returnMenuPanel = menuPanel;
        if (menuPanel != null)
            menuPanel.SetActive(false);

        comparisonPanel.SetActive(true);
        completionPanel.SetActive(false);
    }


    public void HideComparison()
    {
        if (!RequireCurrentComparison())
            return;

        GameObject destination = returnMenuPanel;
        InvalidateAssessmentContext();
        if (destination != null)
            destination.SetActive(true);
        else
            ShowCompletion();
    }

    public void ShowCompletion()
    {
        var card = completionPanel.transform.Find(CompletionCardPath);
        if (card != null)
        {
            var session = FindFirstObjectByType<UserSessionManager>();
            bool hasSession = session != null && session.HasActiveSession;
            bool canCompare = session != null && session.HasRole(UserRole.Manager)
                && permissionManager != null && permissionManager.HasPermission(UserPermission.ViewComparison);
            bool bothSubmitted = HasComparisonAccess(ActiveAssessmentContext.ResponseID);

            card.Find("CompletionActionsContainer/OpenComparisonButton")?.gameObject.SetActive(canCompare && bothSubmitted);
            card.Find("CompletionActionsContainer/RegresarAlSelectorDeRolBitton")?.gameObject.SetActive(hasSession);
            card.Find("StatusContainer/ComparisonPendingText")?.gameObject.SetActive(canCompare && !bothSubmitted);
        }

        completionPanel.SetActive(true);
    }


    private void GenerateComparisonRows(System.Collections.Generic.List<TopicComparisonResult> comparisons)
    {
        if (contentContainer == null || competencyRowPrefab == null)
        {
            Debug.LogError("ComparisonUI: falta asignar Content o Competency Row Prefab.");
            return;
        }

        ClearComparisonRows();

        // Crear una fila por cada competencia.
        foreach (TopicComparisonResult result in comparisons)
        {
            GameObject newRow = Instantiate(competencyRowPrefab, contentContainer, false);

            CompetencyRowUI rowUI =
                newRow.GetComponent<CompetencyRowUI>();

            if (rowUI == null)
            {
                Debug.LogError( "El prefab no tiene el componente CompetencyRowUI.");
                Destroy(newRow);
                continue;
            }

            rowUI.Setup(result);
            rowUI.OnEvidenceRequested += ShowEvidence;
            generatedRows.Add(rowUI);
        }

        Debug.Log("ComparisonUI: filas generadas: " + comparisons.Count);
    }

    private void ClearComparisonRows()
    {
        foreach (CompetencyRowUI row in generatedRows)
        {
            if (row == null) continue;
            row.OnEvidenceRequested -= ShowEvidence;
            row.gameObject.SetActive(false);
            Destroy(row.gameObject);
        }
        generatedRows.Clear();
    }


    private void BindGlobalSummary()
    {
        if (comparisonPanel == null || strengthsCountText == null ||
            opportunitiesCountText == null || blindSpotsCountText == null)
        {
            Debug.LogError("ComparisonUI: faltan contadores del resumen global.");
            return;
        }

        // The existing counters are direct children of their cards, which share the summary container.
        var cards = new[] { strengthsCountText.transform.parent, opportunitiesCountText.transform.parent,
            blindSpotsCountText.transform.parent };
        Transform summary = cards[0] != null ? cards[0].parent : null;
        if (summary == null || summary == comparisonPanel.transform ||
            !summary.IsChildOf(comparisonPanel.transform) || cards[0] == cards[1] ||
            cards[0] == cards[2] || cards[1] == cards[2] ||
            System.Array.Exists(cards, card => card == null || card.parent != summary))
        {
            Debug.LogError("ComparisonUI: los contadores no pertenecen a las tres tarjetas del resumen.");
            return;
        }

        summaryCards = cards;
        globalSummary = summary;
        globalSummary.gameObject.SetActive(false);
    }

    private void UpdateGlobalSummary(System.Collections.Generic.List<TopicComparisonResult> comparisons)
    {
        if (globalSummary == null)
            return;

        int strengthsCount = 0;
        int opportunitiesCount = 0;
        int blindSpotsCount = 0;

        foreach (TopicComparisonResult result in comparisons)
        {
            if (IsStrength(result))
                strengthsCount++;
            else
                opportunitiesCount++;

            if (IsBlindSpot(result))
                blindSpotsCount++;
        }

        strengthsCountText.text = strengthsCount.ToString();
        opportunitiesCountText.text = opportunitiesCount.ToString();
        blindSpotsCountText.text = blindSpotsCount.ToString();

        foreach (Transform card in summaryCards)
            card.gameObject.SetActive(true);
        globalSummary.gameObject.SetActive(true);
    }

    private static bool IsStrength(TopicComparisonResult result) =>
        result.requiredLevelStatus == RequiredLevelStatus.BothMeetRequiredLevel;

    private static bool IsBlindSpot(TopicComparisonResult result) =>
        result.perceptionAlignment == PerceptionAlignment.ManagerRatesHigher &&
        result.bossAverage < result.requiredLevel;

    private System.Collections.Generic.List<TopicComparisonResult>
        GetFilteredComparisons()
    {
        var filtered = new System.Collections.Generic.List<TopicComparisonResult>();

        if (currentComparisons == null)
            return filtered;

        foreach (TopicComparisonResult result in currentComparisons)
        {
            bool include = false;

            switch (activeFilter)
            {
                case "All":
                    include = true;
                    break;

                case "Strengths":
                    include = IsStrength(result);
                    break;

                case "Opportunities":
                    include = !IsStrength(result);
                    break;

                case "BlindSpots":
                    include = IsBlindSpot(result);
                    break;
            }

            if (include)
                filtered.Add(result);
        }

        return filtered;
    }


    private void RefreshCompetencyList()
    {
        UpdateFilterDescription();

        var filtered = GetFilteredComparisons();

        bool hasResults = filtered.Count > 0;

        emptyStatePanel.SetActive(!hasResults);
        contentContainer.gameObject.SetActive(hasResults);

        if (!hasResults)
        {
            emptyStateText.text = GetEmptyStateMessage();

            GenerateComparisonRows(new System.Collections.Generic.List<TopicComparisonResult>());

            pageText.text = "Sin resultados";

            previousButton.interactable = false;
            nextButton.interactable = false;

            return;
        }

        int totalPages = Mathf.Max(  1, Mathf.CeilToInt(filtered.Count / (float)itemsPerPage) );

        currentPage = Mathf.Clamp(currentPage, 0, totalPages - 1);

        int startIndex = currentPage * itemsPerPage;

        int count = Mathf.Min( itemsPerPage,  filtered.Count - startIndex  );

        var pageResults = filtered.GetRange(startIndex, count);

        GenerateComparisonRows(pageResults);

        pageText.text = "Página " + (currentPage + 1) + " de " + totalPages;

        previousButton.interactable = currentPage > 0;
        nextButton.interactable = currentPage < totalPages - 1;
    }


    private string GetEmptyStateMessage()
    {
        switch (activeFilter)
        {
            case "Strengths":
                return "Todavía no se identifican fortalezas compartidas.";

            case "Opportunities":
                return "¡Excelente! Ambas perspectivas indican que todas " +
                       "las competencias alcanzan el nivel requerido.";

            case "BlindSpots":
                return "No se identificaron posibles puntos ciegos " +
                       "con los criterios de esta evaluación.";

            default:
                return "No hay competencias disponibles para mostrar.";
        }
    }


    private void UpdateFilterDescription()
    {
        switch (activeFilter)
        {
            case "All":
                filterDescriptionText.text = "Explora los resultados de las 13 competencias " + "y compara las dos perspectivas.";
                break;

            case "Strengths":
                filterDescriptionText.text = "Competencias en las que tanto tú como tu jefe " +  "consideran que alcanzas el nivel de desempeño esperado.";
                break;

            case "Opportunities":
                filterDescriptionText.text = "Competencias en las que una o ambas perspectivas " + "identifican una oportunidad para alcanzar el nivel esperado.";
                break;

            case "BlindSpots":
                filterDescriptionText.text =
                    "Competencias en las que tu autoevaluación es superior " +
                    "a la evaluación de tu jefe y existe una brecha respecto " +
                    "al nivel requerido desde su perspectiva. Son señales " +
                    "para reflexionar, no conclusiones definitivas.";
                break;
        }
    }

    private void ShowEvidence(TopicComparisonResult result)
    {
        if (!RequireCurrentComparison() || result == null || !currentComparisons.Contains(result))
            return;

        var selectedTopic = assessmentManager.assessmentData.topics
            .Find(topic => topic.id == result.topicID);

        if (selectedTopic == null)
        {
            Debug.LogError("ComparisonUI: no se encontró la competencia.");
            return;
        }

        evidenceCompetencyNameText.text = result.topicTitle;

        evidenceAScoreText.text =
            "Promedio: " + result.managerAverage.ToString("F1") + " / 5";

        evidenceBScoreText.text =
            "Promedio: " + result.bossAverage.ToString("F1") + " / 5";

        evidenceAText.text = BuildEvidenceText(
            selectedTopic.question,
            assessmentManager.managerResponses.responses
        );

        evidenceBText.text = BuildEvidenceText(
            selectedTopic.question,
            assessmentManager.bossResponses.responses
        );

        comparisonPanel.SetActive(false);
        evidencePanel.SetActive(true);

        if (evidenceTopicID != result.topicID)
        {
            evidenceTopicID = result.topicID;
            Canvas.ForceUpdateCanvases();
            ResetEvidenceScroll(evidenceAText);
            ResetEvidenceScroll(evidenceBText);
        }
    }

    private static void ResetEvidenceScroll(TMP_Text evidenceText)
    {
        ScrollRect scroll = evidenceText.GetComponentInParent<ScrollRect>();
        if (scroll == null)
            return;

        scroll.StopMovement();
        scroll.verticalNormalizedPosition = 1;
    }

    private void HideEvidence()
    {
        if (!RequireCurrentComparison())
            return;

        evidencePanel.SetActive(false);
        comparisonPanel.SetActive(true);
    }

    private string BuildEvidenceText(
    System.Collections.Generic.List<AssesmentQuestion> questions,
    System.Collections.Generic.List<QuestionResponses> responses)
    {
        StringBuilder builder = new StringBuilder();

        for (int i = 0; i < questions.Count; i++)
        {
            var question = questions[i];

            var response = responses.Find(
                r => r.questionID == question.id
            );

            builder.AppendLine("Pregunta " + (i + 1));
            builder.AppendLine(question.text);

            if (response != null)
            {
                builder.AppendLine("Puntuación: " + response.score + " / 5");

                builder.AppendLine(
                    "Evidencia: " +
                    (string.IsNullOrWhiteSpace(response.evidence)
                        ? "Sin evidencia registrada."
                        : response.evidence)
                );
            }
            else
            {
                builder.AppendLine("Sin respuesta registrada.");
            }

            builder.AppendLine();
        }

        return builder.ToString();
    }


    private void GenerateChartRows( List<TopicComparisonResult> comparisons)
    {
        if (chartContentContainer == null || competencyChartRowPrefab == null)
        {
            Debug.LogError( "ComparisonUI: faltan referencias de la gráfica.");
            return;
        }

        ClearChartRows();

        // Crear una fila por competencia.
        foreach (TopicComparisonResult result in comparisons)
        {
            GameObject rowObject = Instantiate(  competencyChartRowPrefab, chartContentContainer);
            generatedChartRows.Add(rowObject);

            CompetencyChartRowUI rowUI = rowObject.GetComponent<CompetencyChartRowUI>();

            if (rowUI == null)
            {
                Debug.LogError( "ComparisonUI: el prefab no tiene CompetencyChartRowUI." );
                continue;
            }

            rowUI.Setup(result);
        }

        Debug.Log("ComparisonUI: filas gráficas generadas: " + comparisons.Count );
    }

    private void ClearChartRows()
    {
        foreach (GameObject row in generatedChartRows)
        {
            if (row == null) continue;
            row.SetActive(false);
            Destroy(row);
        }
        generatedChartRows.Clear();
    }

    //BOTONES

    private void PreviousPage()
    {
        if (!RequireCurrentComparison())
            return;

        if (currentPage > 0)
        {
            currentPage--;
            RefreshCompetencyList();
        }
    }
    private void NextPage()
    {
        if (!RequireCurrentComparison())
            return;

        currentPage++;

        RefreshCompetencyList();
    }

    private void FilterAll()
    {
        SetFilter("All");
    }

    private void FilterStrengths()
    {
        SetFilter("Strengths");
    }

    private void FilterOpportunities()
    {
        SetFilter("Opportunities");
    }

    private void FilterBlindSpots()
    {
        SetFilter("BlindSpots");
    }

    private void SetFilter(string filter)
    {
        if (!RequireCurrentComparison())
            return;

        activeFilter = filter;
        currentPage = 0;

        RefreshCompetencyList();
    }

    private void ShowChart()
    {
        if (!RequireCurrentComparison())
            return;

        comparisonPanel.SetActive(false);
        chartPanel.SetActive(true);
    }

    private void HideChart()
    {
        if (!RequireCurrentComparison())
            return;

        chartPanel.SetActive(false);
        comparisonPanel.SetActive(true);
    }
}

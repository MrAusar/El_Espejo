
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class AssessmentUI : MonoBehaviour
{
    [Header("Sistema de evaluación")]
    [SerializeField] private AssessmentNavigation navigation;

    [Header("Textos")]
    [SerializeField] private TMP_Text topicText;
    [SerializeField] private TMP_Text progressText;
    [SerializeField] private TMP_Text questionText;
    [SerializeField] private TMP_Text feedbackText;

    [Header("Progreso")]
    [SerializeField] private Slider progressBar;
    [SerializeField] private TMP_Text completionPercentageText;

    [Header("Respuestas")]
    [SerializeField] private Toggle[] scoreToggles;
    [SerializeField] private TMP_Text scoreLabel;
    [SerializeField] private TMP_InputField evidenceInput;

    private static readonly Color32 UnselectedScoreColor = new Color32(212, 227, 239, 255);
    private static readonly Color32 SelectedScoreColor = new Color32(9, 21, 33, 255);
    private ToggleGroup ScoreGroup => scoreToggles[0].group;

    [Header("Navegación")]
    [SerializeField] private Button previousButton;
    [SerializeField] private Button nextButton;
    [SerializeField] private TMP_Text nextButtonText;

    [Header("Pantalla de finalización")]
    [SerializeField] private GameObject completionPanel;
    [SerializeField] private GameObject assessmentPanel;

    [Header("Exit Assessment")]
    [SerializeField]
    private GameObject mainMenuPanel;

    [SerializeField]
    private GameObject exitConfirmationPanel;

    [SerializeField]
    private Button exitAssessmentButton;

    [SerializeField]
    private Button confirmExitButton;

    [SerializeField]
    private Button cancelExitButton;
    private AssessmentAccessUIController draftDialogController;

    private void Start()
    {
        // Conectar los botones de navegación.
        previousButton.onClick.AddListener(OnPreviousClicked);
        nextButton.onClick.AddListener(OnNextClicked);

        // Conectar las cinco opciones de puntuación.
        for (int i = 0; i < scoreToggles.Length; i++)
        {
            int score = i + 1;

            scoreToggles[i].onValueChanged.AddListener(
                isOn => OnScoreChanged(score, isOn));
        }

        // Ya no iniciamos automáticamente el cuestionario.
        // El acceso se realizará desde el selector de roles.

        if (exitAssessmentButton != null)
            exitAssessmentButton.onClick.AddListener(ShowExitConfirmation);

        if (confirmExitButton != null)
            confirmExitButton.onClick.AddListener(ConfirmExitAssessment);

        if (cancelExitButton != null)
            cancelExitButton.onClick.AddListener(CancelExitAssessment);
    }


    public bool OpenAssessmentForRole(string role)
    {

        if (navigation == null)
        {
            Debug.LogWarning( "AssessmentNavigation no está asignado.");
            return false;
        }

        if (assessmentPanel.activeInHierarchy && navigation.IsNavigationStarted)
        {
            ShowFeedback("Cierra la evaluación actual antes de volver a abrirla.");
            return false;
        }

        string assessmentID = ActiveAssessmentContext.ActiveID;

        if (string.IsNullOrWhiteSpace(assessmentID))
        {
            Debug.LogWarning(
                "Abre una evaluación antes de acceder al cuestionario."
            );

            return false;
        }

        if (navigation.IsNavigationStarted)
            SaveCurrentInput();

        // Iniciar la navegación con la perspectiva autorizada.
        bool started = navigation.StartNavigation( role,assessmentID);

        if (!started)
        {
            Debug.LogWarning( $"No se pudo iniciar la evaluación para: {role}");

            return false;
        }

        // Comprobar si la evaluación ya fue enviada.
        if (navigation.CurrentRoleIsSubmitted())
        {
            navigation.EndNavigation();
            assessmentPanel.SetActive(false);
            ShowCompletion();
        }
        else
        {
            completionPanel.SetActive(false);
            ScoreGroup.allowSwitchOff = true;
            assessmentPanel.SetActive(true);

            RefreshUI();
        }

        Debug.Log($"Interfaz de evaluación preparada para: {role}");

        return true;
    }

    internal bool UsesAssessmentManager(AssessmentManager_script manager) =>
        navigation != null && assessmentPanel != null && navigation.UsesAssessmentManager(manager);

    internal bool HasUnsavedAssessmentChanges()
    {
        if (navigation.HasQuestionnaireState)
            SaveCurrentInput();

        return navigation.HasUnsavedAnswer;
    }

    internal bool CanSaveAssessmentDraft => navigation.CanSaveDraft;

    internal bool TrySaveAssessmentDraft() => CanSaveAssessmentDraft && navigation.SaveCurrentAnswer();

    internal void BindDraftDialog(AssessmentAccessUIController controller) => draftDialogController = controller;

    internal bool IsQuestionnaireVisible => assessmentPanel != null && assessmentPanel.activeInHierarchy;

    internal bool ResolveQuestionnaireExit(bool save)
    {
        if (!IsQuestionnaireVisible)
            return false;

        if (save && HasUnsavedAssessmentChanges() && !TrySaveAssessmentDraft())
            return false;

        LeaveQuestionnaire();
        return true;
    }

    internal void InvalidateAssessmentContext()
    {
        navigation.InvalidateAssessmentContext();
        if (exitConfirmationPanel != null)
            exitConfirmationPanel.SetActive(false);
    }

    private void OnScoreChanged(int score, bool isOn)
    {
        // Solo reaccionar cuando una opción queda seleccionada.
        if (!isOn)
            return;

        ScoreGroup.allowSwitchOff = false;
        navigation.SetCurrentAnswer(score, evidenceInput.text);

        UpdateScoreDisplay(score);

        ShowFeedback("");
    }


    private void OnNextClicked()
    {
        SaveCurrentInput();

        bool isLastQuestion = navigation.CurrentQuestionNumber == navigation.TotalQuestions;

        if (isLastQuestion)
        {
            if (navigation.TrySubmitCurrentAssessment())
            {
                navigation.EndNavigation();
                assessmentPanel.SetActive(false);
                ShowCompletion();
            }
            else
            {
                ShowFeedback("No se pudo finalizar. Verifica la puntuación, " + "la evidencia y que las 65 preguntas estén respondidas.");
            }

            return;
        }

        if (navigation.NextQuestion())
        {
            RefreshUI();
        }
        else
        {
            ShowFeedback( "No se pudo avanzar. Verifica la puntuación y la evidencia.");
        }
    }


    private void ShowCompletion()
    {
        var comparison = FindFirstObjectByType<ComparisonUI>();
        if (comparison != null)
            comparison.ShowCompletion();
        else
            completionPanel.SetActive(true);
    }

    private void OnPreviousClicked()
    {
        SaveCurrentInput();

        if (navigation.PreviousQuestion())
        {
            RefreshUI();
        }
        else
        {
            ShowFeedback("No se puede retroceder más o la respuesta actual no es válida.");
        }
    }

    private void SaveCurrentInput()
    {
        int selectedScore = 0;

        for (int i = 0; i < scoreToggles.Length; i++)
        {
            if (scoreToggles[i].isOn)
            {
                selectedScore = i + 1;
                break;
            }
        }

        navigation.SetCurrentAnswer(selectedScore,evidenceInput.text);
    }


    private void RefreshUI()
    {
        AssesmentTopic topic = navigation.CurrentTopic;
        AssesmentQuestion question = navigation.CurrentQuestion;

        if (topic == null || question == null)
        {
            ShowFeedback("No se encontró la pregunta actual.");
            return;
        }

        topicText.text = topic.title;
        questionText.text = question.text;

        progressText.text = $"Pregunta {navigation.CurrentQuestionNumber} de {navigation.TotalQuestions}";

        progressBar.minValue = 0;
        progressBar.maxValue = navigation.TotalQuestions;
        progressBar.value = navigation.CurrentQuestionNumber;

        float percentage = navigation.GetCompletionPercentage();

        completionPercentageText.text = $"{percentage:0.#}% completado";

        // Primero restaurar la evidencia de la pregunta actual.
        evidenceInput.SetTextWithoutNotify(navigation.CurrentEvidence);

        RestoreScoreSelection(navigation.CurrentScore);

        previousButton.interactable = navigation.CurrentQuestionNumber > 1;

        nextButton.interactable = true;

        bool isLastQuestion =navigation.CurrentQuestionNumber == navigation.TotalQuestions;

        nextButtonText.text = isLastQuestion
            ? "Finalizar evaluación"
            : "Siguiente";

        ShowFeedback("");
    }

    private void RestoreScoreSelection(int score)
    {
        ToggleGroup group = ScoreGroup;
        group.allowSwitchOff = true;
        group.SetAllTogglesOff(false);

        bool hasScore = score >= 1 && score <= scoreToggles.Length;
        if (hasScore)
        {
            scoreToggles[score - 1].SetIsOnWithoutNotify(true);
            group.allowSwitchOff = false;
        }

        UpdateScoreDisplay(hasScore ? score : 0);
    }

    private void UpdateScoreDisplay(int score)
    {
        scoreLabel.text = score > 0
            ? $"Calificación seleccionada: {score}"
            : "Selecciona una calificación del 1 al 5";

        foreach (Toggle toggle in scoreToggles)
        {
            Text label = toggle.GetComponentInChildren<Text>(true);
            if (label != null)
                label.color = toggle.isOn ? SelectedScoreColor : UnselectedScoreColor;
        }
    }


    private void ShowFeedback(string message)
    {
        if (feedbackText != null)
            feedbackText.text = message;
    }

    private void ShowExitConfirmation()
    {
        if (RequireExitDraftDecision())
            return;

        if (exitConfirmationPanel != null)
            exitConfirmationPanel.SetActive(true);
    }

    private void CancelExitAssessment()
    {
        if (exitConfirmationPanel != null)
            exitConfirmationPanel.SetActive(false);
    }

    private void ConfirmExitAssessment()
    {
        if (!RequireExitDraftDecision())
            LeaveQuestionnaire();
    }

    private bool RequireExitDraftDecision()
    {
        if (navigation == null || !HasUnsavedAssessmentChanges())
            return false;

        CancelExitAssessment();
        if (draftDialogController != null)
            draftDialogController.ShowQuestionnaireExitDraft(CanSaveAssessmentDraft);
        else
            ShowFeedback("No se pudo abrir el diálogo de salida. Tu respuesta sigue disponible.");

        return true;
    }

    private void LeaveQuestionnaire()
    {
        if (navigation != null)
            navigation.EndNavigation();

        if (exitConfirmationPanel != null)
            exitConfirmationPanel.SetActive(false);

        if (assessmentPanel != null)
            assessmentPanel.SetActive(false);

        if (mainMenuPanel != null)
            mainMenuPanel.SetActive(true);

        Debug.Log("Se salió de la evaluación sin enviarla.");
    }
}

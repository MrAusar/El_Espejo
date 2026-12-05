using System.Collections.Generic;
using UnityEngine;

public class PrioritizationManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField]
    private PersonalDevelopmentPlanManager planManager;

    [SerializeField] private ReflectionManager reflectionManager;
    [SerializeField] private InterpretationManager interpretationManager;
    [SerializeField] private BehaviorManager behaviorManager;

    internal const string PendingContentMessage = "Contenido de desarrollo pendiente para esta competencia.";

    internal bool CanDevelopTopic(string topicID)
    {
        if (reflectionManager == null || !reflectionManager.HasReflectionContent(topicID) ||
            interpretationManager == null || behaviorManager == null)
            return false;

        var interpretations = interpretationManager.GetOptionsForTopic(topicID);
        if (interpretations.Count == 0)
            return false;

        var ids = new HashSet<string>();
        foreach (var option in interpretations)
        {
            if (string.IsNullOrWhiteSpace(option.optionID) || string.IsNullOrWhiteSpace(option.optionText) ||
                !ids.Add(option.optionID))
                return false;
        }

        var questions = behaviorManager.GetQuestionsForTopic(topicID);
        if (questions.Count == 0)
            return false;

        ids.Clear();
        foreach (var question in questions)
        {
            if (string.IsNullOrWhiteSpace(question.questionID) || string.IsNullOrWhiteSpace(question.questionText) ||
                !ids.Add(question.questionID))
                return false;

            if (question.questionType == "Frequency")
                continue;

            if ((question.questionType != "Context" && question.questionType != "Consistency") ||
                question.options == null || question.options.Count == 0)
                return false;

            var optionIDs = new HashSet<string>();
            foreach (var option in question.options)
            {
                if (option == null || string.IsNullOrWhiteSpace(option.optionID) ||
                    string.IsNullOrWhiteSpace(option.optionText) || !optionIDs.Add(option.optionID))
                    return false;
            }
        }

        return true;
    }

    internal bool CanSelectPriority(string topicID) =>
        (planManager != null && planManager.IsSavedPriority(topicID)) || CanDevelopTopic(topicID);

    internal bool CanConfirmPriorities() =>
        HasValidPriorities() && GetSelectedPriorities().TrueForAll(CanSelectPriority);

    [Header("Role Permissions")]
    [SerializeField]
    private RolePermissionManager permissionManager;

    public List<DevelopmentTopicSummary> GetAvailableTopics()
    {
        if (planManager == null ||
            planManager.CurrentPlan == null ||
            planManager.CurrentPlan.topicResults == null)
        {
            return new List<DevelopmentTopicSummary>();
        }

        return new List<DevelopmentTopicSummary>(planManager.CurrentPlan.topicResults);
    }

    public List<string> GetSelectedPriorities()
    {
        if (planManager == null ||
            planManager.CurrentPlan == null ||
            planManager.CurrentPlan.prioritizationData == null)
        {
            return new List<string>();
        }

        List<string> selected = planManager.CurrentPlan.prioritizationData.selectedTopicIDs;

        return selected != null
            ? new List<string>(selected)
            : new List<string>();
    }

    public bool SetTopicPriority(string topicID, bool selected)
    {

        if (permissionManager == null ||!permissionManager.HasPermission( UserPermission.AccessDevelopment))
        {
            Debug.LogWarning("Acceso denegado: este usuario no puede " + "modificar las prioridades del gerente." );

            return false;
        }
        if (planManager == null ||
            planManager.CurrentPlan == null ||
            planManager.CurrentPlan.prioritizationData == null)
        {
            return false;
        }

        PrioritizationData data =
            planManager.CurrentPlan.prioritizationData;

        if (data.selectedTopicIDs == null)
            data.selectedTopicIDs = new List<string>();

        // Solo permitir competencias que existan
        // en los resultados del assessment.
        bool topicExists = GetAvailableTopics().Exists( topic => topic.topicID == topicID );

        if (!topicExists)
            return false;

        bool alreadySelected =
            data.selectedTopicIDs.Contains(topicID);

        if (!selected)
        {
            data.selectedTopicIDs.Remove(topicID);
            return true;
        }

        // No duplicar competencias.
        if (alreadySelected)
            return true;

        if (!CanSelectPriority(topicID))
            return false;

        // Máximo tres competencias.
        if (data.selectedTopicIDs.Count >= PrioritizationData.MaxPriorities)
        {
            Debug.LogWarning( "No puedes seleccionar más de 3 prioridades.");
            return false;
        }

        data.selectedTopicIDs.Add(topicID);

        return true;
    }

    public bool HasValidPriorities()
    {
        List<string> selected = GetSelectedPriorities();

        if (selected.Count < 1 || selected.Count > PrioritizationData.MaxPriorities)
            return false;

        List<DevelopmentTopicSummary> available = GetAvailableTopics();

        HashSet<string> uniqueIDs = new HashSet<string>();

        foreach (string topicID in selected)
        {
            if (!uniqueIDs.Add(topicID))
                return false;

            if (!available.Exists(
                topic => topic.topicID == topicID))
                return false;
        }

        return true;
    }
}

using System.Collections.Generic;
using UnityEngine;

public class PersonalDevelopmentPlanManager : MonoBehaviour
{
    public AssessmentManager_script assessmentManager;

    private DevelopmentPlanBuilder planBuilder;

    private DevelopmentReportBuilder reportBuilder;

    private PersonalDevelopmentPlanData preparedPlan;
    private int preparedVersion;
    private bool hasSavedPlan;
    private string savedDevelopmentData;
    private readonly HashSet<string> savedPriorityIDs = new HashSet<string>();

    internal bool IsSavedPriority(string topicID) =>
        CurrentPlan != null && savedPriorityIDs.Contains(topicID);

    private void CaptureSavedPriorities(PersonalDevelopmentPlanData plan)
    {
        savedPriorityIDs.Clear();
        if (plan.prioritizationData?.selectedTopicIDs != null)
            savedPriorityIDs.UnionWith(plan.prioritizationData.selectedTopicIDs);
    }

    public PersonalDevelopmentPlanData CurrentPlan =>
        preparedPlan != null && preparedVersion == ActiveAssessmentContext.Version &&
        assessmentManager != null && assessmentManager.IsLoadedFor(preparedPlan.assessmentID)
        ? preparedPlan : null;

    internal bool HasUnsavedDevelopmentChanges => preparedPlan != null &&
        savedDevelopmentData != CaptureDevelopmentData(preparedPlan);

    [Header("Role Permissions")]
    [SerializeField]
    private RolePermissionManager permissionManager;

    private void Awake()
    {
        planBuilder = new DevelopmentPlanBuilder();
        reportBuilder = new DevelopmentReportBuilder();

        // During the legacy flow, the existing preference may already identify a plan.
        string id = ActiveAssessmentContext.ResponseID;
        if (id != null)
            TryPreparePlan(id);
    }

    public bool TryPreparePlan(string assessmentID)
    {
        if (!AssessmentRegistry.IsAcceptableID(assessmentID) ||
            assessmentID != ActiveAssessmentContext.ResponseID)
            return false;

        if (preparedPlan?.assessmentID == assessmentID && preparedVersion == ActiveAssessmentContext.Version)
            return true;

        if (HasUnsavedDevelopmentChanges)
        {
            Debug.LogWarning("Resuelve los cambios pendientes del PPD antes de preparar otro plan.");
            return false;
        }

        InvalidateAssessmentContext();

        var status = PreparePlanData(assessmentID, out var prepared);
        if (prepared == null)
        {
            Debug.LogError($"No se pudo preparar el PPD. Estado de lectura: {status}.");
            return false;
        }

        InstallPreparedPlan(prepared);
        return true;
    }

    internal sealed class PreparedPlan
    {
        internal PersonalDevelopmentPlanData Plan;
        internal bool HasSavedPlan;
        internal string SavedDevelopmentData;
    }

    internal static PersonalDevelopmentPlanStorage.LoadStatus PreparePlanData(string assessmentID,
        out PreparedPlan prepared)
    {
        prepared = null;
        var status = PersonalDevelopmentPlanStorage.Read(assessmentID, out var plan);
        switch (status)
        {
            case PersonalDevelopmentPlanStorage.LoadStatus.Loaded:
                break;

            case PersonalDevelopmentPlanStorage.LoadStatus.Missing:
                plan = new PersonalDevelopmentPlanData
                {
                    assessmentID = assessmentID,
                    reflectionData = new ReflectionData { assessmentID = assessmentID },
                    interpretationData = new InterpretationData { assessmentID = assessmentID },
                    prioritizationData = new PrioritizationData { assessmentID = assessmentID },
                    behaviorData = new BehaviorData { assessmentID = assessmentID },
                    challengeData = new DevelopmentChallengeData { assessmentID = assessmentID }
                };
                break;

            default:
                return status;
        }

        prepared = new PreparedPlan
        {
            Plan = plan,
            HasSavedPlan = status == PersonalDevelopmentPlanStorage.LoadStatus.Loaded,
            SavedDevelopmentData = CaptureDevelopmentData(plan)
        };
        return status;
    }

    internal void InstallPreparedPlan(PreparedPlan prepared)
    {
        preparedPlan = prepared.Plan;
        preparedVersion = ActiveAssessmentContext.Version;
        hasSavedPlan = prepared.HasSavedPlan;
        savedDevelopmentData = prepared.SavedDevelopmentData;
        CaptureSavedPriorities(prepared.Plan);
    }

    internal bool HasInstalledPlanFor(string assessmentID) =>
        preparedVersion == ActiveAssessmentContext.Version &&
        PersonalDevelopmentPlanStorage.MatchesAssessment(preparedPlan, assessmentID);

    // The development coordinator calls this only after resolving pending edits.
    internal void InvalidateAssessmentContext()
    {
        preparedPlan = null;
        hasSavedPlan = false;
        savedDevelopmentData = null;
        savedPriorityIDs.Clear();
    }

    public void CreateNewPlan()
    {
        TryPreparePlan(ActiveAssessmentContext.ResponseID);
    }

    public bool TryLoadSavedPlan()
    {
        return TryPreparePlan(ActiveAssessmentContext.ResponseID) && hasSavedPlan;
    }

    internal bool HasPlanPermission(UserPermission permission) =>
        permissionManager != null && permissionManager.HasPermission(permission);

    public bool BuildAssessmentSummary()
    {
        return TryPreparePlan(ActiveAssessmentContext.ResponseID) && CurrentPlan != null &&
            planBuilder.TryBuildAssessmentSummary(assessmentManager, CurrentPlan);
    }

    public bool SaveCurrentPlan()
    {
        if (permissionManager == null || !permissionManager.HasPermission(UserPermission.AccessDevelopment))
        {
            Debug.LogWarning("Acceso denegado: el usuario no tiene permiso para modificar el PPD.");
            return false;
        }

        PersonalDevelopmentPlanData plan = CurrentPlan;
        if (!PersonalDevelopmentPlanStorage.MatchesAssessment(plan, ActiveAssessmentContext.ResponseID))
        {
            Debug.LogWarning("Guardado bloqueado: el PPD y las respuestas deben pertenecer al assessment activo.");
            return false;
        }

        var status = PersonalDevelopmentPlanStorage.Read(plan.assessmentID, out _);
        if (status != PersonalDevelopmentPlanStorage.LoadStatus.Loaded &&
            (status != PersonalDevelopmentPlanStorage.LoadStatus.Missing || hasSavedPlan))
        {
            Debug.LogError($"Guardado del PPD bloqueado. Estado de lectura: {status}.");
            return false;
        }

        if (!PersonalDevelopmentPlanStorage.Save(plan))
            return false;

        hasSavedPlan = true;
        savedDevelopmentData = CaptureDevelopmentData(plan);
        CaptureSavedPriorities(plan);
        return true;
    }

    private static string CaptureDevelopmentData(PersonalDevelopmentPlanData plan)
    {
        // The summary is derived from submitted answers and is rebuilt when opening development.
        return string.Join("\n",
            JsonUtility.ToJson(plan.reflectionData),
            JsonUtility.ToJson(plan.interpretationData),
            JsonUtility.ToJson(plan.prioritizationData),
            JsonUtility.ToJson(plan.behaviorData),
            JsonUtility.ToJson(plan.challengeData));
    }

    public bool TryGenerateDevelopmentReport(out DevelopmentReportData report)
    {
        report = null;

        PersonalDevelopmentPlanData plan = CurrentPlan;
        if (!CanReadDevelopmentReport(assessmentManager))
        {
            return false;
        }

        if (reportBuilder == null)
        {
            Debug.LogWarning( "DevelopmentReportBuilder no inicializado.");

            return false;
        }

        bool generated = reportBuilder.TryBuildReport(plan, out report);

        if (!generated)
        {
            Debug.LogWarning( "No se pudo preparar el informe de desarrollo.");

            return false;
        }

        Debug.Log( "Informe de desarrollo preparado correctamente.");

        bool responsesAdded = reportBuilder.TryAddAssessmentResponses(report);

        if (!responsesAdded)
        {
            Debug.LogWarning( "No se pudieron incorporar las respuestas " + "de ambos participantes.");

            report = null;
            return false;
        }

        bool validReport = DevelopmentReportValidator.ValidateReport(report);

        if (!validReport)
        {
            Debug.LogWarning("El informe contiene datos inconsistentes.");

            report = null;
            return false;
        }

        return true;
    }

    internal bool TryGetReportComparisons(AssessmentManager_script source, DevelopmentReportData report,
        out System.Collections.Generic.List<AssessmentManager_script.TopicComparisonResult> comparisons)
    {
        comparisons = null;
        if (!CanReadDevelopmentReport(source))
            return false;

        if (report == null || report.assessmentID != ActiveAssessmentContext.ResponseID)
        {
            Debug.LogError("La comparación y el informe deben pertenecer al mismo assessment.");
            return false;
        }

        return source.TryCompareManagerAndBoss(out comparisons);
    }

    private bool CanReadDevelopmentReport(AssessmentManager_script source)
    {
        if (permissionManager == null || !permissionManager.HasPermission(UserPermission.ViewPersonalPlan) ||
            !permissionManager.HasPermission(UserPermission.ViewComparison))
        {
            Debug.LogWarning("Acceso denegado al informe de desarrollo.");
            return false;
        }

        string id = ActiveAssessmentContext.ResponseID;
        if (source == null || source != assessmentManager || !source.IsLoadedFor(id) ||
            !PersonalDevelopmentPlanStorage.MatchesAssessment(CurrentPlan, id) ||
            !source.AreBothAssessmentsSubmitted() ||
            source.managerResponses.assesmentID != id || source.managerResponses.participantRole != AssessmentManager_script.ManagerRole ||
            source.bossResponses.assesmentID != id || source.bossResponses.participantRole != AssessmentManager_script.BossRole)
        {
            Debug.LogError("Informe bloqueado: el PPD y ambas evaluaciones enviadas deben corresponder al assessment activo.");
            return false;
        }

        return true;
    }

}

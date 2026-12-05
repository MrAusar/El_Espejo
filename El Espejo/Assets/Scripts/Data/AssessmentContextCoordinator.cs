using System;
using UnityEngine;

public enum AssessmentChangeStatus
{
    InitializationError,
    Success,
    InvalidID,
    UnknownAssessment,
    InvalidRegistry,
    StorageUnavailable,
    InvalidResponses,
    InvalidPlan,
    PlanUnavailable,
    UnsavedChanges,
    SaveUnavailable,
    SaveFailed,
    PermissionDenied
}

public enum AssessmentDraftResolution { RequireDecision, Discard, Save }

[Flags]
public enum AssessmentPendingEdits { None = 0, Questionnaire = 1, Development = 2 }

public readonly struct AssessmentChangeResult
{
    public AssessmentChangeStatus Status { get; }
    public string AssessmentID { get; }
    public AssessmentPendingEdits PendingEdits { get; }
    public bool CanSavePendingEdits { get; }

    internal AssessmentChangeResult(AssessmentChangeStatus status, string id = null,
        AssessmentPendingEdits pending = AssessmentPendingEdits.None, bool canSave = false)
    {
        Status = status;
        AssessmentID = id;
        PendingEdits = pending;
        CanSavePendingEdits = canSave;
    }
}

// Construct once from the scene's existing controllers. Call synchronously on Unity's main thread.
public sealed class AssessmentContextCoordinator
{
    private readonly UserSessionManager session;
    private readonly RolePermissionManager permissions;
    private readonly AssessmentManager_script assessmentManager;
    private readonly AssessmentUI assessmentUI;
    private readonly PersonalDevelopmentPlanManager planManager;
    private readonly DevelopmentNavigationUI development;
    private readonly ComparisonUI comparison;
    private readonly SessionPrivacyUIController privacy;
    private static bool operationInProgress;

    public AssessmentContextCoordinator(UserSessionManager session, RolePermissionManager permissions,
        AssessmentManager_script assessmentManager, AssessmentUI assessmentUI,
        PersonalDevelopmentPlanManager planManager, DevelopmentNavigationUI development,
        ComparisonUI comparison, SessionPrivacyUIController privacy)
    {
        this.session = session;
        this.permissions = permissions;
        this.assessmentManager = assessmentManager;
        this.assessmentUI = assessmentUI;
        this.planManager = planManager;
        this.development = development;
        this.comparison = comparison;
        this.privacy = privacy;
    }

    public string ActiveID => ActiveAssessmentContext.ActiveID;

    public AssessmentChangeResult Open(string id,
        AssessmentDraftResolution resolution = AssessmentDraftResolution.RequireDecision) =>
        Execute(id, resolution, create: false, close: false);

    public AssessmentChangeResult Create(
        AssessmentDraftResolution resolution = AssessmentDraftResolution.RequireDecision) =>
        Execute(null, resolution, create: true, close: false);

    public AssessmentChangeResult Close(
        AssessmentDraftResolution resolution = AssessmentDraftResolution.RequireDecision) =>
        Execute(null, resolution, create: false, close: true);

    private bool IsConfigured =>
        session != null && permissions != null && assessmentManager != null && assessmentUI != null &&
        planManager != null && development != null && comparison != null && privacy != null &&
        planManager.assessmentManager == assessmentManager && assessmentUI.UsesAssessmentManager(assessmentManager) &&
        development.UsesPlanManager(planManager) && comparison.UsesAssessmentManager(assessmentManager);

    private bool HasPermission(bool create)
    {
        if (session.HasRole(UserRole.Manager))
            return permissions.HasPermission(UserPermission.AnswerSelfAssessment);
        return !create && session.HasRole(UserRole.Boss) &&
            permissions.HasPermission(UserPermission.AnswerBossAssessment);
    }

    private AssessmentChangeResult Execute(string id, AssessmentDraftResolution resolution, bool create, bool close)
    {
        if (operationInProgress || !IsConfigured)
            return new AssessmentChangeResult(AssessmentChangeStatus.InitializationError, id);

        operationInProgress = true;
        try
        {
            if (!close && !HasPermission(create))
                return new AssessmentChangeResult(AssessmentChangeStatus.PermissionDenied);

            int sessionVersion = session.SessionVersion;
            if (!create && !close)
            {
                var status = ValidateDestination(id);
                if (status != AssessmentChangeStatus.Success)
                    return new AssessmentChangeResult(status, id);

                if (ActiveID == id && assessmentManager.IsLoadedFor(id) && planManager.HasInstalledPlanFor(id))
                    return new AssessmentChangeResult(AssessmentChangeStatus.Success, id);
            }

            AssessmentPendingEdits pending = GetPendingEdits();
            bool canSave = pending == AssessmentPendingEdits.Questionnaire && assessmentUI.CanSaveAssessmentDraft;
            if (pending != AssessmentPendingEdits.None)
            {
                if (resolution == AssessmentDraftResolution.Save && !canSave)
                    return new AssessmentChangeResult(AssessmentChangeStatus.SaveUnavailable, id, pending);
                if (resolution != AssessmentDraftResolution.Discard && resolution != AssessmentDraftResolution.Save)
                    return new AssessmentChangeResult(AssessmentChangeStatus.UnsavedChanges, id, pending, canSave);
            }

            if (create)
            {
                var reservation = AssessmentRegistry.Create(out id);
                if (reservation != AssessmentCreationStatus.Created)
                {
                    var failure = reservation == AssessmentCreationStatus.InvalidRegistry
                        ? AssessmentChangeStatus.InvalidRegistry : AssessmentChangeStatus.StorageUnavailable;
                    return new AssessmentChangeResult(failure);
                }
            }

            AssessmentManager_script.PreparedResponses responses = null;
            PersonalDevelopmentPlanManager.PreparedPlan plan = null;
            if (!close)
            {
                var status = Prepare(id, out responses, out plan);
                if (status != AssessmentChangeStatus.Success)
                    return new AssessmentChangeResult(status, id);
            }

            if (session.SessionVersion != sessionVersion)
                return new AssessmentChangeResult(AssessmentChangeStatus.PermissionDenied, id);

            if (pending != AssessmentPendingEdits.None && resolution == AssessmentDraftResolution.Save)
            {
                if (!assessmentUI.TrySaveAssessmentDraft())
                    return new AssessmentChangeResult(AssessmentChangeStatus.SaveFailed, id, pending, canSave);

                // Promoting the legacy selection can reload the same assessment whose draft was just saved.
                if (!close && id == ActiveAssessmentContext.ResponseID)
                {
                    var status = Prepare(id, out responses, out plan);
                    if (status != AssessmentChangeStatus.Success)
                        return new AssessmentChangeResult(status, id);
                }
            }

            return Commit(id, close, sessionVersion, responses, plan);
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            return new AssessmentChangeResult(AssessmentChangeStatus.InitializationError, id);
        }
        finally
        {
            operationInProgress = false;
        }
    }

    private AssessmentPendingEdits GetPendingEdits()
    {
        var pending = AssessmentPendingEdits.None;
        if (assessmentUI.HasUnsavedAssessmentChanges())
            pending |= AssessmentPendingEdits.Questionnaire;
        if (development.HasUnsavedDevelopmentChanges || planManager.HasUnsavedDevelopmentChanges)
            pending |= AssessmentPendingEdits.Development;
        return pending;
    }

    private static AssessmentChangeStatus ValidateDestination(string id)
    {
        switch (AssessmentRegistry.Lookup(id))
        {
            case AssessmentLookupStatus.Registered:
            case AssessmentLookupStatus.Legacy: return AssessmentChangeStatus.Success;
            case AssessmentLookupStatus.InvalidID: return AssessmentChangeStatus.InvalidID;
            case AssessmentLookupStatus.Unknown: return AssessmentChangeStatus.UnknownAssessment;
            case AssessmentLookupStatus.InvalidRegistry: return AssessmentChangeStatus.InvalidRegistry;
            case AssessmentLookupStatus.InvalidResponse: return AssessmentChangeStatus.InvalidResponses;
            default: return AssessmentChangeStatus.StorageUnavailable;
        }
    }

    private AssessmentChangeStatus Prepare(string id, out AssessmentManager_script.PreparedResponses responses,
        out PersonalDevelopmentPlanManager.PreparedPlan plan)
    {
        plan = null;
        switch (assessmentManager.TryPrepareResponses(id, out responses))
        {
            case AssessmentManager_script.PreparationStatus.InvalidResponses: return AssessmentChangeStatus.InvalidResponses;
            case AssessmentManager_script.PreparationStatus.StorageError: return AssessmentChangeStatus.StorageUnavailable;
            case AssessmentManager_script.PreparationStatus.InitializationError: return AssessmentChangeStatus.InitializationError;
        }

        switch (PersonalDevelopmentPlanManager.PreparePlanData(id, out plan))
        {
            case PersonalDevelopmentPlanStorage.LoadStatus.Invalid: return AssessmentChangeStatus.InvalidPlan;
            case PersonalDevelopmentPlanStorage.LoadStatus.StorageError: return AssessmentChangeStatus.PlanUnavailable;
            default: return AssessmentChangeStatus.Success;
        }
    }

    private AssessmentChangeResult Commit(string id, bool close, int sessionVersion,
        AssessmentManager_script.PreparedResponses responses, PersonalDevelopmentPlanManager.PreparedPlan plan)
    {
        ActiveAssessmentContext.BeginTransition();
        bool published = false;
        try
        {
            privacy.ClosePrivatePanels();
            comparison.InvalidateAssessmentContext();
            assessmentUI.InvalidateAssessmentContext();
            development.TryInvalidateAssessmentContext(discardUnsavedChanges: true);

            if (close)
                return new AssessmentChangeResult(AssessmentChangeStatus.Success);

            if (session.SessionVersion != sessionVersion || !HasPermission(create: false))
                return new AssessmentChangeResult(AssessmentChangeStatus.PermissionDenied, id);

            assessmentManager.InstallPreparedResponses(responses);
            planManager.InstallPreparedPlan(plan);
            if (assessmentManager.LoadedAssessmentID != id ||
                assessmentManager.managerResponses?.assesmentID != id ||
                assessmentManager.bossResponses?.assesmentID != id || !planManager.HasInstalledPlanFor(id))
                return new AssessmentChangeResult(AssessmentChangeStatus.InitializationError, id);

            ActiveAssessmentContext.CompleteTransition(id, session, sessionVersion);
            published = true;
            return new AssessmentChangeResult(AssessmentChangeStatus.Success, id);
        }
        finally
        {
            if (!published)
            {
                assessmentManager.InvalidateResponses();
                planManager.InvalidateAssessmentContext();
                ActiveAssessmentContext.CompleteTransition(null, null, 0);
            }
        }
    }
}

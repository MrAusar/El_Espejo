using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class AssessmentAccessUIController : MonoBehaviour
{
    [SerializeField] private UserSessionManager session;
    [SerializeField] private RolePermissionManager permissions;
    [SerializeField] private AssessmentManager_script assessmentManager;
    [SerializeField] private AssessmentUI assessmentUI;
    [SerializeField] private PersonalDevelopmentPlanManager plan;
    [SerializeField] private DevelopmentNavigationUI development;
    [SerializeField] private ComparisonUI comparison;
    [SerializeField] private SessionPrivacyUIController privacy;
    [SerializeField] private RoleSelectionUIController roles;
    [SerializeField] private MainMenuUIController menu;
    [SerializeField] private MainMenuRoleUI menuRoles;

    [SerializeField] private GameObject accessPanel;
    [SerializeField] private GameObject accessCard;
    [SerializeField] private GameObject confirmationCard;
    [SerializeField] private GameObject createButton;
    [SerializeField] private TMP_InputField input;
    [SerializeField] private TMP_Text description;
    [SerializeField] private TMP_Text feedback;
    [SerializeField] private TMP_InputField confirmedID;
    [SerializeField] private TMP_Text confirmationFeedback;

    [SerializeField] private GameObject draftDialog;
    [SerializeField] private TMP_Text draftFeedback;
    [SerializeField] private Button cancelDraftButton;
    [SerializeField] private Button discardDraftButton;
    [SerializeField] private Button saveDraftButton;

    private enum Operation { None, Create, Open, ChangeAssessment, ChangeRole, ExitQuestionnaire, ExitReflection }
    private AssessmentContextCoordinator coordinator;
    private Operation pending;
    private string pendingID;
    private GameObject previousSelection;
    private int exitContextVersion;
    private int exitSessionVersion;

    private void Awake()
    {
        coordinator = new AssessmentContextCoordinator(session, permissions, assessmentManager, assessmentUI,
            plan, development, comparison, privacy);
        if (assessmentUI != null)
            assessmentUI.BindDraftDialog(this);
        if (development != null)
            development.BindReflectionDraftDialog(this);
    }

    internal void ShowForCurrentRole()
    {
        if (!session.HasActiveSession)
            return;

        HideDraftDialog();
        menu.MenuPanel.SetActive(false);
        accessCard.SetActive(true);
        confirmationCard.SetActive(false);
        bool isManager = session.HasRole(UserRole.Manager);
        createButton.SetActive(isManager);
        description.text = isManager
            ? "Crea una evaluación o recupera una existente con su ID."
            : "Introduce el ID que te compartió el gerente para abrir tu evaluación.";
        input.SetTextWithoutNotify("");
        feedback.text = "";
        accessPanel.SetActive(true);
    }

    internal bool RedirectMenuIfNeeded()
    {
        if (!session.HasActiveSession || CanEnterMenu())
            return false;

        ShowForCurrentRole();
        return true;
    }

    private bool CanEnterMenu() =>
        session.HasActiveSession && assessmentManager.IsLoadedFor(ActiveAssessmentContext.ActiveID);

    public void CreateAssessment() => Execute(Operation.Create);

    public void OpenAssessment() => Execute(Operation.Open, input.text.Trim());

    public void RequestAssessmentChange() => Execute(Operation.ChangeAssessment);

    public void RequestRoleSelection()
    {
        if (!session.HasActiveSession)
        {
            HideDraftDialog();
            accessPanel.SetActive(false);
            roles.ShowRoleSelectionAfterClose();
            return;
        }

        Execute(Operation.ChangeRole);
    }

    private void Execute(Operation operation, string id = null,
        AssessmentDraftResolution resolution = AssessmentDraftResolution.RequireDecision)
    {
        bool wasActive = CanEnterMenu();
        AssessmentChangeResult result;
        switch (operation)
        {
            case Operation.ExitQuestionnaire: ResolveQuestionnaireExit(resolution); return;
            case Operation.ExitReflection: ResolveReflectionExit(resolution); return;
            case Operation.Create: result = coordinator.Create(resolution); break;
            case Operation.Open: result = coordinator.Open(id, resolution); break;
            case Operation.ChangeAssessment:
            case Operation.ChangeRole: result = coordinator.Close(resolution); break;
            default: return;
        }

        if (result.Status == AssessmentChangeStatus.UnsavedChanges)
        {
            ShowDraftDialog(operation, id, result);
            return;
        }

        if (result.Status != AssessmentChangeStatus.Success)
        {
            string message = GetErrorMessage(result.Status);
            if (operation == Operation.Create && !string.IsNullOrEmpty(result.AssessmentID))
            {
                HideDraftDialog();
                input.SetTextWithoutNotify(result.AssessmentID);
                feedback.text = "El ID quedó reservado. Usa «Abrir evaluación» para reintentar con el mismo ID. " + message;
            }
            else if (wasActive && !CanEnterMenu())
            {
                ShowForCurrentRole();
                feedback.text = message;
            }
            else if (draftDialog.activeSelf)
            {
                draftFeedback.text = message;
            }
            else
            {
                if (!accessPanel.activeSelf && !CanEnterMenu())
                    ShowForCurrentRole();
                if (accessPanel.activeSelf)
                    feedback.text = message;
                else
                    ShowDraftError(message);
            }
            return;
        }

        HideDraftDialog();
        switch (operation)
        {
            case Operation.Create:
                if (CanEnterMenu() && result.AssessmentID == coordinator.ActiveID)
                {
                    confirmedID.SetTextWithoutNotify(result.AssessmentID);
                    confirmationFeedback.text = "";
                    accessCard.SetActive(false);
                    confirmationCard.SetActive(true);
                }
                break;
            case Operation.Open:
                ContinueToMenu();
                break;
            case Operation.ChangeAssessment:
                ShowForCurrentRole();
                break;
            case Operation.ChangeRole:
                accessPanel.SetActive(false);
                roles.ShowRoleSelectionAfterClose();
                break;
        }
    }

    public void CopyID()
    {
        if (!CanEnterMenu() || confirmedID.text != coordinator.ActiveID)
            return;

        try
        {
            GUIUtility.systemCopyBuffer = confirmedID.text;
            confirmationFeedback.text = GUIUtility.systemCopyBuffer == confirmedID.text
                ? "ID copiado." : "Selecciona el ID para copiarlo manualmente.";
        }
        catch (Exception)
        {
            confirmationFeedback.text = "Selecciona el ID para copiarlo manualmente.";
        }
    }

    public void ContinueToMenu()
    {
        if (!CanEnterMenu())
        {
            ShowForCurrentRole();
            feedback.text = "Abre una evaluación para continuar.";
            return;
        }

        accessPanel.SetActive(false);
        menuRoles.RefreshMenu();
        menu.ShowMainMenu();
    }

    private void ShowDraftDialog(Operation operation, string id, AssessmentChangeResult result)
    {
        pending = operation;
        pendingID = id;
        bool developmentDraft = (result.PendingEdits & AssessmentPendingEdits.Development) != 0;
        draftFeedback.text = developmentDraft
            ? "Hay cambios de desarrollo sin guardar. Cancela para volver a ellos o confirma que quieres descartarlos."
            : "Hay una respuesta sin guardar. Elige cómo continuar.";
        ShowDraftChoices("Descartar cambios", "Guardar y continuar", result.CanSavePendingEdits);
    }

    internal void ShowQuestionnaireExitDraft(bool canSave)
    {
        pending = Operation.ExitQuestionnaire;
        pendingID = null;
        exitContextVersion = ActiveAssessmentContext.Version;
        exitSessionVersion = session.SessionVersion;
        draftFeedback.text = "Hay una respuesta sin guardar. Decide qué hacer antes de salir de la evaluación.";
        ShowDraftChoices("Descartar y salir", "Guardar y salir", canSave);
    }

    private void ResolveQuestionnaireExit(AssessmentDraftResolution resolution)
    {
        if (!assessmentUI.IsQuestionnaireVisible || exitContextVersion != ActiveAssessmentContext.Version ||
            exitSessionVersion != session.SessionVersion)
        {
            ShowDraftError("El perfil o la evaluación cambiaron. No se guardó la respuesta.");
            return;
        }

        if (resolution != AssessmentDraftResolution.Save && resolution != AssessmentDraftResolution.Discard)
            return;

        if (assessmentUI.ResolveQuestionnaireExit(resolution == AssessmentDraftResolution.Save))
            HideDraftDialog();
        else
            draftFeedback.text = "No se pudo guardar la respuesta. Reintenta o cancela para revisarla. Tu borrador se conserva.";
    }

    internal void ShowReflectionExitDraft(bool canSave)
    {
        pending = Operation.ExitReflection;
        pendingID = null;
        exitContextVersion = ActiveAssessmentContext.Version;
        exitSessionVersion = session.SessionVersion;
        draftFeedback.text = "Hay una reflexión sin guardar. Decide qué hacer antes de volver a Mi desarrollo.";
        ShowDraftChoices("Descartar y volver", "Guardar y volver", canSave);
    }

    private void ResolveReflectionExit(AssessmentDraftResolution resolution)
    {
        if (!development.IsReflectionVisible || exitContextVersion != ActiveAssessmentContext.Version ||
            exitSessionVersion != session.SessionVersion)
        {
            ShowDraftError("El perfil o la evaluación cambiaron. No se guardó la reflexión.");
            return;
        }

        if (resolution != AssessmentDraftResolution.Save && resolution != AssessmentDraftResolution.Discard)
            return;

        if (development.ResolveReflectionExit(resolution == AssessmentDraftResolution.Save))
            HideDraftDialog();
        else
            draftFeedback.text = "No se pudo guardar la reflexión. Reintenta o cancela. Tu borrador se conserva.";
    }

    private void ShowDraftChoices(string discard, string save, bool canSave)
    {
        discardDraftButton.GetComponentInChildren<TMP_Text>(true).text = discard;
        saveDraftButton.GetComponentInChildren<TMP_Text>(true).text = save;
        discardDraftButton.gameObject.SetActive(true);
        saveDraftButton.gameObject.SetActive(canSave);
        ShowDraftModal();
    }

    private void ShowDraftError(string message)
    {
        pending = Operation.None;
        draftFeedback.text = message;
        discardDraftButton.gameObject.SetActive(false);
        saveDraftButton.gameObject.SetActive(false);
        ShowDraftModal();
    }

    private void ShowDraftModal()
    {
        var eventSystem = EventSystem.current;
        if (!draftDialog.activeSelf && eventSystem != null)
            previousSelection = eventSystem.currentSelectedGameObject;

        draftDialog.transform.SetAsLastSibling();
        draftDialog.SetActive(true);
        if (discardDraftButton.gameObject.activeSelf)
        {
            LinkDraftButtons(cancelDraftButton, null, discardDraftButton);
            LinkDraftButtons(discardDraftButton, cancelDraftButton,
                saveDraftButton.gameObject.activeSelf ? saveDraftButton : null);
            LinkDraftButtons(saveDraftButton, discardDraftButton, null);
        }
        else
        {
            LinkDraftButtons(cancelDraftButton, null, null);
        }
        if (eventSystem != null)
            eventSystem.SetSelectedGameObject(cancelDraftButton.gameObject);
    }

    private static void LinkDraftButtons(Button button, Button left, Button right)
    {
        button.navigation = new Navigation
        {
            mode = Navigation.Mode.Explicit, selectOnLeft = left, selectOnRight = right
        };
    }

    private void HideDraftDialog()
    {
        pending = Operation.None;
        pendingID = null;
        if (!draftDialog.activeSelf)
            return;

        draftDialog.SetActive(false);
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(previousSelection != null && previousSelection.activeInHierarchy
                ? previousSelection : null);
        previousSelection = null;
    }

    public void CancelDraftChange() => HideDraftDialog();
    public void DiscardDraftChanges() => Execute(pending, pendingID, AssessmentDraftResolution.Discard);
    public void SaveDraftChanges() => Execute(pending, pendingID, AssessmentDraftResolution.Save);

    private static string GetErrorMessage(AssessmentChangeStatus status)
    {
        switch (status)
        {
            case AssessmentChangeStatus.InvalidID: return "Introduce un ID válido.";
            case AssessmentChangeStatus.UnknownAssessment: return "No existe una evaluación con ese ID.";
            case AssessmentChangeStatus.InvalidRegistry: return "El registro local de evaluaciones está dañado o es incompatible.";
            case AssessmentChangeStatus.StorageUnavailable: return "No se pudo acceder al registro o a las respuestas locales. Inténtalo de nuevo.";
            case AssessmentChangeStatus.InvalidResponses: return "Las respuestas de esta evaluación están dañadas o son incompatibles.";
            case AssessmentChangeStatus.InvalidPlan: return "El Plan Personal de Desarrollo está dañado o es incompatible.";
            case AssessmentChangeStatus.PlanUnavailable: return "No se pudo leer el Plan Personal de Desarrollo.";
            case AssessmentChangeStatus.PermissionDenied: return "Este perfil no tiene permiso para realizar esta operación.";
            case AssessmentChangeStatus.SaveUnavailable: return "Estos cambios no se pueden guardar desde este diálogo. Cancela para revisarlos.";
            case AssessmentChangeStatus.SaveFailed: return "No se pudieron guardar los cambios. Tu borrador sigue disponible.";
            default: return "No se pudo preparar la evaluación. Inténtalo de nuevo.";
        }
    }
}

using UnityEngine;

public class AssessmentRoleAccessController : MonoBehaviour
{
    [Header("Managers")]
    [SerializeField]
    private UserSessionManager sessionManager;

    [SerializeField]
    private RolePermissionManager permissionManager;

    [Header("Assessment UI")]
    [SerializeField]
    private GameObject mainMenuPanel;

    [SerializeField]
    private GameObject assessmentPanel;

    [Header("Assessment Controller")]
    [SerializeField]
    private AssessmentUI assessmentUI;

    public void OpenAssessmentByRole()
    {
        if (sessionManager == null ||
            permissionManager == null ||
            assessmentPanel == null)
        {
            Debug.LogWarning( "Faltan referencias para abrir la evaluación.");
            return;
        }

        if (!sessionManager.HasActiveSession)
        {
            Debug.LogWarning("Debes seleccionar un perfil antes de continuar.");
            return;
        }

        UserRole role = sessionManager.CurrentRole;

        if (role == UserRole.Manager)
        {
            if (!permissionManager.HasPermission(
                UserPermission.AnswerSelfAssessment))
                return;

            OpenAssessment(AssessmentManager_script.ManagerRole);
        }
        else if (role == UserRole.Boss)
        {
            if (!permissionManager.HasPermission(
                UserPermission.AnswerBossAssessment))
                return;

            OpenAssessment(AssessmentManager_script.BossRole);
        }
        else
        {
            Debug.LogWarning( "El perfil seleccionado no puede responder evaluaciones.");
        }
    }


    private void OpenAssessment(string assessmentRole)
    {
        if (sessionManager == null ||
            permissionManager == null ||
            assessmentUI == null)
        {
            Debug.LogWarning("Faltan referencias para iniciar la evaluación." );

            return;
        }

        UserPermission requiredPermission;

        switch (assessmentRole)
        {
            case AssessmentManager_script.ManagerRole:
                requiredPermission = UserPermission.AnswerSelfAssessment;
                break;

            case AssessmentManager_script.BossRole:
                requiredPermission = UserPermission.AnswerBossAssessment;
                break;

            default:
                Debug.LogWarning("Perspectiva de evaluación no reconocida.");
                return;
        }

        bool correctRole =
            (assessmentRole == AssessmentManager_script.ManagerRole &&
             sessionManager.HasRole(UserRole.Manager)) ||
            (assessmentRole == AssessmentManager_script.BossRole &&
             sessionManager.HasRole(UserRole.Boss));

        if (!correctRole ||
            !permissionManager.HasPermission(requiredPermission))
        {
            Debug.LogWarning( "Acceso denegado a la evaluación." );

            return;
        }

        // Iniciar el cuestionario y cargar sus respuestas.
        bool opened = assessmentUI.OpenAssessmentForRole(assessmentRole);

        if (!opened)
            return;

        if (mainMenuPanel != null)
            mainMenuPanel.SetActive(false);

        Debug.Log($"Evaluación abierta correctamente: {assessmentRole}");
    }


    public event System.Action<string> OnAssessmentAccessGranted;
}

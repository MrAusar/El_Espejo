using UnityEngine;

public class PersonalDevelopmentPlanManager : MonoBehaviour
{
    public AssessmentManager_script assessmentManager;

    private DevelopmentPlanBuilder planBuilder;

    private DevelopmentReportBuilder reportBuilder;

    public PersonalDevelopmentPlanData CurrentPlan { get; private set; }

    [Header("Role Permissions")]
    [SerializeField]
    private RolePermissionManager permissionManager;

    private void Awake()
    {
        planBuilder = new DevelopmentPlanBuilder();
        reportBuilder = new DevelopmentReportBuilder();

        CreateNewPlan();
        TryLoadSavedPlan();
    }

    public void CreateNewPlan()
    {
        CurrentPlan = new PersonalDevelopmentPlanData();

        CurrentPlan.assessmentID = GetLocalAssessmentID();

        CurrentPlan.reflectionData = new ReflectionData
        {
            assessmentID = CurrentPlan.assessmentID
        };

        CurrentPlan.interpretationData = new InterpretationData
        {
            assessmentID = CurrentPlan.assessmentID
        };

        CurrentPlan.prioritizationData = new PrioritizationData
        {
            assessmentID = CurrentPlan.assessmentID
        };

        CurrentPlan.behaviorData = new BehaviorData
        {
            assessmentID = CurrentPlan.assessmentID
        };

        CurrentPlan.challengeData = new DevelopmentChallengeData
        {
            assessmentID = CurrentPlan.assessmentID
        };

        Debug.Log("Nuevo Plan Personal de Desarrollo creado.");
    }

    public bool BuildAssessmentSummary()
    {
        if (assessmentManager == null)
        {
            Debug.LogWarning("Falta asignar AssessmentManager.");
            return false;
        }

        return planBuilder.TryBuildAssessmentSummary(assessmentManager, CurrentPlan);
    }

    private const string LocalAssessmentIDKey = "EspejoGerente_CurrentAssessmentID";

    private string GetLocalAssessmentID()
    {
        return AssessmentIdentity.GetCurrentAssessmentID();
    }

    public bool TryLoadSavedPlan()
    {
        string assessmentID = GetLocalAssessmentID();

        PersonalDevelopmentPlanData savedPlan =
            PersonalDevelopmentPlanStorage.Load(assessmentID);

        if (savedPlan == null)
        {
            Debug.Log("No existe un PPD guardado todavía.");
            return false;
        }

        CurrentPlan = savedPlan;

        Debug.Log("PPD recuperado correctamente.");

        return true;
    }
    public bool SaveCurrentPlan()
    {
        // Verificar que exista un plan.
        if (CurrentPlan == null)
        {
            Debug.LogWarning( "No existe un PPD para guardar.");

            return false;
        }

        // Verificar que el usuario pueda modificar
        // su Plan Personal de Desarrollo.
        if (permissionManager == null ||
            !permissionManager.HasPermission(
                UserPermission.AccessDevelopment))
        {
            Debug.LogWarning( "Acceso denegado: el usuario no tiene " + "permiso para modificar el PPD.");

            return false;
        }

        // Guardar únicamente si tiene autorización.
        bool saved = PersonalDevelopmentPlanStorage.Save( CurrentPlan);

        if (saved)
        {
            Debug.Log( "PPD guardado por el usuario autorizado.");
        }

        return saved;
    }

    public bool TryGenerateDevelopmentReport(out DevelopmentReportData report)
    {
        report = null;

        if (CurrentPlan == null)
        {
            Debug.LogWarning( "No existe un PPD disponible.");

            return false;
        }

        if (reportBuilder == null)
        {
            Debug.LogWarning( "DevelopmentReportBuilder no inicializado.");

            return false;
        }

        bool generated = reportBuilder.TryBuildReport(CurrentPlan,out report);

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


}

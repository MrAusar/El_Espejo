using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static AssessmentManager_script;

public class PersonalDevelopmentPlanUIController : MonoBehaviour
{
    [Header("Manager")]
    [SerializeField]
    private PersonalDevelopmentPlanManager planManager;

    [Header("Panel")]
    [SerializeField]
    private GameObject planPanel;

    [Header("Results")]
    [SerializeField]
    private TMP_Text resultsContentText;

    [Header("Priorities")]
    [SerializeField]
    private TMP_Text prioritiesContentText;

    [Header("Feedback")]
    [SerializeField]
    private TMP_Text feedbackText;

    [Header("Reflections")]
    [SerializeField]
    private TMP_Text reflectionContentText;

    [Header("Interpretations")]
    [SerializeField]
    private InterpretationManager interpretationManager;

    [SerializeField]
    private TMP_Text interpretationContentText;

    [Header("Behavior")]
    [SerializeField]
    private BehaviorManager behaviorManager;

    [SerializeField]
    private TMP_Text behaviorContentText;

    [Header("Development Resources")]
    [SerializeField]
    private TMP_Text resourcesContentText;

    [Header("Plan Status")]
    [SerializeField]
    private ReflectionManager reflectionManager;

    [SerializeField]
    private InterpretationManager planInterpretationManager;

    [SerializeField]
    private BehaviorManager planBehaviorManager;

    [SerializeField]
    private PrioritizationManager prioritizationManager;

    [SerializeField]
    private TMP_Text planStatusText;

    [Header("Save")]
    [SerializeField]
    private Button savePlanButton;

    [SerializeField]
    private AssessmentManager_script assessmentManager;
    private int? viewContextVersion;

    internal void InvalidateAssessmentContext()
    {
        viewContextVersion = null;
        if (resultsContentText != null) resultsContentText.text = "";
        if (prioritiesContentText != null) prioritiesContentText.text = "";
        if (feedbackText != null) feedbackText.text = "";
        if (reflectionContentText != null) reflectionContentText.text = "";
        if (interpretationContentText != null) interpretationContentText.text = "";
        if (behaviorContentText != null) behaviorContentText.text = "";
        if (resourcesContentText != null) resourcesContentText.text = "";
        if (planStatusText != null) planStatusText.text = "";
    }

    public bool OpenPlan()
    {
        if (planManager == null ||
            planPanel == null ||
            resultsContentText == null ||
            prioritiesContentText == null)
        {
            Debug.LogWarning("Faltan referencias del Plan Personal de Desarrollo.");

            return false;
        }

        if (!planManager.HasPlanPermission(UserPermission.ViewPersonalPlan) ||
            !HasMatchingPlan() || !assessmentManager.AreBothAssessmentsSubmitted())
        {
            planPanel.SetActive(false);
            InvalidateAssessmentContext();
            Debug.LogWarning("Acceso denegado al Plan Personal de Desarrollo para la sesión o evaluación actual.");
            return false;
        }

        // Reconstruir el resumen desde las evaluaciones.
        if (!planManager.BuildAssessmentSummary())
            return false;

        PersonalDevelopmentPlanData plan = planManager.CurrentPlan;

        if (plan.topicResults == null ||
            plan.topicResults.Count == 0)
        {
            Debug.LogWarning("No existen resultados para generar el plan.");

            return false;
        }

        ShowResults(plan);
        ShowPriorities(plan);
        ShowReflections(plan);

        ShowInterpretations(plan);
        ShowBehavior(plan);

        UpdatePlanStatus(plan);

        ShowDevelopmentResources();

        if (feedbackText != null)
            feedbackText.text = "";

        planPanel.SetActive(true);
        viewContextVersion = ActiveAssessmentContext.Version;

        Debug.Log("Plan Personal de Desarrollo abierto correctamente.");

        return true;
    }


    private void ShowResults(PersonalDevelopmentPlanData plan)
    {
        StringBuilder text = new StringBuilder();

        text.AppendLine("RESULTADOS DE MIS COMPETENCIAS");
        text.AppendLine();

        foreach (DevelopmentTopicSummary topic in plan.topicResults)
        {
            text.AppendLine($"{topic.topicID} - {topic.topicTitle}");

            text.AppendLine($"Autoevaluación: {topic.managerAverage:F1}");

            text.AppendLine($"Evaluación del jefe: {topic.bossAverage:F1}");

            text.AppendLine($"Nivel requerido: {topic.requiredLevel:F1}");

            text.AppendLine();
        }

        resultsContentText.text = text.ToString();
    }
    private void ShowPriorities(PersonalDevelopmentPlanData plan)
    {
        StringBuilder text = new StringBuilder();

        text.AppendLine("MIS COMPETENCIAS PRIORITARIAS");
        text.AppendLine();

        if (plan.prioritizationData == null ||
            plan.prioritizationData.selectedTopicIDs == null ||
            plan.prioritizationData.selectedTopicIDs.Count == 0)
        {
            text.AppendLine("Todavía no has seleccionado prioridades.");

            prioritiesContentText.text = text.ToString();
            return;
        }

        foreach (string topicID in
            plan.prioritizationData.selectedTopicIDs)
        {
            DevelopmentTopicSummary topic = plan.topicResults.Find(item => item.topicID == topicID);

            if (topic != null)
            {
                string pending = prioritizationManager != null && !prioritizationManager.CanDevelopTopic(topicID)
                    ? " — Contenido de desarrollo pendiente"
                    : "";
                text.AppendLine($"• {topic.topicTitle} ({topic.topicID}){pending}");
            }
        }

        prioritiesContentText.text = text.ToString();
    }

    private void ShowReflections(PersonalDevelopmentPlanData plan)
    {
        if (reflectionContentText == null)
        {
            Debug.LogWarning( "ReflectionContentText no asignado.");
            return;
        }

        StringBuilder text = new StringBuilder();

        text.AppendLine("MIS REFLEXIONES");
        text.AppendLine();

        if (plan.reflectionData == null ||
            plan.reflectionData.responses == null ||
            plan.reflectionData.responses.Count == 0)
        {
            reflectionContentText.text ="Todavía no has registrado reflexiones.";

            return;
        }

        foreach (DevelopmentTopicSummary topic in plan.topicResults)
        {
            bool hasResponses = false;

            foreach (ReflectionResponse response
                in plan.reflectionData.responses)
            {
                if (response.topicID != topic.topicID)
                    continue;

                if (!hasResponses)
                {
                    text.AppendLine($"{topic.topicID} - {topic.topicTitle}");

                    hasResponses = true;
                }

                string stageName = response.reflectionStage;

                switch (response.reflectionStage)
                {
                    case "Awareness":
                        stageName = "Conciencia";
                        break;

                    case "Evidence":
                        stageName = "Evidencia";
                        break;

                    case "Projection":
                        stageName = "Proyección";
                        break;
                }

                text.AppendLine($"[{stageName}]");
                text.AppendLine(response.answer);
                text.AppendLine();
            }

            if (hasResponses)
            {
                text.AppendLine("------------------------");
                text.AppendLine();
            }
        }

        reflectionContentText.text = text.ToString();
    }

    private void ShowInterpretations(
    PersonalDevelopmentPlanData plan)
    {
        if (interpretationContentText == null)
            return;

        StringBuilder text = new StringBuilder();

        if (plan.interpretationData == null ||
            plan.interpretationData.interpretations == null ||
            plan.interpretationData.interpretations.Count == 0)
        {
            interpretationContentText.text =
                "Todavía no has registrado interpretaciones.";
            return;
        }

        foreach (DevelopmentTopicSummary topic in plan.topicResults)
        {
            TopicInterpretation interpretation =
                plan.interpretationData.interpretations.Find(
                    item => item.topicID == topic.topicID
                );

            if (interpretation == null ||
                interpretation.selectedOptionIDs == null ||
                interpretation.selectedOptionIDs.Count == 0)
                continue;

            text.AppendLine(
                $"{topic.topicID} - {topic.topicTitle}"
            );

            List<InterpretationOption> availableOptions =
                interpretationManager != null
                    ? interpretationManager.GetOptionsForTopic(
                        topic.topicID)
                    : new List<InterpretationOption>();

            foreach (string optionID in
                interpretation.selectedOptionIDs)
            {
                InterpretationOption option =
                    availableOptions.Find(
                        item => item.optionID == optionID
                    );

                text.AppendLine(
                    option != null
                        ? $"• {option.optionText}"
                        : $"• Opción {optionID}"
                );
            }

            if (!string.IsNullOrWhiteSpace(
                interpretation.customExplanation))
            {
                text.AppendLine();
                text.AppendLine("Explicación personal:");
                text.AppendLine(
                    interpretation.customExplanation
                );
            }

            text.AppendLine();
            text.AppendLine("------------------------");
            text.AppendLine();
        }

        interpretationContentText.text = text.ToString();
    }

    private void ShowBehavior(
    PersonalDevelopmentPlanData plan)
    {
        if (behaviorContentText == null)
            return;

        StringBuilder text = new StringBuilder();

        if (plan.behaviorData == null ||
            plan.behaviorData.responses == null ||
            plan.behaviorData.responses.Count == 0)
        {
            behaviorContentText.text =
                "Todavía no has registrado respuestas de comportamiento.";
            return;
        }

        foreach (DevelopmentTopicSummary topic in plan.topicResults)
        {
            List<BehaviorResponse> responses =
                plan.behaviorData.responses.FindAll(
                    item => item.topicID == topic.topicID
                );

            if (responses.Count == 0)
                continue;

            text.AppendLine(
                $"{topic.topicID} - {topic.topicTitle}"
            );

            List<BehaviorQuestion> questions =
                behaviorManager != null
                    ? behaviorManager.GetQuestionsForTopic(
                        topic.topicID)
                    : new List<BehaviorQuestion>();

            foreach (BehaviorResponse response in responses)
            {
                BehaviorQuestion question =
                    questions.Find(
                        item => item.questionID ==
                                response.questionID
                    );

                if (question != null)
                    text.AppendLine(question.questionText);

                if (response.questionType == "Frequency")
                {
                    text.AppendLine(
                        $"Frecuencia: {response.frequencyScore}/5"
                    );
                }
                else
                {
                    BehaviorOption selectedOption =
                        question?.options?.Find(
                            item => item.optionID ==
                                    response.selectedOptionID
                        );

                    text.AppendLine(
                        selectedOption != null
                            ? selectedOption.optionText
                            : $"Opción: {response.selectedOptionID}"
                    );
                }

                if (!string.IsNullOrWhiteSpace(
                    response.writtenResponse))
                {
                    text.AppendLine(
                        $"Comentario: {response.writtenResponse}"
                    );
                }

                text.AppendLine();
            }

            text.AppendLine("------------------------");
            text.AppendLine();
        }

        behaviorContentText.text = text.ToString();
    }

    private void ShowDevelopmentResources()
    {
        if (resourcesContentText == null)
            return;

        resourcesContentText.text =
            "RECURSOS DE DESARROLLO\n\n" +
            "Próximamente encontrarás aquí guías y retos " +
            "de desarrollo relacionados con tus competencias " +
            "prioritarias.\n\n" +
            "Podrás consultar estos materiales mediante " +
            "enlaces a documentos PDF externos.";
    }

    private void UpdatePlanStatus(PersonalDevelopmentPlanData plan)
    {
        if (planStatusText == null ||
            reflectionManager == null ||
            interpretationManager == null ||
            behaviorManager == null ||
            prioritizationManager == null)
        {
            Debug.LogWarning( "Faltan referencias para calcular el estado del PPD.");
            return;
        }

        bool hasResults =
            plan.topicResults != null &&
            plan.topicResults.Count == 13;

        bool validPriorities = prioritizationManager.HasValidPriorities();

        bool completed = hasResults && validPriorities;

        List<string> priorities =prioritizationManager.GetSelectedPriorities();

        int completedPriorities = 0;

        foreach (string topicID in priorities)
        {
            if (!prioritizationManager.CanDevelopTopic(topicID))
            {
                completed = false;
                continue;
            }

            bool reflectionComplete = reflectionManager.IsTopicReflectionCompleted(topicID);

            bool interpretationComplete = interpretationManager.IsTopicInterpretationCompleted(topicID);

            bool behaviorComplete =behaviorManager.IsTopicBehaviorCompleted( topicID);

            if (reflectionComplete &&
                interpretationComplete &&
                behaviorComplete)
            {
                completedPriorities++;
            }
            else
            {
                completed = false;
            }
        }

        planStatusText.text = completed
                ? "Estado del plan: Listo para revisión"
                : $"Estado del plan: En construcción " +
                  $"({completedPriorities}/{priorities.Count} " +
                  "prioridades completadas)";
    }

    private bool HasMatchingPlan()
    {
        string id = ActiveAssessmentContext.ActiveID;
        return assessmentManager != null && assessmentManager.IsLoadedFor(id) &&
            PersonalDevelopmentPlanStorage.MatchesAssessment(planManager.CurrentPlan, id);
    }

    internal bool TrySaveOpenPlan()
    {
        if (savePlanButton == null || planPanel == null || !planPanel.activeInHierarchy)
            return false;

        bool saved = planManager != null &&
            planManager.HasPlanPermission(UserPermission.AccessDevelopment) &&
            viewContextVersion == ActiveAssessmentContext.Version &&
            HasMatchingPlan() &&
            planManager.SaveCurrentPlan();

        if (!saved && feedbackText != null)
            feedbackText.text = "No se pudo guardar tu progreso.";

        return saved;
    }

    public void VerifyDevelopmentReport()
    {
        if (planManager == null)
        {
            Debug.LogWarning( "PersonalDevelopmentPlanManager no asignado.");

            return;
        }

        bool generated =planManager.TryGenerateDevelopmentReport( out DevelopmentReportData report );

        if (!generated || report == null)
        {
            Debug.LogWarning("No se pudo generar el informe de prueba.");

            return;
        }

        PersonalDevelopmentPlanData plan = planManager.CurrentPlan;

        bool sameAssessment = report.assessmentID == plan.assessmentID;

        bool correctTopics = report.topicResults != null && report.topicResults.Count == 13;

        int reflectionCount = report.reflectionData?.responses?.Count ?? 0;

        int interpretationCount = report.interpretationData?.interpretations?.Count ?? 0;

        int behaviorCount = report.behaviorData?.responses?.Count ?? 0;

        int priorityCount = report.prioritizationData?.selectedTopicIDs?.Count ?? 0;

        Debug.Log(
            "=== VERIFICACIÓN DEL INFORME ===\n" +
            $"Assessment ID correcto: {sameAssessment}\n" +
            $"Competencias: {report.topicResults.Count}/13\n" +
            $"Reflexiones: {reflectionCount}\n" +
            $"Interpretaciones: {interpretationCount}\n" +
            $"Respuestas de comportamiento: {behaviorCount}\n" +
            $"Prioridades: {priorityCount}"
        );

        if (sameAssessment && correctTopics)
        {
            Debug.Log( "VERIFICACIÓN BÁSICA DEL INFORME CORRECTA.");
        }
    }

    public void VerifyReportIndependence()
    {
        if (planManager == null ||
            planManager.CurrentPlan == null)
        {
            Debug.LogWarning("No existe un PPD disponible.");
            return;
        }

        if (!planManager.TryGenerateDevelopmentReport(
                out DevelopmentReportData report))
        {
            Debug.LogWarning("No se pudo generar el informe.");
            return;
        }

        PersonalDevelopmentPlanData original =
            planManager.CurrentPlan;

        bool topicsIndependent =
            !ReferenceEquals(
                original.topicResults,
                report.topicResults
            );

        bool reflectionsIndependent =
            !ReferenceEquals(
                original.reflectionData,
                report.reflectionData
            );

        bool interpretationsIndependent =
            !ReferenceEquals(
                original.interpretationData,
                report.interpretationData
            );

        bool behaviorsIndependent =
            !ReferenceEquals(
                original.behaviorData,
                report.behaviorData
            );

        bool prioritiesIndependent =
            !ReferenceEquals(
                original.prioritizationData,
                report.prioritizationData
            );

        bool passed =
            topicsIndependent &&
            reflectionsIndependent &&
            interpretationsIndependent &&
            behaviorsIndependent &&
            prioritiesIndependent;

        Debug.Log(
            "=== INDEPENDENCIA DEL INFORME ===\n" +
            $"Competencias independientes: {topicsIndependent}\n" +
            $"Reflexiones independientes: {reflectionsIndependent}\n" +
            $"Interpretaciones independientes: {interpretationsIndependent}\n" +
            $"Comportamientos independientes: {behaviorsIndependent}\n" +
            $"Prioridades independientes: {prioritiesIndependent}\n" +
            $"Resultado: {(passed ? "CORRECTO" : "FALLIDO")}"
        );
    }

    public void VerifyAssessmentReport()
    {
        if (planManager == null)
        {
            Debug.LogWarning(
                "No se asignó PersonalDevelopmentPlanManager."
            );
            return;
        }

        if (!planManager.TryGenerateDevelopmentReport(
                out DevelopmentReportData report))
        {
            Debug.LogWarning(
                "No se pudo construir el informe completo."
            );
            return;
        }

        int managerCount =
            report.managerResponses.responses.Count;

        int bossCount =
            report.bossResponses.responses.Count;

        bool correctID =
            report.managerResponses.assesmentID ==
            report.assessmentID &&
            report.bossResponses.assesmentID ==
            report.assessmentID;

        bool correctCount =
            managerCount == 65 &&
            bossCount == 65;

        bool independent =
            !ReferenceEquals(
                report.managerResponses,
                report.bossResponses
            );

        bool passed =
            correctID &&
            correctCount &&
            independent;

        Debug.Log(
            "=== INFORME COMPLETO ===\n" +
            $"Assessment ID correcto: {correctID}\n" +
            $"Respuestas gerente: {managerCount}/65\n" +
            $"Respuestas jefe: {bossCount}/65\n" +
            $"Conjuntos independientes: {independent}\n" +
            $"Resultado: {(passed ? "CORRECTO" : "FALLIDO")}"
        );
    }

    public void VerifyExportRows()
    {
        if (planManager == null || assessmentManager == null)
        {
            Debug.LogWarning( "Faltan referencias de PlanManager o AssessmentManager." );
            return;
        }

        if (!planManager.TryGenerateDevelopmentReport(
                out DevelopmentReportData report))
        {
            Debug.LogWarning("No se pudo obtener el informe.");
            return;
        }

        if (assessmentManager != planManager.assessmentManager ||
            !assessmentManager.IsLoadedFor(report.assessmentID) || assessmentManager.assessmentData == null)
        {
            Debug.LogError("El catálogo de preguntas y el informe deben pertenecer al mismo assessment.");
            return;
        }

        // Generar las filas completas de ambos participantes.
        var managerRows =
            AssessmentExportBuilder.BuildRows(
                report.managerResponses,
                assessmentManager.assessmentData
            );

        var bossRows =
            AssessmentExportBuilder.BuildRows(
                report.bossResponses,
                assessmentManager.assessmentData
            );

        // Comprobar que existen las 65 filas por participante.
        bool correctCount =
            managerRows.Count == 65 &&
            bossRows.Count == 65;

        Debug.Log(
            "=== FILAS PARA EXPORTACIÓN ===\n" +
            $"Gerente: {managerRows.Count}/65\n" +
            $"Jefe: {bossRows.Count}/65\n" +
            $"Resultado: {(correctCount ? "CORRECTO" : "FALLIDO")}"
        );

        // Mostrar los datos de la primera fila para verificar
        // que se relacionaron correctamente con AssessmentData.
        if (managerRows.Count > 0)
        {
            AssessmentExportRow first = managerRows[0];

            Debug.Log(
                "=== PRIMERA FILA EXPORTABLE ===\n" +
                $"Competencia: {first.topicID} - {first.topicTitle}\n" +
                $"Pregunta: {first.questionID}\n" +
                $"Texto: {first.questionText}\n" +
                $"Nivel requerido: {first.requiredLevel}\n" +
                $"Calificación: {first.score}\n" +
                $"Evidencia disponible: {!string.IsNullOrEmpty(first.evidence)}"
            );
        }
    }

    public void VerifyComparisonExport()
    {
        if (planManager == null ||
            !planManager.TryGenerateDevelopmentReport(out var report) ||
            !planManager.TryGetReportComparisons(assessmentManager, report, out var comparisons))
            return;

        List<ComparisonExportRow> rows =
            ComparisonExportBuilder.BuildRows(comparisons);

        bool correctCount = rows.Count == 13;

        Debug.Log(
            "=== RESUMEN EXPORTABLE ===\n" +
            $"Competencias: {rows.Count}/13\n" +
            $"Resultado: {(correctCount ? "CORRECTO" : "FALLIDO")}"
        );

        if (rows.Count > 0)
        {
            ComparisonExportRow first = rows[0];

            Debug.Log(
                "=== PRIMERA COMPETENCIA ===\n" +
                $"Competencia: {first.topicID} - {first.topicTitle}\n" +
                $"Promedio gerente: {first.managerAverage:F1}\n" +
                $"Promedio jefe: {first.bossAverage:F1}\n" +
                $"Nivel requerido: {first.requiredLevel:F1}\n" +
                $"Diferencia de percepción: {first.perceptionDifference:F1}\n" +
                $"Clasificación: {first.perceptionAlignment}\n" +
                $"Estado requerido: {first.requiredLevelStatus}"
            );
        }
    }

    public void VerifyDevelopmentAnalysisExport()
    {
        if (planManager == null)
        {
            Debug.LogWarning(
                "PersonalDevelopmentPlanManager no asignado."
            );
            return;
        }

        if (!planManager.TryGenerateDevelopmentReport(
                out DevelopmentReportData report))
        {
            Debug.LogWarning(
                "No se pudo generar el informe."
            );
            return;
        }

        bool generated =
            DevelopmentAnalysisExportBuilder.TryBuild(
                report,
                out DevelopmentAnalysisExportData exportData
            );

        if (!generated || exportData == null)
        {
            Debug.LogWarning(
                "No se pudo preparar el análisis exportable."
            );
            return;
        }

        bool sameID =
            exportData.assessmentID == report.assessmentID;

        bool correctReflections =
            exportData.reflections.Count ==
            report.reflectionData.responses.Count;

        bool correctInterpretations =
            exportData.interpretations.Count ==
            report.interpretationData.interpretations.Count;

        bool correctBehaviors =
            exportData.behaviors.Count ==
            report.behaviorData.responses.Count;

        bool passed =
            sameID &&
            correctReflections &&
            correctInterpretations &&
            correctBehaviors;

        Debug.Log(
            "=== ANÁLISIS EXPORTABLE ===\n" +
            $"Assessment ID correcto: {sameID}\n" +
            $"Reflexiones: {exportData.reflections.Count}\n" +
            $"Interpretaciones: {exportData.interpretations.Count}\n" +
            $"Comportamientos: {exportData.behaviors.Count}\n" +
            $"Resultado: {(passed ? "CORRECTO" : "FALLIDO")}"
        );
    }

    public void VerifyDevelopmentPlanExport()
    {
        if (planManager == null ||
            !planManager.TryGenerateDevelopmentReport(
                out DevelopmentReportData report))
        {
            Debug.LogWarning(
                "No se pudo generar el informe."
            );
            return;
        }

        bool generated = DevelopmentPlanExportBuilder.TryBuild(
            report,
            out DevelopmentPlanExportData exportData
        );

        if (!generated || exportData == null)
        {
            Debug.LogWarning(
                "No se pudo preparar el PPD exportable."
            );
            return;
        }

        int originalCount =
            report.prioritizationData.selectedTopicIDs.Count;

        int exportedCount =
            exportData.priorities.Count;

        bool sameID =
            exportData.assessmentID == report.assessmentID;

        bool correctCount =
            originalCount == exportedCount &&
            exportedCount >= 1 &&
            exportedCount <= PrioritizationData.MaxPriorities;

        Debug.Log(
            "=== PPD EXPORTABLE ===\n" +
            $"Assessment ID correcto: {sameID}\n" +
            $"Prioridades originales: {originalCount}\n" +
            $"Prioridades exportables: {exportedCount}\n" +
            $"Resultado: {(sameID && correctCount ? "CORRECTO" : "FALLIDO")}"
        );

        foreach (DevelopmentPriorityExportRow priority
                 in exportData.priorities)
        {
            Debug.Log(
                $"Prioridad {priority.position}: " +
                $"{priority.topicID} - {priority.topicTitle}"
            );
        }
    }

    internal void ShowWorkbookFeedback(string message)
    {
        if (planPanel != null && planPanel.activeInHierarchy && feedbackText != null)
            feedbackText.text = message;
    }

    public void VerifyExcelWorkbook()
    {
        if (!ExcelWorkbookBuilder.TryBuildForContext(planManager, assessmentManager, out var workbook, out var message))
        {
            ShowWorkbookFeedback(message);
            return;
        }

        ShowWorkbookFeedback("Informe verificado correctamente");

        Debug.Log(
            "=== LIBRO EXCEL ===\n" +
            $"Assessment ID: {workbook.assessmentID}\n" +
            $"Resumen: {workbook.summary.Count}/13\n" +
            $"Gerente: {workbook.managerRows.Count}/65\n" +
            $"Jefe: {workbook.bossRows.Count}/65\n" +
            $"Reflexiones: {workbook.analysis.reflections.Count}\n" +
            $"Interpretaciones: {workbook.analysis.interpretations.Count}\n" +
            $"Comportamientos: {workbook.analysis.behaviors.Count}\n" +
            $"Prioridades: {workbook.developmentPlan.priorities.Count}\n" +
            "LIBRO PREPARADO CORRECTAMENTE"
        );
    }
}

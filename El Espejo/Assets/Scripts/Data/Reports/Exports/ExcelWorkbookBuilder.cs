
using System.Collections.Generic;
using UnityEngine;
using static AssessmentManager_script;

public static class ExcelWorkbookBuilder
{
    internal static bool TryBuildForContext(PersonalDevelopmentPlanManager planManager,
        AssessmentManager_script assessmentManager, out ExcelWorkbookData workbook, out string message)
    {
        workbook = null;
        message = null;
        if (planManager == null || assessmentManager == null)
        {
            message = "El informe no está configurado.";
            Debug.LogError("Faltan referencias para preparar el libro Excel.");
            return false;
        }

        if (!planManager.HasPlanPermission(UserPermission.ViewPersonalPlan) ||
            !planManager.HasPlanPermission(UserPermission.ViewComparison))
        {
            message = "Tu perfil no tiene permiso para consultar este informe.";
            Debug.LogWarning("Acceso denegado al informe de desarrollo.");
            return false;
        }

        if (planManager.TryGenerateDevelopmentReport(out var report) &&
            planManager.TryGetReportComparisons(assessmentManager, report, out var comparisons) &&
            TryBuild(report, assessmentManager.assessmentData, comparisons, out workbook))
            return true;

        string id = ActiveAssessmentContext.ActiveID;
        if (!assessmentManager.IsLoadedFor(id) ||
            !PersonalDevelopmentPlanStorage.MatchesAssessment(planManager.CurrentPlan, id))
            message = "El plan no corresponde a la evaluación activa.";
        else if (!assessmentManager.AreBothAssessmentsSubmitted())
            message = "El informe requiere que ambas evaluaciones estén enviadas.";
        else
            message = "El informe no superó la validación de respuestas y datos de desarrollo.";

        return false;
    }

    private static bool TryBuild(
        DevelopmentReportData report,
        AssesmentData assessmentData,
        List<TopicComparisonResult> comparisons,
        out ExcelWorkbookData workbook)
    {
        workbook = null;

        if (report == null ||
            assessmentData == null ||
            comparisons == null)
        {
            Debug.LogWarning(
                "Faltan datos para construir el libro Excel."
            );
            return false;
        }

        // Preparar las cinco secciones.
        var summary =
            ComparisonExportBuilder.BuildRows(comparisons);

        var managerRows =
            AssessmentExportBuilder.BuildRows(
                report.managerResponses,
                assessmentData
            );

        var bossRows =
            AssessmentExportBuilder.BuildRows(
                report.bossResponses,
                assessmentData
            );

        bool analysisReady =
            DevelopmentAnalysisExportBuilder.TryBuild(
                report,
                out DevelopmentAnalysisExportData analysis
            );

        bool planReady =
            DevelopmentPlanExportBuilder.TryBuild(
                report,
                out DevelopmentPlanExportData plan
            );

        if (summary.Count != 13 ||
            managerRows.Count != 65 ||
            bossRows.Count != 65 ||
            !analysisReady ||
            !planReady)
        {
            Debug.LogWarning(
                "El libro Excel contiene secciones incompletas."
            );
            return false;
        }

        workbook = new ExcelWorkbookData
        {
            assessmentID = report.assessmentID,
            summary = summary,
            managerRows = managerRows,
            bossRows = bossRows,
            analysis = analysis,
            developmentPlan = plan
        };

        return true;
    }
}

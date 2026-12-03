
using System.Collections.Generic;
using UnityEngine;
using static AssessmentManager_script;

public static class ExcelWorkbookBuilder
{
    public static bool TryBuild(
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

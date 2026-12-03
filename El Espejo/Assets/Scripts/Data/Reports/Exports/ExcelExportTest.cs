using System;
using System.IO;
using UnityEngine;
using static AssessmentManager_script;

public class ExcelExportTest : MonoBehaviour
{

    [SerializeField]
    private PersonalDevelopmentPlanManager planManager;

    [SerializeField]
    private AssessmentManager_script assessmentManager;

    [SerializeField]
    private UserSessionManager sessionManager;
    public void GenerateSummaryExcel()
    {
        if (planManager == null || assessmentManager == null)
        {
            Debug.LogWarning("Faltan referencias.");
            return;
        }

        if (!planManager.TryGenerateDevelopmentReport(
            out DevelopmentReportData report))
        {
            Debug.LogWarning("No se pudo generar el informe.");
            return;
        }

        if (!assessmentManager.TryCompareManagerAndBoss(
            out System.Collections.Generic.List<TopicComparisonResult> comparisons))
        {
            Debug.LogWarning("No se pudo obtener la comparación.");
            return;
        }

        if (!ExcelWorkbookBuilder.TryBuild(
            report,
            assessmentManager.assessmentData,
            comparisons,
            out ExcelWorkbookData workbook))
        {
            Debug.LogWarning("No se pudo preparar el libro.");
            return;
        }

        string filename =
            "Espejo_Resumen_" +
            System.DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") +
            "_" + System.Guid.NewGuid().ToString("N").Substring(0, 8) +
            ".xlsx";

        string path = System.IO.Path.Combine(
            Application.persistentDataPath,
            filename
        );

        try
        {
            SimpleXlsxWriter.CreateSummaryFile(
                path,
                workbook.summary
            );

            Debug.Log(
                "RESUMEN EXCEL GENERADO CORRECTAMENTE\n" +
                "Ruta: " + path
            );
        }
        catch (System.Exception ex)
        {
            Debug.LogError(
                "Error generando Excel: " + ex.Message
            );
        }
    }


    public void GenerateThreeSheetExcel()
    {
        if (sessionManager == null ||
            !sessionManager.HasRole(UserRole.Manager))
        {
            Debug.LogWarning(
                "Solo el gerente puede exportar este informe."
            );
            return;
        }

        if (planManager == null || assessmentManager == null)
        {
            Debug.LogWarning("Faltan referencias.");
            return;
        }

        if (!planManager.TryGenerateDevelopmentReport(
                out DevelopmentReportData report))
        {
            Debug.LogWarning("No se pudo generar el informe.");
            return;
        }

        if (!assessmentManager.TryCompareManagerAndBoss(
                out System.Collections.Generic.List<TopicComparisonResult> comparisons))
        {
            Debug.LogWarning("No se pudo generar la comparación.");
            return;
        }

        if (!ExcelWorkbookBuilder.TryBuild(
                report,
                assessmentManager.assessmentData,
                comparisons,
                out ExcelWorkbookData workbook))
        {
            Debug.LogWarning("No se pudo construir el libro.");
            return;
        }

        string filename =
            "Espejo_Resultados_" +
            System.DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") +
            "_" + System.Guid.NewGuid().ToString("N").Substring(0, 8) +
            ".xlsx";

        string path = System.IO.Path.Combine(
            Application.persistentDataPath,
            filename);

        try
        {
            SimpleXlsxWriter.CreateThreeSheetFile(
                path,
                workbook);

            Debug.Log(
                "EXCEL DE TRES HOJAS GENERADO\n" +
                $"Resumen: {workbook.summary.Count}\n" +
                $"Gerente: {workbook.managerRows.Count}\n" +
                $"Jefe: {workbook.bossRows.Count}\n" +
                "Ruta: " + path
            );
        }
        catch (System.Exception ex)
        {
            Debug.LogError(
                "Error generando Excel: " + ex.Message);
        }
    }

    public void GenerateCompleteExcel()
    {
        // Control de acceso del MVP.
        if (sessionManager == null ||
            !sessionManager.HasRole(UserRole.Manager))
        {
            Debug.LogWarning(
                "Solo el gerente puede exportar el informe."
            );
            return;
        }

        if (planManager == null || assessmentManager == null)
        {
            Debug.LogWarning(
                "Faltan referencias para generar el Excel."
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

        if (!assessmentManager.TryCompareManagerAndBoss(
            out System.Collections.Generic.List<TopicComparisonResult> comparisons))
        {
            Debug.LogWarning(
                "No se pudieron generar las comparaciones."
            );
            return;
        }

        if (!ExcelWorkbookBuilder.TryBuild(
            report,
            assessmentManager.assessmentData,
            comparisons,
            out ExcelWorkbookData workbook))
        {
            Debug.LogWarning(
                "No se pudo construir el libro Excel."
            );
            return;
        }

        string filename =
            "Espejo_Resultados_Completo_" +
            System.DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") +
            "_" + System.Guid.NewGuid().ToString("N").Substring(0, 8) +
            ".xlsx";

        string path = System.IO.Path.Combine(
            Application.persistentDataPath,
            filename
        );

        try
        {
            SimpleXlsxWriter.CreateCompleteExcelFile(
                path,
                workbook
            );

            Debug.Log(
                "=== EXCEL COMPLETO GENERADO ===\n" +
                $"Assessment ID: {workbook.assessmentID}\n" +
                $"Competencias: {workbook.summary.Count}\n" +
                $"Gerente: {workbook.managerRows.Count}\n" +
                $"Jefe: {workbook.bossRows.Count}\n" +
                $"Reflexiones: {workbook.analysis.reflections.Count}\n" +
                $"Interpretaciones: {workbook.analysis.interpretations.Count}\n" +
                $"Comportamientos: {workbook.analysis.behaviors.Count}\n" +
                $"Prioridades: {workbook.developmentPlan.priorities.Count}\n" +
                $"Ruta: {path}"
            );
        }
        catch (System.Exception ex)
        {
            Debug.LogError(
                "Error al generar el Excel completo: " + ex
            );
        }
    }

}
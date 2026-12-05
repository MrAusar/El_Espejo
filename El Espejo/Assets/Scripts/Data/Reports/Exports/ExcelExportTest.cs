using System;
using System.IO;
using UnityEngine;

public class ExcelExportTest : MonoBehaviour
{
    [SerializeField]
    private PersonalDevelopmentPlanManager planManager;

    [SerializeField]
    private AssessmentManager_script assessmentManager;

    [SerializeField]
    private UserSessionManager sessionManager;

    [SerializeField]
    private PersonalDevelopmentPlanUIController planUI;

    public void GenerateSummaryExcel() =>
        Export("Espejo_Resumen_", (path, book) => SimpleXlsxWriter.CreateSummaryFile(path, book.summary));

    public void GenerateThreeSheetExcel() =>
        Export("Espejo_Resultados_", SimpleXlsxWriter.CreateThreeSheetFile);

    public void GenerateCompleteExcel() =>
        Export("Espejo_Resultados_Completo_", SimpleXlsxWriter.CreateCompleteExcelFile);

    private void Export(string prefix, Action<string, ExcelWorkbookData> write)
    {
        if (sessionManager == null || !sessionManager.HasRole(UserRole.Manager))
        {
            Debug.LogWarning("Solo el gerente puede exportar este informe.");
            planUI?.ShowWorkbookFeedback("Solo el gerente puede exportar este informe.");
            return;
        }

        if (!ExcelWorkbookBuilder.TryBuildForContext(planManager, assessmentManager, out var book, out var message))
        {
            planUI?.ShowWorkbookFeedback(message);
            return;
        }

        string filename = prefix + DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") +
            "_" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".xlsx";
        string path = Path.GetFullPath(Path.Combine(Application.persistentDataPath, filename));

        try
        {
            write(path, book);
        }
        catch (Exception error)
        {
            Debug.LogError($"Error generando Excel: {error}");
            planUI?.ShowWorkbookFeedback(error is SimpleXlsxWriter.WorkbookWriteException
                ? error.Message : "No se pudo generar el Excel.");
            return;
        }

        Debug.Log($"Excel generado correctamente. Assessment ID: {book.assessmentID}. Ruta: {path}");
        planUI?.ShowWorkbookFeedback($"Excel generado correctamente.\n{path}");
    }
}

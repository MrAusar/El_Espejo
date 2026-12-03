
using System.Collections.Generic;
using UnityEngine;

public static class DevelopmentPlanExportBuilder
{
    public static bool TryBuild(
        DevelopmentReportData report,
        out DevelopmentPlanExportData exportData)
    {
        exportData = null;

        if (report == null ||
            string.IsNullOrWhiteSpace(report.assessmentID) ||
            report.prioritizationData == null ||
            report.topicResults == null)
        {
            Debug.LogWarning(
                "Faltan datos para preparar el plan exportable."
            );
            return false;
        }

        PrioritizationData prioritization =
            report.prioritizationData;

        if (prioritization.assessmentID != report.assessmentID)
        {
            Debug.LogWarning(
                "El PPD pertenece a otro Assessment."
            );
            return false;
        }

        List<string> selectedIDs =
            prioritization.selectedTopicIDs;

        if (selectedIDs == null ||
            selectedIDs.Count == 0 ||
            selectedIDs.Count > PrioritizationData.MaxPriorities)
        {
            Debug.LogWarning(
                "La cantidad de prioridades no es válida."
            );
            return false;
        }

        DevelopmentPlanExportData result =
            new DevelopmentPlanExportData
            {
                assessmentID = report.assessmentID
            };

        HashSet<string> processedIDs =
            new HashSet<string>();

        foreach (string topicID in selectedIDs)
        {
            if (string.IsNullOrWhiteSpace(topicID) ||
                !processedIDs.Add(topicID))
            {
                Debug.LogWarning(
                    "Se encontró una prioridad vacía o duplicada."
                );
                return false;
            }

            DevelopmentTopicSummary topic =
                report.topicResults.Find(
                    item => item != null &&
                            item.topicID == topicID
                );

            if (topic == null)
            {
                Debug.LogWarning(
                    $"No se encontró la competencia {topicID}."
                );
                return false;
            }

            result.priorities.Add(
                new DevelopmentPriorityExportRow
                {
                    position = result.priorities.Count + 1,
                    topicID = topic.topicID,
                    topicTitle = topic.topicTitle,
                    managerAverage = topic.managerAverage,
                    bossAverage = topic.bossAverage,
                    requiredLevel = topic.requiredLevel
                }
            );
        }

        exportData = result;
        return true;
    }
}

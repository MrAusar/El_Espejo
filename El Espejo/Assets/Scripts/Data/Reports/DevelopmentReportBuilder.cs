using System;
using UnityEngine;

public class DevelopmentReportBuilder
{
    public bool TryBuildReport(PersonalDevelopmentPlanData plan, out DevelopmentReportData report)
    {
        report = null;

        // 1. Validar la existencia del plan.
        if (plan == null ||
            string.IsNullOrWhiteSpace(plan.assessmentID) ||
            plan.topicResults == null ||
            plan.topicResults.Count != 13)
        {
            Debug.LogWarning("No hay resultados suficientes para generar el informe.");

            return false;
        }

        // 2. Crear el informe.
        DevelopmentReportData newReport =
            new DevelopmentReportData
            {
                assessmentID = plan.assessmentID,
                generatedAt =
                    DateTime.UtcNow.ToString("o")
            };

        // 3. Copiar resultados.
        string topicsJSON = JsonUtility.ToJson(
                new TopicResultsWrapper
                {
                    topics = plan.topicResults
                }
            );

        TopicResultsWrapper copiedTopics = JsonUtility.FromJson<TopicResultsWrapper>(topicsJSON);

        newReport.topicResults = copiedTopics.topics;

        // 4. Copiar las respuestas del PPD.
        newReport.reflectionData = CloneData(plan.reflectionData);

        newReport.interpretationData = CloneData(plan.interpretationData);

        newReport.behaviorData = CloneData(plan.behaviorData);

        newReport.prioritizationData = CloneData(plan.prioritizationData);

        report = newReport;

        return true;
    }

    private T CloneData<T>(T original)
        where T : class
    {
        if (original == null)
            return null;

        string json = JsonUtility.ToJson(original);

        return JsonUtility.FromJson<T>(json);
    }

    [Serializable]
    private class TopicResultsWrapper
    {
        public System.Collections.Generic.List<DevelopmentTopicSummary> topics;
    }
}

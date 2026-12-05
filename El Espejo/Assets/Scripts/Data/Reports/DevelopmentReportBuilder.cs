using System;
using UnityEngine;

public class DevelopmentReportBuilder
{
    public bool TryBuildReport(PersonalDevelopmentPlanData plan, out DevelopmentReportData report)
    {
        report = null;

        // 1. Validar la existencia del plan.
        if (!PersonalDevelopmentPlanStorage.MatchesAssessment(plan, ActiveAssessmentContext.ResponseID) ||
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

    public bool TryAddAssessmentResponses(
    DevelopmentReportData report)
    {
        if (report == null || string.IsNullOrWhiteSpace(report.assessmentID) ||
            report.assessmentID != ActiveAssessmentContext.ResponseID)
        {
            Debug.LogWarning(
                "Informe o Assessment ID no válido."
            );

            return false;
        }

        AssesmentResponses manager =
            AssessmentLocalStorage.Load(
                report.assessmentID,
                AssessmentManager_script.ManagerRole
            );

        AssesmentResponses boss =
            AssessmentLocalStorage.Load(
                report.assessmentID,
                AssessmentManager_script.BossRole
            );

        if (!IsValidAssessment(
                manager,
                report.assessmentID,
                AssessmentManager_script.ManagerRole) ||
            !IsValidAssessment(
                boss,
                report.assessmentID,
                AssessmentManager_script.BossRole))
        {
            Debug.LogWarning(
                "No se encontraron evaluaciones completas " +
                "para ambos participantes."
            );

            return false;
        }

        // Crear copias independientes.
        AssesmentResponses managerCopy =
            CloneData(manager);

        AssesmentResponses bossCopy =
            CloneData(boss);

        // Asignarlas solo después de validar ambas.
        report.managerResponses = managerCopy;
        report.bossResponses = bossCopy;

        return true;
    }

    private bool IsValidAssessment(
        AssesmentResponses data,
        string expectedID,
        string expectedRole)
    {
        return data != null &&
               data.assesmentID == expectedID &&
               data.participantRole == expectedRole &&
               data.isSubmitted &&
               data.responses != null &&
               data.responses.Count == 65;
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

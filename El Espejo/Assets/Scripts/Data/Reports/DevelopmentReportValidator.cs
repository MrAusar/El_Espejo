using System.Collections.Generic;
using UnityEngine;

public static class DevelopmentReportValidator
{
    public static bool ValidateReport(DevelopmentReportData report)
    {
        if (report == null ||
            report.managerResponses == null ||
            report.bossResponses == null)
        {
            Debug.LogError("El informe está incompleto.");
            return false;
        }

        string id = ActiveAssessmentContext.ResponseID;
        if (id == null || report.assessmentID != id ||
            report.reflectionData?.assessmentID != id || report.interpretationData?.assessmentID != id ||
            report.behaviorData?.assessmentID != id || report.prioritizationData?.assessmentID != id)
        {
            Debug.LogError("El informe o sus secciones pertenecen a otro assessment.");
            return false;
        }

        bool managerValid = ValidateResponses(
            report.managerResponses,
            report.assessmentID,
            AssessmentManager_script.ManagerRole
        );

        bool bossValid = ValidateResponses(
            report.bossResponses,
            report.assessmentID,
            AssessmentManager_script.BossRole
        );

        if (!managerValid || !bossValid)
            return false;

        // Verificar que ambos respondieron las mismas preguntas.
        HashSet<string> managerIDs = new HashSet<string>();

        foreach (QuestionResponses answer in report.managerResponses.responses)
        {
            managerIDs.Add(answer.questionID);
        }

        foreach (QuestionResponses answer in report.bossResponses.responses)
        {
            if (!managerIDs.Contains(answer.questionID))
            {
                Debug.LogError( $"Pregunta no encontrada en gerente: {answer.questionID}" );

                return false;
            }
        }

        Debug.Log("VALIDACIÓN CORRECTA: 130 respuestas verificadas.");

        return true;
    }

    private static bool ValidateResponses(
        AssesmentResponses data,
        string expectedID,
        string expectedRole)
    {
        if (data.assesmentID != expectedID ||
            data.participantRole != expectedRole ||
            !data.isSubmitted ||
            data.responses == null ||
            data.responses.Count != 65)
        {
            Debug.LogError(
                $"Datos de evaluación inválidos: {expectedRole}"
            );

            return false;
        }

        HashSet<string> questionIDs = new HashSet<string>();

        foreach (QuestionResponses answer in data.responses)
        {
            if (answer == null ||
                string.IsNullOrWhiteSpace(answer.questionID))
            {
                Debug.LogError("Se encontró una pregunta sin ID.");
                return false;
            }

            if (!questionIDs.Add(answer.questionID))
            {
                Debug.LogError($"Pregunta duplicada: {answer.questionID}");

                return false;
            }

            if (answer.score < 1 || answer.score > 5)
            {
                Debug.LogError($"Puntuación inválida en {answer.questionID}");

                return false;
            }

            if (expectedRole == AssessmentManager_script.ManagerRole &&
                (string.IsNullOrWhiteSpace(answer.evidence) || answer.evidence.Trim().Length < 20))
            {
                Debug.LogError( $"Evidencia insuficiente: {answer.questionID}");

                return false;
            }
        }

        return true;
    }
}

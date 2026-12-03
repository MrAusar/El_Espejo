
using System.Collections.Generic;
using UnityEngine;

public static class DevelopmentAnalysisExportBuilder
{
    public static bool TryBuild(
        DevelopmentReportData report,
        out DevelopmentAnalysisExportData exportData)
    {
        exportData = null;

        if (report == null ||
            string.IsNullOrWhiteSpace(report.assessmentID))
        {
            Debug.LogWarning(
                "No existe un informe válido para exportación."
            );
            return false;
        }

        if (report.reflectionData == null ||
            report.interpretationData == null ||
            report.behaviorData == null)
        {
            Debug.LogWarning(
                "Faltan datos del análisis de desarrollo."
            );
            return false;
        }

        // Verificar que pertenecen al mismo Assessment.
        if (report.reflectionData.assessmentID != report.assessmentID ||
            report.interpretationData.assessmentID != report.assessmentID ||
            report.behaviorData.assessmentID != report.assessmentID)
        {
            Debug.LogWarning(
                "Los datos de desarrollo pertenecen a " +
                "evaluaciones diferentes."
            );
            return false;
        }

        DevelopmentAnalysisExportData result =
            new DevelopmentAnalysisExportData
            {
                assessmentID = report.assessmentID
            };

        // 1. Reflexiones.
        if (report.reflectionData.responses != null)
        {
            foreach (ReflectionResponse reflection
                     in report.reflectionData.responses)
            {
                if (reflection == null)
                    continue;

                result.reflections.Add(
                    new ReflectionExportRow
                    {
                        topicID = reflection.topicID,
                        questionID = reflection.questionID,
                        stage = reflection.reflectionStage,
                        response = reflection.answer
                    }
                );
            }
        }

        // 2. Interpretaciones.
        if (report.interpretationData.interpretations != null)
        {
            foreach (TopicInterpretation interpretation
                     in report.interpretationData.interpretations)
            {
                if (interpretation == null)
                    continue;

                result.interpretations.Add(
                    new InterpretationExportRow
                    {
                        topicID = interpretation.topicID,

                        selectedOptions =
                            interpretation.selectedOptionIDs != null
                            ? new List<string>(
                                interpretation.selectedOptionIDs)
                            : new List<string>(),

                        customExplanation =
                            interpretation.customExplanation
                    }
                );
            }
        }

        // 3. Comportamientos.
        if (report.behaviorData.responses != null)
        {
            foreach (BehaviorResponse behavior
                     in report.behaviorData.responses)
            {
                if (behavior == null)
                    continue;

                result.behaviors.Add(
                    new BehaviorExportRow
                    {
                        topicID = behavior.topicID,
                        questionID = behavior.questionID,
                        questionType = behavior.questionType,
                        frequencyScore = behavior.frequencyScore,
                        selectedOptionID = behavior.selectedOptionID,
                        writtenResponse = behavior.writtenResponse
                    }
                );
            }
        }

        exportData = result;
        return true;
    }
}

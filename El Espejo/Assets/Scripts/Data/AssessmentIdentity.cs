using System;
using UnityEngine;

public static class AssessmentIdentity
{
    private const string AssessmentIDKey ="EspejoGerente_CurrentAssessmentID";

    public static bool TryGetStoredAssessmentID(out string assessmentID)
    {
        assessmentID = PlayerPrefs.GetString(AssessmentIDKey, "");
        return !string.IsNullOrWhiteSpace(assessmentID);
    }

    public static string GetCurrentAssessmentID()
    {
        if (!TryGetStoredAssessmentID(out string assessmentID))
        {
            assessmentID = Guid.NewGuid().ToString();

            PlayerPrefs.SetString(
                AssessmentIDKey,
                assessmentID
            );

            PlayerPrefs.Save();
        }

        return assessmentID;
    }
}

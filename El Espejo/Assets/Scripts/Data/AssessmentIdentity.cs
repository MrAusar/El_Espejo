using System;
using UnityEngine;

public static class AssessmentIdentity
{
    private const string AssessmentIDKey ="EspejoGerente_CurrentAssessmentID";

    public static string GetCurrentAssessmentID()
    {
        string assessmentID =PlayerPrefs.GetString(AssessmentIDKey, "");

        if (string.IsNullOrWhiteSpace(assessmentID))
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
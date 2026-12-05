
using System;
using System.IO;
using System.Text;
using UnityEngine;

public static class PersonalDevelopmentPlanStorage
{
    internal enum LoadStatus
    {
        Loaded,
        Missing,
        Invalid,
        StorageError
    }

    internal static string GetFilePath(string assessmentID)
    {
        // Crear un nombre seguro y estable para el archivo.
        string fileID = Convert.ToBase64String(
            Encoding.UTF8.GetBytes(assessmentID)
        )
        .TrimEnd('=')
        .Replace('+', '-')
        .Replace('/', '_');

        return Path.Combine(
            Application.persistentDataPath,
            $"development_plan_{fileID}.json"
        );
    }

    public static bool Save(
        PersonalDevelopmentPlanData plan)
    {
        if (plan == null ||
            string.IsNullOrWhiteSpace(plan.assessmentID))
        {
            Debug.LogWarning(
                "No se puede guardar un PPD sin Assessment ID."
            );
            return false;
        }

        try
        {
            string json = JsonUtility.ToJson(plan, true);

            string path = GetFilePath(plan.assessmentID);

            // Escribir primero en un archivo temporal.
            string temporaryPath = path + ".tmp";

            File.WriteAllText(
                temporaryPath,
                json,
                Encoding.UTF8
            );

            if (File.Exists(path))
            {
                File.Replace(temporaryPath, path, null);
            }
            else
            {
                File.Move(temporaryPath, path);
            }

            Debug.Log("PPD guardado correctamente.");

            return true;
        }
        catch (Exception exception)
        {
            Debug.LogError(
                $"Error al guardar PPD: {exception.Message}"
            );

            return false;
        }
    }

    public static PersonalDevelopmentPlanData Load(
        string assessmentID)
    {
        return Read(assessmentID, out var plan) == LoadStatus.Loaded ? plan : null;
    }

    internal static LoadStatus Read(string assessmentID, out PersonalDevelopmentPlanData plan)
    {
        plan = null;
        if (!AssessmentRegistry.IsAcceptableID(assessmentID))
            return LoadStatus.Invalid;

        string path = GetFilePath(assessmentID);
        try
        {
            FileAttributes attributes = File.GetAttributes(path);
            if ((attributes & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0)
                return LoadStatus.Invalid;
        }
        catch (FileNotFoundException)
        {
            return LoadStatus.Missing;
        }
        catch (DirectoryNotFoundException)
        {
            return LoadStatus.Missing;
        }
        catch (Exception exception) when (IsStorageError(exception))
        {
            return LoadStatus.StorageError;
        }

        try
        {
            var loadedPlan = JsonUtility.FromJson<PersonalDevelopmentPlanData>(
                File.ReadAllText(path, Encoding.UTF8));
            if (!MatchesAssessment(loadedPlan, assessmentID))
                return LoadStatus.Invalid;

            plan = loadedPlan;
            return LoadStatus.Loaded;
        }
        catch (Exception exception) when (IsStorageError(exception))
        {
            return LoadStatus.StorageError;
        }
        catch (ArgumentException)
        {
            return LoadStatus.Invalid;
        }
    }

    internal static bool MatchesAssessment(PersonalDevelopmentPlanData plan, string id)
    {
        return plan != null && id != null && plan.assessmentID == id &&
            plan.topicResults != null && !plan.topicResults.Exists(topic => topic == null) &&
            plan.reflectionData?.assessmentID == id && plan.reflectionData.responses != null &&
            !plan.reflectionData.responses.Exists(response => response == null) &&
            plan.interpretationData?.assessmentID == id && plan.interpretationData.interpretations != null &&
            !plan.interpretationData.interpretations.Exists(item => item == null) &&
            plan.prioritizationData?.assessmentID == id && plan.prioritizationData.selectedTopicIDs != null &&
            plan.behaviorData?.assessmentID == id && plan.behaviorData.responses != null &&
            !plan.behaviorData.responses.Exists(response => response == null) &&
            plan.challengeData?.assessmentID == id && plan.challengeData.challenges != null &&
            !plan.challengeData.challenges.Exists(challenge => challenge == null);
    }

    private static bool IsStorageError(Exception exception)
    {
        return exception is IOException || exception is UnauthorizedAccessException ||
            exception is System.Security.SecurityException;
    }
}

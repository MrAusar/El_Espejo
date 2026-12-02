using UnityEngine;

public class AssessmentMigrationTool : MonoBehaviour
{
    private const string OldAssessmentID =
        "ASSESSMENT_COMPLETION_TEST_01";

    public void MigrateAssessment()
    {
        string newID =
            AssessmentIdentity.GetCurrentAssessmentID();

        if (string.IsNullOrWhiteSpace(newID) ||
            newID == OldAssessmentID)
        {
            Debug.LogWarning("ID de destino no válido.");
            return;
        }

        // 1. Cargar los archivos originales.
        AssesmentResponses manager =
            AssessmentLocalStorage.Load(
                OldAssessmentID,
                AssessmentManager_script.ManagerRole
            );

        AssesmentResponses boss =
            AssessmentLocalStorage.Load(
                OldAssessmentID,
                AssessmentManager_script.BossRole
            );

        if (!IsValidSource(
                manager,
                AssessmentManager_script.ManagerRole) ||
            !IsValidSource(
                boss,
                AssessmentManager_script.BossRole))
        {
            Debug.LogError(
                "Migración cancelada: faltan datos originales."
            );
            return;
        }

        // 2. Evitar sobrescribir evaluaciones de destino.
        if (AssessmentLocalStorage.Load(
                newID,
                AssessmentManager_script.ManagerRole) != null ||
            AssessmentLocalStorage.Load(
                newID,
                AssessmentManager_script.BossRole) != null)
        {
            Debug.LogWarning(
                "Ya existen evaluaciones con el nuevo ID. " +
                "No se sobrescribirá ningún archivo."
            );
            return;
        }

        // 3. Crear copias independientes.
        AssesmentResponses managerCopy =
            CloneResponses(manager);

        AssesmentResponses bossCopy =
            CloneResponses(boss);

        managerCopy.assesmentID = newID;
        bossCopy.assesmentID = newID;

        // 4. Guardar las copias.
        bool managerSaved =
            AssessmentLocalStorage.Save(managerCopy);

        bool bossSaved =
            AssessmentLocalStorage.Save(bossCopy);

        if (!managerSaved || !bossSaved)
        {
            Debug.LogError(
                "Migración incompleta. Revisa los archivos " +
                "antes de volver a ejecutar el proceso."
            );
            return;
        }

        // 5. Recuperar los archivos nuevos.
        AssesmentResponses verifiedManager =
            AssessmentLocalStorage.Load(
                newID,
                AssessmentManager_script.ManagerRole
            );

        AssesmentResponses verifiedBoss =
            AssessmentLocalStorage.Load(
                newID,
                AssessmentManager_script.BossRole
            );

        bool managerOK =
            Matches(managerCopy, verifiedManager);

        bool bossOK =
            Matches(bossCopy, verifiedBoss);

        if (managerOK && bossOK)
        {
            Debug.Log(
                "MIGRACIÓN COMPLETADA CORRECTAMENTE.\n" +
                $"ID: {newID}\n" +
                $"Gerente: {verifiedManager.responses.Count} respuestas\n" +
                $"Jefe: {verifiedBoss.responses.Count} respuestas\n" +
                $"Gerente enviado: {verifiedManager.isSubmitted}\n" +
                $"Jefe enviado: {verifiedBoss.isSubmitted}"
            );
        }
        else
        {
            Debug.LogError(
                "La verificación falló. " +
                "Conserva los archivos originales."
            );
        }
    }

    private bool IsValidSource(
        AssesmentResponses data,
        string expectedRole)
    {
        return data != null &&
               data.assesmentID == OldAssessmentID &&
               data.participantRole == expectedRole &&
               data.responses != null &&
               data.responses.Count == 65;
    }

    private AssesmentResponses CloneResponses(
        AssesmentResponses original)
    {
        string json = JsonUtility.ToJson(original);

        return JsonUtility.FromJson<AssesmentResponses>(
            json
        );
    }

    private bool Matches(
        AssesmentResponses expected,
        AssesmentResponses actual)
    {
        if (actual == null ||
            expected.assesmentID != actual.assesmentID ||
            expected.participantRole != actual.participantRole ||
            expected.isSubmitted != actual.isSubmitted ||
            actual.responses == null ||
            expected.responses.Count != actual.responses.Count)
        {
            return false;
        }

        foreach (QuestionResponses answer in expected.responses)
        {
            QuestionResponses recovered =
                actual.responses.Find(
                    item => item.questionID == answer.questionID
                );

            if (recovered == null ||
                recovered.score != answer.score ||
                recovered.evidence != answer.evidence)
            {
                return false;
            }
        }

        return true;
    }
}

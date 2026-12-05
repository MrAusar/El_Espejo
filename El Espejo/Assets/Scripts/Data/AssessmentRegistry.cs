using System;
using System.Collections.Generic;
using System.IO;
using System.Security;
using UnityEngine;

public enum AssessmentLookupStatus
{
    Registered,
    Legacy,
    Unknown,
    InvalidID,
    InvalidResponse,
    InvalidRegistry,
    StorageError
}

public enum AssessmentCreationStatus
{
    Created,
    InvalidRegistry,
    StorageError
}

public static class AssessmentRegistry
{
    private const string RegistryFileName = "assessment_registry.json";
    private const int SchemaVersion = 1;

    [Serializable]
    private sealed class RegistryData
    {
        public int version;
        public List<string> assessmentIDs;
    }

    internal enum ResponseStatus
    {
        Missing,
        Valid,
        Invalid
    }

    public static bool IsAcceptableID(string assessmentID)
    {
        // Leave room for the longest legacy suffix (_Manager.json).
        if (string.IsNullOrWhiteSpace(assessmentID) || assessmentID.Length > 242 ||
            assessmentID != assessmentID.Trim() || assessmentID == "." || assessmentID == ".." ||
            assessmentID.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            return false;

        const string reservedCharacters = "<>:\"/\\|?*";
        foreach (char character in assessmentID)
        {
            if (char.IsControl(character) || reservedCharacters.IndexOf(character) >= 0)
                return false;
        }

        // Windows reserves these names even when followed by an extension.
        int firstDot = assessmentID.IndexOf('.');
        if (firstDot < 0)
            return true;

        string stem = assessmentID.Substring(0, firstDot).TrimEnd().ToUpperInvariant();
        if (stem == "CON" || stem == "PRN" || stem == "AUX" || stem == "NUL" ||
            stem == "CONIN$" || stem == "CONOUT$")
            return false;

        bool reservedPort = stem.Length == 4 && "0123456789¹²³".IndexOf(stem[3]) >= 0 &&
            (stem.StartsWith("COM", StringComparison.Ordinal) || stem.StartsWith("LPT", StringComparison.Ordinal));
        return !reservedPort;
    }

    public static AssessmentLookupStatus Lookup(string assessmentID)
    {
        if (!IsAcceptableID(assessmentID))
            return AssessmentLookupStatus.InvalidID;

        try
        {
            if (!TryReadRegistry(GetRegistryPath(), out RegistryData registry, out _))
                return AssessmentLookupStatus.InvalidRegistry;

            ResponseStatus manager = ReadResponse(assessmentID, AssessmentManager_script.ManagerRole, out _);
            ResponseStatus boss = ReadResponse(assessmentID, AssessmentManager_script.BossRole, out _);
            if (manager == ResponseStatus.Invalid || boss == ResponseStatus.Invalid)
                return AssessmentLookupStatus.InvalidResponse;

            if (registry.assessmentIDs.Contains(assessmentID))
                return AssessmentLookupStatus.Registered;

            return manager == ResponseStatus.Valid || boss == ResponseStatus.Valid
                ? AssessmentLookupStatus.Legacy
                : AssessmentLookupStatus.Unknown;
        }
        catch (Exception exception) when (IsStorageError(exception))
        {
            return AssessmentLookupStatus.StorageError;
        }
    }

    public static AssessmentCreationStatus Create(out string assessmentID)
    {
        assessmentID = null;
        string temporaryPath = null;
        try
        {
            string path = GetRegistryPath();
            Directory.CreateDirectory(Path.GetDirectoryName(path));

            // All creators take the same lock. Readers only see the published registry.
            using (var creationLock = new FileStream(path + ".lock", FileMode.OpenOrCreate,
                FileAccess.ReadWrite, FileShare.None))
            {
                if (!TryReadRegistry(path, out RegistryData registry, out bool registryExists))
                    return AssessmentCreationStatus.InvalidRegistry;

                string candidate;
                do
                {
                    candidate = Guid.NewGuid().ToString("D");
                }
                while (registry.assessmentIDs.Contains(candidate) || HasAssociatedFile(candidate));

                registry.assessmentIDs.Add(candidate);
                string stagingPath = path + "." + candidate + ".tmp";
                using (var stream = new FileStream(stagingPath, FileMode.CreateNew, FileAccess.Write))
                {
                    temporaryPath = stagingPath;
                    using (var writer = new StreamWriter(stream, new System.Text.UTF8Encoding(false), 1024, true))
                    {
                        writer.Write(JsonUtility.ToJson(registry, true));
                    }
                    stream.Flush(true);
                }

                if (registryExists)
                    File.Replace(temporaryPath, path, null);
                else
                    File.Move(temporaryPath, path);

                temporaryPath = null;
                assessmentID = candidate;
                return AssessmentCreationStatus.Created;
            }
        }
        catch (Exception exception) when (IsStorageError(exception))
        {
            assessmentID = null;
            return AssessmentCreationStatus.StorageError;
        }
        finally
        {
            if (temporaryPath != null)
            {
                try
                {
                    File.Delete(temporaryPath);
                }
                catch (Exception exception) when (IsStorageError(exception))
                {
                    // A failed cleanup leaves an unpublished temporary file.
                }
            }
        }
    }

    private static string GetRegistryPath()
    {
        string directory = Application.persistentDataPath;
        if (string.IsNullOrEmpty(directory) || !Path.IsPathRooted(directory))
            throw new IOException("No hay una ruta absoluta de almacenamiento local.");

        return Path.Combine(directory, RegistryFileName);
    }

    private static bool TryReadRegistry(string path, out RegistryData registry, out bool exists)
    {
        string json = ReadFile(path, out exists);
        if (!exists)
        {
            registry = new RegistryData { version = SchemaVersion, assessmentIDs = new List<string>() };
            return true;
        }

        registry = Deserialize<RegistryData>(json);
        if (registry == null || registry.version != SchemaVersion || registry.assessmentIDs == null)
            return false;

        var uniqueIDs = new HashSet<string>(StringComparer.Ordinal);
        foreach (string id in registry.assessmentIDs)
        {
            if (!Guid.TryParseExact(id, "D", out Guid guid) || id != guid.ToString("D") ||
                guid == Guid.Empty || !uniqueIDs.Add(id))
                return false;
        }

        return true;
    }

    // Callers must validate the ID before reaching the path builder.
    internal static ResponseStatus ReadResponse(string assessmentID, string role, out AssesmentResponses response)
    {
        response = null;
        string json = ReadFile(AssessmentLocalStorage.GetFilePath(assessmentID, role), out bool exists);
        if (!exists)
            return ResponseStatus.Missing;

        response = Deserialize<AssesmentResponses>(json);
        return response != null && response.assesmentID == assessmentID &&
            response.participantRole == role && response.responses != null
            ? ResponseStatus.Valid
            : ResponseStatus.Invalid;
    }

    private static string ReadFile(string path, out bool exists)
    {
        FileAttributes? attributes = GetAttributes(path);
        exists = attributes.HasValue;
        if (!exists || (attributes.Value & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0)
            return null;

        using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete))
        using (var reader = new StreamReader(stream))
            return reader.ReadToEnd();
    }

    private static FileAttributes? GetAttributes(string path)
    {
        try
        {
            return File.GetAttributes(path);
        }
        catch (FileNotFoundException)
        {
            return null;
        }
        catch (DirectoryNotFoundException)
        {
            return null;
        }
    }

    private static bool HasAssociatedFile(string id)
    {
        return GetAttributes(AssessmentLocalStorage.GetFilePath(id, AssessmentManager_script.ManagerRole)).HasValue ||
            GetAttributes(AssessmentLocalStorage.GetFilePath(id, AssessmentManager_script.BossRole)).HasValue ||
            GetAttributes(PersonalDevelopmentPlanStorage.GetFilePath(id)).HasValue;
    }

    private static T Deserialize<T>(string json) where T : class
    {
        if (string.IsNullOrWhiteSpace(json))
            return null;

        try
        {
            return JsonUtility.FromJson<T>(json);
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    private static bool IsStorageError(Exception exception)
    {
        return exception is IOException || exception is UnauthorizedAccessException ||
            exception is SecurityException;
    }
}

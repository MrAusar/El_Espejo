using System;
using System.Collections.Generic;

[Serializable]
public class DevelopmentAnalysisExportData
{
    public string assessmentID;

    public List<ReflectionExportRow> reflections =
        new List<ReflectionExportRow>();

    public List<InterpretationExportRow> interpretations =
        new List<InterpretationExportRow>();

    public List<BehaviorExportRow> behaviors =
        new List<BehaviorExportRow>();
}

[Serializable]
public class ReflectionExportRow
{
    public string topicID;
    public string questionID;
    public string stage;
    public string response;
}

[Serializable]
public class InterpretationExportRow
{
    public string topicID;
    public List<string> selectedOptions = new List<string>();

    public string customExplanation;
}

[Serializable]
public class BehaviorExportRow
{
    public string topicID;
    public string questionID;
    public int frequencyScore;
    public string selectedOptionID;
    public string writtenResponse;

    public string questionType;
}
using System;
using System.Collections.Generic;

[Serializable]
public class DevelopmentReportData
{
    public string assessmentID;

    public string generatedAt;

    public List<DevelopmentTopicSummary> topicResults = new List<DevelopmentTopicSummary>();

    public ReflectionData reflectionData;
    public InterpretationData interpretationData;
    public BehaviorData behaviorData;
    public PrioritizationData prioritizationData;

    public AssesmentResponses managerResponses;
    public AssesmentResponses bossResponses;
}
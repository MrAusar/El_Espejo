using System;
using System.Collections.Generic;

[Serializable]
public class DevelopmentPlanExportData
{
    public string assessmentID;

    public List<DevelopmentPriorityExportRow> priorities =
        new List<DevelopmentPriorityExportRow>();
}

[Serializable]
public class DevelopmentPriorityExportRow
{
    public int position;
    public string topicID;
    public string topicTitle;
    public float managerAverage;
    public float bossAverage;
    public float requiredLevel;
}
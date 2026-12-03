using System;
using System.Collections.Generic;

[Serializable]
public class ExcelWorkbookData
{
    public string assessmentID;

    public List<ComparisonExportRow> summary =
        new List<ComparisonExportRow>();

    public List<AssessmentExportRow> managerRows =
        new List<AssessmentExportRow>();

    public List<AssessmentExportRow> bossRows =
        new List<AssessmentExportRow>();

    public DevelopmentAnalysisExportData analysis;

    public DevelopmentPlanExportData developmentPlan;
}
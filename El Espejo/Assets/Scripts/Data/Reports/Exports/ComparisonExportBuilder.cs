using System.Collections.Generic;
using static AssessmentManager_script;

public static class ComparisonExportBuilder
{
    public static List<ComparisonExportRow> BuildRows(
        List<TopicComparisonResult> comparisons)
    {
        List<ComparisonExportRow> rows =
            new List<ComparisonExportRow>();

        if (comparisons == null)
            return rows;

        foreach (TopicComparisonResult comparison in comparisons)
        {
            if (comparison == null)
                continue;

            ComparisonExportRow row =
                new ComparisonExportRow
                {
                    topicID = comparison.topicID,
                    topicTitle = comparison.topicTitle,

                    managerAverage = comparison.managerAverage,
                    bossAverage = comparison.bossAverage,
                    requiredLevel = comparison.requiredLevel,

                    managerDifference = comparison.managerDifference,
                    bossDifference = comparison.bossDifference,
                    perceptionDifference =
                        comparison.perceptionDifference,

                    perceptionAlignment =
                        comparison.perceptionAlignment.ToString(),

                    requiredLevelStatus =
                        comparison.requiredLevelStatus.ToString()
                };

            rows.Add(row);
        }

        return rows;
    }
}
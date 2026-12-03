using System.Collections.Generic;

public static class AssessmentExportBuilder
{
    public static List<AssessmentExportRow> BuildRows( AssesmentResponses assessment,AssesmentData assessmentData)
    {
        List<AssessmentExportRow> rows =new List<AssessmentExportRow>();

        if (assessment == null ||
            assessment.responses == null ||
            assessmentData == null ||
            assessmentData.topics == null)
        {
            return rows;
        }

        foreach (AssesmentTopic topic in assessmentData.topics)
        {
            if (topic == null || topic.question == null)
                continue;

            foreach (AssesmentQuestion question in topic.question)
            {
                if (question == null)
                    continue;

                QuestionResponses answer = assessment.responses.Find(response => response.questionID == question.id);

                if (answer == null)
                {

                    continue;
                }

                AssessmentExportRow row =new AssessmentExportRow
                    {
                        questionID = question.id,
                        topicID = topic.id,
                        topicTitle = topic.title,
                        questionText = question.text,
                        requiredLevel = topic.requiredLevel,
                        score = answer.score,
                        evidence = answer.evidence
                    };

                rows.Add(row);
            }
        }

        return rows;
    }
}
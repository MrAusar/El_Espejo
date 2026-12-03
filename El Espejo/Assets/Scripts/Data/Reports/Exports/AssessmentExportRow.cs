using System;

[System.Serializable]
public class AssessmentExportRow
{
    public string questionID;
    public string topicID;
    public string topicTitle;
    public string questionText;

    public float requiredLevel;
    public int score;
    public string evidence;
}
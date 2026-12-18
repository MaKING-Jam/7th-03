using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "ADMIT ONE/Guest Data")]
public class GuestData : ScriptableObject
{
    public enum GuestType { Human, Monster, Danger }
    public enum Decision { Admit, Capture, Reject, Left }

    public string id;
    public int day;
    public GuestType type;
    public string spriteName;
    public string ticketName;
    public string firstLine;
    public List<QuestionData> questions = new List<QuestionData>();
}

[Serializable]
public class QuestionData
{
    public string id;
    public string text;
    public string answer;
    public string requiredId;
}
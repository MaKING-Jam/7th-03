using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "ADMIT ONE/Guest Data")]
public class GuestData : ScriptableObject
{
    public enum GuestType { Human, Monster, Danger }

    // 심사 결과: 입장, 포획, 거절, 인내심 소진으로 떠남
    public enum Decision { Admit, Capture, Reject, Left }

    public string id;
    public int day;
    public GuestType type;
    public Sprite spriteName;
    public string ticketName; // 비어 있을 수 있음 (그림자 군주)
    public string firstLine;
    public List<QuestionData> questions = new List<QuestionData>();
}

// 손님의 정체: 인간, 일반 괴물, 위험 개체


[Serializable]
public class QuestionData
{
    public string id;
    public string text;
    public string answer;
    public string requiredId; // 먼저 물어봐야 하는 질문. 비어 있으면 처음부터 열림
}

using System;
using System.Collections.Generic;

// 손님의 정체: 인간, 일반 괴물, 위험 개체
public enum GuestType { Human, Monster, Danger }

// 심사 결과: 입장, 포획, 거절, 인내심 소진으로 떠남
public enum Decision { Admit, Capture, Reject, Left }

[Serializable]
public class QuestionData
{
    public string id;
    public string text;
    public string answer;
    public string requiredId; // 먼저 물어봐야 하는 질문. 비어 있으면 처음부터 열림
}

[Serializable]
public class GuestData
{
    public string id;
    public int day;
    public GuestType type;
    public string spriteName;
    public string ticketName; // 비어 있을 수 있음 (그림자 군주)
    public string firstLine;
    public List<QuestionData> questions = new List<QuestionData>();
}

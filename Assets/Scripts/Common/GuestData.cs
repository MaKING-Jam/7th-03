using System;
using System.Collections.Generic;

// 손님의 정체: 인간, 일반 괴물, 위험 개체
public enum GuestType { Human, Monster, Danger }

// 심사 결과: 입장, 포획, 거절, 인내심 소진으로 떠남
public enum Decision { Admit, Capture, Reject, Left }

// 손님 한 명
[Serializable]
public class GuestData
{
    public string id;
    public GuestType type;
    public string spriteName;
    public string ticketName;     // 비어 있을 수 있음 (그림자 군주)
    public string firstLine;      // 등장 첫 대사 (무료)
    public string monsterName;    // 괴물 이름. 인간이면 비움
    public string trueSpriteName; // 공연에서 공개할 본모습 이미지. 인간이면 비움
    public List<DialogueData> dialogues = new List<DialogueData>();

    // 이 손님의 답변. 해당 질문에 답이 없으면 null
    public string GetAnswer(string questionId)
    {
        DialogueData found = dialogues.Find(d => d.questionId == questionId);
        return found != null ? found.answer : null;
    }
}

// 손님 한 명이 질문 하나에 하는 답변
[Serializable]
public class DialogueData
{
    public string questionId;
    public string answer;
}

using System;
using System.Collections.Generic;
using UnityEngine;

// 손님 한 명. Project 창 우클릭 > Create > ADMIT ONE > Guest Data로 생성
[CreateAssetMenu(menuName = "ADMIT ONE/Guest Data")]
public class GuestData : ScriptableObject
{
    // 손님의 정체
    public enum GuestType { Human, Monster }

    // 심사 결과: 입장 허용, 포획, 입장 거부, 자발적 이탈
    public enum Decision { Admit, Capture, Reject, Left }

    // 정체 공개 방식: 공연에서 공개, 포획 직후 특수 연출로 공개
    public enum RevealType { Normal, Special }

    public string id;
    public bool isMaster; // Master is displayed by the tutorial scene.
    public GuestType type;
    public string guestName;      // 손님 이름. 시민은 직업
    public string monsterId;
    public string monsterKind;      // 괴물 종류. 인간이면 비움
    public string spriteName;     // 시민 외형 (괴물은 위장 외형)
    public string trueSpriteName; // 괴물 본모습. 인간이면 비움
    public string firstLine;      // 첫인사
    public string warningLine;    // 인내심 경고 대사
    public string exitLine;       // 이탈 대사
    public string revealLine;     // 특수 포획 때 정체를 드러내는 대사
    public string defaultAnswer;  // 준비된 답변이 없는 질문에 하는 대답
    public int minDay = 1;        // 이 날짜부터 등장
    public RevealType revealType;
    public List<DialogueData> dialogues = new List<DialogueData>();

    // 이 손님의 답변. 준비된 답이 없으면 기본 대답, 그것도 없으면 null
    public string GetAnswer(string questionId)
    {
        DialogueData found = dialogues.Find(d => d.questionId == questionId);
        if (found != null) return found.answer;
        return string.IsNullOrEmpty(defaultAnswer) ? null : defaultAnswer;
    }
}

// 손님 한 명이 질문 하나에 하는 답변. 질문 내용은 GameData.cs의 QuestionData에 있음
[Serializable]
public class DialogueData
{
    public string questionId;
    public string answer;
    public string clueType; // 기획 검수용. 게임에서는 쓰지 않음
}

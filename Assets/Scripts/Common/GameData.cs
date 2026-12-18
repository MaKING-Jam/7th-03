using System;
using System.Collections.Generic;

// 질문. 모든 손님이 같이 쓰고, 답변은 손님마다 DialogueData에 적음
[Serializable]
public class QuestionData
{
    public string id;
    public string text;
    public string requiredId; // 추가 질문이면 먼저 물어봐야 하는 질문 id. 공통 질문이면 비움
}

// 신문 기사. 하루에 여러 개 가능
[Serializable]
public class NewsData
{
    public string id;
    public int day;
    public string title;
    public string body;
}

// 하루 구성
[Serializable]
public class DayData
{
    public int day;
    public List<string> guestIds = new List<string>();
    public List<string> newQuestionIds = new List<string>(); // 이날 새로 열리는 공통 질문
}

// 숫자 조절용. 점수는 임시값이고 규칙이 정해지면 바꿈
[Serializable]
public class BalanceData
{
    public int startPatience = 5;
    public int warningPatience = 1; // 남은 인내심이 이 값이면 이탈 경고 (질문 4번)

    public int correctScore = 10;       // 맞게 판정
    public int monsterAdmitScore = -10; // 괴물이나 위험 개체를 입장시킴
    public int wrongCaptureScore = -10; // 인간이나 위험 개체를 포획함
    public int wrongRejectScore = 0;    // 인간이나 일반 괴물을 거절함
    public int leftScore = 0;           // 인내심 소진으로 떠남

    public List<GradeData> grades = new List<GradeData>();
}

// 등급 기준. 예: grade = "S", minScore = 90
[Serializable]
public class GradeData
{
    public string grade;
    public int minScore;
}

// 게임 데이터 전체
[Serializable]
public class GameData
{
    public List<GuestData> guests = new List<GuestData>();
    public List<QuestionData> questions = new List<QuestionData>();
    public List<DayData> days = new List<DayData>();
    public List<NewsData> news = new List<NewsData>();
    public BalanceData balance = new BalanceData();

    // 그날 나오는 손님 목록
    public List<GuestData> GetGuests(int day)
    {
        var result = new List<GuestData>();
        DayData dayData = days.Find(d => d.day == day);
        if (dayData == null) return result;

        foreach (string id in dayData.guestIds)
        {
            GuestData guest = guests.Find(g => g.id == id);
            if (guest != null) result.Add(guest);
            else UnityEngine.Debug.LogError($"{day}일차 손님 id를 찾을 수 없음: {id}");
        }
        return result;
    }

    // 지금 이 손님에게 보여줄 질문 목록
    // 공통 질문은 그날까지 열린 것, 추가 질문은 관련 질문을 이미 한 것만. 이미 물어본 질문은 빠짐
    public List<QuestionData> GetAvailableQuestions(int day, GuestData guest, ICollection<string> askedIds)
    {
        return questions.FindAll(q =>
        {
            if (askedIds.Contains(q.id) || guest.GetAnswer(q.id) == null) return false;
            if (!string.IsNullOrEmpty(q.requiredId)) return askedIds.Contains(q.requiredId);
            return days.Exists(d => d.day <= day && d.newQuestionIds.Contains(q.id));
        });
    }
}

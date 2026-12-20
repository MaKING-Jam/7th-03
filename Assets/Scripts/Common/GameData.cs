using System;
using System.Collections.Generic;

// 질문. 모든 손님이 같이 쓰고, 답변은 손님마다 DialogueData에 적음
[Serializable]
public class QuestionData
{
    public string id;
    public string text;
    public bool isDefault; // true면 처음부터 열림. false면 신문으로 열림
}

// 신문 기사
[Serializable]
public class NewsData
{
    public string id;
    public string title;           // 기사 제목
    public string articleText;
    public string guide;           // 오늘의 판별 지침에 들어갈 글. 없으면 비움
    public string unlockQuestionId; // 이 기사로 열리는 질문. 없으면 비움
    public string bonusMonsterId;   // 공연에 올리면 추가 점수를 주는 괴물. 없으면 비움
    public string category;        // Required: 괴물 단서 기사, Bonus: 랜덤 기사
    public string targetMonsterId; // 단서가 가리키는 괴물. 없으면 비움
}

// 하루 구성
[Serializable]
public class DayData
{
    public int day;
    public int monsterCount;
    public int citizenCount;
    public int requiredNewsPerMonster = 1;
    public string featuredNewsId; // 다섯 번째 질문과 고정 손님을 결정하는 기사
    public List<string> guestIds = new List<string>();
    public List<string> requiredNewsIds = new List<string>(); // 반드시 나오는 기사
    public List<string> newsPool = new List<string>();        // 랜덤으로 뽑을 기사 후보
    public int randomNewsCount = 1; // 후보에서 뽑을 기사 수
    public int questionCost; // 그날 질문 한 번에 깎이는 인내심(%). 0이면 Balance.csv 값을 씀
}

// 숫자 조절용. 실제 값은 Balance.csv에서 읽음
[Serializable]
public class BalanceData
{
    // 인내심 (단위: %)
    public float startPatience = 100f;
    public float timeDecay = 0.5f;        // 1초마다 감소
    public float questionCost = 10f;      // 질문 1회마다 감소
    public float warningThreshold = 20f;  // 이 값 이하면 경고

    // 점수. Balance.csv가 비어 있을 때 씀. 괴물을 입장시키면 점수와 상관없이 배드엔딩
    public int humanAdmitScore = 10;
    public int monsterCaptureScore = 20;
    public int newsBonusScore = 10;         // 신문에 나온 괴물을 공연에 올리면 포획 점수에 더함 (20 + 10 = 30)
    public int humanRejectScore = 0;
    public int humanCaptureScore = -20;
    public int monsterRejectScore = 0;
    public int clapScore = 2;        // 공연 중 흰 장갑을 누를 때마다
    public int rainbowClapScore = 5; // 무지개 장갑
    public int leftScore = -10;              // 인내심 고갈

    // 3일 동안 모은 총 박수로 정하는 최종 등급. 만점은 411점(심사 330 + 박수 81)이고, F는 배드엔딩
    public List<GradeData> grades = new List<GradeData>
    {
        new GradeData { grade = "S", minScore = 411 },
        new GradeData { grade = "A", minScore = 330 },
        new GradeData { grade = "B", minScore = 240 },
        new GradeData { grade = "C", minScore = 180 },
        new GradeData { grade = "F", minScore = 0 }
    };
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
    // unlockedIds: 신문으로 열린 질문, askedIds: 이 손님에게 이미 한 질문
    public List<QuestionData> GetAvailableQuestions(GuestData guest, ICollection<string> unlockedIds, ICollection<string> askedIds)
    {
        return questions.FindAll(q =>
            (q.isDefault || unlockedIds.Contains(q.id))
            && !askedIds.Contains(q.id)
            && guest.GetAnswer(q.id) != null);
    }
}

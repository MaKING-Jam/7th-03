using System.Collections.Generic;
using UnityEngine;

// 테스트용 임시 데이터. 실제 시트가 들어오면 지움
public static class SampleData
{
    public static GameData Create()
    {
        var data = new GameData();

        data.questions.Add(new QuestionData { id = "Q001", text = "어떻게 이곳까지 오셨나요?", isDefault = true });
        data.questions.Add(new QuestionData { id = "Q003", text = "쉬는 날에는 주로 무엇을 하시나요?", isDefault = true });
        data.questions.Add(new QuestionData { id = "Q005", text = "최근에 몸이 아프거나 다친 적이 있으신가요?" });
        data.questions.Add(new QuestionData { id = "Q007", text = "비 오는 날에는 주로 무엇을 하시나요?" });

        GuestData human = ScriptableObject.CreateInstance<GuestData>();
        human.id = "sample_human";
        human.type = GuestData.GuestType.Human;
        human.ticketName = "임시 손님";
        human.firstLine = "안녕하세요. 공연 보러 왔어요.";
        human.warningLine = "저기, 아직 멀었나요?";
        human.exitLine = "됐어요. 그냥 갈게요.";
        human.dialogues = new List<DialogueData>
        {
            new DialogueData { questionId = "Q001", answer = "마차를 타고 왔어요." },
            new DialogueData { questionId = "Q003", answer = "강가에서 낚시를 해요." },
            new DialogueData { questionId = "Q005", answer = "지난주에 감기를 앓았어요." },
            new DialogueData { questionId = "Q007", answer = "집에서 책을 읽어요." }
        };
        data.guests.Add(human);

        GuestData harry = ScriptableObject.CreateInstance<GuestData>();
        harry.id = "sample_harry";
        harry.type = GuestData.GuestType.Monster;
        harry.monsterId = "harry";
        harry.ticketName = "해리";
        harry.firstLine = "아, 안녕하세요... 입장권 여기 있어요.";
        harry.warningLine = "저, 이제 들어가도 될까요...?";
        harry.exitLine = "죄송해요. 돌아갈게요.";
        harry.dialogues = new List<DialogueData>
        {
            new DialogueData { questionId = "Q001", answer = "걸어서 왔어요. 다리는 멀쩡해요." },
            new DialogueData { questionId = "Q003", answer = "가만히 앉아서 기다려요." },
            new DialogueData { questionId = "Q005", answer = "손가락이 빠졌는데 다시 끼웠어요." },
            new DialogueData { questionId = "Q007", answer = "몸이 눅눅해져서 가만히 있어요." }
        };
        data.guests.Add(harry);

        data.news.Add(new NewsData
        {
            id = "N001",
            title = "손을 다시 끼우는 소년, 골목에서 목격돼",
            articleText = "망가진 몸을 스스로 다시 조립하는 인형이 목격되었다. 목격자는 소년이 떨어진 손가락을 주워 아무렇지 않게 끼웠다고 전했다. 겉모습은 평범한 시민과 다르지 않아 주의가 필요하다.",
            guide = "다친 곳을 치료가 아니라 수리한 것처럼 말하는 손님을 의심할 것.",
            unlockQuestionId = "Q005",
            bonusMonsterId = "harry"
        });
        data.news.Add(new NewsData { id = "N002", title = "비 오는 날마다 피어오르는 증기", articleText = "비가 오는 날이면 골목마다 수상한 증기가 피어오른다는 신고가 이어지고 있다.", guide = "물이나 비를 지나치게 꺼리는 손님을 의심할 것.", unlockQuestionId = "Q007" });
        data.news.Add(new NewsData { id = "N003", title = "임시 제목 1", articleText = "임시 랜덤 기사 1" });
        data.news.Add(new NewsData { id = "N004", title = "임시 제목 2", articleText = "임시 랜덤 기사 2" });

        data.days.Add(new DayData
        {
            day = 1,
            guestIds = new List<string> { "sample_human", "sample_harry" },
            requiredNewsIds = new List<string> { "N001" }
        });
        data.days.Add(new DayData
        {
            day = 2,
            guestIds = new List<string> { "sample_human", "sample_harry" },
            requiredNewsIds = new List<string> { "N002" },
            newsPool = new List<string> { "N003", "N004" }
        });

        return data;
    }
}

using System.Collections.Generic;

// 테스트용 임시 데이터. 실제 시트가 들어오면 지움
public static class SampleData
{
    public static GameData Create()
    {
        var data = new GameData();

        data.questions.Add(new QuestionData { id = "q_name", text = "이름이 무엇인가요?" });
        data.questions.Add(new QuestionData { id = "q_from", text = "어디에서 오셨나요?" });
        data.questions.Add(new QuestionData { id = "q_from_more", text = "그곳은 어떤 곳인가요?", requiredId = "q_from" });

        data.guests.Add(new GuestData
        {
            id = "sample_human",
            type = GuestType.Human,
            ticketName = "임시 손님",
            firstLine = "안녕하세요. 공연 보러 왔어요.",
            dialogues = new List<DialogueData>
            {
                new DialogueData { questionId = "q_name", answer = "티켓에 적힌 그대로예요." },
                new DialogueData { questionId = "q_from", answer = "옆 마을에서 왔어요." },
                new DialogueData { questionId = "q_from_more", answer = "강이 흐르는 조용한 마을이에요." }
            }
        });

        data.guests.Add(new GuestData
        {
            id = "sample_mimic",
            type = GuestType.Monster,
            ticketName = "임시 괴물",
            firstLine = "공연... 보러 왔어요.",
            monsterName = "흉내쟁이",
            dialogues = new List<DialogueData>
            {
                new DialogueData { questionId = "q_name", answer = "이름이 무엇인가요?" },
                new DialogueData { questionId = "q_from", answer = "어디에서 오셨나요?" }
            }
        });

        data.days.Add(new DayData
        {
            day = 1,
            guestIds = new List<string> { "sample_human", "sample_mimic" },
            newQuestionIds = new List<string> { "q_name", "q_from" }
        });

        data.news.Add(new NewsData { id = "news_1", day = 1, title = "임시 기사", body = "말을 그대로 따라 하는 손님을 조심하세요." });

        return data;
    }
}

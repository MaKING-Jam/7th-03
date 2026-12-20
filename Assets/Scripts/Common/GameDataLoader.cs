using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

// Resources/CSV의 CSV를 읽어서 GameData로 만듦
// 내용은 CSV만 바꾸면 되고, 첫 줄의 칸 이름과 파일 이름은 바꾸면 안 됨
// 괴물과 시민을 랜덤으로 뽑으므로 새 게임을 시작할 때마다 한 번 불러야 함
public static class GameDataLoader
{
    private const string Folder = "CSV/";

    public static GameData Load()
    {
        var data = new GameData { balance = LoadBalance() };

        foreach (Row row in Read("Questions"))
            data.questions.Add(new QuestionData
            {
                id = row.Get("QuestionID"),
                text = row.Get("Text"),
                isDefault = row.Get("IsDefault").ToUpperInvariant() == "TRUE"
            });

        data.guests.AddRange(LoadGuests());

        foreach (Row row in Read("Newspapers")) data.news.Add(CreateNews(row, data));
        foreach (Row row in Read("Days")) data.days.Add(CreateDay(row, data));
        return data;
    }

    // 튜토리얼 대사. Action은 Next, WaitClick, WaitClose, End
    public static List<TutorialLine> LoadTutorial()
    {
        var lines = new List<TutorialLine>();
        foreach (Row row in Read("TutorialDialogue"))
        {
            string actionName = row.Get("Action");
            if (!Enum.TryParse(actionName, out TutorialAction action)) Debug.LogError($"TutorialDialogue: 모르는 Action: {actionName}");
            lines.Add(new TutorialLine
            {
                id = row.Get("ID"),
                text = row.Get("Dialogue"),
                expression = row.Get("Expression"),
                action = action,
                target = row.Get("Target"),
                eventName = row.Get("Event")
            });
        }
        return lines;
    }

    // 최종 등급이나 실패 이유(MonsterAdmitted, NoAudience, NoPerformer)마다 마스터가 하는 말
    public static string LoadResultComment(string grade)
    {
        foreach (Row row in Read("Result"))
            if (row.Get("Grade") == grade) return row.Get("Comment");
        return "";
    }

    // 실패 이유에 맞는 뉴스
    public static FailNews LoadFailNews(FailReason reason)
    {
        foreach (Row row in Read("FailNews"))
        {
            if (row.Get("FailReason") != reason.ToString()) continue;
            return new FailNews
            {
                headline = row.Get("Headline"),
                article = row.Get("Article"),
                masterWords = row.Get("MasterWords")
            };
        }
        Debug.LogError($"FailNews: {reason} 뉴스를 찾을 수 없음");
        return new FailNews();
    }

    // 백스테이지 카드에 들어갈 말과 그림 높이
    public static List<BackstageLine> LoadBackstageLines()
    {
        var lines = new List<BackstageLine>();
        foreach (Row row in Read("Backstage"))
            lines.Add(new BackstageLine
            {
                monsterId = row.Get("MonsterID"),
                line = row.Get("Line"),
                pickedLine = row.Get("PickedLine"),
                height = row.GetInt("Height", 470),
                moveDown = row.GetInt("MoveDown", 0)
            });
        return lines;
    }

    // CSV에서 GuestData와 질문별 답변을 읽음
    public static List<GuestData> LoadGuests()
    {
        var guests = new List<GuestData>();
        var questionIds = new HashSet<string>();
        foreach (Row row in Read("Questions")) questionIds.Add(row.Get("QuestionID"));
        foreach (Row row in Read("Guests")) guests.Add(CreateGuest(row));
        foreach (Row row in Read("Dialogues"))
        {
            GuestData guest = guests.Find(g => g.id == row.Get("GuestID"));
            if (guest == null) Debug.LogError($"Dialogues: 손님 id를 찾을 수 없음: {row.Get("GuestID")}");
            else if (!questionIds.Contains(row.Get("QuestionID"))) Debug.LogError($"Dialogues: 질문 id를 찾을 수 없음: {row.Get("QuestionID")}");
            else guest.dialogues.Add(new DialogueData { questionId = row.Get("QuestionID"), answer = row.Get("Answer"), clueType = row.Get("ClueType") });
        }
        // 새 괴물은 별도 대사 CSV가 준비될 때까지 기존 대사를 사용한다.
        CopyDialogueTemplate(guests, "G_MARGO", "G_PENESIA");
        CopyDialogueTemplate(guests, "G_JACK", "G_HARRY");
        CopyDialogueTemplate(guests, "G_ROSALIN", "G_FLINT");
        return guests;
    }

    private static void CopyDialogueTemplate(List<GuestData> guests, string targetId, string sourceId)
    {
        GuestData target = guests.Find(g => g.id == targetId);
        GuestData source = guests.Find(g => g.id == sourceId);
        if (target == null || source == null) return;
        foreach (DialogueData line in source.dialogues)
        {
            if (target.dialogues.Exists(d => d.questionId == line.questionId)) continue;
            target.dialogues.Add(new DialogueData { questionId = line.questionId, answer = line.answer, clueType = line.clueType });
        }
    }

    private static GuestData CreateGuest(Row row)
    {
        GuestData guest = ScriptableObject.CreateInstance<GuestData>();
        guest.name = row.Get("GuestID");
        guest.id = row.Get("GuestID");
        guest.type = row.Get("Truth") == "Monster" ? GuestData.GuestType.Monster : GuestData.GuestType.Human;
        guest.guestName = row.Get("Name");
        guest.monsterId = row.Get("MonsterID");
        guest.monsterKind = row.Get("MonsterKind");
        guest.minDay = row.GetInt("MinDay", 1);
        guest.spriteName = row.Get("DisguiseSpriteID");
        guest.trueSpriteName = row.Get("TrueSpriteID");
        guest.revealType = row.Get("RevealType") == "Special" ? GuestData.RevealType.Special : GuestData.RevealType.Normal;
        guest.firstLine = row.Get("Intro");
        guest.warningLine = row.Get("Warning");
        guest.exitLine = row.Get("Exit");
        guest.revealLine = row.Get("RevealLine");
        guest.defaultAnswer = row.Get("DefaultAnswer");
        return guest;
    }

    private static NewsData CreateNews(Row row, GameData data)
    {
        var news = new NewsData
        {
            id = row.Get("NewsID"),
            category = row.Get("Category"),
            targetMonsterId = row.Get("TargetMonsterID"),
            title = row.Get("Headline"),
            articleText = row.Get("ArticleText"),
            unlockQuestionId = row.Get("UnlockQuestionID"),
            bonusMonsterId = row.Get("BonusMonsterID"),
            guide = row.Get("Guide") // 아직 CSV에 없는 칸. 추가하면 자동으로 읽음
        };
        if (news.unlockQuestionId == "") return news;

        QuestionData question = data.questions.Find(q => q.id == news.unlockQuestionId);
        if (question == null) Debug.LogError($"Newspapers: 질문 id를 찾을 수 없음: {news.unlockQuestionId}");
        else if (news.guide == "") news.guide = $"수상한 손님에게 이렇게 물어볼 것.\n“{question.text}”";
        return news;
    }

    // 그날의 괴물과 시민을 정해진 수만큼 겹치지 않게 뽑고, 뽑힌 괴물의 기사를 필수 기사로 넣음
    private static DayData CreateDay(Row row, GameData data)
    {
        return new DayData
        {
            day = row.GetInt("DayID", 0),
            monsterCount = row.GetInt("MonsterCount", 0),
            citizenCount = row.GetInt("CitizenCount", 0),
            requiredNewsPerMonster = row.GetInt("RequiredNewsPerMonster", 1),
            randomNewsCount = row.GetInt("BonusNewsCount", 1),
            questionCost = row.GetInt("QuestionCost", 0)
        };
    }

    // 아침마다 실제 포획 기록을 반영해 손님과 기사를 고른다.
    public static void PrepareDay(GameData data, DayData day, ICollection<string> captured, ICollection<string> unlockedQuestions)
    {
        if (day.monsterCount <= 0 && day.citizenCount <= 0) return;
        day.guestIds.Clear();
        day.requiredNewsIds.Clear();
        day.newsPool.Clear();
        day.featuredNewsId = null;

        var available = data.guests.FindAll(g => g.type == GuestData.GuestType.Monster
            && g.minDay <= day.day && !captured.Contains(g.monsterId));
        var articles = data.news.FindAll(n => n.category == "Required" && IsInterviewNews(n)
            && available.Exists(g => g.monsterId == n.targetMonsterId)
            && (unlockedQuestions == null || !unlockedQuestions.Contains(n.unlockQuestionId)));
        var monsters = new List<GuestData>();
        if (day.monsterCount > 0 && articles.Count > 0)
        {
            NewsData featured = articles[UnityEngine.Random.Range(0, articles.Count)];
            GuestData fixedGuest = available.Find(g => g.monsterId == featured.targetMonsterId);
            monsters.Add(fixedGuest);
            day.featuredNewsId = featured.id;
            day.requiredNewsIds.Add(featured.id);
        }
        else if (day.monsterCount > 0)
            Debug.LogError($"{day.day}일차: 출연 가능한 괴물의 단서 기사가 없습니다.");

        // 별도 기사가 없는 괴물을 우선 뽑아 이후 날짜의 단서 기사 대상을 남긴다.
        var others = available.FindAll(g => !monsters.Contains(g));
        var withoutArticle = others.FindAll(g => !data.news.Exists(n =>
            n.category == "Required" && IsInterviewNews(n) && n.targetMonsterId == g.monsterId));
        monsters.AddRange(PickRandom(withoutArticle, day.monsterCount - monsters.Count));
        others.RemoveAll(g => monsters.Contains(g));
        monsters.AddRange(PickRandom(others, day.monsterCount - monsters.Count));
        if (monsters.Count < day.monsterCount)
            Debug.LogError($"{day.day}일차 괴물 부족: {monsters.Count}/{day.monsterCount}");

        var humans = PickCitizens(data, day.day, day.citizenCount, monsters);
        foreach (GuestData guest in monsters) day.guestIds.Add(guest.id);
        foreach (GuestData guest in humans) day.guestIds.Add(guest.id);
        foreach (GuestData monster in monsters)
        {
            if (day.featuredNewsId != null && data.news.Exists(n =>
                n.id == day.featuredNewsId && n.targetMonsterId == monster.monsterId)) continue;
            var matching = data.news.FindAll(n => n.category == "Required" && n.targetMonsterId == monster.monsterId);
            foreach (NewsData news in PickRandom(matching, day.requiredNewsPerMonster))
                if (!day.requiredNewsIds.Contains(news.id)) day.requiredNewsIds.Add(news.id);
        }
        foreach (NewsData news in data.news)
            if (news.category == "Bonus") day.newsPool.Add(news.id);
    }

    private static bool IsInterviewNews(NewsData news)
    {
        return !string.IsNullOrEmpty(news.unlockQuestionId);
    }

    // 괴물은 짝 시민의 얼굴로 변장하므로, 오늘 나오는 괴물과 얼굴이 같은 시민은 빼고 뽑음. 모자랄 때만 그 시민도 씀
    // 전날 나온 시민은 일부러 피하지 않음. 피하면 "어제 본 얼굴은 괴물"이라는 힌트가 됨
    private static List<GuestData> PickCitizens(GameData data, int day, int count, List<GuestData> monsters)
    {
        List<GuestData> candidates = data.guests.FindAll(g => g.type == GuestData.GuestType.Human && g.minDay <= day);
        if (candidates.Count < count) Debug.LogError($"{day}일차: 뽑을 시민이 부족함 ({count}명 필요, {candidates.Count}명 있음)");

        List<GuestData> sameFace = candidates.FindAll(g => monsters.Exists(m => m.spriteName == g.spriteName));
        candidates.RemoveAll(g => sameFace.Contains(g));
        List<GuestData> citizens = PickRandom(candidates, count);
        citizens.AddRange(PickRandom(sameFace, count - citizens.Count));
        return citizens;
    }

    private static List<T> PickRandom<T>(List<T> source, int count)
    {
        var pool = new List<T>(source);
        var result = new List<T>();
        while (pool.Count > 0 && result.Count < count)
        {
            int index = UnityEngine.Random.Range(0, pool.Count);
            result.Add(pool[index]);
            pool.RemoveAt(index);
        }
        return result;
    }

    // 빈칸은 BalanceData의 임시값을 그대로 씀. 감점은 양수로 적어도 음수로 바꿈
    private static BalanceData LoadBalance()
    {
        var balance = new BalanceData();
        foreach (Row row in Read("Balance"))
        {
            string value = row.Get("Value");
            if (value == "") continue;

            string key = row.Get("Key");
            if (key == "GradeThresholds")
            {
                SetGrades(balance, value);
                continue;
            }

            if (!float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float number))
            {
                Debug.LogError($"Balance: {key}의 값이 숫자가 아님: {value}");
                continue;
            }

            int score = Mathf.RoundToInt(number);
            switch (key)
            {
                case "PatienceStart": balance.startPatience = number; break;
                case "TimeDecayPerSec": balance.timeDecay = number; break;
                case "QuestionCost": balance.questionCost = number; break;
                case "WarningThreshold": balance.warningThreshold = number; break;
                case "ScoreAudience": balance.humanAdmitScore = score; break;
                case "ScorePerformer": balance.monsterCaptureScore = score; break;
                case "ScoreClap": balance.clapScore = score; break;
                case "ScoreRainbowClap": balance.rainbowClapScore = score; break;
                case "ScoreNewsBonus": balance.newsBonusScore = score; break;
                case "PenaltyWrongCapture": balance.humanCaptureScore = -Math.Abs(score); break;
                case "PenaltyHumanReject": balance.humanRejectScore = -Math.Abs(score); break;
                case "PenaltyLeave": balance.leftScore = -Math.Abs(score); break;
                default: Debug.LogWarning($"Balance: 모르는 항목이라 건너뜀: {key}"); break;
            }
        }
        return balance;
    }

    // 낮은 등급부터 ; 로 구분한 기준 점수 5개. 예: 0;165;220;300;381
    private static void SetGrades(BalanceData balance, string value)
    {
        string[] names = { "F", "C", "B", "A", "S" };
        string[] parts = value.Split(';');
        var grades = new List<GradeData>();
        foreach (string part in parts)
            if (int.TryParse(part.Trim(), out int score) && grades.Count < names.Length)
                grades.Add(new GradeData { grade = names[grades.Count], minScore = score });

        if (parts.Length == names.Length && grades.Count == names.Length) balance.grades = grades;
        else Debug.LogWarning($"Balance: 등급 기준은 F, C, B, A, S 순서로 숫자 5개여야 함. 임시값을 사용함: {value}");
    }

    private static List<Row> Read(string fileName)
    {
        var asset = Resources.Load<TextAsset>(Folder + fileName);
        if (asset == null)
        {
            Debug.LogError($"CSV 파일을 찾을 수 없음: Resources/{Folder}{fileName}.csv");
            return new List<Row>();
        }
        return ParseRows(asset.text);
    }

    private static List<Row> ParseRows(string text)
    {
        var rows = new List<Row>();
        List<List<string>> lines = ParseCsv(text.TrimStart('\uFEFF'));
        if (lines.Count == 0) return rows;

        for (int i = 1; i < lines.Count; i++)
        {
            var row = new Row();
            bool hasValue = false;
            for (int c = 0; c < lines[0].Count; c++)
            {
                string value = c < lines[i].Count ? lines[i][c].Trim() : "";
                row.values[lines[0][c].Trim()] = value;
                if (value != "") hasValue = true;
            }
            if (hasValue) rows.Add(row);
        }
        return rows;
    }

    // 따옴표로 묶인 칸 안의 쉼표, 줄바꿈, 겹따옴표까지 처리
    private static List<List<string>> ParseCsv(string text)
    {
        var lines = new List<List<string>>();
        var line = new List<string>();
        var cell = new StringBuilder();
        bool inQuotes = false;

        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (inQuotes)
            {
                if (c != '"') cell.Append(c);
                else if (i + 1 < text.Length && text[i + 1] == '"') { cell.Append('"'); i++; }
                else inQuotes = false;
            }
            else if (c == '"') inQuotes = true;
            else if (c == ',') { line.Add(cell.ToString()); cell.Clear(); }
            else if (c == '\n') { line.Add(cell.ToString()); cell.Clear(); lines.Add(line); line = new List<string>(); }
            else if (c != '\r') cell.Append(c);
        }
        if (cell.Length > 0 || line.Count > 0) { line.Add(cell.ToString()); lines.Add(line); }
        return lines;
    }

    private class Row
    {
        public readonly Dictionary<string, string> values = new Dictionary<string, string>();

        public string Get(string column)
        {
            return values.TryGetValue(column, out string value) ? value : "";
        }

        public int GetInt(string column, int defaultValue)
        {
            return int.TryParse(Get(column), out int number) ? number : defaultValue;
        }
    }
}

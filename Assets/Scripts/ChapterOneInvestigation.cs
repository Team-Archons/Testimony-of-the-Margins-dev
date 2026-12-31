using System.Collections.Generic;

public sealed class ChapterOneInvestigation
{
    public enum Question { None, Two, Voluntary, Together }

    public const string Concealment = "보호망은 세 번째 생활자를 숨겼다. 남은 흔적은 급히 치우다 생긴 불완전한 은폐다.";
    public const string Exposure = "조사 순서를 예상한 노출";
    public const string Realization = "에밀  「누군가 내가 이 순서로 볼 것을 계산했다」";

    private readonly ClueJournal journal;
    private readonly HashSet<string> signals = new HashSet<string>();
    private int traces;

    public string Hypothesis { get; private set; }
    public bool Erased { get; private set; }
    public bool Connected { get; private set; }
    public bool CanAsk => signals.Count > 0 && !Erased && !Connected;
    public Question FirstQuestion { get; private set; }
    public bool OfficeOpen { get; private set; }

    public bool ChooseQuestion(Question question)
    {
        if (FirstQuestion != Question.None || question == Question.None)
            return false;

        FirstQuestion = question;
        OfficeOpen = question == Question.Voluntary;
        return true;
    }

    public void LeaveOffice()
    {
        OfficeOpen = false;
    }

    public ChapterOneInvestigation(ClueJournal journal)
    {
        this.journal = journal;
    }

    public bool RecordTrace(string id, string source, string observation)
    {
        if (!journal.Record(id, source, observation))
            return false;

        traces++;
        if (traces == 3 && !Connected)
            Hypothesis = Concealment;
        return true;
    }

    public bool RecordSignal(string id, string source, string observation)
    {
        if (Erased || !journal.Record(id, source, observation))
            return false;

        signals.Add(id);
        return true;
    }

    public bool AskYana()
    {
        if (!CanAsk)
            return false;

        Erased = true;
        return true;
    }

    public bool Connect(string first, string second, out bool replaced)
    {
        replaced = false;
        if (Erased || Connected || first == second || !signals.Contains(first) || !signals.Contains(second))
            return false;

        replaced = Hypothesis == Concealment;
        Connected = true;
        Hypothesis = Exposure;
        return true;
    }
}

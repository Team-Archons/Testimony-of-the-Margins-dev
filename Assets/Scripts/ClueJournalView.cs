using System.Collections.Generic;
using System.Text;

// 입력 장치나 챕터의 판정 규칙에 의존하지 않는 수첩 표시 상태.
public sealed class ClueJournalView
{
    private readonly IReadOnlyList<ClueJournal.Clue> records;
    private int cursor;
    private string firstId;

    public bool HasFirstSelection => firstId != null;
    public bool IsEmpty => records.Count == 0;

    public ClueJournalView(ClueJournal journal)
    {
        records = journal.Records;
    }

    public void Reset()
    {
        cursor = 0;
        firstId = null;
    }

    public void Move(int step)
    {
        if (!IsEmpty)
            cursor = (cursor + step + records.Count) % records.Count;
    }

    public bool Select(out string first, out string second)
    {
        first = firstId;
        second = null;
        if (IsEmpty)
            return false;

        string id = records[cursor].Id;
        if (first == null)
        {
            firstId = id;
            return false;
        }

        second = id;
        firstId = null;
        return true;
    }

    public string FormatSelection() => Format(records, cursor, firstId);

    public static string Format(IReadOnlyList<ClueJournal.Clue> records, int cursor = -1, string firstId = null)
    {
        if (records.Count == 0)
            return "아직 기록한 단서가 없다.";

        var text = new StringBuilder();
        for (int i = 0; i < records.Count; i++)
        {
            if (i > 0)
                text.Append('\n');

            var record = records[i];
            if (cursor < 0)
                text.Append("• ");
            else
            {
                text.Append(i == cursor ? "▶ " : "   ");
                text.Append(record.Id == firstId ? "● " : "   ");
            }
            text.Append(record.Source).Append(cursor < 0 ? ": " : "  /  ").Append(record.Observation);
        }
        return text.ToString();
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

public class ClueJournal : MonoBehaviour
{
    public sealed class Clue
    {
        public string Id { get; }
        public string Source { get; }
        public string Observation { get; }

        internal Clue(string id, string source, string observation)
        {
            Id = id;
            Source = source;
            Observation = observation;
        }
    }

    [SerializeField] private TalkManager talkManager;
    [SerializeField] private string firstClueId;
    [SerializeField] private string secondClueId;
    [TextArea(2, 4)]
    [SerializeField] private string hypothesisText = "두 흔적은 한 사람의 생활을 가리킨다.";
    [TextArea(2, 4)]
    [SerializeField] private string counterevidenceText = "두 표식이 같은 간격으로 반복된다. 누군가 조사자가 볼 것을 예상해 남겼을 수 있다.";

    private readonly List<Clue> clues = new List<Clue>();
    private readonly HashSet<string> ids = new HashSet<string>();
    private IReadOnlyList<Clue> records;

    public IReadOnlyList<Clue> Records => records ??= clues.AsReadOnly();
    public event Action CluesChanged;
    public bool HasHypothesis => HasClue(firstClueId) && HasClue(secondClueId);

    private void Awake()
    {
        if (talkManager == null)
            talkManager = FindFirstObjectByType<TalkManager>();
    }

    public bool Record(string id, string title, string observation)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            Debug.LogError("A clue needs a stable, non-empty ID.", this);
            return false;
        }

        if (!ids.Add(id))
            return false;

        clues.Add(new Clue(id, title, observation));
        CluesChanged?.Invoke();

        return true;
    }

    public bool HasClue(string id) => ids.Contains(id);

    public string GetJournalText()
    {
        string text = ClueJournalView.Format(Records);
        return HasHypothesis ? $"{text}\n\n가설: {hypothesisText}" : text;
    }

    public bool TryConnectCounterevidence(string firstId, string secondId)
    {
        if (!HasClue(firstId) || !HasClue(secondId) || firstId == secondId)
            return false;

        if (talkManager != null)
            talkManager.BringDialogue(new[] { counterevidenceText });
        return true;
    }
}

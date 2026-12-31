using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using FirstQuestion = ChapterOneInvestigation.Question;

[RequireComponent(typeof(PlayerController), typeof(ClueJournal))]
public sealed class ChapterOnePrototype : MonoBehaviour
{
    [SerializeField] private Font font;

    private const int Yana = 5;
    private const int Exit = 6;
    private const int Hall = 7;
    private const int Office = 8;
    private const int CoatRack = 2;
    private const int ServingShelf = 3;
    private const string Claim = "「둘은 함께, 자진해서 떠났습니다.」";
    private static readonly string[] Words = { "둘", "자진", "함께" };
    private const string Marks = "같은 간격으로 짧은 선 세 개가 그어져 있다.";
    private static readonly string[] Sources =
    {
        "공동 부엌 · 그릇", "하숙방 · 교대 침상", "하숙방 · 옷걸이",
        "공동 부엌 · 배급 선반", "제재소 · 반납대", "야나", "낮 조사 종료",
        "모렌 마을 회관", "제재소 · 사무실"
    };
    private static readonly string[] Traces =
    {
        "세 번째 그릇의 오른손이 닿는 쪽만 닳아 있다.",
        "교대 침상에 서로 다른 시간에 눌린 자국이 남았다.",
        "젖은 외투 자국이 세 높이에 걸쳐 번져 있다.",
        "배급은 두 몫이다. 선반 아래에서 세 사람분의 음식 냄새가 난다.",
        "등록명은 둘이다. 공구를 걸던 자리는 세 번째 못까지 이어진다."
    };
    private static readonly string[] Details = { "그릇 밑면", "침상 바깥 솔기", null, null, "세 번째 빈 못" };
    private static readonly Vector2[] Positions =
    {
        new Vector2(0, 1.6f), new Vector2(-5.3f, 1.6f), new Vector2(-5.3f, -1.6f),
        new Vector2(0, -1.6f), new Vector2(5.3f, 1.6f), new Vector2(5.3f, -1.6f), new Vector2(0, -3.2f),
        Vector2.zero, new Vector2(5.3f, 0)
    };

    private enum Mode { Walk, Welcome, Choose, ConfirmWord, Read, Detail, Question, Journal, Confirm, Closing, End }
    private Mode mode;
    private PlayerController player;
    private ClueJournalView journalView;
    private ChapterOneInvestigation investigation;
    private int site;
    private int word = -1;
    private string QuestionLine => "에밀   「‘" + Words[word] + "’" + (word == 2 ? "라고" : "이라고") + " 하셨죠?」";
    private bool visitedOffice;
    private Text officeLabel;
    private bool waitForRelease;
    private Text prompt, heading, body, footer;
    private GameObject map;
    private RectTransform avatar, panel;

    private static readonly Color Ink = new Color32(22, 35, 43, 255);
    private static readonly Color Paper = new Color32(245, 236, 207, 255);
    private static readonly Color Gold = new Color32(245, 192, 103, 255);

    private void Start()
    {
        player = GetComponent<PlayerController>();
        var journal = GetComponent<ClueJournal>();
        journalView = new ClueJournalView(journal);
        investigation = new ChapterOneInvestigation(journal);
        CreateMap();
        Show(Mode.Welcome, "모렌 마을 회관   /   오전",
            "예고보다 일찍 도착한 에밀 앞에 새로 베낀 근무표와 따뜻한 식사가 놓였다.\n\n" +
            "주민들은 한 사람씩 같은 말을 되풀이했다.\n\n" + Claim, "F  첫 질문 고르기");
    }

    private void CreateMap()
    {
        var canvas = new GameObject("Day", typeof(Canvas), typeof(CanvasScaler));
        canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1600, 900);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        Block(canvas.transform, Vector2.zero, 4000, 4000, Ink);
        var root = Rect(canvas.transform, Vector2.zero, 1600, 900);
        map = root.gameObject;
        string[] rooms = { "버드나무 하숙방", "마을 회관 · 공동 부엌", "제재소" };
        for (int i = 0; i < rooms.Length; i++)
        {
            float x = (i - 1) * 530;
            Block(root, new Vector2(x, 0), 512, 720, new Color32(52, 74, 77, 255));
            Label(root, new Vector2(x, 310), 490, 66, 34, rooms[i], Gold);
        }

        for (int i = 0; i < Positions.Length; i++)
        {
            var target = new GameObject(Sources[i]);
            target.transform.position = Positions[i];
            var trigger = target.AddComponent<CircleCollider2D>();
            trigger.isTrigger = true;
            trigger.radius = 1.05f;
            var item = target.AddComponent<ChapterOneSite>();
            item.owner = this;
            item.index = i;
            var pos = Positions[i] * 100;
            Block(root, pos, 240, 72, i == Yana ? new Color32(100, 71, 56, 255) : Ink);
            var label = Label(root, pos, 240, 70, 26, Sources[i].Split('·')[^1].Trim(), Paper);
            if (i == Office)
                officeLabel = label;
        }
        Wall(new Vector2(0, 3.65f), new Vector2(17, 1));
        Wall(new Vector2(0, -4.1f), new Vector2(17, 1));
        Wall(new Vector2(-8.35f, 0), new Vector2(1, 9));
        Wall(new Vector2(8.35f, 0), new Vector2(1, 9));
        avatar = Block(root, Vector2.zero, 44, 52, Gold);
        Label(avatar, Vector2.zero, 44, 52, 24, "E", Ink);
        prompt = Label(root, new Vector2(0, 405), 1550, 72, 29, "", Paper);
        Label(root, new Vector2(0, -405), 1550, 65, 25, "WASD  이동     F  조사 / 대화     Tab  수첩", Paper);

        panel = Block(canvas.transform, Vector2.zero, 1340, 770, Ink);
        heading = Label(panel, new Vector2(0, 320), 1240, 80, 35, "", Gold);
        body = Label(panel, Vector2.zero, 1220, 550, 28, "", Paper);
        body.lineSpacing = 1.35f;
        footer = Label(panel, new Vector2(0, -326), 1260, 90, 25, "", Gold);
        panel.gameObject.SetActive(false);
    }

    private static void Wall(Vector2 position, Vector2 size)
    {
        var wall = new GameObject("Boundary").AddComponent<BoxCollider2D>();
        wall.transform.position = position;
        wall.size = size;
    }

    private static RectTransform Rect(Transform parent, Vector2 pos, float width, float height)
    {
        var rect = new GameObject("Layer", typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchoredPosition = pos;
        rect.sizeDelta = new Vector2(width, height);
        return rect;
    }

    private static RectTransform Block(Transform parent, Vector2 pos, float width, float height, Color color)
    {
        var rect = Rect(parent, pos, width, height);
        rect.gameObject.AddComponent<Image>().color = color;
        return rect;
    }

    private Text Label(Transform parent, Vector2 pos, float width, float height, int size, string value, Color color)
    {
        var label = Rect(parent, pos, width, height).gameObject.AddComponent<Text>();
        label.font = font;
        label.fontSize = size;
        label.color = color;
        label.alignment = TextAnchor.MiddleCenter;
        label.text = value;
        label.lineSpacing = 1.15f;
        return label;
    }

    private void LateUpdate()
    {
        avatar.anchoredPosition = (Vector2)transform.position * 100;
        if (visitedOffice && investigation.OfficeOpen && Vector2.Distance(transform.position, Positions[Office]) > 1.3f)
        {
            investigation.LeaveOffice();
            officeLabel.text = "사무실";
        }
        var keys = Keyboard.current;
        if (keys == null || mode == Mode.End)
            return;

        if (mode == Mode.Closing)
        {
            if (!keys.fKey.isPressed && !keys.tabKey.isPressed)
            {
                mode = Mode.Walk;
                player.PlayerUnlock();
            }
            return;
        }

        if (mode == Mode.Walk)
        {
            string hint = "세 사람분의 저녁   /   낮 조사";
            float nearest = 1.3f;
            for (int i = 0; i < Positions.Length; i++)
            {
                float distance = Vector2.Distance(transform.position, Positions[i]);
                if (distance < nearest)
                {
                    nearest = distance;
                    hint = "F   " + Sources[i];
                }
            }
            prompt.text = hint;

            if (keys.tabKey.wasPressedThisFrame && !keys.fKey.isPressed)
            {
                journalView.Reset();
                ShowJournal();
            }
            return;
        }

        if (waitForRelease)
        {
            waitForRelease = keys.fKey.isPressed || keys.tabKey.isPressed;
            return;
        }

        if (mode == Mode.Welcome || mode == Mode.Choose || mode == Mode.ConfirmWord)
        {
            NavigateOpening(keys);
            return;
        }
        if (keys.escapeKey.wasPressedThisFrame || (mode == Mode.Journal && keys.tabKey.wasPressedThisFrame))
        {
            Close();
            return;
        }
        if (mode == Mode.Journal)
        {
            NavigateJournal(keys);
            return;
        }
        if (keys.sKey.wasPressedThisFrame)
        {
            if (mode == Mode.Detail)
                InspectDetail();
            else if (mode == Mode.Question && investigation.AskYana())
                Show(Mode.Read, "야나", "「그 선은 어디서 봤죠?」\n\n야나가 자리를 떠났다. 돌아와 보니 다른 곳의 선이 지워져 있었다.");
        }
        else if (keys.fKey.wasPressedThisFrame)
        {
            if (mode == Mode.Confirm)
                Show(Mode.End, "낮 조사 종료", investigation.Connected ? "숯 적재층 출입구로 향한다." : "광역 수색을 시작한다.", "");
            else
                Close();
        }
    }

    private void NavigateOpening(Keyboard keys)
    {
        if (mode == Mode.Welcome)
        {
            if (keys.fKey.wasPressedThisFrame)
                ShowWords();
            return;
        }
        if (mode == Mode.ConfirmWord)
        {
            if (keys.escapeKey.wasPressedThisFrame)
                ShowWords();
            else if (keys.fKey.wasPressedThisFrame && investigation.ChooseQuestion((FirstQuestion)(word + 1)))
            {
                if (investigation.OfficeOpen)
                    officeLabel.text = "사무실 · 문이 열려 있다";
                Show(Mode.Read, "모렌 마을 회관   /   낮", QuestionLine + "\n\n" +
                    "주민들이 자리에서 일어났다. 에밀은 마을을 둘러보기로 했다.", "F  조사 시작");
            }
            return;
        }

        int step = (keys.sKey.wasPressedThisFrame ? 1 : 0) - (keys.wKey.wasPressedThisFrame ? 1 : 0);
        if (step != 0)
        {
            word = word < 0 ? (step > 0 ? 0 : Words.Length - 1) : (word + step + Words.Length) % Words.Length;
            ShowWords();
        }
        else if (word >= 0 && keys.fKey.wasPressedThisFrame)
            Show(Mode.ConfirmWord, "첫 질문", QuestionLine, "F  확정     Esc  다시 선택");
    }

    private void ShowWords()
    {
        var lines = new List<string> { Claim, "" };
        for (int i = 0; i < Words.Length; i++)
            lines.Add((word == i ? "▶ " : "   ") + Words[i]);
        Show(Mode.Choose, "어떤 말을 되물을까?", string.Join("\n", lines), "W / S  선택     F  질문 확인");
    }

    private void Show(Mode next, string title, string text, string controls = "F  닫기")
    {
        if (mode == Mode.Walk)
            player.PlayerLock();
        mode = next;
        body.alignment = next == Mode.Journal ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;
        waitForRelease = true;
        map.SetActive(false);
        panel.gameObject.SetActive(true);
        heading.text = title;
        body.text = text;
        footer.text = controls;
    }

    private void Close()
    {
        panel.gameObject.SetActive(false);
        map.SetActive(true);
        // 닫기에 쓴 F가 다시 상호작용으로 들어가지 않도록 키를 뗀 뒤 잠금을 푼다.
        mode = Mode.Closing;
    }

    public void Inspect(int index)
    {
        if (mode != Mode.Walk)
            return;

        site = index;
        if (site == Hall)
        {
            Show(Mode.Read, Sources[site], "주민들의 말   " + Claim + "\n\n에밀이 처음 되물은 말   「" + Words[word] + "」");
            return;
        }
        if (site == Office)
        {
            visitedOffice = true;
            string observation = investigation.OfficeOpen
                ? "카렐은 절도 신고를 보강하러 나갔다. 열린 문 안으로 들어가 보니 책상 앞이 비어 있다."
                : "사무실 문이 닫혀 있다.";
            Show(Mode.Read, Sources[site], observation);
            return;
        }
        if (site == CoatRack && investigation.FirstQuestion == FirstQuestion.Two)
        {
            Show(Mode.Read, Sources[site], "주민들이 옷걸이를 두 사람 몫으로 정리했다. 벽은 방금 닦아 아직 축축하다.");
            return;
        }
        if (site == Exit)
        {
            Show(Mode.Confirm, Sources[site], "낮 조사를 마치고 다음 구역으로 이동할까?", "F  이동     Esc  돌아가기");
            return;
        }
        if (site == Yana)
        {
            string line = "「저녁 준비가 한창이에요. 부엌은 저쪽이에요.」";
            if (investigation.CanAsk)
                Show(Mode.Question, Sources[site], line, "S  짧은 선에 대해 묻기     F  대화 종료");
            else
                Show(Mode.Read, Sources[site], line);
            return;
        }

        string id = "trace." + site;
        string trace = Traces[site];
        if (site == ServingShelf && investigation.FirstQuestion == FirstQuestion.Together)
            trace = "배식 담당이 두 식사 시간을 맞추며 그릇을 옮겼다. 두 몫 뒤에서 세 번째 몫이 드러났다.";
        investigation.RecordTrace(id, Sources[site], trace);
        if (Details[site] == null)
            Show(Mode.Read, Sources[site], trace);
        else
            Show(Mode.Detail, Sources[site], trace, "S  " + Details[site] + " 살피기     F  닫기");
    }

    private void InspectDetail()
    {
        string id = "signal." + site;
        string source = Sources[site] + " / " + Details[site];
        if (investigation.Erased)
        {
            Show(Mode.Read, source, "표면을 문질러 지운 흔적만 남아 있다.");
            return;
        }

        string observation = Marks;
        if (site == 4)
            observation += " 못 끝은 숯 적재층 출입구를 가리킨다.";
        investigation.RecordSignal(id, source, observation);
        Show(Mode.Read, source, observation);
    }

    private bool CanSelectRecords => !journalView.IsEmpty && !investigation.Connected && !investigation.Erased;

    private void ShowJournal(string feedback = "")
    {
        string text = journalView.FormatSelection();
        if (investigation.Hypothesis != null)
            text += "\n\n잠정 가설   " + investigation.Hypothesis;
        string controls = "Tab / Esc  닫기";
        if (CanSelectRecords)
            controls = "W / S  이동     F  " + (journalView.HasFirstSelection ? "두 번째 기록 연결" : "첫 기록 선택") + "     " + controls;
        if (feedback != "")
            controls = feedback + "\n" + controls;
        Show(Mode.Journal, "조사 수첩", text, controls);
    }

    private void NavigateJournal(Keyboard keys)
    {
        if (!CanSelectRecords)
            return;
        int step = (keys.sKey.wasPressedThisFrame ? 1 : 0) - (keys.wKey.wasPressedThisFrame ? 1 : 0);
        if (step != 0)
        {
            journalView.Move(step);
            ShowJournal();
        }
        else if (keys.fKey.wasPressedThisFrame)
        {
            if (!journalView.Select(out string first, out string second))
            {
                ShowJournal();
                return;
            }
            bool success = investigation.Connect(first, second, out bool replaced);
            if (success && replaced)
                Show(Mode.Read, "에밀", ChapterOneInvestigation.Realization);
            else
                ShowJournal(success ? "두 기록을 연결했다." : "이 두 기록은 연결할 수 없다.");
        }
    }
}

using System.Globalization;

namespace Bromodoro;

/// <summary>Every piece of text in the app. The compiler makes sure no language misses one.</summary>
public sealed record Strings
{
    public required string Code { get; init; }

    /// <summary>The language's own name for itself.</summary>
    public required string LanguageName { get; init; }

    /// <summary>A Windows font with this language's characters.</summary>
    public required string Font { get; init; }

    // Timer
    public required string Focus { get; init; }
    public required string ShortBreak { get; init; }
    public required string LongBreak { get; init; }
    public required string FocusCount { get; init; }
    public required string FocusDone { get; init; }
    public required string BreakOver { get; init; }
    public required string TimeForBreak { get; init; }
    public required string ReadyToFocus { get; init; }
    public required string NoneToday { get; init; }
    public required string DoneToday { get; init; }
    public required string Minutes { get; init; }
    public required string Hours { get; init; }
    public required string HoursMinutes { get; init; }

    // Buttons
    public required string Start { get; init; }
    public required string Pause { get; init; }
    public required string Resume { get; init; }
    public required string StartFocus { get; init; }
    public required string StartBreak { get; init; }
    public required string SkipFocus { get; init; }
    public required string SkipBreak { get; init; }
    public required string Reset { get; init; }
    public required string StartOver { get; init; }
    public required string OpenPanel { get; init; }
    public required string Done { get; init; }
    public required string Less { get; init; }
    public required string More { get; init; }

    // Chambers: a short caption, and where it needs one, a full description
    public required string Sessions { get; init; }
    public required string Volume { get; init; }
    public required string Alarm { get; init; }
    public required string Language { get; init; }
    public required string Quit { get; init; }
    public required string QuitLong { get; init; }
    public required string Place { get; init; }
    public required string MoveLeft { get; init; }
    public required string MoveRight { get; init; }
    public required string AtSignIn { get; init; }
    public required string AtSignInLong { get; init; }
    public required string AutoBreak { get; init; }
    public required string AutoBreakLong { get; init; }
    public required string AutoFocus { get; init; }
    public required string AutoFocusLong { get; init; }
    public required string On { get; init; }
    public required string Off { get; init; }
    public required string Left { get; init; }
    public required string Right { get; init; }

    // Under the number being dialed
    public required string UnitMinutes { get; init; }
    public required string UnitMinutesNext { get; init; }
    public required string UnitSessions { get; init; }

    // Alarms
    public required string KitchenTimer { get; init; }
    public required string Bell { get; init; }
    public required string Chime { get; init; }
    public required string Digital { get; init; }
    public required string Marimba { get; init; }
    public required string OwnSound { get; init; }
    public required string ChooseFile { get; init; }
    public required string SoundFiles { get; init; }

    public string NameOf(AlarmSound sound) => sound switch
    {
        AlarmSound.KitchenTimer => KitchenTimer,
        AlarmSound.Bell => Bell,
        AlarmSound.Chime => Chime,
        AlarmSound.Digital => Digital,
        AlarmSound.Marimba => Marimba,
        _ => OwnSound,
    };

    public static Strings Current { get; private set; }

    public static IReadOnlyList<Strings> All { get; } =
    [
        new()
        {
            Code = "en", LanguageName = "English", Font = "Segoe UI",
            Focus = "Focus", ShortBreak = "Short break", LongBreak = "Long break", FocusCount = "Focus {0} of {1}",
            FocusDone = "Focus done", BreakOver = "Break's over", TimeForBreak = "Time for a break", ReadyToFocus = "Ready to focus?",
            NoneToday = "None done today", DoneToday = "{0} done today, {1}",
            Minutes = "{0} min", Hours = "{0} h", HoursMinutes = "{0} h {1} min",
            Start = "Start", Pause = "Pause", Resume = "Resume", StartFocus = "Start focus", StartBreak = "Start break",
            SkipFocus = "Skip to the break", SkipBreak = "Skip the break", Reset = "Reset this timer", StartOver = "Restart the session count", OpenPanel = "Open Bromodoro",
            Done = "Done", Less = "Less", More = "More",
            Sessions = "Sessions", Volume = "Volume", Alarm = "Alarm", Language = "Language",
            Quit = "Quit", QuitLong = "Quit Bromodoro",
            Place = "Place", MoveLeft = "Move the timer to the left", MoveRight = "Move the timer to the right",
            AtSignIn = "At sign-in", AtSignInLong = "Open when I sign in",
            AutoBreak = "Auto break", AutoBreakLong = "Start breaks automatically",
            AutoFocus = "Auto focus", AutoFocusLong = "Start focus automatically",
            On = "On", Off = "Off", Left = "Left", Right = "Right",
            UnitMinutes = "minutes", UnitMinutesNext = "minutes, from the next one", UnitSessions = "until the long break",
            KitchenTimer = "Kitchen timer", Bell = "Bell", Chime = "Chime", Digital = "Digital", Marimba = "Marimba",
            OwnSound = "My sound", ChooseFile = "Choose a file", SoundFiles = "Sound files",
        },
        new()
        {
            Code = "ja", LanguageName = "日本語", Font = "Yu Gothic UI",
            Focus = "集中", ShortBreak = "短い休憩", LongBreak = "長い休憩", FocusCount = "集中 {0}/{1}",
            FocusDone = "集中おわり", BreakOver = "休憩おわり", TimeForBreak = "休憩しましょう", ReadyToFocus = "集中を始めますか?",
            NoneToday = "今日はまだありません", DoneToday = "今日 {0} 回、{1}",
            Minutes = "{0}分", Hours = "{0}時間", HoursMinutes = "{0}時間{1}分",
            Start = "開始", Pause = "一時停止", Resume = "再開", StartFocus = "集中を開始", StartBreak = "休憩を開始",
            SkipFocus = "休憩へスキップ", SkipBreak = "休憩をスキップ", Reset = "タイマーをリセット", StartOver = "回数を最初から数え直す", OpenPanel = "Bromodoro を開く",
            Done = "完了", Less = "減らす", More = "増やす",
            Sessions = "回数", Volume = "音量", Alarm = "アラーム", Language = "言語",
            Quit = "終了", QuitLong = "Bromodoro を終了",
            Place = "位置", MoveLeft = "タイマーを左へ移動", MoveRight = "タイマーを右へ移動",
            AtSignIn = "自動起動", AtSignInLong = "サインイン時に開く",
            AutoBreak = "自動休憩", AutoBreakLong = "休憩を自動で開始",
            AutoFocus = "自動集中", AutoFocusLong = "集中を自動で開始",
            On = "オン", Off = "オフ", Left = "左", Right = "右",
            UnitMinutes = "分", UnitMinutesNext = "分(次回から)", UnitSessions = "回で長い休憩",
            KitchenTimer = "キッチンタイマー", Bell = "ベル", Chime = "チャイム", Digital = "デジタル", Marimba = "マリンバ",
            OwnSound = "自分の音", ChooseFile = "ファイルを選択", SoundFiles = "音声ファイル",
        },
        new()
        {
            Code = "ko", LanguageName = "한국어", Font = "Malgun Gothic",
            Focus = "집중", ShortBreak = "짧은 휴식", LongBreak = "긴 휴식", FocusCount = "집중 {0}/{1}",
            FocusDone = "집중 완료", BreakOver = "휴식 끝", TimeForBreak = "쉬는 시간이에요", ReadyToFocus = "집중할 준비가 됐나요?",
            NoneToday = "오늘은 아직 없어요", DoneToday = "오늘 {0}회, {1}",
            Minutes = "{0}분", Hours = "{0}시간", HoursMinutes = "{0}시간 {1}분",
            Start = "시작", Pause = "일시정지", Resume = "계속", StartFocus = "집중 시작", StartBreak = "휴식 시작",
            SkipFocus = "휴식으로 건너뛰기", SkipBreak = "휴식 건너뛰기", Reset = "타이머 초기화", StartOver = "횟수를 처음부터 다시 세기", OpenPanel = "Bromodoro 열기",
            Done = "완료", Less = "줄이기", More = "늘리기",
            Sessions = "횟수", Volume = "음량", Alarm = "알람", Language = "언어",
            Quit = "종료", QuitLong = "Bromodoro 종료",
            Place = "위치", MoveLeft = "타이머를 왼쪽으로 이동", MoveRight = "타이머를 오른쪽으로 이동",
            AtSignIn = "자동 실행", AtSignInLong = "로그인할 때 열기",
            AutoBreak = "자동 휴식", AutoBreakLong = "휴식 자동 시작",
            AutoFocus = "자동 집중", AutoFocusLong = "집중 자동 시작",
            On = "켜짐", Off = "꺼짐", Left = "왼쪽", Right = "오른쪽",
            UnitMinutes = "분", UnitMinutesNext = "분 (다음부터)", UnitSessions = "회 후 긴 휴식",
            KitchenTimer = "주방 타이머", Bell = "종", Chime = "차임벨", Digital = "디지털", Marimba = "마림바",
            OwnSound = "내 소리", ChooseFile = "파일 선택", SoundFiles = "소리 파일",
        },
        new()
        {
            Code = "zh", LanguageName = "简体中文", Font = "Microsoft YaHei UI",
            Focus = "专注", ShortBreak = "短休息", LongBreak = "长休息", FocusCount = "专注 {0}/{1}",
            FocusDone = "专注完成", BreakOver = "休息结束", TimeForBreak = "该休息了", ReadyToFocus = "准备好专注了吗?",
            NoneToday = "今天还没有完成", DoneToday = "今天 {0} 次,{1}",
            Minutes = "{0} 分钟", Hours = "{0} 小时", HoursMinutes = "{0} 小时 {1} 分钟",
            Start = "开始", Pause = "暂停", Resume = "继续", StartFocus = "开始专注", StartBreak = "开始休息",
            SkipFocus = "跳到休息", SkipBreak = "跳过休息", Reset = "重置计时器", StartOver = "重新计算次数", OpenPanel = "打开 Bromodoro",
            Done = "完成", Less = "减少", More = "增加",
            Sessions = "次数", Volume = "音量", Alarm = "铃声", Language = "语言",
            Quit = "退出", QuitLong = "退出 Bromodoro",
            Place = "位置", MoveLeft = "将计时器移到左侧", MoveRight = "将计时器移到右侧",
            AtSignIn = "开机启动", AtSignInLong = "登录时自动打开",
            AutoBreak = "自动休息", AutoBreakLong = "自动开始休息",
            AutoFocus = "自动专注", AutoFocusLong = "自动开始专注",
            On = "开", Off = "关", Left = "左侧", Right = "右侧",
            UnitMinutes = "分钟", UnitMinutesNext = "分钟(下次生效)", UnitSessions = "次后长休息",
            KitchenTimer = "厨房定时器", Bell = "铃铛", Chime = "风铃", Digital = "电子音", Marimba = "马林巴",
            OwnSound = "我的声音", ChooseFile = "选择文件", SoundFiles = "声音文件",
        },
    ];

    static Strings() => Current = All[0];

    /// <summary>Null means the language Windows is shown in, or English if it is not one of ours.</summary>
    public static void Use(string? code)
    {
        code ??= CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        Current = All.FirstOrDefault(s => s.Code == code) ?? All[0];
    }
}

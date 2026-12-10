using System.Collections.Generic;
using UnityEngine;
using TMPro;

// 導演（掛在空物件 GameDirector 上）
// 1. 更新 UI：所持金錢 Money、倒數時間 Timer
// 2. 接收角色的通知（AddMoney）更新金錢
// 3. 時間到就停止遊戲：工廠停止產生、角色不能動、清掉場上的硬幣，顯示結算畫面
//
// 開始畫面、結算畫面和「+1000」飄字用 OnGUI 畫，不需要 EventSystem，新舊 Input System 都能點。
public class GameDirector : MonoBehaviour
{
    [Header("UI（Text - TextMeshPro）")]
    public TMP_Text moneyText;
    public TMP_Text timerText;

    [Header("規則")]
    [Tooltip("遊戲時間（秒）")]
    public float timeLimit = 60f;
    [Tooltip("剩幾秒時時間變紅色")]
    public float warningTime = 10f;
    [Tooltip("勾選：按 Play 直接開始；不勾：先顯示開始畫面")]
    public bool startImmediately = false;

    enum State { Ready, Playing, End }
    State state = State.Ready;

    public bool IsPlaying => state == State.Playing;
    public int Money { get; private set; }

    float time;
    int best;
    bool newRecord;
    readonly Dictionary<int, int> caughtCount = new Dictionary<int, int>();   // 每種硬幣接到幾枚
    Color timerBaseColor = Color.white;
    Texture2D whiteTex;

    // 飄字（+1000）
    class Popup { public Vector3 pos; public string text; public Color color; public float t; }
    readonly List<Popup> popups = new List<Popup>();

    void Start()
    {
        whiteTex = Texture2D.whiteTexture;
        best = PlayerPrefs.GetInt("HW7_Best", 0);
        if (timerText != null) timerBaseColor = timerText.color;
        time = timeLimit;
        UpdateUI();
        if (startImmediately) StartGame();
    }

    void Update()
    {
        if (state != State.Playing)
        {
            if (GameInput.StartPressed()) StartGame();   // 空白鍵 / Enter 開始
            return;
        }

        time -= Time.deltaTime;
        if (time <= 0f)
        {
            time = 0f;
            EndGame();
        }
        UpdateUI();
    }

    // ---------- 角色呼叫：接到硬幣 ----------
    public void AddMoney(int value, Vector3 worldPos)
    {
        if (!IsPlaying) return;
        Money += value;
        caughtCount.TryGetValue(value, out int n);
        caughtCount[value] = n + 1;
        UpdateUI();
        popups.Add(new Popup { pos = worldPos, text = "+" + value, color = CoinColor(value) });
    }

    // ---------- 流程 ----------
    public void StartGame()
    {
        ClearCoins();
        Money = 0;
        time = timeLimit;
        caughtCount.Clear();
        popups.Clear();
        newRecord = false;
        state = State.Playing;
        UpdateUI();
    }

    void EndGame()
    {
        state = State.End;     // IsPlaying 變 false → 工廠停止產生、角色不能移動
        ClearCoins();          // 清掉還在掉的硬幣
        if (Money > best)
        {
            best = Money;
            newRecord = true;
            PlayerPrefs.SetInt("HW7_Best", best);
            PlayerPrefs.Save();
        }
        UpdateUI();
    }

    void ClearCoins()
    {
        foreach (CoinController c in FindObjectsByType<CoinController>(FindObjectsSortMode.None))
            Destroy(c.gameObject);
    }

    // ---------- UI ----------
    void UpdateUI()
    {
        if (moneyText != null) moneyText.text = "Money: $" + Money.ToString("N0");
        if (timerText != null)
        {
            int sec = Mathf.CeilToInt(time);
            timerText.text = "Time: " + sec;
            timerText.color = (state == State.Playing && time <= warningTime) ? new Color(1f, 0.3f, 0.25f) : timerBaseColor;
        }
    }

    static Color CoinColor(int value)
    {
        if (value >= 1000) return new Color(1f, 0.82f, 0.2f);
        if (value >= 100) return new Color(0.88f, 0.9f, 0.95f);
        return new Color(0.95f, 0.6f, 0.35f);
    }

    // ---------- OnGUI ----------
    const float W = 1920f, H = 1080f;   // 以 1920x1080 為基準畫，再依實際螢幕縮放

    void OnGUI()
    {
        DrawPopups();

        float s = Mathf.Min(Screen.width / W, Screen.height / H);
        float ox = (Screen.width - W * s) / 2f, oy = (Screen.height - H * s) / 2f;
        GUI.matrix = Matrix4x4.TRS(new Vector3(ox, oy, 0f), Quaternion.identity, new Vector3(s, s, 1f));

        if (state == State.Ready) DrawReady();
        else if (state == State.End) DrawEnd();
        else if (moneyText == null || timerText == null) DrawHudFallback();

        GUI.matrix = Matrix4x4.identity;
    }

    void DrawReady()
    {
        Panel(new Rect(460, 170, 1000, 740), new Color(0f, 0f, 0f, 0.55f));
        Label(new Rect(460, 210, 1000, 130), "Coin Catcher", 100, new Color(1f, 0.85f, 0.25f));
        Label(new Rect(460, 360, 1000, 60), "Gold $1000    Silver $100    Copper $10", 40, Color.white);
        Label(new Rect(460, 430, 1000, 60), "Move: A / D  or  Arrow keys  (or hold mouse)", 38, new Color(1f, 1f, 1f, 0.85f));
        Label(new Rect(460, 490, 1000, 60), $"Catch as much money as you can in {timeLimit:0} seconds!", 38, new Color(1f, 1f, 1f, 0.85f));
        if (best > 0) Label(new Rect(460, 560, 1000, 60), "Best: $" + best.ToString("N0"), 40, new Color(0.6f, 1f, 0.6f));
        if (Button(new Rect(W / 2f - 200, 680, 400, 130), "START", 64, new Color(0.95f, 0.6f, 0.15f, 0.95f))) StartGame();
    }

    void DrawEnd()
    {
        Panel(new Rect(460, 120, 1000, 840), new Color(0f, 0f, 0f, 0.6f));
        Label(new Rect(460, 160, 1000, 130), "TIME UP!", 110, new Color(1f, 0.45f, 0.4f));
        Label(new Rect(460, 310, 1000, 110), "$" + Money.ToString("N0"), 96, new Color(1f, 0.85f, 0.25f));
        Count(new Rect(460, 440, 1000, 60), "Gold", 1000);
        Count(new Rect(460, 500, 1000, 60), "Silver", 100);
        Count(new Rect(460, 560, 1000, 60), "Copper", 10);
        Label(new Rect(460, 630, 1000, 60), newRecord ? "NEW RECORD!" : "Best: $" + best.ToString("N0"), 44,
              newRecord ? new Color(0.6f, 1f, 0.6f) : new Color(1f, 1f, 1f, 0.75f));
        if (Button(new Rect(W / 2f - 200, 760, 400, 130), "RESTART", 60, new Color(0.25f, 0.6f, 0.9f, 0.95f))) StartGame();
    }

    void Count(Rect r, string name, int value)
    {
        caughtCount.TryGetValue(value, out int n);
        Label(r, $"{name} ${value}  x {n}", 44, CoinColor(value));
    }

    void DrawHudFallback()
    {
        Label(new Rect(30, 20, 900, 90), "Money: $" + Money.ToString("N0"), 60, Color.white, TextAnchor.UpperLeft);
        Label(new Rect(990, 20, 900, 90), "Time: " + Mathf.CeilToInt(time), 60, Color.white, TextAnchor.UpperRight);
    }

    // 硬幣被接到的位置往上飄的「+1000」，0.8 秒後消失（螢幕座標，不用縮放）
    void DrawPopups()
    {
        Camera cam = Camera.main;
        for (int i = popups.Count - 1; i >= 0; i--)
        {
            Popup p = popups[i];
            if (Event.current.type == EventType.Repaint) p.t += Time.unscaledDeltaTime;
            if (p.t > 0.8f || cam == null) { popups.RemoveAt(i); continue; }
            Vector3 sp = cam.WorldToScreenPoint(p.pos + Vector3.up * (0.6f + p.t * 1.2f));
            if (sp.z < 0f) continue;
            Color c = p.color; c.a = 1f - p.t / 0.8f;
            int size = Mathf.RoundToInt(48f * Screen.height / H);
            Label(new Rect(sp.x - 200, Screen.height - sp.y - 40, 400, 80), p.text, size, c);
        }
    }

    // ---------- 小工具 ----------
    void Panel(Rect r, Color c)
    {
        Color old = GUI.color; GUI.color = c;
        GUI.DrawTexture(r, whiteTex);
        GUI.color = old;
    }

    void Label(Rect r, string text, int size, Color color, TextAnchor anchor = TextAnchor.MiddleCenter)
    {
        GUIStyle st = new GUIStyle(GUI.skin.label) { fontSize = size, alignment = anchor, fontStyle = FontStyle.Bold };
        st.normal.textColor = color;
        // 黑色陰影讓字在亮背景上也看得清楚
        GUIStyle sh = new GUIStyle(st); sh.normal.textColor = new Color(0f, 0f, 0f, color.a * 0.6f);
        GUI.Label(new Rect(r.x + 3, r.y + 3, r.width, r.height), text, sh);
        GUI.Label(r, text, st);
    }

    bool Button(Rect r, string text, int size, Color color)
    {
        Panel(r, color);
        Label(r, text, size, Color.white);
        return GUI.Button(r, GUIContent.none, GUIStyle.none);
    }
}

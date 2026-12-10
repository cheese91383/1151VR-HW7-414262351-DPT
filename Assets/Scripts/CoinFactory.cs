using UnityEngine;

// 硬幣產生器 / 工廠（掛在空物件上，金幣、銀幣、銅幣各放一個，各自設定參數）
//   GoldFactory   → Coin Prefab 放 GoldCoin
//   SilverFactory → Coin Prefab 放 SilverCoin
//   CopperFactory → Coin Prefab 放 CopperCoin
// 每隔 Interval 秒，有 Rate 的機率在「畫面上方、隨機 X 位置」產生一枚硬幣，
// 並把 Speed 交給硬幣當作掉落速度。
public class CoinFactory : MonoBehaviour
{
    [Header("Prefab（從 Project 視窗拖進來）")]
    public GameObject coinPrefab;

    [Header("參數（可以在 Inspector 調整）")]
    [Tooltip("Interval：每隔幾秒產生一次")]
    public float interval = 1f;
    [Tooltip("Speed：掉落速度（公尺/秒）")]
    public float speed = 3f;
    [Tooltip("Rate：每次時間到時，真的產生的機率（0~1）。1 = 每次都產生")]
    [Range(0f, 1f)] public float rate = 1f;
    [Tooltip("掉落速度隨機加減多少（0 = 每枚都一樣快）")]
    public float speedRandom = 0.5f;

    [Header("產生位置")]
    [Tooltip("離畫面左右邊緣留多少距離（公尺），避免硬幣只露出一半")]
    public float sideMargin = 0.6f;
    [Tooltip("從畫面上緣再往上多少公尺產生（一出現就在畫面外，看起來是從上面掉進來）")]
    public float aboveTop = 0.6f;
    [Tooltip("角色和硬幣所在的平面 Z")]
    public float planeZ = 0f;

    float timer;
    GameDirector director;

    void Start()
    {
        director = FindAnyObjectByType<GameDirector>();
        // 每個工廠從不同的時間開始數，金銀銅幣才不會同時掉下來
        timer = Random.Range(0f, interval);
    }

    // 讓別的腳本一次修改三個參數
    public void SetParameter(float interval, float speed, float rate)
    {
        this.interval = Mathf.Max(0.05f, interval);
        this.speed = speed;
        this.rate = Mathf.Clamp01(rate);
    }

    void Update()
    {
        if (director != null && !director.IsPlaying) return;   // 遊戲沒在進行就不產生

        timer += Time.deltaTime;
        if (timer < interval) return;
        timer -= interval;

        if (Random.value > rate) return;   // 這次沒抽中，不產生
        Spawn();
    }

    public void Spawn()
    {
        if (coinPrefab == null) return;

        // 畫面左右邊界 → 在中間隨機挑一個 X（畫面由左至右隨機掉落）
        ScreenArea.XRange(planeZ, 0.5f, out float minX, out float maxX);
        float x = Random.Range(minX + sideMargin, maxX - sideMargin);
        float y = ScreenArea.TopY(planeZ, x) + aboveTop;

        GameObject coin = Instantiate(coinPrefab, new Vector3(x, y, planeZ), coinPrefab.transform.rotation);

        CoinController ctrl = coin.GetComponent<CoinController>();
        if (ctrl != null)
            ctrl.fallSpeed = Mathf.Max(0.5f, speed + Random.Range(-speedRandom, speedRandom));
    }
}

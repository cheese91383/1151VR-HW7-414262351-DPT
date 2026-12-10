using UnityEngine;

// 掉落物腳本（掛在 GoldCoin、SilverCoin、CopperCoin 三個 Prefab 上，三個共用同一支）
// 1. 從上方往下掉（產生器 CoinFactory 會把它放在畫面上方、隨機的 X 位置）
// 2. 掉出畫面（或掉到地面以下）就自動 Destroy
// 3. 被角色接住時觸發事件：通知角色（角色再通知導演加錢），然後刪除自己
//
// Prefab 需要：Collider（勾 Is Trigger）＋ Rigidbody（取消 Use Gravity、勾 Is Kinematic）
public class CoinController : MonoBehaviour
{
    [Header("這枚硬幣值多少錢")]
    public int value = 10;          // 金幣 1000、銀幣 100、銅幣 10

    [Header("掉落")]
    [Tooltip("掉落速度（公尺/秒）。產生器產生硬幣時會覆蓋這個值。")]
    public float fallSpeed = 3f;
    [Tooltip("掉落時自轉的速度（度/秒），0 = 不轉")]
    public float spinSpeed = 180f;
    [Tooltip("低於這個高度就刪除（地面是 0，掉進地面就看不到了）")]
    public float destroyY = -0.5f;

    [Header("被接住時的音效（可以不放）")]
    public AudioClip catchSE;

    bool caught = false;

    void Update()
    {
        // 往下掉（Space.World：硬幣自轉也不會影響掉落方向）
        transform.Translate(0f, -fallSpeed * Time.deltaTime, 0f, Space.World);
        transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);

        // 掉出畫面 → 自動刪除
        if (transform.position.y < destroyY || ScreenArea.BelowScreen(transform.position))
            Destroy(gameObject);
    }

    // 有 Collider 進入這枚硬幣的 Trigger 時，Unity 會自動呼叫
    void OnTriggerEnter(Collider other)
    {
        if (caught) return;
        if (!other.CompareTag("Player")) return;   // 只有角色接得到

        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player == null) return;

        caught = true;
        player.CatchCoin(this);   // 觸發事件：通知角色「接到我了」
        Destroy(gameObject);
    }
}

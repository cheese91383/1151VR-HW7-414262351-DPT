using UnityEngine;

// 角色控制器（掛在 Player 上，Player 的 Tag 要設成 Player）
// 1. A/D 或 ←/→ 左右移動；也可以按住滑鼠左鍵，角色會往滑鼠的位置跑
// 2. 角色永遠不會跑出畫面左右兩邊
// 3. 走路時手腳擺動、身體轉向移動方向（不用做動畫檔，用程式轉手腳）
// 4. 接到硬幣時（CoinController 呼叫 CatchCoin）播放音效、跳一下，並通知導演加錢
public class PlayerController : MonoBehaviour
{
    [Header("移動")]
    public float moveSpeed = 7f;
    [Tooltip("離畫面左右邊緣留多少距離")]
    public float sideMargin = 0.5f;

    [Header("模型（角色的 FBX，放在 Player 底下）")]
    [Tooltip("不填會自動抓第一個子物件")]
    public Transform model;
    [Tooltip("往左右走時身體轉幾度（90 = 完全側身，70 還看得到臉）")]
    public float turnAngle = 70f;
    [Tooltip("模型背對相機的話改成 180")]
    public float modelYawOffset = 0f;

    [Header("走路擺動")]
    public float swingAngle = 35f;
    public float stepsPerSecond = 3f;
    [Tooltip("T-pose 模型（手臂平舉，例如 KayKit Barbarian）把手臂放下幾度；0 = 不處理")]
    public float armDownAngle = 70f;

    [Header("接到硬幣")]
    [Tooltip("硬幣沒有設定音效時用這個（可以不放）")]
    public AudioClip defaultCatchSE;
    [Range(0f, 1f)] public float volume = 1f;
    public float hopHeight = 0.25f;

    GameDirector director;
    AudioSource audioSource;
    Transform armL, armR, legL, legR;
    Quaternion armLBase, armRBase, legLBase, legRBase;
    Vector3 modelBasePos;
    float phase, swingWeight, yaw, hopTime = 1f;

    // 支援的手腳名稱：自己做的 Character.fbx、KayKit（Barbarian 等）、Mixamo
    static readonly string[] ArmLNames = { "ArmL", "upperarm.l", "mixamorig:LeftArm", "LeftArm", "UpperArm_L" };
    static readonly string[] ArmRNames = { "ArmR", "upperarm.r", "mixamorig:RightArm", "RightArm", "UpperArm_R" };
    static readonly string[] LegLNames = { "LegL", "upperleg.l", "mixamorig:LeftUpLeg", "LeftUpLeg", "UpperLeg_L" };
    static readonly string[] LegRNames = { "LegR", "upperleg.r", "mixamorig:RightUpLeg", "RightUpLeg", "UpperLeg_R" };

    void Start()
    {
        director = FindAnyObjectByType<GameDirector>();
        if (director == null) Debug.LogWarning("場景裡找不到 GameDirector，金錢不會更新。");

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;

        if (model == null && transform.childCount > 0) model = transform.GetChild(0);
        if (model != null)
        {
            modelBasePos = model.localPosition;
            // Humanoid 的模型直接問 Animator；其他的用名字找
            Animator anim = model.GetComponentInChildren<Animator>();
            if (anim != null && anim.isHuman)
            {
                armL = anim.GetBoneTransform(HumanBodyBones.LeftUpperArm);
                armR = anim.GetBoneTransform(HumanBodyBones.RightUpperArm);
                legL = anim.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
                legR = anim.GetBoneTransform(HumanBodyBones.RightUpperLeg);
            }
            if (armL == null) armL = FindDeep(model, ArmLNames);
            if (armR == null) armR = FindDeep(model, ArmRNames);
            if (legL == null) legL = FindDeep(model, LegLNames);
            if (legR == null) legR = FindDeep(model, LegRNames);
            if (armL) armLBase = armL.localRotation;
            if (armR) armRBase = armR.localRotation;
            if (legL) legLBase = legL.localRotation;
            if (legR) legRBase = legR.localRotation;
            if (armL == null && legL == null) Debug.LogWarning("找不到角色的手腳，走路時手腳不會擺動（不影響遊戲）。");
        }
    }

    void Update()
    {
        float dir = 0f;
        if (director == null || director.IsPlaying)
            dir = ReadInput();

        // 左右移動，並限制在畫面內
        Vector3 p = transform.position;
        p.x += dir * moveSpeed * Time.deltaTime;
        if (ScreenArea.XRange(p.z, 0.25f, out float minX, out float maxX))
            p.x = Mathf.Clamp(p.x, minX + sideMargin, maxX - sideMargin);
        transform.position = p;

        Animate(dir);
    }

    float ReadInput()
    {
        float dir = GameInput.MoveX();

        // 按住滑鼠：往滑鼠的 X 位置跑（靠近了就停下來，避免抖動）
        if (dir == 0f && GameInput.PointerHeld(out Vector2 screenPos) && Camera.main != null)
        {
            Ray ray = Camera.main.ScreenPointToRay(screenPos);
            Plane plane = new Plane(Vector3.forward, transform.position);
            if (plane.Raycast(ray, out float d))
            {
                float dx = ray.GetPoint(d).x - transform.position.x;
                if (Mathf.Abs(dx) > 0.15f) dir = Mathf.Sign(dx);
            }
        }
        return dir;
    }

    // 被 CoinController 呼叫：接到硬幣了！
    public void CatchCoin(CoinController coin)
    {
        if (director != null) director.AddMoney(coin.value, coin.transform.position);

        AudioClip clip = coin.catchSE != null ? coin.catchSE : defaultCatchSE;
        if (clip != null) audioSource.PlayOneShot(clip, volume);

        hopTime = 0f;   // 開心地跳一下
    }

    // ---------- 程式動畫 ----------
    void Animate(float dir)
    {
        if (model == null) return;

        // 轉向：往右走轉向右邊、往左走轉向左邊、停下來面向相機
        float targetYaw = -dir * turnAngle;
        yaw = Mathf.Lerp(yaw, targetYaw, 1f - Mathf.Exp(-12f * Time.deltaTime));
        model.localRotation = Quaternion.Euler(0f, yaw + modelYawOffset, 0f);

        // 手腳擺動（停下來時慢慢回到原位）
        swingWeight = Mathf.MoveTowards(swingWeight, dir != 0f ? 1f : 0f, 6f * Time.deltaTime);
        phase += Time.deltaTime * stepsPerSecond * Mathf.PI;
        float a = Mathf.Sin(phase) * swingAngle * swingWeight;
        Swing(armL, armLBase, a, true);
        Swing(armR, armRBase, -a, true);
        Swing(legL, legLBase, -a, false);
        Swing(legR, legRBase, a, false);

        // 接到硬幣時跳一下（0.3 秒的拋物線）＋走路時上下起伏
        hopTime += Time.deltaTime;
        float hop = hopTime < 0.3f ? Mathf.Sin(hopTime / 0.3f * Mathf.PI) * hopHeight : 0f;
        float bob = Mathf.Abs(Mathf.Sin(phase)) * 0.05f * swingWeight;
        model.localPosition = modelBasePos + Vector3.up * (hop + bob);
    }

    // 用「世界座標的軸」轉手腳，不管模型的骨頭軸向怎麼設都能用
    void Swing(Transform bone, Quaternion baseRot, float angle, bool isArm)
    {
        if (bone == null) return;
        bone.localRotation = baseRot;

        // T-pose 的模型（手臂平舉）：先把手臂放下來
        if (isArm && armDownAngle > 0f && bone.childCount > 0)
        {
            Vector3 armDir = (bone.GetChild(0).position - bone.position).normalized;
            Vector3 down = -model.up;
            float current = Vector3.Angle(armDir, down);
            if (current > 30f)
            {
                Vector3 target = Vector3.RotateTowards(armDir, down, Mathf.Deg2Rad * Mathf.Min(armDownAngle, current), 0f);
                bone.rotation = Quaternion.FromToRotation(armDir, target) * bone.rotation;
            }
        }

        // 繞著角色的左右軸前後擺
        bone.rotation = Quaternion.AngleAxis(angle, model.right) * bone.rotation;
    }

    static Transform FindDeep(Transform root, string[] names)
    {
        Transform[] all = root.GetComponentsInChildren<Transform>(true);
        foreach (string n in names)
            foreach (Transform t in all)
                if (t.name == n) return t;
        return null;
    }
}

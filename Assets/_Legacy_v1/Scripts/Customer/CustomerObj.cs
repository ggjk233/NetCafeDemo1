using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum CustomerState
{
    Queueing,//排队中
    Idle,//到了队列最前方，这是可以被玩家引导的状态
    Following,//跟随玩家中
    Playing,//占据一台电脑玩游戏中
    Stunned,//被玩家踢飞中
    Ordering,//正在点餐中
    Leaving//正在离开中
}

public class CustomerObj : MonoBehaviour
{
    [Header("顾客的基础属性")]
    public float moveSpeed = 1.5f;
    public float rotateSpeed = 1000f;
    public float stunnedDuration = 3f;//被踢飞后的眩晕时间，单位秒
    public int currentPatience = 3;//顾客的耐心值
    [Header("被踢的相关属性")]
    public float kickDuration = 0.5f;//被踢飞的动画时间，单位秒
    public float kickHeight = 1f;//被踢飞的高度，可以根据需要调整
    [Header("顾客退场相关属性")]
    public float flySpeed = 2f;
    public float flyRotateSpeed = 360f;
    public float fadeDuration = 1.5f;
    [Header("顾客当前状态")]
    public bool isMoving = false;//是否正在移动
    public CustomerState currentState = CustomerState.Idle;//顾客当前状态
    public PcObj occupiedPc;//如果顾客正在上网，这个属性就会记录他占据的电脑对象
    private CustomerState previousState;//记录被踢飞之前的状态，眩晕结束后会恢复到这个状态继续执行之前的逻辑
    private GameObject stunEffect;

    //private Vector2Int faceDir = new Vector2Int(0, 1);//顾客当前朝向，默认为向上，可以根据移动方向改变朝向，但不影响移动逻辑

    private Coroutine stopCoroutine;//停止动画的协程，如果正在运行就先停止它，避免动画被重置
    private Coroutine stopKickedCoroutine;//停止被踢的协程，如果正在运行就先停止它，避免被踢状态被重置
    private Animator animator;//顾客动画组件

    private PlayerController player;
    public List<Vector2Int> pathToPlayer = new List<Vector2Int>();//顾客到玩家的路径列表
    public List<Vector2Int> pathToTarget = new List<Vector2Int>();//顾客到目标（例如出口）的 A* 路径列表

    private void Awake()
    {
        player = FindObjectOfType<PlayerController>();
        animator = GetComponent<Animator>();
    }
    private void Update()
    {
        switch (currentState)
        {
            case CustomerState.Queueing:
                // 排队相关逻辑（保持朝向等）
                break;

            case CustomerState.Leaving:
                // 离开时使用 pathToTarget（由 CusFindPath.SetTarget 填充）
                if (pathToTarget != null && pathToTarget.Count > 0 && !isMoving)
                {
                    StartCoroutine(CustomerRotate(pathToTarget[0]));//先旋转朝向目标位置，旋转完成后再移动
                    if (GridMgr.Instance.isGridEmpty(pathToTarget[0]))
                    {
                        Vector2Int targetPos = pathToTarget[0];
                        Vector2Int currentPos = new Vector2Int(Mathf.RoundToInt(transform.position.x), Mathf.RoundToInt(transform.position.z));
                        GridMgr.Instance.EntityMove(currentPos, targetPos);

                        StartCoroutine(CustomerMove(targetPos));

                        pathToTarget.RemoveAt(0);
                    }
                    else
                    {
                        // 目标格子被占用：简单策略是等待下一帧重试，或者在此插入重试/重寻路逻辑
                    }
                }
                else if ((pathToTarget == null || pathToTarget.Count == 0) && !isMoving)
                {
                    // 当没有目标路径并且不在移动时，说明已到达目标或没有目标，触发离开（升天）
                    StartAscension();
                }
                break;

            case CustomerState.Idle:
                // 待机状态什么也不做，或者可以写点东张西望的逻辑
                break;

            case CustomerState.Following:
                // 只有在跟随状态下，才会去读路径寻路（使用 pathToPlayer，玩家轨迹队列）
                if (pathToPlayer.Count > 0 && !isMoving)
                {
                    StartCoroutine(CustomerRotate(pathToPlayer[0]));//先旋转朝向目标位置，旋转完成后再移动
                    if (GridMgr.Instance.isGridEmpty(pathToPlayer[0]))
                    {
                        Vector2Int targetPos = pathToPlayer[0];
                        Vector2Int currentPos = new Vector2Int(Mathf.RoundToInt(transform.position.x), Mathf.RoundToInt(transform.position.z));
                        GridMgr.Instance.EntityMove(currentPos, targetPos);

                        StartCoroutine(CustomerMove(targetPos));

                        pathToPlayer.RemoveAt(0);
                    }
                    else if (pathToPlayer.Count == 1 && GridMgr.Instance.GetEntityAt(pathToPlayer[0]).eType == entityType.PC)
                    {
                        // 如果路径列表只剩一个位置了，并且那个位置上是电脑，就直接进入上网状态，不需要再移动了
                        currentState = CustomerState.Playing;

                        Vector3 playPos = transform.position + Vector3.up * 1.5f;
                        Instantiate(Resources.Load<GameObject>("PlaySuccessEffect1"), playPos, Quaternion.identity);
                        pathToPlayer.Clear();
                    }
                }
                break;

            case CustomerState.Playing:
                // 上网逻辑（计时、扣费等）写在这里
                break;

            case CustomerState.Stunned:
                // 被踢浮空的过程
                break;
        }
    }
    private void OnDestroy()
    {
        if (player != null)
        {
            player.onPlayerMoved -= MoveToPlayer;
        }
    }

    public void MoveToPlayer(Vector2Int playerPos)//跟随玩家移动时
    {
        pathToPlayer.Add(playerPos);
    }
    
    public void UpdatePatience(int value)//耐心值变化
    {
        if (currentPatience <= 0) return;
        else
        {
            currentPatience += value;
            if (currentPatience <= 0)
            {
                StartAscension();
                if (occupiedPc != null)//如果顾客准备上网，先把电脑释放了
                {
                    occupiedPc.occupied = false;
                    occupiedPc = null;
                }
                if (player.followedCustomer != null && player.followedCustomer == this)
                {
                    PlayerController.onGuidingStateChanged(false);//如果被踢走的顾客是当前正在跟随的，就取消玩家的被跟随状态
                    player.followedCustomer = null;
                }
            }
        }
    }

    private IEnumerator CustomerMove(Vector2Int targetPos)//顾客移动方法
    {
        isMoving = true;
        animator.SetBool("isWalking", true);
        if (stopCoroutine != null)
        {
            //如果正在停止动画的协程还在运行，就先停止它，避免动画被重置
            StopCoroutine(stopCoroutine);
            stopCoroutine = null;
        }

        Vector3 targetPosition = new Vector3(targetPos.x, transform.position.y, targetPos.y);
        while (transform.position != targetPosition)
        {
            //使用MoveTowards函数平滑移动位置，直到达到目标位置
            transform.position = Vector3.MoveTowards(transform.position, targetPosition, moveSpeed * Time.deltaTime);
            yield return null;
        }
        transform.position = targetPosition;
        isMoving = false;
        stopCoroutine = StartCoroutine(StopAnimation());
    }

    private IEnumerator CustomerRotate(Vector2Int targetPos)//顾客移动旋转方法
    {
        Vector3 targetDirection = new Vector3(targetPos.x - transform.position.x, 0, targetPos.y - transform.position.z);
        Quaternion targetRotation = Quaternion.LookRotation(targetDirection);
        while (transform.rotation != targetRotation)
        {
            //使用RotateTowards函数平滑旋转朝向，直到达到目标朝向
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, rotateSpeed * Time.deltaTime);
            yield return null;
        }
        transform.rotation = targetRotation;
    }

    private IEnumerator StopAnimation()//动画切换相关方法
    {
        yield return new WaitForSeconds(0.08f);
        animator.SetBool("isWalking", false);
    }

    //被踢飞的协程，参数是踢飞的方向和被踢之前的状态，眩晕结束后会恢复到之前的状态继续执行之前的逻辑
    public IEnumerator BeKicked(Vector2Int kickFaceDir)
    {
        if (stopKickedCoroutine != null)//这一步相当于重置眩晕状态了
        {
            StopCoroutine(stopKickedCoroutine);
        }
        if (currentState != CustomerState.Stunned)//如果当前状态不是被踢飞中，才记录之前的状态，否则就继续保持之前的状态不变，这样连续被踢飞就不会丢失之前的状态了
        {
            previousState = currentState;
        }
        if (stunEffect == null)//如果还没有眩晕特效，就实例化一个，否则就继续使用之前的特效，这样连续被踢飞就不会重复实例化特效了
        {
            stunEffect = Instantiate(Resources.Load<GameObject>("StunEffect1"), transform.position + Vector3.up * 1.5f, Quaternion.identity, this.transform);
        }
        CustomerFace currentFace = GetComponent<CustomerFace>();
        if (currentFace != null) currentFace.StartKickedFace();//调用顾客被踢后的脸部动画

        Vector2Int currentPos = new Vector2Int(Mathf.RoundToInt(transform.position.x), Mathf.RoundToInt(transform.position.z));
        Vector2Int targetGridPos = currentPos + kickFaceDir;//被踢飞的目标格子位置，根据踢飞方向计算得到

        if (GridMgr.Instance.isGridEmpty(targetGridPos) && currentPatience > 0)//如果目标格子不空了，就直接眩晕在原地，不移动了
        {
            if (currentState == CustomerState.Following || previousState == CustomerState.Following) pathToPlayer.Insert(0, currentPos);//把被踢飞之前的位置插入到路径列表的开头，这样眩晕结束后就会继续沿着原来的路径走下去
            isMoving = true;//能被踢飞的情况下肯定是不在移动中的，所以直接把状态设为正在移动

            Vector3 targetPosition = transform.position + new Vector3(kickFaceDir.x, 0, kickFaceDir.y);
            float elapsed = 0f;
            Vector3 startPostion = transform.position;
            while (elapsed < kickDuration)
            {
                elapsed += Time.deltaTime;
                float progress = elapsed / kickDuration;
                //float progress_2 = 1f - (1f - progress) * (1f - progress);//二次缓动函数，让被踢飞的动画看起来更自然

                Vector3 currentTargetPos = Vector3.Lerp(startPostion, targetPosition, progress);
                float heightOffset = 4f * progress * (1f - progress) * kickHeight;//正弦函数的垂直位移，周期为0到π，峰值为kickHeight
                
                currentTargetPos.y += heightOffset;//在水平位移的基础上叠加一个正弦函数的垂直位移，让被踢飞的动画看起来更自然
                transform.position = currentTargetPos;

                yield return null;
            }
            transform.position = targetPosition;
            GridMgr.Instance.EntityMove(currentPos, targetGridPos);//更新格子管理器中的实体位置，保持数据一致性
        }
        isMoving = false;

        currentState = CustomerState.Stunned;//改变顾客状态为被踢

        stopKickedCoroutine = StartCoroutine(IsStunned());
    }

    //被踢后调用
    private IEnumerator IsStunned()
    {
        yield return new WaitForSeconds(stunnedDuration);
        currentState = previousState;//眩晕结束后恢复到之前的状态，继续执行之前的逻辑
        Destroy(stunEffect);//销毁眩晕特效，如果之前的状态是跟随玩家，就继续跟随，如果之前的状态是上网，就继续上网，以此类推
        stunEffect = null;
    }


    #region 别了解，直接用的封装方法
    public void StartAscension()
    {
        StartCoroutine(AscendAndVanish());
    }
    private IEnumerator AscendAndVanish()
    {
        SkinnedMeshRenderer smr = GetComponentInChildren<SkinnedMeshRenderer>();

        // 【核心魔法】当你在代码里调用 smr.materials 时，
        // Unity 会自动在内存里为这个角色的每一件衣服创建一个“临时专属副本”。
        // 我们拿到的 activeMaterials，就是可以直接修改、且绝不会影响其他顾客的克隆体！
        Material[] activeMaterials = new Material[0];

        if (smr != null)
        {
            activeMaterials = smr.materials;

            // 遍历他身上的所有材质，用代码给它们进行“透明化手术”
            foreach (Material mat in activeMaterials)
            {
                MakeMaterialTransparent(mat);
            }
        }

        // 释放网格（让出位置）
        Vector2Int currentGrid = new Vector2Int(Mathf.RoundToInt(transform.position.x), Mathf.RoundToInt(transform.position.z));
        GridMgr.Instance.ClearGrid(currentGrid);

        float elapsed = 0f;

        // 开始物理升天和渐变
        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            float progress = elapsed / fadeDuration;

            // 1. 物理升空与旋转
            transform.position += Vector3.up * flySpeed * Time.deltaTime;
            transform.Rotate(Vector3.up, flyRotateSpeed * Time.deltaTime);

            // 2. 视觉渐变：修改刚刚做完手术的临时材质的 Alpha 值
            foreach (Material mat in activeMaterials)
            {
                // 兼容不同管线的颜色属性名
                string colorProp = mat.HasProperty("_BaseColor") ? "_BaseColor" : "_Color";
                if (mat.HasProperty(colorProp))
                {
                    Color c = mat.GetColor(colorProp);
                    c.a = Mathf.Lerp(1f, 0f, progress); // Alpha从1降到0
                    mat.SetColor(colorProp, c);
                }
            }

            yield return null;
        }

        // 动画结束，销毁顾客。刚才自动创建的临时材质副本也会随着死亡自动被垃圾回收！
        Destroy(gameObject);
    }
    /// <summary>
    /// 【透明化手术刀】
    /// 无论外面传进来的是什么不透明材质，强制将其底层渲染属性修改为透明模式。
    /// 这就相当于你在编辑器里手动把 Surface Type 选成了 Transparent。
    /// </summary>
    private void MakeMaterialTransparent(Material material)
    {
        // 如果是 URP 材质 (Lit/Simple Lit)
        if (material.HasProperty("_Surface"))
        {
            material.SetFloat("_Surface", 1); // 1 = Transparent
            material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetInt("_ZWrite", 0); // 关闭深度写入
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            material.EnableKeyword("_ALPHABLEND_ON");
        }
        // 如果是老版本的 Standard 材质
        else if (material.HasProperty("_Mode"))
        {
            material.SetFloat("_Mode", 2); // 2 = Fade, 3 = Transparent
            material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetInt("_ZWrite", 0);
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            material.EnableKeyword("_ALPHAPREMULTIPLY_ON");
        }
    }
    #endregion
}
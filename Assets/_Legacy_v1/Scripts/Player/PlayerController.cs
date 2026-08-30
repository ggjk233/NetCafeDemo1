using System;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;


public class PlayerController : MonoBehaviour
{
    public float moveSpeed = 5f;
    public float rotateSpeed = 100f;

    public Action<Vector2Int> onPlayerMoved;//玩家移动完成后的回调事件，参数为玩家当前所在的格子坐标
    public static Action<bool> onGuidingStateChanged;//玩家引导状态改变时的回调事件，参数为是否正在引导顾客
    public static Action<Vector2Int, Vector2Int> onPlayerActOver;//玩家动作完成后的回调事件，参数为玩家当前所在的格子坐标和玩家朝向的格子坐标

    private bool isMoving = false;//是否正在移动，如果正在移动就不接受输入，直到移动完成
    private bool isKicking = false;//是否正在踢，如果正在踢就不接受输入，直到踢完
    public CustomerObj followedCustomer;//正在跟随玩家的顾客对象
    public Vector2Int faceDir = new Vector2Int(0, 1);//玩家当前朝向，默认为向上，可以根据输入改变朝向，但不影响移动逻辑

    private Animator animator;//玩家动画组件
    private Coroutine stopCoroutine;//停止动画的协程，如果正在运行就先停止它，避免动画被重置
    private Coroutine stopKickCoroutine;//停止踢的协程，如果正在运行就先停止它，避免踢状态被重置

    private void Awake()
    {
        animator = GetComponent<Animator>();
    }

    private void Update()
    {
        if (isMoving || isKicking) return;

        //以下为玩家输入逻辑，根据WASD键控制玩家移动，先旋转玩家朝向，再判断目标格子是否为空，如果为空就移动玩家到目标格子
        //根据玩家输入的方向键，计算目标格子的位置，并且先旋转玩家朝向，再判断目标格子是否为空，如果为空就移动玩家到目标格子
        if (Input.GetKey(KeyCode.W))//向上方走
        {
            faceDir = new Vector2Int(0, 1);
            StartCoroutine(PlayerRotate(GetGrid(0, 1)));
            if (GridMgr.Instance.isGridEmpty(GetGrid(0, 1)))
            {
                GridMgr.Instance.EntityMove(GetGrid(0, 0), GetGrid(0, 1));
                StartCoroutine(PlayerMove(GetGrid(0, 1)));
            }
        }
        else if (Input.GetKey(KeyCode.S))//向下方走
        {
            faceDir = new Vector2Int(0, -1);
            StartCoroutine(PlayerRotate(GetGrid(0, -1)));
            if (GridMgr.Instance.isGridEmpty(GetGrid(0, -1)))
            {
                GridMgr.Instance.EntityMove(GetGrid(0, 0), GetGrid(0, -1));
                StartCoroutine(PlayerMove(GetGrid(0, -1)));
            }
        }
        else if (Input.GetKey(KeyCode.A))//向左方走
        {
            faceDir = new Vector2Int(-1, 0);
            StartCoroutine(PlayerRotate(GetGrid(-1, 0)));
            if (GridMgr.Instance.isGridEmpty(GetGrid(-1, 0)))
            {
                GridMgr.Instance.EntityMove(GetGrid(0, 0), GetGrid(-1, 0));
                StartCoroutine(PlayerMove(GetGrid(-1, 0)));
            }
        }
        else if (Input.GetKey(KeyCode.D))//向右方走
        {
            faceDir = new Vector2Int(1, 0);
            StartCoroutine(PlayerRotate(GetGrid(1, 0)));
            if (GridMgr.Instance.isGridEmpty(GetGrid(1, 0)))
            {
                GridMgr.Instance.EntityMove(GetGrid(0, 0), GetGrid(1, 0));
                StartCoroutine(PlayerMove(GetGrid(1, 0)));
            }
        }
        else if (Input.GetKeyDown(KeyCode.J))//交互键
        {
            Vector2Int faceGrid = GetGrid(faceDir.x, faceDir.y);
            EntityType entity = GridMgr.Instance.GetEntityAt(faceGrid);
            if (entity != null)
            {
                //如果玩家按下J键，并且面前有实体，就触发该实体的交互事件，参数为玩家当前所在的格子坐标和玩家当前朝向的格子坐标
                InteractWithFront(entity);
            }
        }
        else if (Input.GetKeyDown(KeyCode.K))//踢键
        {
            animator.SetTrigger("kick");
            isKicking = true;
            // 既然开始踢腿了，必须确保把残留的走路动画强行关掉
            animator.SetBool("isWalking", false);

            if (stopKickCoroutine != null)
            {
                StopCoroutine(stopKickCoroutine);
            }
            stopKickCoroutine = StartCoroutine(StopKick());

            Vector2Int faceGrid = GetGrid(faceDir.x, faceDir.y);
            EntityType entity = GridMgr.Instance.GetEntityAt(faceGrid);
            if (entity != null)
            {
                KickInFront(entity);
            }
        }
    }

    private Vector2Int GetGrid(int x, int z)
    {
        return new Vector2Int(
            Mathf.RoundToInt(transform.position.x + x),
            Mathf.RoundToInt(transform.position.z + z)
        );
    }

    private IEnumerator PlayerMove(Vector2Int targetGrid)
    {
        isMoving = true;
        animator.SetBool("isWalking", true);
        if (stopCoroutine != null)
        {
            //如果正在停止动画的协程还在运行，就先停止它，避免动画被重置
            StopCoroutine(stopCoroutine);
            stopCoroutine = null;
        }
        onPlayerMoved?.Invoke(targetGrid);//玩家移动完成后触发回调事件，通知其他脚本玩家当前所在的格子坐标

        Vector3 targetPosition = new Vector3(targetGrid.x, transform.position.y, targetGrid.y);
        while (transform.position != targetPosition)
        {
            //使用MoveTowards函数平滑移动玩家位置，直到达到目标位置
            transform.position = Vector3.MoveTowards(transform.position, targetPosition, moveSpeed * Time.deltaTime);
            yield return null;
        }
        transform.position = targetPosition;
        isMoving = false;

        onPlayerActOver?.Invoke(GetGrid(0, 0), faceDir);//玩家动作完成后触发回调事件，通知其他脚本玩家当前所在的格子坐标和玩家朝向的格子坐标

        stopCoroutine = StartCoroutine(StopAnimation());
    }
    private IEnumerator PlayerRotate(Vector2Int targetGrid)
    {
        Vector3 targetDirection = new Vector3(targetGrid.x - transform.position.x, 0, targetGrid.y - transform.position.z);
        Quaternion targetRotation = Quaternion.LookRotation(targetDirection);
        while (transform.rotation != targetRotation)
        {
            //使用RotateTowards函数平滑旋转玩家朝向，直到达到目标朝向
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, rotateSpeed * Time.deltaTime);
            yield return null;
        }
        transform.rotation = targetRotation;

        onPlayerActOver?.Invoke(GetGrid(0, 0), faceDir);//玩家动作完成后触发回调事件，通知其他脚本玩家当前所在的格子坐标和玩家朝向的格子坐标
    }

    private IEnumerator StopAnimation()
    {
        yield return new WaitForSeconds(0.08f);
        animator.SetBool("isWalking", false);
    }
    private IEnumerator StopKick()
    {
        yield return new WaitForSeconds(0.35f);
        isKicking = false;
    }

    private void InteractWithFront(EntityType entity)//与面前的实体交互，根据实体类型触发不同的交互事件
    {
        if (entity.eType == entityType.customer)
        {
            InteractWithCustomer(entity);
        }
        else if (entity.eType == entityType.PC)
        {
            InteractWithPC(entity);
        }
    }

    private void InteractWithCustomer(EntityType entity)
    {
        CustomerObj customer = entity.GetComponent<CustomerObj>();
        //如果面前的实体是顾客，并且该顾客没有在跟随玩家，并且玩家也没有被其他顾客跟随，就让该顾客开始跟随玩家
        if (customer != null && customer.currentState == CustomerState.Idle && followedCustomer == null)
        {
            followedCustomer = customer;//记录正在跟随玩家的顾客对象，方便后续取消跟随
            customer.currentState = CustomerState.Following;//改变顾客状态为跟随
            customer.pathToPlayer.Add(GetGrid(0, 0));

            onPlayerMoved += customer.MoveToPlayer;//订阅玩家移动完成后的回调事件，让顾客跟随玩家移动
            onGuidingStateChanged?.Invoke(true);//触发玩家引导状态改变的回调事件，通知其他脚本玩家正在引导顾客
        }
    }
    private void InteractWithPC(EntityType entity)
    {
        if (followedCustomer == null) return;//如果没有顾客在跟随玩家，就不触发交互事件
        Vector3 pcForward3D = entity.transform.forward;

        // 将 3D 的向量转换成网格的 2D 方向（四舍五入确保精确）
        Vector2Int pcFacingDir = new Vector2Int(
            Mathf.RoundToInt(pcForward3D.x),
            Mathf.RoundToInt(pcForward3D.z)
        );
        // 核心逻辑判断：玩家必须和电脑“面对面”
        // 如果电脑朝前 (0,1)，玩家必须朝后 (0,-1) 才能对视。
        if (faceDir + pcFacingDir != Vector2Int.zero) return;

        PcObj pc = entity.GetComponent<PcObj>();
        if (pc != null && !pc.occupied)
        {
            CustomerObj customer = followedCustomer.GetComponent<CustomerObj>();
            onPlayerMoved -= customer.MoveToPlayer;//取消订阅玩家移动完成后的回调事件，让顾客不再跟随玩家移动
            customer.pathToPlayer.Add(GetGrid(faceDir.x, faceDir.y));//让顾客移动到电脑前的格子，准备坐下
            followedCustomer = null;//清空正在跟随玩家的顾客对象
            pc.occupied = true;//占用该电脑格子，表示顾客已经坐下
            customer.occupiedPc = pc;//记录顾客占用的电脑对象，方便后续使用

            onGuidingStateChanged?.Invoke(false);//触发玩家引导状态改变的回调事件，通知其他脚本玩家不再引导顾客
        }
    }

    private void KickInFront(EntityType entity)
    {
        if (entity.eType == entityType.customer)
        {
            KickCustomer(entity);
        }
    }

    private void KickCustomer(EntityType entity)
    {
        CustomerObj customer = entity.GetComponent<CustomerObj>();
        if (customer != null && customer.currentState != CustomerState.Playing && !customer.isMoving)
        {
            Vector3 effPos = transform.position + new Vector3(faceDir.x * 0.5f, 0.5f, faceDir.y * 0.5f);
            Quaternion effRot = Quaternion.LookRotation(Camera.main.transform.position - effPos);

            Instantiate(Resources.Load("KickEffect1"), effPos, effRot);//生成踢击特效，位置在玩家面前0.5格，朝向面向摄像机
            customer.UpdatePatience(-1);
            customer.StartCoroutine(customer.BeKicked(faceDir));
        }
    }

    private void OnDestroy()
    {
        if (stopCoroutine != null)
        {
            StopCoroutine(stopCoroutine);
        }
    }
}

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ThiefCollector : MonoBehaviour
{
    ThiefBrain ThiefBrain;
    ThiefUIController uiController;

    private void Awake()
    {
        ThiefBrain = GetComponentInParent<ThiefBrain>();
        uiController = GetComponentInParent<ThiefUIController>();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (ThiefBrain.currentState != ThiefState.Seeking) return;

        CoinBehavior coinBehavior = other.GetComponent<CoinBehavior>();

        if (coinBehavior == null) return;

        // 1. 把金币回收掉（模拟被小偷吃掉）
        LevelManager.AllActiveCoins.Remove(coinBehavior);
        PoolMgr.Instance.PushObj(coinBehavior.gameObject);

        if (coinBehavior == ThiefBrain.targetCoin) ThiefBrain.targetCoin = null;

        // 2. 战利品 +1
        ThiefBrain.currentStolenCoins++;
        Debug.Log($"小偷偷到了金币！当前携带: {ThiefBrain.currentStolenCoins}/{ThiefBrain.maxStolenCapacity}");

        // 3. 检查包包满没满
        if (ThiefBrain.currentStolenCoins >= ThiefBrain.maxStolenCapacity)
        {
            uiController.TriggerEmotion(ThiefUIEmotion.Satisfy);
            ThiefBrain.ChangeState(ThiefState.Leaving);
        }
        else
        {
            // 没满，继续找下一个！
            ThiefBrain.FindNearestCoin();
        }
    }
}

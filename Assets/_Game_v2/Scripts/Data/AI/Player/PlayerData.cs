using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Player", menuName = "NetCafe/Player Data")]
public class PlayerData : ScriptableObject
{
    [Header("基础移动")]
    public float moveSpeed = 3f;
    public float rotateSpeed = 15f;
    public float runSpeed = 6.5f;

    [Header("移动时体力值")]
    public float maxStamina = 100f;
    [Tooltip("消耗体力的移动状态下，每秒消耗的体力。")]
    public float staminaDrainRate = 25f;
    [Tooltip("不处于消耗体力的移动状态时，每秒恢复的体力。")]
    public float staminaRegenRate = 10f;
    [Tooltip("停止消耗体力后，开始恢复前的等待时间。")]
    public float staminaRegenDelay = 1f;

    [Header("蓄力阶段参数配置")]
    public List<ChargeStage> chargeStages = new List<ChargeStage>();
}

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PcQteModifier : MonoBehaviour
{
    [Min(0f)]
    public float arrowScaleMultiplier = 1.5f; // 箭头缩放倍率，例如 1.5 表示放大到 1.5 倍

    public float interactToleranceBonus = 10f; // QTE 判定范围增加值
}

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PcQteModifier : MonoBehaviour, IPcQteModifier
{
    [Min(0f)]
    public float arrowScaleMultiplier = 2f; // 箭头缩放倍率，例如 1.5 表示放大到 1.5 倍

    public float interactToleranceBonus = 22.5f; // QTE 判定范围增加值

    public void ModifyPcQte(ref PcQtePanelSettings settings)
    {
        settings.originalQteArrowIconScale *= arrowScaleMultiplier;
        settings.interactTolerance += interactToleranceBonus;
    }
}

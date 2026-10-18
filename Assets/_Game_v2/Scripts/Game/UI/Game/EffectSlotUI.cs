using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class EffectSlotUI : MonoBehaviour
{
    public Sprite effectIcon;
    public Sprite effectSlotIcon;

    [Header("效果图层")]
    public Image effectIcon_Light;
    public Image effectSlotIcon_Light;
    public Image effectIcon_Dark;
    public Image effectSlotIcon_Dark;

    public bool HasRequiredImages()
    {
        return effectIcon_Light != null
            && effectSlotIcon_Light != null
            && effectIcon_Dark != null
            && effectSlotIcon_Dark != null;
    }
}

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public enum entityType//所有占地一格的东西
{
    PC,//电脑：重要组件，游戏流程的重要部分
    movable,//可移动的杂物：唯一的作用就是可以被移动，不参与交互等功能性作用，如箱子等
    immovable,//不可移动的杂物：唯一的作用就是占地，不参与交互功能性作用，例如柜台等
    customer,//顾客：会自主移动，也可以被玩家移动，游戏流程的重要部分
    vending,//售货机：不可移动，可以交互，游戏流程的重要部分
    player
}

public class EntityType : MonoBehaviour
{
    public entityType eType;
}

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public struct KickData
{
    public Vector3 kickDir;
    public float force;

    public KickData(Vector3 a, float b)
    {
        kickDir = a;
        force = b;
    }
}

public interface IKickable
{
    void GetKicked(KickData kickData, GameObject gameObject);// 受击方法，任何物体都可以调用它来让这个对象被踢飞
}

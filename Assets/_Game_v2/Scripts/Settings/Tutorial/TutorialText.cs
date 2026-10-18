using System.Collections;
using System.Collections.Generic;
using UnityEditor.Build;
using UnityEngine;

public class TutorialText : MonoBehaviour
{
    public static TutorialText Instance { get; private set; }

    public List<string> afterSpawn;

    public List<string> afterGameStart;

    public List<string> afterInteractNpc;
    private bool Npc_1 = false;

    public List<string> afterInteractPc;
    private bool hasPc = false;

    public List<string> afterNpc1HasNeed;
    [HideInInspector] public bool Npc1HasNeed = false;

    public List<string> npc1IsLeave;
    [HideInInspector] public bool npc1Leave = false;

    public List<string> npc2Spawn;
    [HideInInspector]
    public bool npc2spawned = false;

    public List<string> afterNpc2HasNeed;

    public List<string> npc2NeedFinish;

    public List<string> npc2IsLeave;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else Destroy(gameObject);
    }

    private void OnEnable()
    {
        MapBuilder.OnBuildComplete += Text_1;

        LevelManager.OnOperatingStarted += Text_2;
    }

    private void OnDestroy()
    {
        MapBuilder.OnBuildComplete -= Text_1;

        LevelManager.OnOperatingStarted -= Text_2;

        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void Text_1()
    {
        ToastManager.Instance.ShowMessages(afterSpawn);
    }

    private void Text_2()
    {
        ToastManager.Instance.ShowMessages(afterGameStart);
    }

    public void InteractCustomer()
    {
        if (Npc_1) return;
        ToastManager.Instance.ShowMessages(afterInteractNpc);
        Npc_1 = true;
    }

    public void InteractPc()
    {
        if (hasPc) return;
        ToastManager.Instance.ShowMessages(afterInteractPc);
        hasPc = true;
    }

    public void NpcHasNeed()
    {
        if (!Npc1HasNeed)
        {
            Npc1HasNeed = true;
            ToastManager.Instance.ShowMessages(afterNpc1HasNeed);
        }
        else
        {
            ToastManager.Instance.ShowMessages(afterNpc2HasNeed);
        }
    }

    public void NpcLeave()
    {
        if (!npc1Leave)
        {
            ToastManager.Instance.ShowMessages(npc1IsLeave);
            npc1Leave = true;
        }
        else
        {
            ToastManager.Instance.ShowMessages(npc2IsLeave);
        }
    }

    public void Npc2Spawned()
    {
        npc2spawned = true;
        ToastManager.Instance.ShowMessages(npc2Spawn);
    }

    public void NpcNeedFinish()
    {
        ToastManager.Instance.ShowMessages(npc2NeedFinish);
    }
}

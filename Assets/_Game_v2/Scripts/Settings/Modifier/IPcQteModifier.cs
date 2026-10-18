using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public interface IPcQteModifier
{
    void ModifyPcQte(ref PcQtePanelSettings settings);
}

using UdonSharp;
using UnityEngine;
using TMPro;

// 现实锚点面板上的可交互按钮：把点击转发成面板上的自定义事件
[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class RAS_Button : UdonSharpBehaviour
{
    public RAS_LocationPanel target;
    public string eventName = "";
    public TextMeshPro label;

    public override void Interact()
    {
        if (target == null) return;
        if (eventName == "") return;
        target.SendCustomEvent(eventName);
    }
}

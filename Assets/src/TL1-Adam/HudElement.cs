using UnityEngine;

// One item on the HUD (health, XP, ...). To add a new one, make a subclass,
// put it on a UI object, and add it to HudController's Elements list.
// Any team can subclass this in their own folder.
public abstract class HudElement : MonoBehaviour
{
    // Called every frame while the HUD is visible. Compare with the last value
    // you showed and only touch the UI when it changed.
    public abstract void Refresh(RunSession session);
}

using UnityEngine;

public class Attack_State: Enemy_State
{
    
    public new string Tick()
    {
        return "enemy attack";
    }
}//override to new
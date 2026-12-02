using UnityEngine;

// Base class: calls made through Pickup are dispatched to the actual subclass.
public class Pickup
{
    public virtual string Collect(PlayerStats player)
    {
        return "Generic pickup collected";
    }

//remove virtual here
    public virtual Color GetColor()
    {
        return Color.gray;
    }
}
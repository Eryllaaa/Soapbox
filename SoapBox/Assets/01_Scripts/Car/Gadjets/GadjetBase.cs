using UnityEngine;
public interface IGadjet 
{
    public void ActivateGadjet();

    public void DeactivateGadjet();
}
public class GadjetBase : MonoBehaviour, IGadjet
{
    [HideInInspector] public bool isActive;
    public float activationTime, gadjetTimer;

    public virtual void ActivateGadjet()
    {
        isActive = true;
    }

    public virtual void DeactivateGadjet()
    {
        isActive = false;
    }
}

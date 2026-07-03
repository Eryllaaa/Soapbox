using UnityEngine;

public class BoomerangProjectile : GadjetProjectileBase
{
    [SerializeField] private float spinSpeed = 30;

    public override void TickProjectile(float deltaTime)
    {
        base.TickProjectile(deltaTime);

        transform.rotation *= Quaternion.Euler(0, spinSpeed * deltaTime * Mathf.Abs(m_CurrentSpeed01), 0);
    }
}

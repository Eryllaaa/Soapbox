using System.Collections;
using UnityEngine;

public class GadjetProjectileBase : MonoBehaviour
{
    private const float MAX_LIFETIME = 99;
    private Coroutine lifetimeCoroutine;
    [SerializeField] protected AnimationCurve SpeedCurve;
    protected float m_MaxSpeed;
    protected float m_CurrentMaxLifetime;
    protected Vector3 m_CurrentDir;

    protected float m_CurrentSpeed01;
    protected float m_Lifetime;
    protected float m_CurrentSpeed;
    protected Vector3 m_Velocity;

    public virtual void InitializeProjectile(Vector3 Direction, float Speed, float lifetime = MAX_LIFETIME) 
    {
        transform.rotation = Quaternion.LookRotation(Direction);

        lifetimeCoroutine = StartCoroutine(ProjectileTimerCoroutine(lifetime));

        m_CurrentMaxLifetime = lifetime;
        m_CurrentDir = Direction;
        m_MaxSpeed = Speed;
    }
    public virtual void InitializeProjectile(Vector3 Direction, float Speed) 
    {
        InitializeProjectile(Direction, Speed, MAX_LIFETIME);
    }

    private void Update()
    {
        TickProjectile(Time.deltaTime);
    }

    public virtual void TickProjectile(float deltaTime) 
    {
        m_Lifetime += deltaTime;
        float lifetimeRatio = m_Lifetime / m_CurrentMaxLifetime;
        m_CurrentSpeed01 = SpeedCurve.Evaluate(lifetimeRatio);

        m_CurrentSpeed = m_CurrentSpeed01 * m_MaxSpeed;

        m_Velocity = m_CurrentDir * m_CurrentSpeed;

        transform.position += m_Velocity * deltaTime;
    }

    public virtual void DestroyProjectile() 
    { 
        StopCoroutine(lifetimeCoroutine);
        Destroy(gameObject);
    }

    private IEnumerator ProjectileTimerCoroutine(float lifetime) 
    { 
        yield return new WaitForSeconds(lifetime);
        DestroyProjectile();
    }
}

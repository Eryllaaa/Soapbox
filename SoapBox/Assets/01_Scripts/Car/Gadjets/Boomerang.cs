using UnityEngine;

public class Boomerang : GadjetBase
{
    [SerializeField] GameObject BoomerangProjectile;
    public override void ActivateGadjet()
    {
        base.ActivateGadjet();
    }

    public BoomerangProjectile ThrowBoomerang(Vector3 launchDir, float launchForce) 
    {
       BoomerangProjectile boomerang = Instantiate(BoomerangProjectile).GetComponent<BoomerangProjectile>();

       boomerang.InitializeProjectile(launchDir, launchForce);

       return boomerang;
    }
}

using UnityEngine;

[System.Serializable]
public class LaunchSpecial : TrapSpecial
{
    [SerializeField] private float launchVelocity = 6f;

    public override void OnHit(Bot bot)
    {
        bot.Launch(launchVelocity);
    }
}

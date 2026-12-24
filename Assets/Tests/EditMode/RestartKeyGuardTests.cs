using NUnit.Framework;
using Swarm.Game;

/// <summary>Space and Enter restart after a round ends, but never from a key held at the moment of death.</summary>
public class RestartKeyGuardTests
{
    [Test]
    public void FreshPressRestartsAfterRoundEndsWithNoKeyHeld()
    {
        var guard = new RestartKeyGuard();
        guard.Block(heldAtDeath: false);
        Assert.That(guard.Step(pressedThisFrame: true, heldNow: true), Is.True);
    }

    [Test]
    public void KeyHeldAtDeathDoesNotRestartWhileHeld()
    {
        var guard = new RestartKeyGuard();
        guard.Block(heldAtDeath: true);
        Assert.That(guard.Step(pressedThisFrame: false, heldNow: true), Is.False);
        Assert.That(guard.Step(pressedThisFrame: false, heldNow: true), Is.False);
    }

    [Test]
    public void KeyHeldAtDeathStillDoesNotRestartAfterRepeatedDownEvent()
    {
        var guard = new RestartKeyGuard();
        guard.Block(heldAtDeath: true);
        Assert.That(guard.Step(pressedThisFrame: true, heldNow: true), Is.False);
    }

    [Test]
    public void ReleaseThenPressRestarts()
    {
        var guard = new RestartKeyGuard();
        guard.Block(heldAtDeath: true);
        guard.Step(pressedThisFrame: false, heldNow: true);
        Assert.That(guard.Step(pressedThisFrame: false, heldNow: false), Is.False);
        Assert.That(guard.Step(pressedThisFrame: true, heldNow: true), Is.True);
    }

    [Test]
    public void ReleaseDuringTapDelayIsStillSeen()
    {
        // Released before the tap delay ends: the next press must still count.
        var guard = new RestartKeyGuard();
        guard.Block(heldAtDeath: true);
        guard.Step(pressedThisFrame: false, heldNow: false);
        Assert.That(guard.Step(pressedThisFrame: true, heldNow: true), Is.True);
    }

    [Test]
    public void NoPressMeansNoRestart()
    {
        var guard = new RestartKeyGuard();
        guard.Block(heldAtDeath: false);
        Assert.That(guard.Step(pressedThisFrame: false, heldNow: false), Is.False);
    }
}

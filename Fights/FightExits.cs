using GlobalEnums;
using UnityEngine;

namespace DebugMod.Fights;

/// <summary>
/// Keeps Hornet in the room of the fight. The gates of an arena only close once the fight has begun, and some have none
/// </summary>
internal static class FightExits
{
    // The same distance the game keeps
    private const float TOP_GAP = 0.2f;

    /// <summary>
    /// Called for as long as Hornet touches an exit, unless that is a door.
    /// Returns true if the exit is closed, in which case she has been moved out of it.
    /// </summary>
    public static bool Block(TransitionPoint exit, Collider2D heroCollider)
    {
        if (!FightManager.ExitsClosed) return false;

        HeroController hero = HeroController.instance;
        if (DebugMod.noclip || hero.cState.hazardDeath || hero.cState.hazardRespawning
            || GameManager.instance.GameState != GameState.PLAYING)
        {
            return true;
        }

        Bounds exitBounds = exit.GetComponent<Collider2D>().bounds;
        Bounds heroBounds = heroCollider.bounds;

        // The game does the same when Hornet touches an exit she can't use at that moment, for example while binding
        switch (exit.GetGatePosition())
        {
            case GatePosition.left:
                PushSideways(hero, exitBounds.max.x - heroBounds.min.x);
                break;
            case GatePosition.right:
                PushSideways(hero, exitBounds.min.x - heroBounds.max.x);
                break;
            case GatePosition.top:
                hero.rb2d.linearVelocity = new Vector2(hero.rb2d.linearVelocity.x, 0f);
                hero.transform.Translate(0f, exitBounds.min.y - heroBounds.max.y - TOP_GAP, 0f, Space.World);
                break;
            case GatePosition.bottom:
                // Some are too wide to get out of again
                RespawnFromPit(hero);
                break;
        }

        return true;
    }

    private static void PushSideways(HeroController hero, float distance)
    {
        hero.rb2d.linearVelocity = new Vector2(0f, hero.rb2d.linearVelocity.y);
        hero.transform.Translate(distance, 0f, 0f, Space.World);
    }

    // What the game does for pits that deal no damage. Not through TakeDamage(), which would ignore this while invincible
    private static void RespawnFromPit(HeroController hero)
    {
        hero.HeroDamaged();
        hero.RegainControl();
        hero.StartAnimationControl();
        hero.StartCoroutine(hero.DieFromHazard(HazardType.PIT, 0f));
    }
}

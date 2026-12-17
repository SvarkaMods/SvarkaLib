using System;
using System.Collections.Generic;
using RimWorld;
using SvarkaLib.Core;
using SvarkaLib.Patching;
using SvarkaLib.Settings;
using Verse;

namespace SvarkaLib.Content
{
    public class SvarkaBulletExtension : DefModExtension
    {
        public float igniteChance = 0f;
        public float empBonusDamage = 0f;
        public float healShooterAmount = 0f;
        public int stunTicks = 0;
        public float explosiveRadius = 0f;
        public DamageDef explosiveDamageDef;
        public int explosiveDamageAmount = 15;
        public HediffDef applyHediff;
        public float hediffSeverity = 0.25f;
        public float hediffChance = 1f;
    }

    public class SvarkaBullet : Bullet
    {
        protected override void Impact(Thing hitThing, bool blockedByShield = false)
        {
            Thing shooter = launcher;
            IntVec3 impactPos = Position;
            Map impactMap = Map;
            var ext = def?.GetModExtension<SvarkaBulletExtension>();

            base.Impact(hitThing, blockedByShield);

            if (blockedByShield) return;

            SmartPatcher.Trigger("Combat.Impact", shooter, hitThing, impactPos, impactMap);

            if (SvarkaLibMod.Settings != null && !SvarkaLibMod.Settings.enableCombatExtensions)
                return;

            if (ext != null)
                CombatEffectsHelper.ApplyAll(shooter, hitThing, impactPos, impactMap, ext);
        }
    }

    public static class CombatEffectsHelper
    {
        public static void ApplyAll(Thing launcher, Thing hitThing, IntVec3 pos, Map map, SvarkaBulletExtension ext)
        {
            SafeLogger.RunSafe("CombatEffectsHelper", () =>
            {
                if (ext.explosiveRadius > 0f && map != null && pos.InBounds(map))
                {
                    GenExplosion.DoExplosion(
                        center: pos,
                        map: map,
                        radius: ext.explosiveRadius,
                        damType: ext.explosiveDamageDef ?? DamageDefOf.Bomb,
                        instigator: launcher,
                        damAmount: ext.explosiveDamageAmount);
                }

                if (hitThing != null)
                {
                    if (ext.igniteChance > 0f)
                        TryIgnite(launcher, hitThing, ext.igniteChance);

                    if (ext.empBonusDamage > 0f)
                        ApplyEmpBonus(launcher, hitThing, ext.empBonusDamage);

                    if (ext.stunTicks > 0 && hitThing is Pawn stunPawn && !stunPawn.Dead && stunPawn.stances?.stunner != null)
                        stunPawn.stances.stunner.StunFor(ext.stunTicks, launcher);

                    if (ext.applyHediff != null && ext.hediffSeverity > 0f && Rand.Value < ext.hediffChance && hitThing is Pawn targetPawn && !targetPawn.Dead)
                        HealthUtility.AdjustSeverity(targetPawn, ext.applyHediff, ext.hediffSeverity);
                }

                if (ext.healShooterAmount > 0f && launcher != null)
                    HealShooterMinor(launcher, ext.healShooterAmount);
            });
        }

        public static void TryIgnite(Thing launcher, Thing hitThing, float chance)
        {
            if (Rand.Value >= chance) return;

            if (hitThing is Pawn pawn && !pawn.Dead && pawn.Spawned)
                FireUtility.TryAttachFire(pawn, 0.25f, launcher);
            else if (hitThing is Building building && building.Spawned && building.Map != null)
                FireUtility.TryStartFireIn(building.Position, building.Map, 0.25f, launcher);
        }

        public static void ApplyEmpBonus(Thing launcher, Thing hitThing, float amount)
        {
            if (!hitThing.Spawned || hitThing.MapHeld == null) return;
            hitThing.TakeDamage(new DamageInfo(DamageDefOf.EMP, amount, 0f, -1f, launcher));
        }

        public static void HealShooterMinor(Thing launcher, float amount)
        {
            if (launcher is not Pawn pawn || pawn.Dead || pawn.health?.hediffSet == null)
                return;

            float remaining = amount;
            List<Hediff> hediffs = pawn.health.hediffSet.hediffs;

            for (int i = hediffs.Count - 1; i >= 0 && remaining > 0f; i--)
            {
                if (hediffs[i] is Hediff_Injury injury && injury.CanHealNaturally())
                {
                    float heal = Math.Min(injury.Severity, remaining);
                    injury.Heal(heal);
                    remaining -= heal;
                }
            }
        }
    }
}

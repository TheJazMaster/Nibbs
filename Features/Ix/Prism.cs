using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using HarmonyLib;
using Microsoft.Extensions.Logging;
using Nickel;
using TheJazMaster.Nibbs.Actions;
using TheJazMaster.Nibbs.Artifacts;
using TheJazMaster.Nibbs.Characters;
using static TheJazMaster.Nibbs.Features.Ix.AngledAttacksManager;

namespace TheJazMaster.Nibbs.Features.Ix;

public class PrismManager
{
	private static ModEntry Instance => ModEntry.Instance;
	private static Harmony Harmony => Instance.Harmony;
	private static IxManager IxManager => Instance.IxManager;
	private static IModData ModData => ModEntry.Instance.Helper.ModData;

	public PrismManager() {
		Harmony.TryPatch(
			logger: Instance.Logger,
			original: AccessTools.DeclaredMethod(typeof(ASpawn), nameof(ASpawn.Begin)),
			postfix: new HarmonyMethod(GetType(), nameof(ASpawn_Begin_Postfix))
		);
	}

	private static AAttack CopyAttack(AAttack attack) {
		var ret = Mutil.DeepCopy(attack);
		if (ret.cardOnHit != null) ret.cardOnHit = ret.cardOnHit.CopyWithNewId();
		return ret;
	}

	public class RefractorObject : StuffBase
	{
        public required RefractorStats refractor;

        public override List<CardAction>? GetActionsOnShotWhileInvincible(State s, Combat c, bool wasPlayer, int damage)
		{
            if (!refractor.DoesRefract(this) || AffectDamageDoneManager.AttackContext == null) {
				if (bubbleShield) {
                    bubbleShield = false;
                    return null;
                }
				c.DestroyDroneAt(s, x, wasPlayer);
				return null;
			}
			refractor.AfterHit(s, c, AffectDamageDoneManager.AttackContext, this);
			var attack = CopyAttack(AffectDamageDoneManager.AttackContext);
			attack.fromDroneX = x;
			ModData.SetModData(attack, RefractKey, ModData.GetModDataOrDefault(attack, RefractKey, 0) + 1);
			var ret = refractor.Refract(s, c, attack, this);
			if (ret != null) return [new ARefractedAttack {
				attacks = ret,
				destroyAfter = refractor.DestroyAfter(s, c, attack, this) ? this : null,
				wasPlayer = wasPlayer
			}];
			else return null;
		}

        public override List<CardAction>? GetActionsOnDestroyed(State s, Combat c, bool wasPlayer, int worldX)
        {
            if (wasPlayer && s.EnumerateAllArtifacts().OfType<HealingCrystalsArtifact>().FirstOrDefault() is { } artifact && artifact.active) {
                artifact.active = false;
                return [
					new AHeal {
						healAmount = 2,
						targetPlayer = true,
						artifactPulse = artifact.Key()
					}
				];
            }
            return [];
        }

        public override bool Invincible() => AffectDamageDoneManager.AttackContext != null && refractor.DoesRefract(this);

        public override Spr? GetIcon() => refractor.GetIcon(this);

		public override void Render(G g, Vec v)
		{
            refractor.Render(g, v, this);
		}

        public override List<Tooltip> GetTooltips() => refractor.GetTooltips(this);

		public override string GetDialogueTag() => refractor.GetDialogueTag();
    }

	public abstract class RefractorStats
	{
		public double animDuration;
		public double animOffset;

		public abstract List<CardAction>? Refract(State s, Combat c, in AAttack attack, StuffBase stuff);
		public abstract bool DestroyAfter(State s, Combat c, in AAttack attack, StuffBase stuff);
        public virtual void AfterHit(State s, Combat c, in AAttack attack, StuffBase stuff) { }
        public virtual bool DoesRefract(StuffBase stuff) => true;
        public abstract Spr? GetIcon(StuffBase stuff);
        public abstract void Render(G g, Vec v, StuffBase stuff);
        public abstract List<Tooltip> GetTooltips(StuffBase stuff);
		public abstract string GetDialogueTag();
		internal static (int, double) GetPrismAnimationProgress(double time, double duration, double cutoff, double steepness, int sprCount, int cycles) {
			// A nice curve, normalized to [-1, 1]
			double progress = Math.Atan(steepness*(time % duration - duration/2)) * 2 / Math.PI;
			// Extend the curve, clamp what goes over and stretch to [0, 1/cycles]
			progress = (Math.Clamp(progress/cutoff, -1, 1) + 1) / (2*cycles);
			// Add a fraction based on which cycle this is
			progress += ((int)(time/duration % cycles)) * (1.0/cycles);
			// Return nearest valid integer for frame number
			return ((int)((progress * sprCount + 0.5) % sprCount), progress % 1);
		}
    }

	public class Prism : RefractorStats
	{

		public Prism() {
			animDuration = BaseAnimDuration * (0.85 + Mutil.NextRand()*0.3);
			animOffset = Mutil.NextRand();
		}

        public override List<CardAction>? Refract(State s, Combat c, in AAttack attack, StuffBase stuff) {
			// if (s.EnumerateAllArtifacts().OfType<RayleighScatteringArtifact>().FirstOrDefault() is not null) {
			// 	return [
			// 		SetTo1(CopyAttack(attack)).ApplyModData(SidewaysAttackKey, Sideways.LEFT),
			// 		SetTo1(CopyAttack(attack)).ApplyModData(SidewaysAttackKey, Sideways.RIGHT),
			// 		SetTo1(CopyAttack(attack))
			// 	];
			// }
            return [
				SetTo1(CopyAttack(attack)).ApplyModData(SidewaysAttackKey, Sideways.LEFT),
				SetTo1(CopyAttack(attack)).ApplyModData(SidewaysAttackKey, Sideways.RIGHT)
			];

			static AAttack SetTo1(AAttack attack) {
                attack.damage = 1;
                return attack;
            }
		}

        public override bool DestroyAfter(State s, Combat c, in AAttack attack, StuffBase stuff) => false;

        public override Spr? GetIcon(StuffBase stuff) => IxManager.PrismIcon;

		private const double BaseAnimDuration = 7;
		private const double Cutoff = .71;
		private const double Steepness = 1.04;
		private List<Spr> GetSprs() => IxManager.PrismSprites;

		public override void Render(G g, Vec v, StuffBase stuff)
		{
			(int animationFrame, _) = GetPrismAnimationProgress(g.time + animOffset*animDuration, animDuration, Cutoff, Steepness, GetSprs().Count, 2);
			stuff.DrawWithHilight(g, GetSprs()[animationFrame], v + stuff.GetOffset(g));
		}

		public override List<Tooltip> GetTooltips(StuffBase stuff) => [
			new GlossaryTooltip("midrow.prism") {
				TitleColor = Colors.midrow,
				Icon = IxManager.PrismIcon,
				Title = ModEntry.Instance.Localizations.Localize(["midrow", "prism", "name"]),
				Description = ModEntry.Instance.Localizations.Localize(["midrow", "prism", "description"]),
			}
		];

        public override string GetDialogueTag() => "prism";
    }

	public class PerfectPrism : Prism
	{
		public PerfectPrism() {
			animDuration = BaseAnimDuration * (0.85 + Mutil.NextRand()*0.3);
			animOffset = Mutil.NextRand();
		}

		public override List<CardAction>? Refract(State s, Combat c, in AAttack attack, StuffBase stuff) {
			// if (s.EnumerateAllArtifacts().OfType<RayleighScatteringArtifact>().FirstOrDefault() is not null) {
			// 	return [
			// 		CopyAttack(attack).ApplyModData(SidewaysAttackKey, Sideways.LEFT),
			// 		CopyAttack(attack).ApplyModData(SidewaysAttackKey, Sideways.RIGHT),
			// 		CopyAttack(attack)
			// 	];
			// }
			return [
				CopyAttack(attack).ApplyModData(SidewaysAttackKey, Sideways.LEFT),
				CopyAttack(attack).ApplyModData(SidewaysAttackKey, Sideways.RIGHT)
			];
		}
        public override void AfterHit(State s, Combat c, in AAttack attack, StuffBase stuff) {}
        public override bool DestroyAfter(State s, Combat c, in AAttack attack, StuffBase stuff) => false;

        public override Spr? GetIcon(StuffBase stuff) => IxManager.PerfectPrismIcon;

		private const double BaseAnimDuration = 5;
		private const double Cutoff = .6;
		private const double Steepness = 4.8;
		private readonly Color glowColor = new("ffae00");
		private List<Spr> GetSprs() => IxManager.PerfectPrismSprites;
		public override void Render(G g, Vec v, StuffBase stuff)
		{
			(int animationFrame, double progress) = GetPrismAnimationProgress(g.time + animOffset*animDuration, animDuration, Cutoff, Steepness, GetSprs().Count, 1);
			double progressSquared = progress-0.5; progressSquared *= progressSquared*4;
			Glow.Draw(g.boxes.Last().rect.xy + stuff.GetGetRect().CenterOffset() - new Vec(0, 1), 40 - 5*progressSquared, glowColor.gain(0.3));
			stuff.DrawWithHilight(g, GetSprs()[animationFrame], v + stuff.GetOffset(g));
		}

		public override List<Tooltip> GetTooltips(StuffBase stuff) => [
			new GlossaryTooltip("midrow.prism") {
				TitleColor = Colors.midrow,
				Icon = IxManager.PerfectPrismIcon,
				Title = ModEntry.Instance.Localizations.Localize(["midrow", "perfectPrism", "name"]),
				Description = ModEntry.Instance.Localizations.Localize(["midrow", "perfectPrism", "description"]),
			}
		];

		public override string GetDialogueTag() => "perfect_prism";
    }

	public class Mirror : RefractorStats
	{
        public bool flipped;

		public Mirror() {
			animDuration = BaseAnimDuration * (0.85 + Mutil.NextRand()*0.3);
			animOffset = Mutil.NextRand();
		}

        public override List<CardAction>? Refract(State s, Combat c, in AAttack attack, StuffBase stuff) {
            bool left = attack.targetPlayer ^ flipped ^ stuff.targetPlayer;
            // if (s.EnumerateAllArtifacts().OfType<RayleighScatteringArtifact>().FirstOrDefault() is not null) {
			// 	return [
			// 		Flip(CopyAttack(attack)).ApplyModData(SidewaysAttackKey, left ? Sideways.LEFT : Sideways.RIGHT),
			// 		Flip(CopyAttack(attack))
			// 	];
			// }
			return [
				Flip(CopyAttack(attack)).ApplyModData(SidewaysAttackKey, left ? Sideways.LEFT : Sideways.RIGHT),
			];

			static AAttack Flip(AAttack attack) {
				if (attack.targetPlayer) attack.cardOnHit = null;
				attack.targetPlayer = !attack.targetPlayer;
				if (attack.targetPlayer && attack.dialogueSelector == null) {
					if (attack.armorize) attack.dialogueSelector = ".SmartMirrorArmor";
					else if (attack.weaken || attack.brittle || ModData.GetModDataOrDefault(attack, FluxManager.FluxenKey, false)) attack.dialogueSelector = ".StupidMirrorArmor";
				}
				return attack;
			}
		}

		public override bool DestroyAfter(State s, Combat c, in AAttack attack, StuffBase stuff) => attack.damage > 0;

		public override Spr? GetIcon(StuffBase stuff) => flipped ? IxManager.MirrorIconFlipped : IxManager.MirrorIcon;

		private const double BaseAnimDuration = 5;
		private const double Cutoff = .55;
		private const double Steepness = 1;
		private static List<Spr> GetSprs() => IxManager.MirrorSprites;
		public override void Render(G g, Vec v, StuffBase stuff)
		{
			(int animationFrame, _) = GetPrismAnimationProgress(g.time + animOffset*animDuration, animDuration, Cutoff, Steepness, GetSprs().Count, 2);
			stuff.DrawWithHilight(g, GetSprs()[animationFrame], v + stuff.GetOffset(g), flipped, stuff.targetPlayer);
		}

		public override List<Tooltip> GetTooltips(StuffBase stuff) => [
			new GlossaryTooltip("midrow.mirror") {
				TitleColor = Colors.midrow,
				Icon = IxManager.MirrorIcon,
				Title = ModEntry.Instance.Localizations.Localize(["midrow", "mirror", "name"]),
				Description = ModEntry.Instance.Localizations.Localize(["midrow", "mirror", "description"]),
			}
		];

		public override string GetDialogueTag() => "mirror";
	}

	public static void ASpawn_Begin_Postfix(ASpawn __instance, State s, Combat c) {
		if (__instance.thing is RefractorObject refractor) {
			if (s.storyVars.lastNamedDroneSpawned == null || refractor.refractor is PerfectPrism)
				s.storyVars.lastNamedDroneSpawned = refractor.GetDialogueTag();
		}
	}
}
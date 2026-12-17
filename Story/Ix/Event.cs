using Nanoray.PluginManager;
using System.Collections.Generic;

namespace TheJazMaster.Nibbs.Story.Ix;

internal class IxEventDialogue() : BaseDialogue(
	ModEntry.Instance.IxManager.IxCharacter.CharacterType,
	ModEntry.Instance.Package.PackageRoot.GetRelativeDirectory("I18n/en/Ix").GetRelativeFile("events.json")
) {
	internal void Inject()
	{
		var nodePresets = new Dictionary<string, StoryNode> {
			{$"LoseCharacterCard_{characterType}", new StoryNode {
				oncePerRun = true,
				bg = "BGSupernova",
			}},
			{$"CrystallizedFriendEvent_{characterType}", new StoryNode {
				oncePerRun = true,
				bg = "BGCrystalizedFriend",
			}},
			{$"ChoiceCardRewardOfYourColorChoice_{characterType}", new StoryNode {
				oncePerRun = true,
				bg = "BGBootSequence",
			}},
			{"ShopkeeperInfinite", new StoryNode {
				lookup = [
					"shopBefore"
				],
				bg = "BGShop",
			}},
			{"RunStartFirst", new StoryNode {
				lookup = [
					"zone_first"
				],
				priority = true,
				once = true,
			}},
			{"Batboy", new StoryNode {
				lookup = [
					"before_batboy"
				],
				priority = false,
				once = true,
				requiredScenes = [
					"Batboy_1"
				],
			}},
			{"AfterCrystal", new StoryNode {
				lookup = [
					"after_crystal"
				],
      			bg = "BGCrystalNebula",
				once = true,
			}},
			{"Jumbo", new StoryNode {
				lookup = [
					"miner_midcombat"
				],
				priority = true,
				once = true,
				requiredScenes = [
					"Miner_1"
				]
			}},
			{"Knight_1", new StoryNode {
				lookup = [
					"before_knight"
				],
				bg = "BGCastle",
				priority = true,
				once = true,
				requiredScenes = [
					"Knight_1"
				]
			}},
			{"Knight_2", new StoryNode {
				lookup = [
					"before_knight"
				],
				bg = "BGCastle",
				priority = true,
				once = true,
				requiredScenes = [
					"TheJazMaster.Nibbs::Ix_Knight_1"
				]
			}},
			{"Knight_Midfight", new StoryNode {
				lookup = [
					"knight_duel"
				],
				allPresent = [
					"knight",
					TranslateChar("Ix")
				],
				oncePerCombat = true,
				choiceFunc = nameof(Events.KnightCombatChoices),
				requiredScenes = [
					"TheJazMaster.Nibbs::Ix_Knight_1"
				]
			}},
			{"StartZ1", new StoryNode {
				lookup = [
					"zone_first"
				],
				requiredScenes = [
					"TheJazMaster.Nibbs::Ix_RunStartFirst"
				],
				once = true,
			}},
			{"StartZ2", new StoryNode {
				lookup = [
					"zone_lawless"
				],
				once = true,
			}},
			{"StartZ3", new StoryNode {
				lookup = [
					"zone_three"
				],
				once = true,
			}},
			{"IsaacPolluting_2", new StoryNode {
				lookup = [
					"zone_lawless"
				],
				allPresent = [
					TranslateChar("Isaac"),
					TranslateChar("Ix")
				],
				once = true,
				requiredScenes = [
					"TheJazMaster.Nibbs::Ix_StartZ3_Isaac"
				]
			}},
			{"IsaacPolluting_3", new StoryNode {
				lookup = [
					"before_theCobalt"
				],
				allPresent = [
					TranslateChar("Isaac"),
					TranslateChar("Ix")
				],
				once = true,
				bg = "BGTheCobalt",
				requiredScenes = [
					"TheJazMaster.Nibbs::Ix_IsaacPolluting_2"
				]
			}},
			{"BuriedRelic", new StoryNode {
				lookup = [
					"before_stone"
				],
				bg = "BGStoneGuyDialogue",
				requiredScenes = [
					"StoneGuy_1"
				],
				once = true,
			}},
			{"RiggsAfterEvilRiggs", new StoryNode {
				lookup = [
					"after_pirateBoss"
				],
				allPresent = [
					TranslateChar("Riggs"),
					TranslateChar("Ix")
				],
				requiredScenes = [
					"PirateBoss_1"
				],
				once = true,
			}},
		};

		InjectStory(nodePresets);
		ModEntry.Instance.Helper.Events.OnLoadStringsForLocale += (_, e) => InjectLocalizations(e);
	}

	internal override NodeType GetNodeType()
	{
		return NodeType.@event;
	}

	internal override bool FlipPortrait(string who)
	{
		return who != TranslateChar("Ix");
	}
}
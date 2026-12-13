Scriptname CompanionRecall:MainScript extends Quest
{Companion Recall, on CompanionRecall_Quest. The Mod Configuration Menu (MCM) calls RecallFromKey, at the end of this file, when the player presses the key bound on the mod's page. One press brings the player's followers: the current companion and Dogmeat (the game's Followers quest), Daniel (the Creation otm06_remnantcompanion.esm, when installed) and Heather Casdin (llamaCompanionHeatherv2.esp, when installed, through her own transponder item).

Nothing runs between presses: no timer and no event.}

ReferenceAlias Property Companion Auto Const Mandatory
{Fallout4.esm, the Followers quest's alias 0: the current companion. FollowersScript.SetCompanion, called as its defaults have it, puts the actor it hires here, so a mod's companion hired through that function is here too.}
ReferenceAlias Property DogmeatCompanion Auto Const Mandatory
{Fallout4.esm, the Followers quest's alias 5: Dogmeat while he is with the player.}
ActorValue Property FollowerState Auto Const Mandatory
{Fallout4.esm. The actor value the Followers quest sets to wait or follow.}
GlobalVariable Property iFollower_Com_Follow Auto Const Mandatory
{Fallout4.esm. The value of FollowerState that means follow: FollowersScript's follow command sets it.}

; Daniel is kept by his Creation's own follower quest, not by the Followers quest. Looked up by file name on each
; press, so this plugin needs no master for him and loads without the Creation.
String Property DanielPlugin = "otm06_remnantcompanion.esm" AutoReadOnly
; OTM06_Follower; its alias 0 is named Companion.
Int Property DanielQuestID = 0x00AA82 AutoReadOnly

; Heather Casdin is hired by her own scripts and is in neither quest. Her mod's transponder item is what calls
; her, so the key uses a carried one. The four form IDs were read from version 2.7 of her plugin.
String Property HeatherPlugin = "llamaCompanionHeatherv2.esp" AutoReadOnly
; llamaMoveMePotion, "Heather's Transponder".
Int Property HeatherTransponderID = 0x04F2AE AutoReadOnly
; llamaCompanionHiredFaction: she is in it while she is hired.
Int Property HeatherHiredFactionID = 0x0357EA AutoReadOnly
; llamaDismissOverride: 2 while she is assigned to a settlement, when her transponder gives itself back and shows
; a notice, and nothing else.
Int Property HeatherDismissStateID = 0xB30B67 AutoReadOnly
; Her placed actor, which her own scripts' HeatherActor property points at.
Int Property HeatherActorID = 0x00D157 AutoReadOnly
; How long the key waits for her transponder to come back before it gives up, in seconds counted in steps of
; HeatherWaitStep. The real time is longer, since each look at the inventory takes time too.
Float Property HeatherWaitSeconds = 5.0 AutoReadOnly
Float Property HeatherWaitStep = 0.1 AutoReadOnly
; How long the key first waits to see the transponder leave the inventory. Whether the game takes the item
; before EquipItem returns is not known: if it does, this wait ends at its first look.
Float Property HeatherTakenSeconds = 1.0 AutoReadOnly
; A recall that started longer ago than this no longer blocks the key, in seconds of real time.
Float Property BusySeconds = 30.0 AutoReadOnly

; The real time (seconds since the game was started) at which the recall that runs now began, or below 0 while
; none runs: presses in quick succession make one recall. A function of this script runs alone until it calls out,
; and the test and the set below have no call between them (the limit and the clock are read before the test).
; The mark is kept by a save. A mark from another run of the game (later than the clock now) or older than
; BusySeconds counts as none, so a recall that never reached its end, whatever the reason, blocks the key for
; BusySeconds at most and not for good. The price: a recall that waits longer than that with a menu open no longer
; holds a second press back.
Float startedAt = -1.0

Function RecallCompanions()
	Float limit = BusySeconds
	Float now = Utility.GetCurrentRealTime()
	If startedAt >= 0.0 && now >= startedAt && now - startedAt < limit
		Return
	EndIf
	startedAt = now
	; If the key fires with a menu open, the move happens once every menu is closed, where the player stands then.
	While Utility.IsInMenuMode()
		Utility.Wait(0.1)
	EndWhile
	Actor player = Game.GetPlayer()
	Float follow = iFollower_Com_Follow.GetValue()
	Recall(Companion.GetActorReference(), player, follow)
	Recall(DogmeatCompanion.GetActorReference(), player, follow)
	If Game.IsPluginInstalled(DanielPlugin)
		Quest danielQuest = Game.GetFormFromFile(DanielQuestID, DanielPlugin) as Quest
		If danielQuest
			ReferenceAlias danielAlias = danielQuest.GetAlias(0) as ReferenceAlias
			If danielAlias
				Recall(danielAlias.GetActorReference(), player, follow)
			EndIf
		EndIf
	EndIf
	; Last, since it waits for her script.
	RecallHeather(player)
	startedAt = -1.0
EndFunction

Function Recall(Actor follower, Actor player, Float follow)
	; Only a living, enabled actor on the player's team is moved. The Followers quest makes a companion a teammate
	; when it takes them and ends that when it dismisses them, and a quest that holds a companion for a scene may
	; end it too: such a companion is left as the quest set them.
	If follower == None || follower.IsDead() || follower.IsDisabled() || !follower.IsPlayerTeammate()
		Return
	EndIf
	; Ends "wait here".
	follower.SetValue(FollowerState, follow)
	; Onto the player's own spot: the one place known to be walkable and on the player's side of every wall.
	follower.MoveTo(player)
	; Makes them pick their AI package again, which ends a "stay" given in command mode.
	follower.EvaluatePackage(True)
EndFunction

Function RecallHeather(Actor player)
	; Uses a carried transponder with Actor.EquipItem, the function the base game's PA_MedicPumpScript uses a
	; carried stimpak with, so that her own script runs with its own checks and gives the item back at its end.
	; Nothing here moves her or changes anything of hers.
	If !Game.IsPluginInstalled(HeatherPlugin)
		Return
	EndIf
	Potion transponder = Game.GetFormFromFile(HeatherTransponderID, HeatherPlugin) as Potion
	Faction hired = Game.GetFormFromFile(HeatherHiredFactionID, HeatherPlugin) as Faction
	GlobalVariable dismissState = Game.GetFormFromFile(HeatherDismissStateID, HeatherPlugin) as GlobalVariable
	Actor heather = Game.GetFormFromFile(HeatherActorID, HeatherPlugin) as Actor
	; Another version of her mod may hold other records at these IDs: one that is missing or of another kind
	; leaves her alone. A record of the right kind that is not hers is not caught.
	If transponder == None || hired == None || dismissState == None || heather == None
		Return
	EndIf
	; Only while she is hired: her transponder would hire a dismissed Heather again, and the key leaves every
	; other dismissed companion alone. Not while she is assigned to a settlement: her script refuses then.
	If heather.IsDead() || heather.IsDisabled() || !heather.IsInFaction(hired) || dismissState.GetValue() == 2.0
		Return
	EndIf
	; Without one carried the use would still start her script (inferred: the base game's HC_ManagerScript starts
	; effects with potions the player does not carry, by the same function), which would then add one: none
	; carried, no use.
	Int carried = player.GetItemCount(transponder)
	If carried < 1
		Return
	EndIf
	player.EquipItem(transponder, False, True)
	; Her script runs on its own from here and gives the item back as its last step for a hired Heather. The key
	; stays busy meanwhile, so a second press cannot start a second run beside the first: first until the item
	; is seen to be gone, then until the count is back, each wait with its limit.
	Float waited = 0.0
	While player.GetItemCount(transponder) >= carried && waited < HeatherTakenSeconds
		Utility.Wait(HeatherWaitStep)
		waited += HeatherWaitStep
	EndWhile
	waited = 0.0
	While player.GetItemCount(transponder) < carried && waited < HeatherWaitSeconds
		Utility.Wait(HeatherWaitStep)
		waited += HeatherWaitStep
	EndWhile
EndFunction

Function RecallFromKey() Global
	; What the MCM key calls. A key that calls a function on the quest itself did nothing in the game in an
	; earlier build of this design; a global function that fetches the quest does.
	CompanionRecall:MainScript main = Game.GetFormFromFile(0x000800, "CompanionRecall.esp") as CompanionRecall:MainScript
	If main
		main.RecallCompanions()
	EndIf
EndFunction

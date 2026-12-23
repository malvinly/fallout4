Scriptname CollectorsGlow:MainScript extends Quest
{Collectors Glow, on CollectorsGlow_Quest. Every 3 seconds it looks for bobbleheads and perk magazines lying near the player, plays the chosen effect shader on each and keeps each in a reference collection, one per kind, which that kind's objective points at (compass, on-screen and map markers). On a key it makes dead bodies and ash or goo piles near the player glow for a set time. Every switch, distance and colour is a global the MCM page writes.

Kept cheap on purpose: one timer; a kind with both switches off and nothing held runs no search; a look that finds nothing nearby and holds nothing ends there; bodies are looked for only when the key is pressed.}

Group Keywords
	Keyword Property BobbleheadKeyword Auto Const Mandatory
	{Fallout4.esm. Of what the search for bobbleheads returns, items with this one count. The search does not ask for it: another mod can put it on everyday items such as bottles and toys, and each of those nearby would come back on every look.}
	Keyword Property FeaturedItem Auto Const Mandatory
	{Fallout4.esm. The search for bobbleheads asks for this one. The game has it on its bobbleheads and perk magazines, and on unique weapons, armor and keys.}
	Keyword Property PerkMagKeyword Auto Const Mandatory
	{Fallout4.esm. The search for magazines asks for this one, and it alone makes an item a perk magazine.}
	Keyword Property BlockWorkshopInteractionKeyword Auto Const Mandatory
	{Fallout4.esm. The game's bobblehead stand and magazine rack put it on the copies they show, which are not marked.}
	Keyword Property IsAshpile Auto Const Mandatory
	{Fallout4.esm. On the ash and goo piles that stand in for a body.}
EndGroup

Group Records
	FormList Property Shaders Auto Const Mandatory
	{One effect shader per colour preset, in the order of the MCM page's colour lists.}
	RefCollectionAlias Property Bobbleheads Auto Const Mandatory
	{This quest's alias 0. Objective 0 targets it.}
	RefCollectionAlias Property Magazines Auto Const Mandatory
	{The magazine quest's alias 0. Its objective 0 targets it.}
	Quest Property MagazineQuest Auto Const Mandatory
	{A quest of its own for the magazines' objective, so the Pip-Boy tracks the two kinds separately. It carries no script.}
	Quest Property CorpseQuest Auto Const Mandatory
	{Started on the key and stopped again at once: starting it fills Corpses.}
	RefCollectionAlias Property Corpses Auto Const Mandatory
	{The corpse quest's alias 0: dead actors in the loaded area within CorpseDistanceUnits, the closest first.}
EndGroup

Group Settings
	GlobalVariable Property BobbleheadHighlight Auto Const Mandatory
	GlobalVariable Property BobbleheadMarker Auto Const Mandatory
	GlobalVariable Property BobbleheadDistance Auto Const Mandatory
	{Metres.}
	GlobalVariable Property BobbleheadColour Auto Const Mandatory
	{A place in Shaders, from 0.}
	GlobalVariable Property MagazineHighlight Auto Const Mandatory
	GlobalVariable Property MagazineMarker Auto Const Mandatory
	GlobalVariable Property MagazineDistance Auto Const Mandatory
	GlobalVariable Property MagazineColour Auto Const Mandatory
	GlobalVariable Property CorpseDistance Auto Const Mandatory
	GlobalVariable Property CorpseColour Auto Const Mandatory
	GlobalVariable Property CorpseSeconds Auto Const Mandatory
	GlobalVariable Property CorpseSkipEmpty Auto Const Mandatory
	GlobalVariable Property CorpseDistanceUnits Auto Const Mandatory
	{Written here before the corpse quest starts: CorpseDistance in game units, which its alias compares against.}
EndGroup

; The one timer of this script. A second StartTimer with the same ID replaces the first.
Int Property ScanTimer = 1 AutoReadOnly
Float Property ScanSeconds = 3.0 AutoReadOnly
; Game units in a metre (a unit is 1.428 cm).
Float Property UnitsPerMetre = 70.0 AutoReadOnly
; An item is taken within the distance and let go beyond 1.5 times it, so one at the edge is not taken and dropped
; in turn (each new item shows the objective again).
Float Property KeepFactor = 1.5 AutoReadOnly

; The place in Shaders of the shader each kind's held items wear now, or -1 for none.
Int shownBobblehead = -1
Int shownMagazine = -1
; True while the key's work runs, so presses in quick succession make one look.
Bool corpsesBusy = False
; Set by ScanKind: whether its last call took a new item.
Bool tookNew = False
; Set on every load and cleared by the next look, which then stops and plays the shader again on every held item:
; whether a loaded game still shows a shader played before the save is not known, and this is right either way.
; A flag the look takes, not a reset of the two numbers above: a look that a save caught halfway goes on after
; the load and would write its own result over a reset.
Bool playAgain = False
; True while a look runs. A look caught halfway by a save goes on after the load, and the timer started on load
; must not begin a second one beside it.
Bool looking = False
Int skipped = 0

Event OnQuestInit()
	RegisterForRemoteEvent(Game.GetPlayer(), "OnPlayerLoadGame")
	StartTimer(ScanSeconds, ScanTimer)
EndEvent

Event Actor.OnPlayerLoadGame(Actor akSender)
	playAgain = True
	corpsesBusy = False
	; Also starts the timer again should it ever have stopped
	StartTimer(1.0, ScanTimer)
EndEvent

Event OnTimer(int aiTimerID)
	If looking && skipped < 5
		; A look is running and starts the next timer when it ends. Should it never end, the sixth timer in a
		; row that finds it running looks anyway, so the mod cannot stop for good.
		skipped += 1
		StartTimer(ScanSeconds, ScanTimer)
		Return
	EndIf
	skipped = 0
	looking = True
	Bool again = playAgain
	playAgain = False
	Actor player = Game.GetPlayer()
	shownBobblehead = ScanKind(player, Self, Bobbleheads, FeaturedItem, BobbleheadKeyword, BobbleheadHighlight.GetValue() > 0, BobbleheadMarker.GetValue() > 0, BobbleheadDistance.GetValue(), BobbleheadColour.GetValueInt(), shownBobblehead, again)
	shownMagazine = ScanKind(player, MagazineQuest, Magazines, PerkMagKeyword, PerkMagKeyword, MagazineHighlight.GetValue() > 0, MagazineMarker.GetValue() > 0, MagazineDistance.GetValue(), MagazineColour.GetValueInt(), shownMagazine, again)
	looking = False
	StartTimer(ScanSeconds, ScanTimer)
EndEvent

EffectShader Function ShaderAt(Int index)
	; None for -1; the first preset for a number outside the list
	If index < 0
		Return None
	EndIf
	If index >= Shaders.GetSize()
		index = 0
	EndIf
	Return Shaders.GetAt(index) as EffectShader
EndFunction

Int Function ScanKind(Actor player, Quest owner, RefCollectionAlias held, Keyword search, Keyword needed, Bool highlight, Bool marker, Float metres, Int colour, Int shown, Bool again)
	; One look for one kind. Returns the place in Shaders of the shader its held items wear afterwards, or -1.
	; Called only from OnTimer, which lets one look run at a time. again: the first look after a load, which stops
	; and plays the shader on every item it keeps.
	tookNew = False
	Int heldCount = held.GetCount()
	If !highlight && !marker && heldCount == 0
		Return -1
	EndIf
	Float radius = metres * UnitsPerMetre
	ObjectReference[] near
	If highlight || marker
		near = player.FindAllReferencesWithKeyword(search, radius * KeepFactor)
	EndIf
	Int nearCount = near.Length
	Int wanted = -1
	If highlight
		wanted = colour
		If wanted < 0 || wanted >= Shaders.GetSize()
			wanted = 0
		EndIf
	EndIf
	If nearCount == 0 && heldCount == 0
		; Nothing near and nothing held. The objective can still be shown when the game itself dropped a held item.
		If owner.IsObjectiveDisplayed(0)
			owner.SetObjectiveDisplayed(0, False)
		EndIf
		Return wanted
	EndIf
	EffectShader oldShader = ShaderAt(shown)
	EffectShader newShader = ShaderAt(wanted)

	; Out: picked up, switched off or out of range. Kept items change shader when the switch or the colour changed.
	Int i = heldCount - 1
	While i >= 0
		ObjectReference item = held.GetAt(i)
		If item == None
			; An empty slot cannot be removed by reference and would keep the objective shown: empty the collection.
			; The shader is stopped on every item first, so none keeps a glow nothing holds any more. What is still
			; in range is taken again below.
			If oldShader
				Int j = held.GetCount() - 1
				While j >= 0
					ObjectReference other = held.GetAt(j)
					If other
						oldShader.Stop(other)
					EndIf
					j -= 1
				EndWhile
			EndIf
			held.RemoveAll()
			i = 0
		; A picked-up item is tested for by its container: while the collection holds it, the search still returns
		; it at the place it lay
		ElseIf nearCount == 0 || near.Find(item) < 0 || item.IsDisabled() || item.GetContainer()
			If oldShader
				oldShader.Stop(item)
			EndIf
			held.RemoveRef(item)
		ElseIf wanted != shown || again
			If oldShader
				oldShader.Stop(item)
			EndIf
			If newShader
				newShader.Play(item)
			EndIf
		EndIf
		i -= 1
	EndWhile

	; In: not held yet, of this kind, not a copy on a stand or rack, drawn (the shader needs the item's 3D; an
	; item not drawn yet is taken at a later look) and within the distance
	i = 0
	While i < nearCount
		ObjectReference item = near[i]
		If item && held.Find(item) < 0 && item.HasKeyword(needed) && !item.HasKeyword(BlockWorkshopInteractionKeyword) && item.Is3DLoaded() && item.GetDistance(player) <= radius
			held.AddRef(item)
			If newShader
				newShader.Play(item)
			EndIf
			tookNew = True
		EndIf
		i += 1
	EndWhile

	; The objective, and with it the markers
	If marker && held.GetCount() > 0
		If !owner.IsObjectiveDisplayed(0)
			owner.SetObjectiveDisplayed(0, True)
			owner.SetActive(True)
		ElseIf tookNew
			; Shown again so the new item gets its marker
			owner.SetObjectiveDisplayed(0, False)
			Utility.Wait(0.3)
			owner.SetObjectiveDisplayed(0, True)
		EndIf
	ElseIf owner.IsObjectiveDisplayed(0)
		owner.SetObjectiveDisplayed(0, False)
	EndIf
	Return wanted
EndFunction

Function ShowCorpses()
	; The key. Dead actors come from the corpse quest's alias, which the game fills when the quest starts; ash and
	; goo piles are activators, not actors, and come from a keyword search. A pile is never tested for being empty:
	; what it holds is not on the pile.
	If corpsesBusy
		Return
	EndIf
	corpsesBusy = True
	Actor player = Game.GetPlayer()
	Float radius = CorpseDistance.GetValue() * UnitsPerMetre
	Float seconds = CorpseSeconds.GetValue()
	Bool skipEmpty = CorpseSkipEmpty.GetValue() > 0
	EffectShader shader = ShaderAt(CorpseColour.GetValueInt())
	If shader && seconds > 0
		CorpseDistanceUnits.SetValue(radius)
		If CorpseQuest.IsRunning()
			; Left running by a save made mid-look: stopped here, and the next press looks again
			CorpseQuest.Stop()
		ElseIf CorpseQuest.IsStopped() && CorpseQuest.Start()
			Int i = Corpses.GetCount() - 1
			While i >= 0
				ObjectReference body = Corpses.GetAt(i)
				If body && body.Is3DLoaded() && !(skipEmpty && body.GetItemCount() == 0)
					shader.Play(body, seconds)
				EndIf
				i -= 1
			EndWhile
			CorpseQuest.Stop()
			; Wait, for two seconds at most, until the quest has stopped, so the next press finds it ready
			Int waits = 0
			While !CorpseQuest.IsStopped() && waits < 20
				Utility.Wait(0.1)
				waits += 1
			EndWhile
		EndIf
		ObjectReference[] piles = player.FindAllReferencesWithKeyword(IsAshpile, radius)
		Int p = piles.Length - 1
		While p >= 0
			If piles[p] && piles[p].Is3DLoaded()
				shader.Play(piles[p], seconds)
			EndIf
			p -= 1
		EndWhile
	EndIf
	corpsesBusy = False
EndFunction

Function ShowCorpsesFromKey() Global
	; What the MCM key calls. A key that calls a function on the quest itself did nothing in the game; a global
	; function that fetches the quest does.
	CollectorsGlow:MainScript main = Game.GetFormFromFile(0x000800, "CollectorsGlow.esp") as CollectorsGlow:MainScript
	If main
		main.ShowCorpses()
	EndIf
EndFunction

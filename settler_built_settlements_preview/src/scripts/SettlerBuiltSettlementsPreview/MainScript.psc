Scriptname SettlerBuiltSettlementsPreview:MainScript extends Quest
{Shows what Settler Built Settlements will build at the settlement the player is in, as one red see-through model without collision (Sanctuary: one for each stage not built yet), and takes it away again. The plans themselves are never touched. It also goes by itself when a save is loaded and when the player leaves the settlement. The Mod Configuration Menu calls ToggleFromKey, at the end of this file. Nothing runs while no preview is shown.}

WorldSpace Property Commonwealth Auto Const Mandatory

; The plans, one entry each in every list. The plans of one settlement share a plugin.
Static[] Property Ghosts Auto Const Mandatory
{The whole plan as one model.}
Float[] Property GhostX Auto Const Mandatory
Float[] Property GhostY Auto Const Mandatory
Float[] Property GhostZ Auto Const Mandatory
Float[] Property Reach Auto Const Mandatory
{How far from the model's place the key works, in game units.}
String[] Property PlanPlugins Auto Const Mandatory
Int[] Property PlanMarkers Auto Const Mandatory
{The marker that Settler Built Settlements switches on when the plan is built.}

; How often, in seconds, a shown preview looks whether the player is still at its settlement.
Float Property LookEvery = 3.0 AutoReadOnly
; For how many seconds after a press the key does nothing.
Float Property Pause = 1.0 AutoReadOnly

ObjectReference[] shown
String shownPlugin = ""
Bool busy = False
Float lastPress = 0.0

Event OnQuestInit()
	RegisterForRemoteEvent(Game.GetPlayer(), "OnPlayerLoadGame")
EndEvent

Event Actor.OnPlayerLoadGame(Actor akSender)
	; A press may have been under way when the save was made. It goes on now: wait for its end. One that has not ended
	; after a minute never will: then what it placed goes too, and the key works again.
	Int waits = 0
	While busy && waits < 120
		Utility.Wait(0.5)
		waits += 1
	EndWhile
	If busy || shownPlugin != ""
		HideByItself()
	EndIf
EndEvent

Event OnTimer(int aiTimerID)
	; A press can run while this asks where the player is. So ask first, then look at what is shown and act at once:
	; between that look and HideByItself setting busy, no call lets another press in.
	If shownPlugin == ""
		Return
	EndIf
	String here = PluginHere()
	If shownPlugin == ""
		Return
	EndIf
	If !busy && here != shownPlugin
		HideByItself()
	Else
		StartTimer(LookEvery)
	EndIf
EndEvent

Function HideByItself()
	busy = True
	Hide()
	Debug.Notification("Settler Built Settlements Preview: off")
	busy = False
EndFunction

Function Toggle()
	; Counted from the start of the game program, so after a restart the last press can lie ahead: then it does not count.
	Float now = Utility.GetCurrentRealTime()
	If busy || (now >= lastPress && now - lastPress < Pause)
		Return
	EndIf
	busy = True
	String here = PluginHere()
	String was = shownPlugin
	If was != ""
		Hide()
	EndIf
	If was != "" && (here == "" || here == was)
		Debug.Notification("Settler Built Settlements Preview: off")
	ElseIf here == ""
		Debug.Notification("Settler Built Settlements Preview: no building plan here")
	Else
		Show(here)
	EndIf
	lastPress = Utility.GetCurrentRealTime()
	busy = False
EndFunction

; The plugin of the nearest plan in reach, or nothing.
String Function PluginHere()
	Actor player = Game.GetPlayer()
	If player.GetWorldSpace() != Commonwealth
		Return ""
	EndIf
	Float px = player.GetPositionX()
	Float py = player.GetPositionY()
	String found = ""
	Float nearest = 0.0
	Int i = 0
	While i < Ghosts.Length
		Float dx = px - GhostX[i]
		Float dy = py - GhostY[i]
		Float away = dx * dx + dy * dy
		If away < Reach[i] * Reach[i] && (found == "" || away < nearest)
			found = PlanPlugins[i]
			nearest = away
		EndIf
		i += 1
	EndWhile
	Return found
EndFunction

Function Show(String plugin)
	Bool found = False
	Bool unbuilt = False
	shown = new ObjectReference[0]
	Int i = 0
	While i < Ghosts.Length
		If PlanPlugins[i] == plugin
			ObjectReference marker = Game.GetFormFromFile(PlanMarkers[i], plugin) as ObjectReference
			If marker
				found = True
				If marker.IsDisabled()
					unbuilt = True
					; Placed switched off, put in its spot, then switched on. Kept by the save until the key takes it away.
					ObjectReference made = Game.GetPlayer().PlaceAtMe(Ghosts[i], 1, True, True, False)
					If made
						shown.Add(made)
						made.SetAngle(0.0, 0.0, 0.0)
						made.SetPosition(GhostX[i], GhostY[i], GhostZ[i])
						made.Enable()
						If !shown
							; The load handler gave this press up meanwhile, and nothing would take this one away.
							made.Disable()
							made.Delete()
						EndIf
					EndIf
				EndIf
			EndIf
		EndIf
		i += 1
	EndWhile
	If shown.Length > 0
		shownPlugin = plugin
		StartTimer(LookEvery)
		Debug.Notification("Settler Built Settlements Preview: on")
	ElseIf unbuilt
		Debug.Notification("Settler Built Settlements Preview: could not be placed")
	ElseIf found
		Debug.Notification("Settler Built Settlements Preview: already built here")
	Else
		Debug.Notification("Settler Built Settlements Preview: the plan for this settlement was not found")
	EndIf
EndFunction

Function Hide()
	CancelTimer()
	Int i = 0
	While shown && i < shown.Length
		shown[i].Disable()
		shown[i].Delete()
		i += 1
	EndWhile
	shown = None
	shownPlugin = ""
EndFunction

Function ToggleFromKey() Global
	; A key that calls a function on the quest itself did nothing in Companion Recall; this way works there.
	SettlerBuiltSettlementsPreview:MainScript main = Game.GetFormFromFile(0x000800, "Settler Built Settlements Preview.esp") as SettlerBuiltSettlementsPreview:MainScript
	If main
		main.Toggle()
	EndIf
EndFunction

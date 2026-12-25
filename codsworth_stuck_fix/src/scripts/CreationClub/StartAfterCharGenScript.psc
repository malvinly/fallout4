Scriptname CreationClub:StartAfterCharGenScript extends Quest
{Starts a Creation Club quest once the player has left Vault 111. Stands in for the game's own script of this name.}
; Codsworth Stuck Fix. Copyright (C) 2026 Malvin Ly. GPL-3.0-or-later.
;
; Game version 1.10.163 has an older script of this name. Each quest that carries it asks the main quest a question
; every time the main quest sets a stage, and such a question can lock the main quest up. This one does what the
; script of game version 1.11.240 does: it goes by the stage number it is told. How the two are held against each
; other: development.md.
;
; Saves, plugins and other scripts know this script by names: its own and those of its properties, its variable, its
; state and its functions. They are the names of the game's script and must stay so.

Quest Property MQ102 Auto Const Mandatory
{The quest to wait for: the main quest, or another a mod sets.}
Int Property MyStageToSet Auto Const Mandatory
{The stage to set on this quest when the time has come.}
Int Property CharGenStageToWatch = 10 Auto Const
{The stage of MQ102 to wait for. 10 of the main quest is the exit from the vault.}

Int CCCharGenTimer = 10 ; the timer's ID, not its length

; The one question to the main quest: is it past that stage already? Then start in a while. If not, listen.
Event OnInit()
    If MQ102.GetStageDone(CharGenStageToWatch)
        StartTimer(5.0, CCCharGenTimer)
        GotoState("WaitingToStart")
    Else
        RegisterForRemoteEvent(MQ102, "OnStageSet")
    EndIf
EndEvent

; Every stage the main quest sets ends up here. Nothing is asked of the main quest.
Event Quest.OnStageSet(Quest akQuest, Int aiStage, Int aiItem)
    If aiStage == CharGenStageToWatch
        If GetStageDone(MyStageToSet) == False
            SetCreationStage()
        EndIf
    EndIf
EndEvent

State WaitingToStart
    Event OnTimer(Int aiTimer)
        If aiTimer == CCCharGenTimer
            If GetStageDone(MyStageToSet) == False
                SetCreationStage()
            EndIf
        EndIf
    EndEvent
EndState

Function SetCreationStage()
    SetStage(MyStageToSet)
EndFunction

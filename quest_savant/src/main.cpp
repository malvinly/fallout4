// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 Malvin Ly
//
// Quest Savant: an F4SE plugin for Fallout 4.
//
// When the game pays the XP of a completed quest, Idiot Savant always triggers: x3 with rank 1, x5 with rank 2,
// also while rank 3's XP boost is running. Other XP sources and other perks are left alone, and a character
// without the perk is not affected. The perk's own entries do the multiplying and its own script runs, so a
// forced trigger does everything a natural one does: the Vault Boy, the "Bright Ideas" count and, for a
// character with rank 3, the 60-second XP boost that the script casts on every trigger.
//
// Four places of the game are hooked:
//   1. the call that pays a completed quest's XP, to mark the thread while it runs;
//   2. the visitor that checks each perk entry of an entry point, to note, while the mark is set, whether the
//      entry is one of Idiot Savant rank 1's or rank 2's;
//   3. the condition function GetRandomPercent, which answers 0 for such an entry;
//   4. the condition function HasMagicEffect, which answers "no" for such an entry when asked about the
//      Idiot Savant XP boost effect.
// The decisions are in logic.h, the checks of what was found in scan.h. This file finds the places, wires them
// up and, each time the game has loaded its data, reads which perk entries are Idiot Savant's.
//
// Finding them. Nothing is taken at a fixed address. Each place is found through the Address Library or by name
// and then checked by what is actually there, because the library's lookup does not fail cleanly: an ID missing
// from the middle of a newer database comes back as the next ID's address. If a check fails, nothing is hooked
// and the log says why. What cannot be caught here is the library's own stop: with no Address Library for the
// running game version, or with an ID beyond the end of the database, the library itself shows an error and
// closes the game. That can happen when the game starts or when it has loaded its data, never during play: no
// hook looks anything up.
//
// What is not checked, because it is compiled in from the library's headers: the layout of a perk record and of
// a form, the layout of the game's table of all forms, and the arguments of the hooked functions.

#include <F4SE/F4SE.h>
#include <RE/Fallout.h>

#include "guard.h"
#include "logic.h"
#include "scan.h"

// From Windows: the entry of the function table (.pdata) that covers an address, or null.
extern "C" __declspec(dllimport) void* __stdcall RtlLookupFunctionEntry(std::uint64_t a_address, std::uint64_t* a_imageBase, void* a_historyTable);

namespace
{
	// Address Library IDs, as found in Fallout 4 1.11.240: QuestExperience has one caller, CompleteQuest, which
	// every way of completing a quest goes through (a stage flagged to complete it, a script, the console).
	constexpr REL::ID CompleteQuest{ 2207732 };    // sets a quest completed, then calls QuestExperience
	constexpr REL::ID QuestExperience{ 2232995 };  // pays a completed quest's XP

	// What QuestExperience answers is not known and is passed on as it comes, in case its caller reads it.
	using QuestExperience_t = std::uintptr_t(void* a_player, void* a_quest);
	using VisitPerkEntry_t = std::uint32_t(void* a_visitor, void* a_entry);
	using Condition_t = RE::SCRIPT_FUNCTION::ConditionFunction_t;

	// The game's own functions. Each is set before the hook that calls it is written.
	QuestExperience_t* g_questExperience{ nullptr };
	VisitPerkEntry_t*  g_visitPerkEntry{ nullptr };
	Condition_t*       g_getRandomPercent{ nullptr };
	Condition_t*       g_hasMagicEffect{ nullptr };

	QuestSavant::ForcedEntries g_forcedEntries;
	std::atomic<bool>          g_installed{ false };  // all four hooks are in place
	std::atomic<bool>          g_forced{ false };     // a roll has been forced since the game started
	std::atomic_flag           g_logged;

	// ---- the four hooks ----

	std::uintptr_t QuestExperienceHook(void* a_player, void* a_quest)
	{
		const auto result = QuestSavant::PayQuestExperience([&] { return g_questExperience(a_player, a_quest); });

		// The one line a hook writes to the log, once, and only here: after the game's function has returned,
		// not while the game is checking a condition.
		if (g_forced.load(std::memory_order_relaxed) && !g_logged.test_and_set())
			REX::INFO("first quest XP with Idiot Savant's roll set to 0");
		return result;
	}

	std::uint32_t VisitPerkEntryHook(void* a_visitor, void* a_entry)
	{
		// The entry is only compared by address; nothing of it is read.
		return QuestSavant::CheckPerkEntry(
			[&] { return g_forcedEntries.Contains(a_entry); },
			[&] { return g_visitPerkEntry(a_visitor, a_entry); });
	}

	// A condition function's second argument is the condition's first parameter, so it is named a_param1 here:
	// for HasMagicEffect it holds the effect asked about, as the game's own HasMagicEffect reads it. (The
	// library's declaration of the type calls that argument "a_param2".) Seen in the running game with an
	// earlier build of this plugin, which answered for the boost effect by the same argument.
	bool GetRandomPercentHook(RE::ConditionCheckParams& a_data, void* a_param1, void* a_param2, float& a_result)
	{
		if (!QuestSavant::ForcesRoll())
			return g_getRandomPercent(a_data, a_param1, a_param2, a_result);

		a_result = 0.0f;
		g_forced.store(true, std::memory_order_relaxed);
		return true;
	}

	bool HasMagicEffectHook(RE::ConditionCheckParams& a_data, void* a_param1, void* a_param2, float& a_result)
	{
		// The effect is looked at only for a forced entry, whose conditions are Idiot Savant's own.
		const auto effect = [&] {
			const auto form = static_cast<const RE::TESForm*>(a_param1);
			return form ? form->GetFormID() : 0;
		};
		if (!QuestSavant::HidesEffect(effect))
			return g_hasMagicEffect(a_data, a_param1, a_param2, a_result);

		a_result = 0.0f;
		return true;
	}

	// ---- finding the four places ----

	// The game's image in memory, its size taken from its PE header.
	QuestSavant::Image GameImage()
	{
		const auto base = REX::FModule::GetExecutingModule().GetBaseAddress();
		const auto header = base + *reinterpret_cast<const std::int32_t*>(base + 0x3C);  // the PE header
		const auto size = *reinterpret_cast<const std::uint32_t*>(header + 0x50);        // SizeOfImage
		return { reinterpret_cast<const std::uint8_t*>(base), size, base };
	}

	// The address of the call of QuestExperience in CompleteQuest, or 0. The call is searched for rather than
	// taken at a fixed offset, so a game update that only moves it inside the function does not matter. The
	// search stays inside CompleteQuest, whose extent comes from the game's function table; if either ID came
	// back as some other function's address, no such call is there and the search finds nothing. Nor does it
	// when the function calls QuestExperience at two places: hooking one of two would be half a hook.
	std::uintptr_t FindQuestExperienceCall(const QuestSavant::Image& a_image, std::uintptr_t a_target)
	{
		const auto start = CompleteQuest.address();
		if (!a_image.Holds(start, 1))
			return 0;

		struct RuntimeFunction
		{
			std::uint32_t begin, end, unwind;
		};
		std::uint64_t imageBase{ 0 };
		const auto    function = static_cast<const RuntimeFunction*>(RtlLookupFunctionEntry(start, &imageBase, nullptr));
		if (!function)
			return 0;
		return QuestSavant::FindCallInFunction(a_image, start, imageBase, function->begin, function->end, a_target);
	}

	// The game's table row of a condition function, by name, or null. The library has the same search, but it
	// trusts the table's address and length; this one checks every pointer before following it.
	RE::SCRIPT_FUNCTION* FindConditionFunction(const QuestSavant::Image& a_image, std::string_view a_name)
	{
		// The table's length in 1.11.240. A longer table only hides its later rows from this search; a shorter
		// one is followed by other data of the game, which is read but only ever matched by name.
		constexpr std::size_t rows{ 818 };
		const auto            row = QuestSavant::FindNamedRow(
					   a_image, RE::ID::SCRIPT_FUNCTION::ScriptFunctions.address(), rows, sizeof(RE::SCRIPT_FUNCTION),
					   offsetof(RE::SCRIPT_FUNCTION, functionName), offsetof(RE::SCRIPT_FUNCTION, conditionFunction), a_name);
		return reinterpret_cast<RE::SCRIPT_FUNCTION*>(row);
	}

	// ---- Idiot Savant's perk entries ----

	struct PerkRead
	{
		std::uint32_t             perk;
		std::vector<const void*>* entries;
	};

	// Appends the addresses of a perk's entries; false if the game's table of forms does not hold a perk of that
	// ID. The table is read without taking its lock, because taking it means calling a function at an address
	// this plugin cannot check. It is read when the game says it has finished loading its data, and only read.
	// Should a form be added at that very moment the lookup can miss; the perk then counts as not found, the
	// log says so, and nothing is forced until the game loads its data again.
	bool ReadPerkEntries(void* a_context)
	{
		const auto& read = *static_cast<PerkRead*>(a_context);

		const auto                                   image = GameImage();
		RE::BSTHashMap<std::uint32_t, RE::TESForm*>* forms{ nullptr };
		if (!image.Read(RE::ID::TESForm::AllForms.address(), forms) || !forms)
			return false;

		const auto found = forms->find(read.perk);
		if (found == forms->end() || !found->second)
			return false;

		const auto  form = found->second;
		const auto& entries = static_cast<const RE::BGSPerk*>(form)->perkEntries;  // not read unless it is a perk
		const auto  isPerk = form->GetFormType() == RE::ENUM_FORM_ID::kPERK;
		if (!QuestSavant::IsThePerk(read.perk, form->GetFormID(), isPerk, isPerk ? entries.size() : 0))
			return false;

		for (const auto entry : entries) {
			if (entry)
				read.entries->push_back(entry);
		}
		return true;
	}

	// F4SE calls this. The message acted on comes twice around every load of the game's data: with "false"
	// before the data is loaded or thrown away, and with "true" when it is there.
	void OnMessage(F4SE::MessagingInterface::Message* a_message)
	{
		if (!a_message)
			return;
		const auto action = QuestSavant::OnDataMessage(
			g_installed.load(std::memory_order_acquire),
			a_message->type == F4SE::MessagingInterface::kGameDataReady,
			a_message->data != nullptr);
		if (action == QuestSavant::DataAction::Nothing)
			return;
		if (action == QuestSavant::DataAction::Drop) {
			g_forcedEntries.Clear();
			return;
		}

		// An access violation on the way (a table that is not where the ID says) counts as "not found".
		const auto read = [](std::uint32_t a_perk, std::vector<const void*>& a_entries) {
			PerkRead   context{ a_perk, std::addressof(a_entries) };
			const auto before = a_entries.size();
			if (QuestSavant::Guarded(ReadPerkEntries, std::addressof(context)))
				return true;
			a_entries.resize(before);
			return false;
		};
		if (g_forcedEntries.Fill(read))
			REX::INFO("ready: {} perk entries of Idiot Savant rank 1 and 2 found", g_forcedEntries.Size());
		else
			REX::ERROR("Idiot Savant's rank 1 and rank 2 perks were not found; no roll will be forced");
	}

	// ---- installing ----

	// Hooks all four places, or none of them.
	bool Install()
	{
		const auto image = GameImage();

		// 1. Find and check everything. Nothing is written yet.
		const auto questExperience = QuestExperience.address();
		const auto call = FindQuestExperienceCall(image, questExperience);
		if (!call) {
			REX::ERROR("the call that pays quest XP was not found; nothing was changed");
			return false;
		}

		// The library has two classes under this table's ID, so the class's own name decides.
		const auto visitorTable = RE::VTABLE::__HandleEntryPointVisitor[0].address();
		if (!QuestSavant::IsVirtualTableOf(image, visitorTable, ".?AVHandleEntryPointVisitor@")) {
			REX::ERROR("the perk entry visitor was not found; nothing was changed");
			return false;
		}

		const auto getRandomPercent = FindConditionFunction(image, "GetRandomPercent");
		const auto hasMagicEffect = FindConditionFunction(image, "HasMagicEffect");
		if (!getRandomPercent || !hasMagicEffect || getRandomPercent == hasMagicEffect) {
			REX::ERROR("a condition function was not found; nothing was changed");
			return false;
		}

		// 2. What the hooks need from F4SE. Memory near the game's code for the call hook: the library's call
		// hook takes 14 bytes of it (a jump to an 8-byte address), and 32 are asked for so that a second hook
		// would not need the size changed. It is asked of F4SE directly, because the library closes the game
		// when it cannot get any. And the message that says the game's data is loaded;
		// the listener does nothing until the hooks are in place.
		constexpr std::size_t trampolineSize{ 32 };
		const auto            trampolines = F4SE::GetTrampolineInterface();
		const auto            memory = reinterpret_cast<std::uintptr_t>(trampolines ? trampolines->AllocateFromBranchPool(trampolineSize) : nullptr);
		if (!memory || !QuestSavant::IsInCallRange(call, memory) || !QuestSavant::IsInCallRange(call, memory + trampolineSize)) {
			REX::ERROR("F4SE gave no memory within reach for the call hook; nothing was changed");
			return false;
		}
		REL::GetTrampoline().set_trampoline(reinterpret_cast<void*>(memory), trampolineSize);

		const auto messaging = F4SE::GetMessagingInterface();
		if (!messaging || !messaging->RegisterListener(OnMessage)) {
			REX::ERROR("F4SE did not accept the message listener; nothing was changed");
			return false;
		}

		// 3. Write. The game's own functions are stored first, so a hook can run the moment it is written. The
		// three table entries come before the call: their hooks do nothing until the call hook marks a thread.
		g_questExperience = reinterpret_cast<QuestExperience_t*>(questExperience);
		g_visitPerkEntry = *reinterpret_cast<VisitPerkEntry_t**>(visitorTable);
		g_getRandomPercent = getRandomPercent->conditionFunction;
		g_hasMagicEffect = hasMagicEffect->conditionFunction;

		const std::array slots{
			QuestSavant::Slot{ visitorTable, reinterpret_cast<std::uintptr_t>(g_visitPerkEntry), reinterpret_cast<std::uintptr_t>(&VisitPerkEntryHook) },
			QuestSavant::Slot{ reinterpret_cast<std::uintptr_t>(std::addressof(getRandomPercent->conditionFunction)), reinterpret_cast<std::uintptr_t>(g_getRandomPercent), reinterpret_cast<std::uintptr_t>(&GetRandomPercentHook) },
			QuestSavant::Slot{ reinterpret_cast<std::uintptr_t>(std::addressof(hasMagicEffect->conditionFunction)), reinterpret_cast<std::uintptr_t>(g_hasMagicEffect), reinterpret_cast<std::uintptr_t>(&HasMagicEffectHook) },
		};
		const auto write = [](std::uintptr_t a_address, std::uintptr_t a_value) { REL::WriteSafeData(a_address, a_value); };
		const auto read = [](std::uintptr_t a_address) { return *reinterpret_cast<const std::uintptr_t*>(a_address); };
		bool restored{ true };
		if (!QuestSavant::WriteAllOrNone(slots, write, read, restored)) {
			if (restored)
				REX::ERROR("a table entry could not be written; the others were put back, nothing is changed");
			else
				REX::ERROR("a table entry could not be written, and one could not be put back; its hook stays and passes everything on to the game");
			return false;
		}

		// The call. Afterwards it has to lead into the memory F4SE gave; if it does not, the game's own call is
		// written back.
		std::array<std::uint8_t, 5> original{};
		std::memcpy(original.data(), reinterpret_cast<const void*>(call), original.size());
		REL::GetTrampoline().write_call<5>(call, QuestExperienceHook);
		const auto destination = QuestSavant::CallDestination(image, call);
		if (!QuestSavant::IsInside(destination, memory, trampolineSize)) {
			REL::WriteSafe(call, original.data(), original.size());
			const auto back = QuestSavant::CallDestination(image, call) == questExperience;
			const auto tables = QuestSavant::RestoreAll(slots, write, read);
			if (back && tables)
				REX::ERROR("the call that pays quest XP could not be changed; everything was put back, nothing is changed");
			else
				REX::ERROR("the call that pays quest XP could not be changed, and not everything could be put back");
			return false;
		}

		g_installed.store(true, std::memory_order_release);
		REX::INFO("installed: quest XP always triggers Idiot Savant rank 1 or 2");
		return true;
	}
}

F4SE_PLUGIN_LOAD(const F4SE::LoadInterface* a_f4se)
{
	F4SE::Init(a_f4se);

	// The result is deliberately not returned: when a place is not found the plugin stays loaded and does
	// nothing, and the game runs unmodified, instead of F4SE reporting a plugin that failed to load.
	Install();
	return true;
}
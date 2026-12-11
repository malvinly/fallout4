// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 Malvin Ly
//
// Get Companion Kill XP: an F4SE plugin for Fallout 4.
//
// When someone other than the player deals a kill, the game pays the kill's XP only if its own damage test
// passes: the damage it has tracked on the victim has to reach a share of the victim's health. This plugin
// leaves that test in charge. Only when the test says no, and the killer is a follower (an actor the game
// flags as the player's teammate), does it answer yes instead, and then the XP the game works out for the kill
// is multiplied by the share from the settings file (100% unless changed). The game pays a kill once, through
// its own code; this plugin never pays anything itself. So a kill the player deals, and a kill the game's test
// passes, are paid exactly as without the plugin.
//
// Four places of the game are changed, all in or around its function that handles an actor's death:
//   1. that function's entry in the actor class's table of virtual functions, to note on the thread, while the
//      function runs, whether the killer is a follower;
//   2. the function's "no tracked damage at all: no XP" branch, which is removed, so that the damage test is
//      reached also when the player did no damage;
//   3. the function's call of the damage test, which goes to PaysExperienceHook;
//   4. the function's call that works out the kill's XP, which goes to KillExperienceHook.
// The decisions are in logic.h, the searches and the checks of what was found in scan.h. This file finds the
// places, wires them up and reads the settings file.
//
// Finding them. Nothing is taken at a fixed address. Each place is found through the Address Library and then
// checked by what is actually there, because the library's lookup does not fail cleanly: an ID missing from the
// middle of a newer database comes back as the next ID's address. If a check fails, nothing is changed and the
// log says why. What cannot be caught here is the library's own stop: with no Address Library for the running
// game version, or with an ID beyond the end of the database, the library itself shows an error and closes the
// game. That can happen only when the game starts: no hook looks anything up.
//
// What is not checked: the arguments of the three hooked functions, which are taken from how the game's own
// code calls them, and that the function which works out the XP is that function. It is recognised only by
// where it is called: once in the death function, shortly after the call of the damage test.

#include <F4SE/F4SE.h>
#include <RE/Fallout.h>

#include "logic.h"
#include "scan.h"

#include <filesystem>
#include <fstream>

namespace
{
	namespace Game = GetCompanionKillXP;

	// Address Library IDs, as found in Fallout 4 1.11.240.
	constexpr REL::ID HandleDeath{ 2230339 };     // Actor's virtual function that handles the actor's death
	constexpr REL::ID DamageTest{ 2209080 };      // "is the tracked damage at least a share of the health?"
	constexpr REL::ID KillExperience{ 2209076 };  // works out a kill's XP

	// The death function's place in the actor class's table of virtual functions, from CommonLibF4's
	// declaration of the class (RE/A/Actor.h: KillImpl, 0x117). It is used only if that entry holds the address
	// the Address Library gives for the function.
	constexpr std::size_t HandleDeathIndex{ 0x117 };

	// How far into the death function its places are searched for. In 1.11.240 the last of them, the call that
	// works out the XP, begins 0xF89 bytes in.
	constexpr std::size_t SearchLength{ 0x1400 };
	// The call that works out the XP comes this soon after the call of the damage test (0x45 bytes in 1.11.240).
	constexpr std::size_t KillExperienceReach{ 0x100 };

	// The arguments as the game's code passes them. The last argument of KillExperience_t is not known to be
	// one; it is passed on as it comes, in case it is.
	using HandleDeath_t = void(void* a_victim, void* a_killer, float a_damage, bool a_sendEvent, bool a_ragdollInstant);
	using DamageTest_t = bool(float a_tracked, float a_health);
	using KillExperience_t = float(std::uint64_t a_first, std::uint64_t a_second, float a_third, std::uint64_t a_fourth);

	// The game's own functions. Each is set before the hook that calls it is written.
	HandleDeath_t*    g_handleDeath{ nullptr };
	DamageTest_t*     g_damageTest{ nullptr };
	KillExperience_t* g_killExperience{ nullptr };

	// Set before any hook is written, never changed afterwards.
	Game::TeammateFlag g_teammate;
	float              g_share{ 1.0f };     // the share as a fraction, 0 to 1
	float              g_percent{ 100.0f };  // the same as the settings file gives it, for the log

	std::atomic<bool> g_scaled{ false };  // a follower's kill has been let through since the game started
	std::atomic_flag  g_logged;

	// ---- the three hooks ----

	void HandleDeathHook(void* a_victim, void* a_killer, float a_damage, bool a_sendEvent, bool a_ragdollInstant)
	{
		// The killer's flag word is read where the game's own function reads it, and like there only when there
		// is a killer.
		Game::HandleDeath([&] { return Game::IsTeammate(a_killer, g_teammate); }, [&] { g_handleDeath(a_victim, a_killer, a_damage, a_sendEvent, a_ragdollInstant); });

		// The one line a hook writes to the log, once, and only here: after the game's function has returned.
		if (g_scaled.load(std::memory_order_relaxed) && !g_logged.test_and_set())
			REX::INFO("first kill by a follower that the game's damage test refused: its XP was let through and multiplied by the share");
	}

	bool PaysExperienceHook(float a_tracked, float a_health)
	{
		return Game::PaysExperience(a_tracked, a_health, g_share, g_damageTest);
	}

	float KillExperienceHook(std::uint64_t a_first, std::uint64_t a_second, float a_third, std::uint64_t a_fourth)
	{
		bool       scaled{ false };
		const auto experience = Game::KillExperience(g_share, scaled, [&] { return g_killExperience(a_first, a_second, a_third, a_fourth); });
		if (scaled)
			g_scaled.store(true, std::memory_order_relaxed);
		return experience;
	}

	// ---- the settings file ----

	// The share from <this DLL's name>.ini beside the DLL. No file, or no SharePercent line in it: 100%.
	Game::Share ReadSettings()
	{
		std::array<wchar_t, 1024> name{};
		const auto                length = REX::W32::GetModuleFileNameW(REX::W32::GetCurrentModule(), name.data(), static_cast<std::uint32_t>(name.size()));
		if (length == 0 || length >= name.size()) {
			REX::WARN("the settings file's folder could not be read; the share is 100%");
			return {};
		}
		auto path = std::filesystem::path(std::wstring_view(name.data(), length));
		path.replace_extension(L".ini");

		std::ifstream file(path, std::ios::binary);
		if (!file) {
			REX::INFO("no settings file; the share is 100%");
			return {};
		}
		std::string text(std::size_t{ 0x10000 }, '\0');  // more than a settings file needs; the rest is not read
		file.read(text.data(), static_cast<std::streamsize>(text.size()));
		text.resize(static_cast<std::size_t>(file.gcount()));

		const auto share = Game::ReadShare(Game::PlainText(text));
		if (!share.found)
			REX::WARN("the settings file has no SharePercent line; the share is 100%");
		else if (!share.valid)
			REX::WARN("SharePercent in the settings file is not a number; the share is 100%");
		else if (share.clamped)
			REX::WARN("SharePercent in the settings file was outside 0 to 100; the share is {}%", share.percent);
		else
			REX::INFO("SharePercent read from the settings file: {}%", share.percent);
		return share;
	}

	// ---- installing ----

	// The game's image in memory, its size taken from its PE header.
	Game::Image GameImage()
	{
		const auto base = REX::FModule::GetExecutingModule().GetBaseAddress();
		const auto header = base + *reinterpret_cast<const std::int32_t*>(base + 0x3C);  // the PE header
		const auto size = *reinterpret_cast<const std::uint32_t*>(header + 0x50);        // SizeOfImage
		return { reinterpret_cast<const std::uint8_t*>(base), size, base };
	}

	bool Holds(std::uintptr_t a_address, const std::uint8_t* a_bytes, std::size_t a_size)
	{
		return std::memcmp(reinterpret_cast<const void*>(a_address), a_bytes, a_size) == 0;
	}

	void Write(std::uintptr_t a_address, const std::uint8_t* a_bytes, std::size_t a_size)
	{
		REL::WriteSafe(a_address, a_bytes, a_size);
	}

	// Changes all four places, or none of them.
	bool Install()
	{
		const auto image = GameImage();

		// 1. Find and check everything. Nothing is written yet.

		// The death function: the Address Library's address for it has to be what the actor class's table of
		// virtual functions holds at the function's place, and the table has to be that class's by its own name.
		const auto handleDeath = HandleDeath.address();
		const auto table = RE::VTABLE::Actor[0].address();
		const auto entry = table + HandleDeathIndex * sizeof(void*);
		std::uintptr_t inTable{ 0 };
		if (!Game::IsVirtualTableOf(image, table, ".?AVActor@@") || !image.Read(entry, inTable) || inTable != handleDeath) {
			REX::ERROR("the function that handles a death was not found in the actor's table (another plugin may have changed the entry); nothing was changed");
			return false;
		}
		const auto length = image.Holds(handleDeath, SearchLength) ? SearchLength : std::size_t{ 0 };

		const auto teammate = Game::FindTeammateFlag(image, handleDeath, length);
		if (!teammate.found) {
			REX::ERROR("the game's teammate test was not found in the death function; nothing was changed");
			return false;
		}

		const auto damageTest = DamageTest.address();
		const auto damageCall = Game::IsDamageTest(image, damageTest) ? Game::FindOnlyCall(image, handleDeath, length, damageTest) : 0;
		const auto branch = damageCall ? Game::FindNoDamageBranch(image, damageCall) : 0;
		if (!branch || !Game::ComparesTrackedWithZero(image, branch, damageCall, handleDeath, length)) {
			REX::ERROR("the game's damage test for kill XP, or the branch in front of it, was not found; nothing was changed");
			return false;
		}

		const auto killExperience = KillExperience.address();
		const auto experienceCall = Game::FindOnlyCall(image, handleDeath, length, killExperience);
		if (!Game::FollowsWithin(damageCall, experienceCall, KillExperienceReach)) {
			REX::ERROR("the call that works out a kill's XP was not found after the damage test; nothing was changed");
			return false;
		}

		// 2. Memory near the game's code for the two call hooks: the library's call hook takes 14 bytes of it
		// (a jump to an 8-byte address) for each. It is asked of F4SE directly, because the library closes the
		// game when it cannot get any.
		constexpr std::size_t trampolineSize{ 32 };
		const auto            trampolines = F4SE::GetTrampolineInterface();
		const auto            memory = reinterpret_cast<std::uintptr_t>(trampolines ? trampolines->AllocateFromBranchPool(trampolineSize) : nullptr);
		const auto            reaches = [&](std::uintptr_t a_call) { return Game::IsInCallRange(a_call, memory) && Game::IsInCallRange(a_call, memory + trampolineSize); };
		if (!memory || !reaches(damageCall) || !reaches(experienceCall)) {
			REX::ERROR("F4SE gave no memory within reach for the call hooks; nothing was changed");
			return false;
		}
		REL::GetTrampoline().set_trampoline(reinterpret_cast<void*>(memory), trampolineSize);

		// 3. Write. What the hooks need is stored first, so a hook can run the moment it is written. Each step
		// leaves the game deciding as before until the last one is in: the XP hook passes everything on while
		// no kill is marked, the damage test hook answers as the game's test while no death is noted, and the
		// table entry only notes.
		g_teammate = teammate;
		g_handleDeath = reinterpret_cast<HandleDeath_t*>(handleDeath);
		g_damageTest = reinterpret_cast<DamageTest_t*>(damageTest);
		g_killExperience = reinterpret_cast<KillExperience_t*>(killExperience);

		// The two calls. Afterwards each has to lead into the memory F4SE gave; if one does not, the game's own
		// calls are written back.
		const auto callBytes = [](std::uintptr_t a_call) {
			std::array<std::uint8_t, 5> bytes{};
			std::memcpy(bytes.data(), reinterpret_cast<const void*>(a_call), bytes.size());
			return Game::MakeChange(a_call, bytes, bytes);
		};
		const std::array calls{ callBytes(experienceCall), callBytes(damageCall) };
		const auto       restoreCalls = [&] { return Game::RestoreAll(calls, Write, Holds); };

		REL::GetTrampoline().write_call<5>(experienceCall, KillExperienceHook);
		REL::GetTrampoline().write_call<5>(damageCall, PaysExperienceHook);
		for (const auto& call : calls) {
			if (Game::IsInside(Game::CallDestination(image, call.address), memory, trampolineSize))
				continue;
			if (restoreCalls())
				REX::ERROR("a call in the death function could not be changed; everything was put back, nothing is changed");
			else
				REX::ERROR("a call in the death function could not be changed, and not everything could be put back");
			return false;
		}

		// The table entry and the branch.
		std::array<std::uint8_t, 6> jump{};
		std::memcpy(jump.data(), reinterpret_cast<const void*>(branch), jump.size());
		const std::array changes{
			Game::MakeChange(entry, handleDeath, reinterpret_cast<std::uintptr_t>(&HandleDeathHook)),
			Game::MakeChange(branch, jump, Game::NoOperation),
		};
		bool restored{ true };
		if (!Game::WriteAllOrNone(changes, Write, Holds, restored)) {
			const auto back = restoreCalls();
			if (restored && back)
				REX::ERROR("the death function could not be changed; everything was put back, nothing is changed");
			else
				REX::ERROR("the death function could not be changed, and not everything could be put back");
			return false;
		}

		REX::INFO("installed: a kill by a follower that the game's damage test refuses pays {}% of its XP", g_percent);
		return true;
	}
}

F4SE_PLUGIN_LOAD(const F4SE::LoadInterface* a_f4se)
{
	F4SE::Init(a_f4se);

	const auto share = ReadSettings();
	g_share = share.Fraction();
	g_percent = share.percent;

	// The result is deliberately not returned: when a place is not found the plugin stays loaded and does
	// nothing, and the game runs unmodified, instead of F4SE reporting a plugin that failed to load.
	Install();
	return true;
}

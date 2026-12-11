// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 Malvin Ly
//
// Get Companion Kill XP: an F4SE plugin for Fallout 4.
//
// When someone other than the player deals a kill, the game pays the kill's XP only if its damage test passes:
// the damage it has tracked on the victim, which is the player's own, has to reach a share of the victim's
// health. This plugin stands in for that test. Its share is this plugin's setting (1% unless changed), not the
// game's own (the game setting fXPDeathRewardHealthThreshold). And when the test says no, and the killer is a
// follower (an actor the game flags as the player's teammate), the plugin answers yes instead, and then the XP
// the game works out for the kill is multiplied by the follower share from the settings (100% unless changed).
// The game pays a kill once, through its own code; this plugin never pays anything itself. A kill the player
// deals is paid exactly as without the plugin.
//
// Four places of the game are changed, all in or around its function that handles an actor's death:
//   1. that function's entry in the actor class's table of virtual functions, to note on the thread, while the
//      function runs, whether the killer is a follower;
//   2. the function's "no tracked damage at all: no XP" branch, which is removed, so that the damage test is
//      reached also when the player did no damage;
//   3. the function's call of the damage test, which goes to PaysExperienceHook;
//   4. the function's call that works out the kill's XP, which goes to KillExperienceHook.
// The decisions are in logic.h, the searches and the checks of what was found in scan.h. This file finds the
// places, wires them up and reads the settings.
//
// The settings are the Mod Configuration Menu's: this plugin ships a page for it, and reads the two files that
// menu uses for a mod's settings: when the game starts, and again each time F4SE says that a game was saved,
// a saved game was loaded or a new game was started. The hooks only read the two numbers that reading stores. The menu itself
// is not needed.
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
#include <optional>
#include <system_error>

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

	// Set once all four places are changed. Until then the damage test hook answers as the game's own test, so
	// that a hook written before the others, or left behind by an install that failed and could not be undone,
	// changes nothing.
	std::atomic<bool> g_installed{ false };

	// Set before any hook is written, never changed afterwards.
	Game::TeammateFlag g_teammate;

	// The two settings as fractions. The hooks read them; they are stored when the settings files are read.
	std::atomic<float> g_share{ Game::ShareRange.builtIn / 100.0f };    // 0 to 1
	std::atomic<float> g_needed{ Game::NeededRange.builtIn / 100.0f };  // 0.01 to 1

	std::atomic<bool> g_scaled{ false };  // a follower's kill has been let through since the game started
	std::atomic_flag  g_logged;

	static_assert(Game::SavedGameLoaded == F4SE::MessagingInterface::kPostLoadGame && Game::GameSaved == F4SE::MessagingInterface::kPostSaveGame && Game::NewGameStarted == F4SE::MessagingInterface::kNewGame);

	// ---- the three hooks ----

	void HandleDeathHook(void* a_victim, void* a_killer, float a_damage, bool a_sendEvent, bool a_ragdollInstant)
	{
		// The killer's flag word is read where the game's own function reads it, and like there only when there
		// is a killer.
		Game::HandleDeath([&] { return Game::IsTeammate(a_killer, g_teammate); }, [&] { g_handleDeath(a_victim, a_killer, a_damage, a_sendEvent, a_ragdollInstant); });

		// The one line a hook writes to the log, once, and only here: after the game's function has returned.
		if (g_scaled.load(std::memory_order_relaxed) && !g_logged.test_and_set())
			REX::INFO("first kill by a follower that the damage test refused: its XP was let through and multiplied by the follower share");
	}

	bool PaysExperienceHook(float a_tracked, float a_health)
	{
		if (!g_installed.load(std::memory_order_acquire))
			return Game::PaysExperienceUnchanged(a_tracked, a_health, g_damageTest);
		return Game::PaysExperience(a_tracked, a_health, g_needed.load(std::memory_order_relaxed), g_share.load(std::memory_order_relaxed));
	}

	float KillExperienceHook(std::uint64_t a_first, std::uint64_t a_second, float a_third, std::uint64_t a_fourth)
	{
		bool       scaled{ false };
		const auto experience = Game::KillExperience(g_share.load(std::memory_order_relaxed), scaled, [&] { return g_killExperience(a_first, a_second, a_third, a_fourth); });
		if (scaled)
			g_scaled.store(true, std::memory_order_relaxed);
		return experience;
	}

	// ---- the settings ----

	// The two settings files, both under the game's Data\MCM folder, which is found from where this DLL is
	// (Data\F4SE\Plugins). Empty when that could not be read.
	struct Files
	{
		std::filesystem::path user;     // Settings\<name>.ini: written by the menu when a setting is changed
		std::filesystem::path shipped;  // Config\<name>\settings.ini: the defaults this mod installs
		std::filesystem::path old;      // the settings file of version 1.0.0, beside the DLL; only looked for
	};

	Files SettingsFiles()
	{
		std::array<wchar_t, 1024> name{};
		const auto                length = REX::W32::GetModuleFileNameW(REX::W32::GetCurrentModule(), name.data(), static_cast<std::uint32_t>(name.size()));
		if (length == 0 || length >= name.size())
			return {};
		const auto dll = std::filesystem::path(std::wstring_view(name.data(), length));
		return { Game::UserSettingsFile(dll), Game::ShippedSettingsFile(dll), Game::OldSettingsFile(dll) };
	}

	// A file's text. Nothing when the file is there and cannot be opened; an empty text when it is not there.
	std::optional<std::string> TextOf(const std::filesystem::path& a_file)
	{
		std::ifstream file(a_file, std::ios::binary);
		if (!file) {
			std::error_code error;
			if (std::filesystem::exists(a_file, error) || error)
				return std::nullopt;
			return std::string{};
		}
		std::string text(std::size_t{ 0x10000 }, '\0');  // more than a settings file needs; the rest is not read
		file.read(text.data(), static_cast<std::streamsize>(text.size()));
		text.resize(static_cast<std::size_t>(file.gcount()));
		return Game::PlainText(text);
	}

	const char* SourceText(Game::Source a_source)
	{
		switch (a_source) {
			case Game::Source::User:
				return "set in the Mod Configuration Menu's settings file";
			case Game::Source::Shipped:
				return "the mod's default";
			default:
				return "built in: no settings file has it";
		}
	}

	// Reads both files and stores the two settings for the hooks. False when a file is there and could not be
	// opened; nothing is stored or logged then. What is in force is written to the log when a_always says so,
	// and otherwise only when a value is another than before: the game saves often.
	bool LoadSettings(const Files& a_files, bool a_always)
	{
		const auto user = TextOf(a_files.user);
		const auto shipped = TextOf(a_files.shipped);
		if (!user || !shipped)
			return false;

		const auto settings = Game::ResolveAll(*user, *shipped);
		const auto share = settings.share.Fraction();
		const auto needed = settings.needed.Fraction();
		const auto shareChanged = g_share.exchange(share, std::memory_order_relaxed) != share;
		const auto neededChanged = g_needed.exchange(needed, std::memory_order_relaxed) != needed;
		if (a_always || shareChanged || neededChanged) {
			REX::INFO("settings: a follower's kill that the damage test refuses pays {}% of its XP ({})", settings.share.percent, SourceText(settings.share.source));
			REX::INFO("settings: the damage test passes once your own damage reached {}% of the victim's health ({})", settings.needed.percent, SourceText(settings.needed.source));
			if (settings.share.invalid || settings.needed.invalid)
				REX::WARN("a settings file has a value that is not a number; it was passed over");
			if (settings.share.clamped)
				REX::WARN("{} was outside {} to {} and was brought into that range", Game::ShareName, Game::ShareRange.lowest, Game::ShareRange.highest);
			if (settings.needed.clamped)
				REX::WARN("{} was outside {} to {} and was brought into that range", Game::NeededName, Game::NeededRange.lowest, Game::NeededRange.highest);
		}
		return true;
	}

	// The two files' places, set when the plugin is loaded and never changed afterwards.
	Files g_files;

	// F4SE's messages. After a game was saved, after a saved game was loaded, whether that worked or not, and
	// after a new game was started, the settings are read again: that is when a setting changed in the menu
	// begins to count. A file that cannot be opened leaves the settings as they are; the log says so the first
	// time. Nothing of the game is touched.
	std::atomic_flag g_warned;

	void OnMessage(F4SE::MessagingInterface::Message* a_message)
	{
		if (!a_message || !Game::ReadsSettingsAgain(a_message->type) || !g_installed.load(std::memory_order_acquire))
			return;
		try {
			if (!LoadSettings(g_files, false) && !g_warned.test_and_set())
				REX::WARN("a settings file could not be opened; the settings stay as they are (said once)");
		} catch (...) {
			// out of memory while reading: the settings stay as they are
		}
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
		// no kill is marked, the damage test hook asks the game's own test until g_installed is set, which is
		// the last thing done here, and the table entry only notes. A hook that could not be put back after a
		// failed install so stays as harmless as it was written.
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

		g_installed.store(true, std::memory_order_release);
		REX::INFO("installed: the four places of the death function are changed");
		return true;
	}
}

F4SE_PLUGIN_LOAD(const F4SE::LoadInterface* a_f4se)
{
	F4SE::Init(a_f4se);

	// The settings are in force before any hook is written.
	g_files = SettingsFiles();
	if (g_files.user.empty())
		REX::WARN("the game's Data folder could not be found from this DLL's place; the built-in settings are used");
	else if (!LoadSettings(g_files, true))
		REX::WARN("a settings file could not be opened; the built-in settings are used until it can");

	// Version 1.0.0 kept its one setting in a file beside the DLL, which is no longer read.
	if (std::error_code error; !g_files.old.empty() && std::filesystem::exists(g_files.old, error))
		REX::WARN("GetCompanionKillXP.ini beside the DLL is from version 1.0.0 and is not read; its SharePercent is now the setting {}", Game::ShareName);

	// When a place is not found the plugin stays loaded and does nothing, and the game runs unmodified, instead
	// of F4SE reporting a plugin that failed to load. The settings are read again only for installed hooks.
	if (Install() && !g_files.user.empty()) {
		const auto messaging = F4SE::GetMessagingInterface();
		if (!messaging || !messaging->RegisterListener(OnMessage))
			REX::WARN("F4SE did not accept the message listener; a changed setting counts from the next start of the game");
	}
	return true;
}

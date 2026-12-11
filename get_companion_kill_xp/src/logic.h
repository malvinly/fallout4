// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 Malvin Ly
//
// Get Companion Kill XP's decisions, kept free of the game and of CommonLibF4 so that test/logic_test.cpp can
// run them without the game. main.cpp wires them to the three hooks.
#pragma once

#include <charconv>
#include <cmath>
#include <cstddef>
#include <cstdint>
#include <filesystem>
#include <string>
#include <string_view>

namespace GetCompanionKillXP
{
	// ---- the settings ----

	// The two settings, as the Mod Configuration Menu names them in its settings files (section [Main]).
	//   fFollowerKillXPPercent  the share of a kill's XP that a follower's kill pays when the damage test below
	//                           refuses it: 0 to 100
	//   fDamageNeededPercent    the damage test: a kill someone else than the player dealt pays its full XP once
	//                           the player's own damage on the victim reached this share of the victim's health:
	//                           1 to 100. It stands in for the game's own share (the game setting
	//                           fXPDeathRewardHealthThreshold, 0.75 in the game's own files) wherever the game asks
	//                           the test in its death function.
	inline constexpr std::string_view ShareName{ "fFollowerKillXPPercent" };
	inline constexpr std::string_view NeededName{ "fDamageNeededPercent" };

	// The Mod Configuration Menu's name for this mod (the modName of mcm/config.json): its page's folder, and
	// its settings file's name.
	inline constexpr std::wstring_view MenuName{ L"GetCompanionKillXP" };

	// The game's Data\MCM folder, from where the DLL is: Data\F4SE\Plugins\<the DLL>.
	[[nodiscard]] inline std::filesystem::path MenuFolder(const std::filesystem::path& a_dll)
	{
		return a_dll.parent_path().parent_path().parent_path() / L"MCM";
	}

	// The file the menu writes a setting to when it is changed, and the file of defaults this mod installs.
	[[nodiscard]] inline std::filesystem::path UserSettingsFile(const std::filesystem::path& a_dll)
	{
		return MenuFolder(a_dll) / L"Settings" / (std::wstring(MenuName) + L".ini");
	}

	[[nodiscard]] inline std::filesystem::path ShippedSettingsFile(const std::filesystem::path& a_dll)
	{
		return MenuFolder(a_dll) / L"Config" / MenuName / L"settings.ini";
	}

	// F4SE's three messages after which the settings are read again, by the numbers its PluginAPI.h gives them:
	// kMessage_PostLoadGame, sent when the game's loading of a saved game has returned, kMessage_PostSaveGame,
	// sent when the game's saving of a game has returned, and kMessage_NewGame, sent after a new game is created.
	inline constexpr std::uint32_t SavedGameLoaded{ 3 };
	inline constexpr std::uint32_t GameSaved{ 5 };
	inline constexpr std::uint32_t NewGameStarted{ 8 };

	[[nodiscard]] constexpr bool ReadsSettingsAgain(std::uint32_t a_message) noexcept
	{
		return a_message == SavedGameLoaded || a_message == GameSaved || a_message == NewGameStarted;
	}

	// The settings file of version 1.0.0, beside the DLL and named after it. It is no longer read, only looked for.
	[[nodiscard]] inline std::filesystem::path OldSettingsFile(const std::filesystem::path& a_dll)
	{
		return std::filesystem::path(a_dll).replace_extension(L".ini");
	}

	struct Range
	{
		float lowest;
		float highest;
		float builtIn;  // the value when no file has a usable line
	};
	inline constexpr Range ShareRange{ 0.0f, 100.0f, 100.0f };
	inline constexpr Range NeededRange{ 1.0f, 100.0f, 1.0f };

	// One line "name = <number>" as a settings file gives it.
	struct Percent
	{
		float percent{ 0.0f };   // within the range, when found and valid
		bool  found{ false };    // the file has a line of that name
		bool  valid{ true };     // false: that line's value is not a number
		bool  clamped{ false };  // the value was outside the range and was brought into it

		[[nodiscard]] constexpr bool Usable() const noexcept { return found && valid; }
	};

	[[nodiscard]] constexpr std::string_view Trim(std::string_view a_text) noexcept
	{
		constexpr std::string_view blank{ " \t\r" };
		const auto                 first = a_text.find_first_not_of(blank);
		if (first == std::string_view::npos)
			return {};
		return a_text.substr(first, a_text.find_last_not_of(blank) - first + 1);
	}

	[[nodiscard]] constexpr bool SameName(std::string_view a_left, std::string_view a_right) noexcept
	{
		if (a_left.size() != a_right.size())
			return false;
		const auto lower = [](char a_char) { return a_char >= 'A' && a_char <= 'Z' ? static_cast<char>(a_char + 32) : a_char; };
		for (std::size_t i = 0; i < a_left.size(); ++i) {
			if (lower(a_left[i]) != lower(a_right[i]))
				return false;
		}
		return true;
	}

	// The settings file's bytes as plain text, for the two ways an editor may have saved it other than as plain
	// text: a UTF-8 file with a byte-order mark loses the mark, and a UTF-16 file (little-endian, with its mark)
	// keeps every first byte of a pair, which is the whole character for everything a setting can hold.
	[[nodiscard]] inline std::string PlainText(std::string_view a_bytes)
	{
		if (a_bytes.starts_with("\xEF\xBB\xBF"))
			return std::string(a_bytes.substr(3));
		if (!a_bytes.starts_with("\xFF\xFE"))
			return std::string(a_bytes);
		std::string text;
		for (std::size_t i = 2; i < a_bytes.size(); i += 2)
			text.push_back(a_bytes[i]);
		return text;
	}

	// Reads one setting from the text of a settings file: the first line "<name> = <number>", letter case aside.
	// Blank lines, lines starting with ";" or "#", section headers and other names are passed over, and what
	// follows a ";" or "#" on the line is a comment. The number may have a "+" in front and a "%" behind.
	[[nodiscard]] inline Percent ReadPercent(std::string_view a_text, std::string_view a_name, const Range& a_range) noexcept
	{
		Percent setting;
		while (!a_text.empty()) {
			const auto end = a_text.find('\n');
			auto       line = a_text.substr(0, end);
			a_text = end == std::string_view::npos ? std::string_view{} : a_text.substr(end + 1);

			line = Trim(line.substr(0, line.find_first_of(";#")));
			const auto equals = line.find('=');
			if (equals == std::string_view::npos || !SameName(Trim(line.substr(0, equals)), a_name))
				continue;

			setting.found = true;
			auto value = Trim(line.substr(equals + 1));
			if (value.ends_with('%'))
				value = Trim(value.substr(0, value.size() - 1));
			if (value.starts_with('+'))
				value.remove_prefix(1);
			float number{ 0.0f };
			const auto parsed = std::from_chars(value.data(), value.data() + value.size(), number);
			if (value.empty() || parsed.ec != std::errc{} || parsed.ptr != value.data() + value.size() || !std::isfinite(number)) {
				setting.valid = false;
				return setting;
			}
			setting.clamped = number < a_range.lowest || number > a_range.highest;
			setting.percent = number < a_range.lowest ? a_range.lowest : number > a_range.highest ? a_range.highest : number;
			return setting;
		}
		return setting;
	}

	// Where a setting's value came from.
	enum class Source
	{
		User,     // the file the Mod Configuration Menu writes when a setting is changed
		Shipped,  // the file of defaults the mod installs beside its page
		BuiltIn,  // neither file has a usable line
	};

	struct Setting
	{
		float  percent{ 0.0f };
		Source source{ Source::BuiltIn };
		bool   invalid{ false };  // a file's line for it was not a number and was passed over
		bool   clamped{ false };  // the value used was outside the range and was brought into it

		[[nodiscard]] constexpr float Fraction() const noexcept { return percent / 100.0f; }
	};

	// One setting from the two files' texts (already through PlainText; empty for a file that is not there), name
	// by name: the user's file counts first, then the shipped one, then the built-in value. The Mod Configuration
	// Menu writes to the user's file only the settings that were changed, so each name falls through by itself.
	[[nodiscard]] inline Setting Resolve(std::string_view a_user, std::string_view a_shipped, std::string_view a_name, const Range& a_range) noexcept
	{
		Setting setting{ a_range.builtIn };
		const auto user = ReadPercent(a_user, a_name, a_range);
		const auto shipped = user.Usable() ? Percent{} : ReadPercent(a_shipped, a_name, a_range);
		setting.invalid = (user.found && !user.valid) || (shipped.found && !shipped.valid);
		if (const auto& used = user.Usable() ? user : shipped; used.Usable()) {
			setting.percent = used.percent;
			setting.clamped = used.clamped;
			setting.source = user.Usable() ? Source::User : Source::Shipped;
		}
		return setting;
	}

	struct Settings
	{
		Setting share{ ShareRange.builtIn };
		Setting needed{ NeededRange.builtIn };
	};

	[[nodiscard]] inline Settings ResolveAll(std::string_view a_user, std::string_view a_shipped) noexcept
	{
		return { Resolve(a_user, a_shipped, ShareName, ShareRange), Resolve(a_user, a_shipped, NeededName, NeededRange) };
	}

	// ---- the hooks ----

	// What the hooks know about the thread they run on. Both values are back at their defaults whenever the
	// game is not handling a death on the thread. They are per thread: a death handled on one thread must not
	// change what another thread decides meanwhile.
	//
	// They are set where the game's death function is entered through the actor class's table. In 1.11.240 the
	// function has one other way in, a direct call from the player character's own death function, which this
	// mod does not stand in front of. A death of the player inside a follower's kill would so see the outer
	// death's values; the game asks neither hook 2 nor hook 3 when the victim is the player, so they are not
	// used there.
	struct State
	{
		bool followerKill{ false };  // the death being handled was dealt by a follower
		bool shared{ false };        // this mod, not the game, let that death's XP through; it is yet to be scaled
	};

	inline thread_local State t_state;

	// Hook 1, around the game's function that handles an actor's death. a_isFollowerKill() says whether the
	// killer is a follower. The game's function runs exactly once, and what the thread knew before is put back
	// afterwards: one death can be handled inside another.
	template <class IsFollowerKill, class Original>
	auto HandleDeath(IsFollowerKill&& a_isFollowerKill, Original&& a_original)
	{
		struct Restore
		{
			State before{ t_state };
			~Restore() { t_state = before; }
		} restore;
		t_state = State{ a_isFollowerKill(), false };
		return a_original();
	}

	// Hook 2, in place of the game's call of its damage test, which decides whether a kill that someone else
	// than the player dealt pays XP. The game's test is "tracked >= share * health", with the share a game
	// setting; here the share is a_needed, this mod's setting, and the game's own test is not asked.
	//
	// The game used to skip the test, and the XP, when no damage was tracked at all; this mod removes that
	// branch so that this function is always reached, and its first line refuses a kill without tracked damage
	// as the branch did. Only when the test says no, and the killer is a follower, and the share of the XP is
	// above 0, does the answer become yes; the XP is then marked to be scaled.
	[[nodiscard]] inline bool PaysExperience(float a_tracked, float a_health, float a_needed, float a_share) noexcept
	{
		if (a_tracked > 0.0f && a_tracked >= a_needed * a_health)
			return true;
		if (!t_state.followerKill || !(a_share > 0.0f))
			return false;
		t_state.shared = true;
		return true;
	}

	// Hook 2 until all four places are changed: the game's own decision. a_original(tracked, health) is the
	// game's damage test. A kill without tracked damage is refused without asking it, as the branch in front of
	// the test does, which may already be removed at that point.
	template <class Original>
	[[nodiscard]] bool PaysExperienceUnchanged(float a_tracked, float a_health, Original&& a_original)
	{
		return a_tracked > 0.0f && a_original(a_tracked, a_health);
	}

	// Hook 3, in place of the game's call that works out a kill's XP. The game's answer is passed on unchanged
	// unless hook 2 let this death's XP through; then it is multiplied by the share, once. a_scaled is set when
	// that happens.
	template <class Original>
	[[nodiscard]] float KillExperience(float a_share, bool& a_scaled, Original&& a_original)
	{
		const float experience = a_original();
		if (!t_state.shared)
			return experience;
		t_state.shared = false;
		a_scaled = true;
		return experience * a_share;
	}
}

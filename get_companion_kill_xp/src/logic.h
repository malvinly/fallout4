// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 Malvin Ly
//
// Get Companion Kill XP's decisions, kept free of the game and of CommonLibF4 so that test/logic_test.cpp can
// run them without the game. main.cpp wires them to the three hooks.
#pragma once

#include <charconv>
#include <cmath>
#include <cstddef>
#include <string>
#include <string_view>

namespace GetCompanionKillXP
{
	// ---- the setting ----

	// The share of a kill's XP that a follower's kill pays when the game by itself would pay none.
	struct Share
	{
		float percent{ 100.0f };  // 0 to 100
		bool  found{ false };     // the file has a SharePercent line
		bool  valid{ true };      // false: that line's value is not a number; 100 is used
		bool  clamped{ false };   // the value was below 0 or above 100 and was brought into range

		[[nodiscard]] constexpr float Fraction() const noexcept { return percent / 100.0f; }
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

	// Reads the share from the text of the settings file: the first line "SharePercent = <number>", letter case
	// aside. Blank lines, lines starting with ";" or "#", section headers and other names are passed over, and
	// what follows a ";" or "#" on the line is a comment. The number may have a "+" in front and a "%" behind.
	// Without such a line the share is 100.
	[[nodiscard]] inline Share ReadShare(std::string_view a_text) noexcept
	{
		Share share;
		while (!a_text.empty()) {
			const auto end = a_text.find('\n');
			auto       line = a_text.substr(0, end);
			a_text = end == std::string_view::npos ? std::string_view{} : a_text.substr(end + 1);

			line = Trim(line.substr(0, line.find_first_of(";#")));
			const auto equals = line.find('=');
			if (equals == std::string_view::npos || !SameName(Trim(line.substr(0, equals)), "SharePercent"))
				continue;

			share.found = true;
			auto value = Trim(line.substr(equals + 1));
			if (value.ends_with('%'))
				value = Trim(value.substr(0, value.size() - 1));
			if (value.starts_with('+'))
				value.remove_prefix(1);
			float number{ 0.0f };
			const auto parsed = std::from_chars(value.data(), value.data() + value.size(), number);
			if (value.empty() || parsed.ec != std::errc{} || parsed.ptr != value.data() + value.size() || !std::isfinite(number)) {
				share.valid = false;
				return share;
			}
			share.clamped = number < 0.0f || number > 100.0f;
			share.percent = number < 0.0f ? 0.0f : number > 100.0f ? 100.0f : number;
			return share;
		}
		return share;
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
	// than the player dealt pays XP. a_original(tracked, health) is the game's test.
	//
	// The game used to skip the test, and the XP, when no damage was tracked at all; this mod removes that
	// branch so that the test is always reached, and the first line here decides as the branch and the test
	// together did. Only when the game says no, and the killer is a follower, and the share is above 0, does
	// the answer become yes; the XP is then marked to be scaled.
	template <class Original>
	[[nodiscard]] bool PaysExperience(float a_tracked, float a_health, float a_share, Original&& a_original)
	{
		if (a_tracked > 0.0f && a_original(a_tracked, a_health))
			return true;
		if (!t_state.followerKill || !(a_share > 0.0f))
			return false;
		t_state.shared = true;
		return true;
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

// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 Malvin Ly
//
// How Get Companion Kill XP checks that what an Address Library ID led to is what it expects, and how it finds
// its places inside the game's function that handles a death. Kept free of the game and of CommonLibF4 so that
// test/logic_test.cpp can run it on a made-up image. Nothing outside the image is read, so a wrong address ends
// in "not found", not in a crash: every read goes through Image::Read or Image::Bytes, which refuse anything
// outside.
#pragma once

#include <array>
#include <cstddef>
#include <cstdint>
#include <cstring>
#include <span>
#include <string_view>

namespace GetCompanionKillXP
{
	// A program's image in memory: size bytes at data, which the program knows as the addresses from base on.
	// In the game, data and base are the same address.
	struct Image
	{
		const std::uint8_t* data{ nullptr };
		std::size_t         size{ 0 };
		std::uintptr_t      base{ 0 };

		// Does [a_address, a_address + a_length) lie inside the image?
		[[nodiscard]] bool Holds(std::uintptr_t a_address, std::size_t a_length) const noexcept
		{
			return a_address >= base && a_length <= size && a_address - base <= size - a_length;
		}

		template <class T>
		[[nodiscard]] bool Read(std::uintptr_t a_address, T& a_value) const noexcept
		{
			if (!Holds(a_address, sizeof(T)))
				return false;
			std::memcpy(&a_value, data + (a_address - base), sizeof(T));
			return true;
		}

		// The a_length bytes at a_address, or null if they do not all lie inside the image.
		[[nodiscard]] const std::uint8_t* Bytes(std::uintptr_t a_address, std::size_t a_length) const noexcept
		{
			return Holds(a_address, a_length) ? data + (a_address - base) : nullptr;
		}
	};

	// One byte of a pattern: a value, or -1 for "any byte".
	inline constexpr int Any{ -1 };

	// Do the bytes at a_address match a_pattern?
	[[nodiscard]] inline bool Matches(const Image& a_image, std::uintptr_t a_address, std::span<const int> a_pattern) noexcept
	{
		const auto bytes = a_image.Bytes(a_address, a_pattern.size());
		if (!bytes)
			return false;
		for (std::size_t i = 0; i < a_pattern.size(); ++i) {
			if (a_pattern[i] != Any && bytes[i] != static_cast<std::uint8_t>(a_pattern[i]))
				return false;
		}
		return true;
	}

	// The one place in [a_begin, a_begin + a_length) where a_pattern matches, or 0 if there is none or more than
	// one: with two matches there is no telling which is meant.
	[[nodiscard]] inline std::uintptr_t FindOnly(const Image& a_image, std::uintptr_t a_begin, std::size_t a_length, std::span<const int> a_pattern) noexcept
	{
		if (a_pattern.empty() || a_length < a_pattern.size() || !a_image.Holds(a_begin, a_length))
			return 0;
		std::uintptr_t found{ 0 };
		for (auto at = a_begin; at <= a_begin + (a_length - a_pattern.size()); ++at) {
			if (!Matches(a_image, at, a_pattern))
				continue;
			if (found)
				return 0;
			found = at;
		}
		return found;
	}

	// Where the "call rel32" at a_call goes, or 0 if there is no such instruction there.
	[[nodiscard]] inline std::uintptr_t CallDestination(const Image& a_image, std::uintptr_t a_call) noexcept
	{
		std::uint8_t opcode{ 0 };
		std::int32_t distance{ 0 };
		if (!a_image.Read(a_call, opcode) || opcode != 0xE8 || !a_image.Read(a_call + 1, distance))
			return 0;
		return a_call + 5 + static_cast<std::intptr_t>(distance);
	}

	// The address of the one "call rel32" in [a_begin, a_begin + a_length) that calls a_target, or 0 if there is
	// none or more than one. Every byte is tried as the start of a call: an E8 byte in the middle of another
	// instruction would have to be followed by the exact four-byte distance to a_target to be mistaken for one.
	[[nodiscard]] inline std::uintptr_t FindOnlyCall(const Image& a_image, std::uintptr_t a_begin, std::size_t a_length, std::uintptr_t a_target) noexcept
	{
		if (a_length < 5 || !a_image.Holds(a_begin, a_length) || !a_image.Holds(a_target, 1))
			return 0;
		std::uintptr_t found{ 0 };
		for (auto at = a_begin; at <= a_begin + (a_length - 5); ++at) {
			if (CallDestination(a_image, at) != a_target)
				continue;
			if (found)
				return 0;
			found = at;
		}
		return found;
	}

	// Is a_table the virtual table of the class whose compiler-made name starts with a_name, with a first
	// function inside the image? The compiler stores a pointer to the table's type record in front of the table;
	// the record holds the image-relative address of the type descriptor at + 0xC, and the descriptor its name
	// at + 0x10 (the layout of MSVC's 64-bit run-time type information). Give the name with its closing "@@",
	// so that a class whose name only starts the same does not match.
	[[nodiscard]] inline bool IsVirtualTableOf(const Image& a_image, std::uintptr_t a_table, std::string_view a_name) noexcept
	{
		std::uintptr_t record{ 0 };
		std::uint32_t  descriptor{ 0 };
		std::uintptr_t first{ 0 };
		if (a_table < sizeof(void*) || !a_image.Read(a_table - sizeof(void*), record) || !a_image.Read(record + 0xC, descriptor))
			return false;

		const auto name = a_image.Bytes(a_image.base + descriptor + 0x10, a_name.size());
		if (!name || std::memcmp(name, a_name.data(), a_name.size()) != 0)
			return false;

		return a_image.Read(a_table, first) && a_image.Holds(first, 1);
	}

	// Is the function at a_function the game's test "is the tracked damage at least a share of the health"?
	// Its whole body is five instructions, and all nineteen bytes are compared but for the four that say where
	// the share (a game setting) is kept, which have to point inside the image:
	//   movss xmm2, [share] / mulss xmm2, xmm1 / comiss xmm0, xmm2 / setae al / ret
	[[nodiscard]] inline bool IsDamageTest(const Image& a_image, std::uintptr_t a_function) noexcept
	{
		static constexpr std::array pattern{
			0xF3, 0x0F, 0x10, 0x15, Any, Any, Any, Any,  // movss xmm2, [rip + ...]
			0xF3, 0x0F, 0x59, 0xD1,                      // mulss xmm2, xmm1
			0x0F, 0x2F, 0xC2,                            // comiss xmm0, xmm2
			0x0F, 0x93, 0xC0,                            // setae al
			0xC3                                         // ret
		};
		std::int32_t distance{ 0 };
		if (!Matches(a_image, a_function, pattern) || !a_image.Read(a_function + 4, distance))
			return false;
		return a_image.Holds(a_function + 8 + static_cast<std::intptr_t>(distance), sizeof(float));
	}

	// The game's "no tracked damage at all: no XP" branch in front of the call of the damage test at a_call, or
	// 0. The code there reads
	//   comiss <tracked damage>, <zero> / jbe NoXP / ... / call DamageTest / test al, al / je NoXP
	// and the branch is the six-byte "jbe rel32". It is recognised by three things together: it stands at most
	// a_reach bytes before the call, directly after a comparison of two registers (comiss), and it jumps to the
	// very place the "je" after the call jumps to. There has to be exactly one such branch.
	[[nodiscard]] inline std::uintptr_t FindNoDamageBranch(const Image& a_image, std::uintptr_t a_call, std::size_t a_reach = 0x40) noexcept
	{
		static constexpr std::array after{ 0x84, 0xC0, 0x0F, 0x84 };  // test al, al / je rel32
		std::int32_t                distance{ 0 };
		if (!Matches(a_image, a_call + 5, after) || !a_image.Read(a_call + 9, distance))
			return 0;
		const auto noXP = a_call + 13 + static_cast<std::intptr_t>(distance);

		if (a_reach < 9 || a_call < a_reach || !a_image.Holds(a_call - a_reach, a_reach))
			return 0;
		std::uintptr_t found{ 0 };
		for (auto at = a_call - a_reach + 3; at + 6 <= a_call; ++at) {
			static constexpr std::array branch{ 0x0F, 0x2F, Any, 0x0F, 0x86 };  // comiss reg, reg / jbe rel32
			std::uint8_t                registers{ 0 };
			if (!Matches(a_image, at - 3, branch) || !a_image.Read(at - 1, registers) || registers < 0xC0)
				continue;
			if (!a_image.Read(at + 2, distance) || at + 6 + static_cast<std::intptr_t>(distance) != noXP)
				continue;
			if (found)
				return 0;
			found = at;
		}
		return found;
	}

	// Does the branch at a_branch really ask "is the tracked damage above zero"? Hook 2 stands in for it with
	// exactly that question about the damage test's first argument, so two things are checked beyond the
	// branch's shape:
	//   - the first register of its comparison is the one the code moves into xmm0, the test's first argument,
	//     directly before the call at a_call ("movaps xmm0, <register>" in the three bytes before the call);
	//   - its second register is one the function sets to zero ("xorps <register>, <register>" somewhere in the
	//     a_length bytes from a_function on).
	// What this does not show: that nothing else writes to that second register between the two places.
	[[nodiscard]] inline bool ComparesTrackedWithZero(const Image& a_image, std::uintptr_t a_branch, std::uintptr_t a_call, std::uintptr_t a_function, std::size_t a_length) noexcept
	{
		const auto isPrefix = [](std::uint8_t a_byte) { return (a_byte & 0xF0) == 0x40; };  // a REX prefix

		// movaps xmm0, <tracked>: 0F 28 /r with xmm0 as the destination and no prefix in front
		std::array<std::uint8_t, 4> move{};
		if (a_call < 4 || !a_image.Read(a_call - 4, move) || isPrefix(move[0]) || move[1] != 0x0F || move[2] != 0x28 || (move[3] & 0xF8) != 0xC0)
			return false;
		const int tracked = move[3] & 7;

		// comiss <first>, <second>: [prefix] 0F 2F /r, both operands registers
		std::array<std::uint8_t, 4> compare{};
		if (a_branch < 4 || !a_image.Read(a_branch - 4, compare) || compare[1] != 0x0F || compare[2] != 0x2F || compare[3] < 0xC0)
			return false;
		const int prefix = isPrefix(compare[0]) ? compare[0] : 0;
		const int first = ((compare[3] >> 3) & 7) | ((prefix & 4) ? 8 : 0);
		const int second = (compare[3] & 7) | ((prefix & 1) ? 8 : 0);
		if (first != tracked || second == first)
			return false;

		// xorps <second>, <second>: 45 0F 57 /r for one of the upper eight registers, else 0F 57 /r with no
		// prefix in front, which would make it the zeroing of another register
		const int registers = 0xC0 | ((second & 7) << 3) | (second & 7);
		if (a_length < 4 || !a_image.Holds(a_function, a_length))
			return false;
		for (auto at = a_function; at <= a_function + (a_length - 4); ++at) {
			std::uint8_t front{ 0 };
			if (!Matches(a_image, at + 1, std::array{ 0x0F, 0x57, registers }) || !a_image.Read(at, front))
				continue;
			if (second >= 8 ? front == 0x45 : !isPrefix(front))
				return true;
		}
		return false;
	}

	// Is the call at a_experienceCall the one that works out the XP of the kill the damage test at a_damageCall
	// let through? It has to come after that call and at most a_reach bytes after it.
	[[nodiscard]] constexpr bool FollowsWithin(std::uintptr_t a_damageCall, std::uintptr_t a_experienceCall, std::size_t a_reach) noexcept
	{
		return a_damageCall != 0 && a_experienceCall > a_damageCall && a_experienceCall - a_damageCall <= a_reach;
	}

	// What replaces the branch: one six-byte instruction that does nothing.
	inline constexpr std::array<std::uint8_t, 6> NoOperation{ 0x66, 0x0F, 0x1F, 0x44, 0x00, 0x00 };

	// How the game itself asks "is the killer a teammate of the player?": which four bytes of an actor hold the
	// flag, and which bit of them it is.
	struct TeammateFlag
	{
		std::uint32_t offset{ 0 };
		std::uint8_t  bit{ 0 };
		bool          found{ false };
	};

	// The game's own teammate test in the function that handles a death, in the a_length bytes from a_function
	// on. Where the function decides whom a kill is credited to, it reads
	//   test killer, killer / je ... / mov eax, [killer + offset] / shr eax, bit / test al, 1 / jne ... /
	//   test cl, cl / je ...
	// and the offset and the bit are taken from there instead of being written into this mod. Nothing is found
	// unless the sequence is there exactly once, the offset is below 0x1000 and the bit below 32.
	[[nodiscard]] inline TeammateFlag FindTeammateFlag(const Image& a_image, std::uintptr_t a_function, std::size_t a_length) noexcept
	{
		static constexpr std::array pattern{
			0x48, 0x85, 0xDB,                    // test rbx, rbx
			0x74, Any,                           // je
			0x8B, 0x83, Any, Any, Any, Any,      // mov eax, [rbx + offset]
			0xC1, 0xE8, Any,                     // shr eax, bit
			0xA8, 0x01,                          // test al, 1
			0x75, Any,                           // jne
			0x84, 0xC9,                          // test cl, cl
			0x74, Any                            // je
		};
		TeammateFlag flag;
		const auto   at = FindOnly(a_image, a_function, a_length, pattern);
		if (!at || !a_image.Read(at + 7, flag.offset) || !a_image.Read(at + 13, flag.bit))
			return {};
		if (flag.offset >= 0x1000 || flag.bit >= 32)
			return {};
		flag.found = true;
		return flag;
	}

	// Is the teammate flag set in an actor's flag word?
	[[nodiscard]] constexpr bool IsTeammate(std::uint32_t a_flags, std::uint8_t a_bit) noexcept
	{
		return a_bit < 32 && ((a_flags >> a_bit) & 1) != 0;
	}

	// Is the actor at a_actor a teammate of the player? No actor is not one. This is the one read of the game's
	// memory outside its image: the four bytes of the actor's flag word, where the game's own death function
	// reads them from the same actor.
	[[nodiscard]] inline bool IsTeammate(const void* a_actor, const TeammateFlag& a_flag) noexcept
	{
		if (!a_actor || !a_flag.found)
			return false;
		std::uint32_t flags{ 0 };
		std::memcpy(&flags, static_cast<const std::uint8_t*>(a_actor) + a_flag.offset, sizeof(flags));
		return IsTeammate(flags, a_flag.bit);
	}

	// One run of up to eight bytes to change: where it is, what it holds now, what it is to hold.
	struct Change
	{
		std::uintptr_t              address{ 0 };
		std::size_t                 size{ 0 };
		std::array<std::uint8_t, 8> original{};
		std::array<std::uint8_t, 8> wanted{};
	};

	template <class T>
	[[nodiscard]] Change MakeChange(std::uintptr_t a_address, const T& a_original, const T& a_wanted) noexcept
	{
		static_assert(sizeof(T) <= 8);
		Change change{ a_address, sizeof(T) };
		std::memcpy(change.original.data(), &a_original, sizeof(T));
		std::memcpy(change.wanted.data(), &a_wanted, sizeof(T));
		return change;
	}

	// Writes every change, or leaves every place as it was. a_write(address, bytes, size) tries to write and
	// a_holds(address, bytes, size) says whether those bytes are there; only what is read back counts, because
	// a write can land and still report failure. When one change does not take, it and all before it are put
	// back. False if not every place holds its wanted bytes; a_restored then says whether every place holds its
	// original bytes again.
	template <class Changes, class Write, class Holds>
	[[nodiscard]] bool WriteAllOrNone(const Changes& a_changes, Write&& a_write, Holds&& a_holds, bool& a_restored)
	{
		a_restored = true;
		std::size_t tried{ 0 };
		bool        ok{ true };
		for (const auto& change : a_changes) {
			++tried;
			a_write(change.address, change.wanted.data(), change.size);
			if (!a_holds(change.address, change.wanted.data(), change.size)) {
				ok = false;
				break;
			}
		}
		if (ok)
			return true;

		std::size_t i{ 0 };
		for (const auto& change : a_changes) {
			if (i++ == tried)
				break;
			if (a_holds(change.address, change.original.data(), change.size))
				continue;
			a_write(change.address, change.original.data(), change.size);
			if (!a_holds(change.address, change.original.data(), change.size))
				a_restored = false;
		}
		return false;
	}

	// Puts every place back to its original bytes, whatever it holds, and says whether each then holds them.
	template <class Changes, class Write, class Holds>
	[[nodiscard]] bool RestoreAll(const Changes& a_changes, Write&& a_write, Holds&& a_holds)
	{
		bool restored{ true };
		for (const auto& change : a_changes) {
			if (!a_holds(change.address, change.original.data(), change.size))
				a_write(change.address, change.original.data(), change.size);
			restored = a_holds(change.address, change.original.data(), change.size) && restored;
		}
		return restored;
	}

	// Does an address lie inside the a_size bytes at a_memory?
	[[nodiscard]] constexpr bool IsInside(std::uintptr_t a_address, std::uintptr_t a_memory, std::size_t a_size) noexcept
	{
		return a_address >= a_memory && a_address - a_memory < a_size;
	}

	// Is a_destination within reach of a "call rel32" at a_call, that is, within 2 GB of the instruction's end?
	[[nodiscard]] constexpr bool IsInCallRange(std::uintptr_t a_call, std::uintptr_t a_destination) noexcept
	{
		const auto from = a_call + 5;
		const auto distance = a_destination >= from ? a_destination - from : from - a_destination;
		return distance <= (a_destination >= from ? std::uintptr_t{ 0x7FFFFFFF } : std::uintptr_t{ 0x80000000 });
	}
}

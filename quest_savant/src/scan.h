// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 Malvin Ly
//
// How Quest Savant checks that what an Address Library ID led to is what it expects, kept free of the game and
// of CommonLibF4 so that test/logic_test.cpp can run it on a made-up image. Nothing outside the image is read,
// so a wrong address ends in "not found", not in a crash: a read goes through Image::Read, which refuses
// anything outside, or, where a run of bytes is compared in place (IsVirtualTableOf, IsName), directly after an
// Image::Holds for exactly the bytes compared.
#pragma once

#include <cstddef>
#include <cstdint>
#include <cstring>
#include <string_view>

namespace QuestSavant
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
	};

	// The address of the first "call rel32" in [a_begin, a_end) that calls a_target, or 0. Every byte is tried
	// as the start of a call: an E8 byte in the middle of another instruction would have to be followed by the
	// exact four-byte distance to a_target to be mistaken for one.
	[[nodiscard]] inline std::uintptr_t FindCall(const Image& a_image, std::uintptr_t a_begin, std::uintptr_t a_end, std::uintptr_t a_target) noexcept
	{
		if (a_end < a_begin || !a_image.Holds(a_begin, a_end - a_begin))
			return 0;
		for (auto at = a_begin; a_end - at >= 5; ++at) {
			std::uint8_t opcode{ 0 };
			std::int32_t distance{ 0 };
			if (!a_image.Read(at, opcode) || opcode != 0xE8 || !a_image.Read(at + 1, distance))
				continue;
			if (at + 5 + static_cast<std::intptr_t>(distance) == a_target)
				return at;
		}
		return 0;
	}

	// The one call of a_target inside one function, which the game's function table says begins at image-relative
	// a_begin and ends at a_end, in an image loaded at a_tableBase. Nothing is found unless that table entry is
	// the entry of exactly the function at a_function: an address in the middle of some function, or one that
	// belongs to another image, is not searched.
	[[nodiscard]] inline std::uintptr_t FindCallInFunction(const Image& a_image, std::uintptr_t a_function, std::uintptr_t a_tableBase, std::uint32_t a_begin, std::uint32_t a_end, std::uintptr_t a_target) noexcept
	{
		if (a_tableBase != a_image.base || a_end <= a_begin || a_tableBase + a_begin != a_function)
			return 0;
		if (!a_image.Holds(a_target, 1))
			return 0;
		const auto end = a_tableBase + a_end;
		const auto call = FindCall(a_image, a_function, end, a_target);
		// It has to be the only one: with two calls, hooking the first would leave the other unhooked.
		if (call && FindCall(a_image, call + 1, end, a_target))
			return 0;
		return call;
	}

	// Is a_table the virtual table of a class whose compiler-made name starts with a_name, with a first function
	// inside the image? The compiler stores a pointer to the table's type record in front of the table; the
	// record holds the image-relative address of the type descriptor at + 0xC, and the descriptor its name at
	// + 0x10 (the layout of MSVC's 64-bit run-time type information).
	[[nodiscard]] inline bool IsVirtualTableOf(const Image& a_image, std::uintptr_t a_table, std::string_view a_name) noexcept
	{
		std::uintptr_t record{ 0 };
		std::uint32_t  descriptor{ 0 };
		std::uintptr_t first{ 0 };
		if (a_table < sizeof(void*) || !a_image.Read(a_table - sizeof(void*), record) || !a_image.Read(record + 0xC, descriptor))
			return false;

		const auto name = a_image.base + descriptor + 0x10;
		if (!a_image.Holds(name, a_name.size()))
			return false;
		if (std::memcmp(a_image.data + (name - a_image.base), a_name.data(), a_name.size()) != 0)
			return false;

		return a_image.Read(a_table, first) && a_image.Holds(first, 1);
	}

	// Is the zero-terminated text at a_text exactly a_name, letter case aside? Exactly: "HasMagicEffect" must not
	// match a longer name that starts the same.
	[[nodiscard]] inline bool IsName(const Image& a_image, std::uintptr_t a_text, std::string_view a_name) noexcept
	{
		if (!a_image.Holds(a_text, a_name.size() + 1))
			return false;
		const auto text = a_image.data + (a_text - a_image.base);
		const auto lower = [](std::uint8_t a_char) { return a_char >= 'A' && a_char <= 'Z' ? static_cast<std::uint8_t>(a_char + 32) : a_char; };
		for (std::size_t i = 0; i < a_name.size(); ++i) {
			if (lower(text[i]) != lower(static_cast<std::uint8_t>(a_name[i])))
				return false;
		}
		return text[a_name.size()] == 0;
	}
	// The address of the row named a_name in a table of a_rows rows of a_stride bytes each, where a row holds a
	// pointer to its name at + a_nameAt and a pointer to its function at + a_functionAt; 0 if the table does not
	// lie inside the image, no row has the name, or the first row that has it points to a function outside the
	// image.
	[[nodiscard]] inline std::uintptr_t FindNamedRow(const Image& a_image, std::uintptr_t a_table, std::size_t a_rows, std::size_t a_stride, std::size_t a_nameAt, std::size_t a_functionAt, std::string_view a_name) noexcept
	{
		if (a_stride == 0 || a_rows > a_image.size / a_stride || !a_image.Holds(a_table, a_rows * a_stride))
			return 0;
		for (std::size_t i = 0; i < a_rows; ++i) {
			const auto     row = a_table + i * a_stride;
			std::uintptr_t name{ 0 };
			std::uintptr_t function{ 0 };
			if (!a_image.Read(row + a_nameAt, name) || !IsName(a_image, name, a_name))
				continue;
			return a_image.Read(row + a_functionAt, function) && a_image.Holds(function, 1) ? row : 0;
		}
		return 0;
	}

	// One pointer-sized place to change: where it is, what it holds now, what it is to hold.
	struct Slot
	{
		std::uintptr_t address{ 0 };
		std::uintptr_t original{ 0 };
		std::uintptr_t hook{ 0 };
	};

	// Writes every slot's hook, or leaves every slot as it was. a_write(address, value) tries to write and
	// a_read(address) says what is there; only what is read back counts, because a write can land and still
	// report failure. When one slot does not take, it and all before it are put back to their originals. False
	// if not every slot holds its hook; a_restored then says whether every slot holds its original again.
	template <class Slots, class Write, class Read>
	[[nodiscard]] bool WriteAllOrNone(const Slots& a_slots, Write&& a_write, Read&& a_read, bool& a_restored)
	{
		a_restored = true;
		std::size_t tried{ 0 };
		bool        ok{ true };
		for (const auto& slot : a_slots) {
			++tried;
			a_write(slot.address, slot.hook);
			if (a_read(slot.address) != slot.hook) {
				ok = false;
				break;
			}
		}
		if (ok)
			return true;

		std::size_t i{ 0 };
		for (const auto& slot : a_slots) {
			if (i++ == tried)
				break;
			if (a_read(slot.address) == slot.original)
				continue;
			a_write(slot.address, slot.original);
			if (a_read(slot.address) != slot.original)
				a_restored = false;
		}
		return false;
	}

	// Puts every slot back to its original, whatever it holds, and says whether each then holds it.
	template <class Slots, class Write, class Read>
	[[nodiscard]] bool RestoreAll(const Slots& a_slots, Write&& a_write, Read&& a_read)
	{
		bool restored{ true };
		for (const auto& slot : a_slots) {
			if (a_read(slot.address) != slot.original)
				a_write(slot.address, slot.original);
			restored = a_read(slot.address) == slot.original && restored;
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

	// Where the "call rel32" at a_call goes, or 0 if there is no such instruction there.
	[[nodiscard]] inline std::uintptr_t CallDestination(const Image& a_image, std::uintptr_t a_call) noexcept
	{
		std::uint8_t opcode{ 0 };
		std::int32_t distance{ 0 };
		if (!a_image.Read(a_call, opcode) || opcode != 0xE8 || !a_image.Read(a_call + 1, distance))
			return 0;
		return a_call + 5 + static_cast<std::intptr_t>(distance);
	}
}

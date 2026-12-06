// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 Malvin Ly
//
// Quest Savant's decisions, kept free of the game and of CommonLibF4 so that test/logic_test.cpp can run them
// without the game. main.cpp wires them to the four hooks.
#pragma once

#include <algorithm>
#include <atomic>
#include <cstddef>
#include <cstdint>
#include <memory>
#include <utility>
#include <vector>

namespace QuestSavant
{
	// Form IDs in Fallout4.esm.
	inline constexpr std::uint32_t IdiotSavant01{ 0x001D245E };             // the perk's rank 1
	inline constexpr std::uint32_t IdiotSavant02{ 0x001D245F };             // the perk's rank 2
	inline constexpr std::uint32_t IdiotSavantXPBoostEffect{ 0x001F6B03 };  // the magic effect of rank 3's boost

	// Is a form the game's table gave for a perk's ID really that perk? It has to say so itself: its own ID, the
	// form type of a perk, and a list of entries of a believable length.
	[[nodiscard]] constexpr bool IsThePerk(std::uint32_t a_wanted, std::uint32_t a_formId, bool a_isPerkType, std::size_t a_entries) noexcept
	{
		return a_formId == a_wanted && a_isPerkType && a_entries >= 1 && a_entries <= 256;
	}

	// The perk entries whose roll is forced: those of Idiot Savant rank 1 and rank 2, and no others. They are
	// read from the two perk records each time the game has loaded its data, outside any hook; a hook only ever
	// compares an entry's address with them and reads nothing of an entry.
	//
	// The game can load its data again while it runs, which frees every perk record and builds new ones. So the
	// list is dropped when the game says its data is going away (Clear) and read again when it is back (Fill).
	// A hook may be comparing against a list at that moment: a list that has been published is therefore never
	// changed or freed, only replaced. Each load leaves one small list behind for the life of the process.
	class ForcedEntries
	{
	public:
		using List = std::vector<const void*>;

		// a_read(perk form ID, list) appends the addresses of that perk's entries and says whether the perk was
		// found. Unless both perks are found with at least one entry each, nothing is forced.
		template <class Read>
		bool Fill(Read&& a_read)
		{
			Clear();
			auto found = std::make_unique<List>();
			for (const auto perk : { IdiotSavant01, IdiotSavant02 }) {
				const auto before = found->size();
				if (!a_read(perk, *found) || found->size() == before)
					return false;
			}
			_current.store(_kept.emplace_back(std::move(found)).get(), std::memory_order_release);
			return true;
		}

		void Clear() noexcept
		{
			_current.store(nullptr, std::memory_order_release);
		}

		[[nodiscard]] bool Contains(const void* a_entry) const noexcept
		{
			const auto list = _current.load(std::memory_order_acquire);
			return a_entry && list && std::find(list->begin(), list->end(), a_entry) != list->end();
		}

		[[nodiscard]] std::size_t Size() const noexcept
		{
			const auto list = _current.load(std::memory_order_acquire);
			return list ? list->size() : 0;
		}

	private:
		std::atomic<const List*>           _current{ nullptr };  // what the hooks compare against
		std::vector<std::unique_ptr<List>> _kept;                // every list ever published; Fill and Clear run on one thread at a time
	};
	// What to do when F4SE says the state of the game's data has changed. The message comes with "false" before
	// the data is loaded or thrown away and with "true" when it is there. Until every hook is in place the
	// plugin does nothing at all, so it also looks nothing up.
	enum class DataAction
	{
		Nothing,  // not our message, or nothing is hooked
		Drop,     // the perk records are about to go: forget their entries
		Read,     // the data is there: read the perks' entries
	};

	[[nodiscard]] constexpr DataAction OnDataMessage(bool a_installed, bool a_isDataMessage, bool a_dataIsThere) noexcept
	{
		if (!a_installed || !a_isDataMessage)
			return DataAction::Nothing;
		return a_dataIsThere ? DataAction::Read : DataAction::Drop;
	}

	// What the hooks know about the thread they run on. Everything a hook decides rests on these two values, and
	// both are back at their defaults whenever no quest XP is being paid on the thread. They are per thread: a
	// quest paying out on one thread must not force a roll that another thread happens to make meanwhile.
	struct State
	{
		int  questExperience{ 0 };  // above 0 while this thread pays a completed quest's XP
		bool force{ false };        // the perk entry being checked is Idiot Savant rank 1 or 2, during quest XP
	};

	inline thread_local State t_state;

	// Hook 1, around the game's function that pays a completed quest's XP. Whatever that function answers is
	// passed on.
	template <class Original>
	auto PayQuestExperience(Original&& a_original)
	{
		struct Mark
		{
			Mark() { ++t_state.questExperience; }
			~Mark() { --t_state.questExperience; }
		} mark;
		return a_original();
	}

	// Hook 2, around the game's check of one perk entry. a_isForced is asked only while quest XP is being paid,
	// so that outside quest XP nothing of ours runs but one comparison. The game's check runs exactly once and
	// its answer is passed on.
	template <class IsForced, class Original>
	auto CheckPerkEntry(IsForced&& a_isForced, Original&& a_original)
	{
		if (t_state.questExperience == 0)
			return a_original();

		struct Restore
		{
			bool before{ t_state.force };
			~Restore() { t_state.force = before; }
		} restore;
		t_state.force = a_isForced();
		return a_original();
	}

	// Hook 3: should GetRandomPercent answer 0 instead of rolling?
	[[nodiscard]] inline bool ForcesRoll() noexcept
	{
		return t_state.force;
	}

	// Hook 4: should HasMagicEffect answer "no" instead of looking? Only for the XP boost effect. a_effect() gives
	// the form ID of the effect asked about, 0 when there is none; it is called only for a forced entry, so the
	// hook reads nothing of the game's object on any other HasMagicEffect check.
	template <class Effect>
	[[nodiscard]] bool HidesEffect(Effect&& a_effect)
	{
		return t_state.force && a_effect() == IdiotSavantXPBoostEffect;
	}
}

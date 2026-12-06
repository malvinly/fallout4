// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 Malvin Ly
//
// Tests src/logic.h, src/scan.h and src/guard.h without the game. The hooks are driven the way the game drives them, with
// stand-ins for the game's own functions and perk records, and the checks of what an Address Library ID led to
// run on a made-up image. Each check names a claim the mod makes. Prints "<n> checks, 0 failed" and returns 0
// when all hold.
//
// Not tested here, because it needs the game: that main.cpp hooks the right four places, that the game hands
// the visitor the same entry objects the perk records list, and the arguments of the hooked functions. Those
// are the in-game checks. Also not tested, and not reachable in game either: the order in which main.cpp's
// Install calls the pieces tested here, which is checked by reading it.
#include "../src/guard.h"
#include "../src/logic.h"
#include "../src/scan.h"

#include <algorithm>
#include <array>
#include <cstdio>
#include <map>
#include <thread>

using namespace QuestSavant;

namespace
{
	int g_checks{ 0 };
	int g_failed{ 0 };

	void Check(bool a_ok, const char* a_what)
	{
		++g_checks;
		if (!a_ok) {
			++g_failed;
			std::printf("FAIL  %s\n", a_what);
		}
	}

	constexpr std::uint32_t IdiotSavant03{ 0x001D2460 };
	constexpr std::uint32_t OtherEffect{ 0x00012345 };

	// Stand-ins for perk entries: only their addresses matter.
	std::array<int, 3> g_rank1;
	std::array<int, 2> g_rank2;
	std::array<int, 1> g_rank3;
	int                g_otherPerk{ 0 };

	// A stand-in for the game's perk records: which entries a perk has.
	bool ReadPerk(std::uint32_t a_perk, std::vector<const void*>& a_entries)
	{
		const auto add = [&](auto& a_list) {
			for (auto& entry : a_list)
				a_entries.push_back(&entry);
			return true;
		};
		switch (a_perk) {
			case IdiotSavant01: return add(g_rank1);
			case IdiotSavant02: return add(g_rank2);
			case IdiotSavant03: return add(g_rank3);
			default: return false;
		}
	}

	ForcedEntries g_forced;

	struct Seen
	{
		bool rollForced{ false };
		bool boostHidden{ false };
		bool otherEffectHidden{ false };
		int  asked{ 0 };          // how often the entry was compared with Idiot Savant's
		int  originalCalls{ 0 };  // how often the game's own check ran
		int  effectReads{ 0 };    // how often HasMagicEffect's parameter was read
		int  result{ 0 };         // what came back from the game's own check
	};

	// What the game does while it checks one perk entry: it evaluates the entry's conditions.
	Seen CheckEntry(const void* a_entry)
	{
		Seen seen;
		seen.result = CheckPerkEntry(
			[&] { ++seen.asked; return g_forced.Contains(a_entry); },
			[&] {
				++seen.originalCalls;
				seen.rollForced = ForcesRoll();
				seen.boostHidden = HidesEffect([&] { ++seen.effectReads; return IdiotSavantXPBoostEffect; });
				seen.otherEffectHidden = HidesEffect([&] { ++seen.effectReads; return OtherEffect; }) || HidesEffect([&] { ++seen.effectReads; return std::uint32_t{ 0 }; });
				return 42;
			});
		return seen;
	}

	Seen DuringQuest(const void* a_entry)
	{
		Seen seen;
		int  calls{ 0 };
		PayQuestExperience([&] { ++calls; seen = CheckEntry(a_entry); });
		Check(calls == 1, "the game's quest XP function runs exactly once");
		return seen;
	}

	bool Idle()
	{
		return t_state.questExperience == 0 && !t_state.force && !ForcesRoll() && !HidesEffect([] { return IdiotSavantXPBoostEffect; });
	}

	void TestLogic()
	{
		Check(Idle(), "at rest nothing is forced");
		Check(PayQuestExperience([] { return 77; }) == 77, "what the game's quest XP function answers is passed on");

		// Before the perk records have been read, and when they cannot be, nothing is forced.
		auto seen = DuringQuest(&g_rank1[0]);
		Check(!seen.rollForced && !seen.boostHidden, "before the perks are read, quest XP forces nothing");
		ForcedEntries missing;
		Check(!missing.Fill([](std::uint32_t a_perk, std::vector<const void*>& a_entries) { return a_perk == IdiotSavant01 && ReadPerk(a_perk, a_entries); }), "a missing rank 2 perk: not ready");
		Check(!missing.Contains(&g_rank1[0]) && missing.Size() == 0, "a missing rank 2 perk: rank 1's entries are not forced either");
		ForcedEntries empty;
		Check(!empty.Fill([](std::uint32_t, std::vector<const void*>&) { return true; }), "perks without entries: not ready");
		Check(!empty.Fill([](std::uint32_t a_perk, std::vector<const void*>& a_entries) { return a_perk == IdiotSavant01 ? ReadPerk(a_perk, a_entries) : true; }), "rank 1 found, rank 2 found without entries: not ready");
		Check(!empty.Contains(&g_rank1[0]), "and rank 1's entries are not forced then");
		Check(empty.Fill(ReadPerk) && empty.Contains(&g_rank2[0]), "a read that failed can be tried again and then holds");

		// The game loads its data again: the old entries are dropped at once, the new ones taken up.
		std::array<int, 2> reloaded1;
		std::array<int, 2> reloaded2;
		const auto         ReadReloaded = [&](std::uint32_t a_perk, std::vector<const void*>& a_entries) {
			auto& list = a_perk == IdiotSavant01 ? reloaded1 : reloaded2;
			for (auto& entry : list)
				a_entries.push_back(&entry);
			return a_perk == IdiotSavant01 || a_perk == IdiotSavant02;
		};
		empty.Clear();
		Check(!empty.Contains(&g_rank1[0]) && !empty.Contains(&g_rank2[0]) && empty.Size() == 0, "when the game's data goes, no entry is forced any more");
		Check(empty.Fill(ReadReloaded) && empty.Size() == 4, "when it is back, the perks are read again");
		Check(empty.Contains(&reloaded1[1]) && empty.Contains(&reloaded2[0]), "the new entries are forced");
		Check(!empty.Contains(&g_rank1[0]) && !empty.Contains(&g_rank2[1]), "the old ones, whose records are gone, are not");
		Check(!empty.Fill([](std::uint32_t, std::vector<const void*>&) { return false; }) && !empty.Contains(&reloaded1[1]) && empty.Size() == 0, "a read that fails after a reload leaves nothing forced, not the entries from before");

		// What F4SE's message about the game's data leads to.
		Check(OnDataMessage(true, true, false) == DataAction::Drop, "the data is going: the entries are dropped");
		Check(OnDataMessage(true, true, true) == DataAction::Read, "the data is there: the perks are read");
		Check(OnDataMessage(true, false, true) == DataAction::Nothing && OnDataMessage(true, false, false) == DataAction::Nothing, "another message: nothing");
		Check(OnDataMessage(false, true, true) == DataAction::Nothing && OnDataMessage(false, true, false) == DataAction::Nothing, "nothing hooked: nothing is read or dropped, whatever the message");

		// Is the form the table gave really the perk?
		Check(IsThePerk(IdiotSavant01, IdiotSavant01, true, 1) && IsThePerk(IdiotSavant02, IdiotSavant02, true, 256), "a perk with the wanted ID and 1 to 256 entries is taken");
		Check(!IsThePerk(IdiotSavant01, IdiotSavant02, true, 3), "a form with another ID is not");
		Check(!IsThePerk(IdiotSavant01, IdiotSavant01, false, 3), "nor a form of that ID that is no perk");
		Check(!IsThePerk(IdiotSavant01, IdiotSavant01, true, 0) && !IsThePerk(IdiotSavant01, IdiotSavant01, true, 257), "nor a perk with no entries or an unbelievable number");

		// Which entries are Idiot Savant rank 1's and rank 2's.
		Check(g_forced.Fill(ReadPerk), "both perks found: ready");
		Check(g_forced.Size() == g_rank1.size() + g_rank2.size(), "exactly the entries of rank 1 and rank 2 are held");
		Check(g_forced.Contains(&g_rank1[0]) && g_forced.Contains(&g_rank1[2]) && g_forced.Contains(&g_rank2[1]), "every entry of rank 1 and rank 2 is recognised");
		Check(!g_forced.Contains(&g_rank3[0]), "rank 3's entry is not");
		Check(!g_forced.Contains(&g_otherPerk) && !g_forced.Contains(nullptr), "another perk's entry and no entry are not");

		// Quest XP triggers rank 1 and rank 2.
		seen = DuringQuest(&g_rank1[1]);
		Check(seen.rollForced && seen.boostHidden, "quest XP, rank 1 entry: the roll is forced and the boost is hidden");
		Check(!seen.otherEffectHidden, "quest XP, rank 1 entry: any other effect is looked up as usual");
		Check(seen.originalCalls == 1 && seen.result == 42, "quest XP, rank 1 entry: the game's check runs once and its answer is passed on");
		seen = DuringQuest(&g_rank2[0]);
		Check(seen.rollForced && seen.boostHidden, "quest XP, rank 2 entry: the roll is forced and the boost is hidden");

		// Nothing else changes.
		seen = DuringQuest(&g_rank3[0]);
		Check(!seen.rollForced && !seen.boostHidden, "quest XP, rank 3 entry: its own roll and its boost check are the game's");
		Check(seen.effectReads == 0, "quest XP, rank 3 entry: HasMagicEffect's parameter is not read");
		seen = DuringQuest(&g_otherPerk);
		Check(!seen.rollForced && !seen.boostHidden && seen.effectReads == 0, "quest XP, another perk's entry: untouched");
		seen = DuringQuest(nullptr);
		Check(!seen.rollForced && seen.originalCalls == 1 && seen.result == 42, "quest XP, no entry: passed on");
		seen = CheckEntry(&g_rank2[0]);
		Check(!seen.rollForced && !seen.boostHidden, "other XP, rank 2 entry: untouched");
		Check(seen.asked == 0 && seen.effectReads == 0, "other XP: the entry is not compared and HasMagicEffect's parameter is not read");
		Check(seen.originalCalls == 1 && seen.result == 42, "other XP: the game's check runs once and its answer is passed on");
		Check(Idle(), "nothing is left set after quest XP");

		// Entries checked inside one another, and quest XP paid inside quest XP.
		PayQuestExperience([&] {
			CheckPerkEntry(
				[] { return true; },
				[&] {
					const auto inner = CheckEntry(&g_otherPerk);
					Check(!inner.rollForced, "an unrelated entry checked inside a rank 2 entry is not forced");
					Check(ForcesRoll(), "and the rank 2 entry is still forced afterwards");
					return 1;
				});
			Check(!ForcesRoll(), "between entries nothing is forced");
			PayQuestExperience([&] { Check(CheckEntry(&g_rank1[0]).rollForced, "nested quest XP still forces"); });
			Check(CheckEntry(&g_rank1[0]).rollForced, "the outer quest XP is still marked after the inner one");
		});
		Check(Idle(), "nothing is left set after nested calls");

		// The marks come off even when the game's function leaves by an exception.
		try {
			PayQuestExperience([] {
				CheckPerkEntry([] { return true; }, []() -> int { throw 1; });
			});
		} catch (int) {
		}
		Check(Idle(), "nothing is left set after an exception");

		// The marks belong to the thread that pays the quest's XP.
		PayQuestExperience([&] {
			CheckPerkEntry(
				[] { return true; },
				[&] {
					bool otherForced{ true };
					bool otherMarked{ true };
					std::thread([&] {
						otherForced = ForcesRoll() || HidesEffect([] { return IdiotSavantXPBoostEffect; });
						otherMarked = CheckEntry(&g_rank1[0]).rollForced;
					}).join();
					Check(!otherForced, "while one thread forces a roll, another thread's roll is the game's");
					Check(!otherMarked, "and an Idiot Savant entry checked on that other thread is not forced");
					return 1;
				});
		});
	}

	// A made-up image of 0x400 bytes at 0x10000, written to as the tests need. The buffer is 16 bytes longer than
	// the image, so that a test can put something just past the image's end and see that it is not read.
	constexpr std::uintptr_t      Base{ 0x10000 };
	std::array<std::uint8_t, 0x410> g_bytes{};
	const Image                   g_image{ g_bytes.data(), 0x400, Base };

	template <class T>
	void Put(std::uintptr_t a_address, const T& a_value)
	{
		std::memcpy(g_bytes.data() + (a_address - Base), &a_value, sizeof(T));
	}

	void PutText(std::uintptr_t a_address, std::string_view a_text)
	{
		std::memcpy(g_bytes.data() + (a_address - Base), a_text.data(), a_text.size());
		g_bytes[a_address - Base + a_text.size()] = 0;
	}

	void PutCall(std::uintptr_t a_address, std::uintptr_t a_target)
	{
		Put(a_address, std::uint8_t{ 0xE8 });
		Put(a_address + 1, static_cast<std::int32_t>(a_target - (a_address + 5)));
	}

	void TestScan()
	{
		// What is inside the image.
		Check(g_image.Holds(Base, 0x400) && g_image.Holds(Base + 0x3FF, 1) && g_image.Holds(Base + 0x400, 0), "the whole image and its last byte are inside it");
		Check(!g_image.Holds(Base - 1, 1) && !g_image.Holds(Base + 0x400, 1) && !g_image.Holds(Base + 0x3FF, 2), "a byte before it, after it, or across its end is not");
		Check(!g_image.Holds(Base, 0x401) && !g_image.Holds(~std::uintptr_t{ 0 }, 2) && !g_image.Holds(0, 1), "nor a range longer than the image, one that wraps around, or address 0");
		std::uint64_t value{ 0 };
		Check(!g_image.Read(Base + 0x3F9, value) && g_image.Read(Base + 0x3F8, value), "a read across the end is refused, one that just fits is not");

		// The call of one function inside another.
		const std::uintptr_t function{ Base + 0x100 }, end{ Base + 0x140 }, target{ Base + 0x300 }, other{ Base + 0x380 };
		PutCall(function + 0x08, other);
		PutCall(function + 0x20, target);
		PutCall(end, target);  // just past the function
		Check(FindCall(g_image, function, end, target) == function + 0x20, "the call of the target is found, not the call of another function before it");
		Check(FindCall(g_image, function, function + 0x24, target) == 0, "a call that does not fit inside the function is not found");
		Check(FindCall(g_image, function, function + 0x25, target) == function + 0x20, "one that just fits is");
		Check(FindCall(g_image, function, end, Base + 0x3A0) == 0, "a function that is never called is not found");
		PutCall(end, Base + 0x3A0);
		Check(FindCall(g_image, function, end, Base + 0x3A0) == 0, "a call just past the function's end is not found");
		Check(FindCall(g_image, end, function, target) == 0 && FindCall(g_image, Base + 0x3F0, Base + 0x500, target) == 0, "a function that ends before it begins, or outside the image, gives nothing");
		PutCall(function + 0x30, Base + 0x40);
		Check(FindCall(g_image, function, end, Base + 0x40) == function + 0x30, "a call of a function that lies before the caller is found too");
		Check(CallDestination(g_image, function + 0x20) == target && CallDestination(g_image, function + 0x30) == Base + 0x40, "where a call goes is read, forwards and backwards");
		Check(CallDestination(g_image, function + 0x21) == 0, "what is no call goes nowhere");
		PutCall(Base + 0x3FB, target);
		Check(CallDestination(g_image, Base + 0x3FB) == target && FindCall(g_image, Base + 0x3F0, Base + 0x400, target) == Base + 0x3FB, "a call that ends exactly with the image is read and found");
		PutCall(Base + 0x3FC, target);  // its last byte lies just past the image
		Put(Base + 0x3FB, std::uint8_t{ 0 });
		Check(CallDestination(g_image, Base + 0x3FC) == 0 && FindCall(g_image, Base + 0x3F0, Base + 0x400, target) == 0, "one whose last byte lies past the image's end is not");
		std::memset(g_bytes.data() + 0x3F0, 0, 0x20);

		// The same search, bounded by the function table's entry for the function.
		const std::uint32_t begin{ 0x100 }, finish{ 0x140 };
		Check(FindCallInFunction(g_image, function, Base, begin, finish, target) == function + 0x20, "the call is found inside the function the table describes");
		Check(FindCallInFunction(g_image, function + 4, Base, begin, finish, target) == 0, "not when the address is in the middle of that function");
		Check(FindCallInFunction(g_image, function, Base - 0x100, begin + 0x100, finish + 0x100, target) == 0, "not when the table entry belongs to another image, though it names the same addresses");
		Check(FindCallInFunction(g_image, function, Base, begin, begin, target) == 0 && FindCallInFunction(g_image, function, Base, begin, begin - 1, target) == 0, "not when the function is empty or ends before it begins");
		PutCall(function + 0x10, Base + 0x400);
		Check(FindCall(g_image, function, end, Base + 0x400) == function + 0x10 && FindCallInFunction(g_image, function, Base, begin, finish, Base + 0x400) == 0, "not when the function looked for lies outside the image, though a call of it is there");
		PutCall(function + 0x38, target);
		Check(FindCall(g_image, function, end, target) == function + 0x20 && FindCallInFunction(g_image, function, Base, begin, finish, target) == 0, "not when the function calls it at two places");
		std::memset(g_bytes.data() + 0x138, 0, 5);
		Check(FindCallInFunction(g_image, function, Base, begin, finish, target) == function + 0x20, "with the second call gone it is found again");
		Check(FindCallInFunction(g_image, function, Base, begin, 0x24 + begin, target) == 0, "not when the call lies past the function's end");

		// Does the call lead into the memory it was given?
		Check(IsInside(0x5000, 0x5000, 32) && IsInside(0x501F, 0x5000, 32), "the first and the last byte of the memory are inside it");
		Check(!IsInside(0x4FFF, 0x5000, 32) && !IsInside(0x5020, 0x5000, 32) && !IsInside(0, 0x5000, 32), "the byte before it, the byte after it and address 0 are not");

		// Within reach of a call: 2 GB either way from the instruction's end.
		const std::uintptr_t far{ 0x200000000 };
		Check(IsInCallRange(far, far + 5 + 0x7FFFFFFF) && !IsInCallRange(far, far + 5 + 0x80000000), "a call reaches 2 GB - 1 forwards and no further");
		Check(IsInCallRange(far, far + 5 - 0x80000000) && !IsInCallRange(far, far + 5 - 0x80000001), "and 2 GB backwards and no further");

		// A virtual table and the name of its class.
		const std::uintptr_t table{ Base + 0x200 }, record{ Base + 0x240 }, descriptor{ Base + 0x280 };
		const auto           BuildTable = [&] {
			Put(table - 8, record);
			Put(record + 0xC, static_cast<std::uint32_t>(descriptor - Base));
			PutText(descriptor + 0x10, ".?AVHandleEntryPointVisitor@?A0x12345678@@");
			Put(table, function);
		};
		BuildTable();
		Check(IsVirtualTableOf(g_image, table, ".?AVHandleEntryPointVisitor@"), "the visitor's table is recognised by its class's name");
		Check(!IsVirtualTableOf(g_image, table, ".?AVPerkEntryVisitor@"), "a table of another class is not");
		Check(!IsVirtualTableOf(g_image, table + 8, ".?AVHandleEntryPointVisitor@"), "nor the address next to the table");
		Put(table, std::uintptr_t{ 0x7FFF0000 });
		Check(!IsVirtualTableOf(g_image, table, ".?AVHandleEntryPointVisitor@"), "nor a table whose first function is outside the image");
		BuildTable();
		Put(table - 8, std::uintptr_t{ 0x7FFF0000 });
		Check(!IsVirtualTableOf(g_image, table, ".?AVHandleEntryPointVisitor@"), "nor one whose type record is outside the image");
		BuildTable();
		// the name, 28 characters at descriptor + 0x10: put so that it ends exactly with the image, then one further
		Put(record + 0xC, std::uint32_t{ 0x400 - 0x10 - 28 });
		PutText(Base + 0x400 - 29, "x.?AVHandleEntryPointVisitor");  // 28 characters up to the last byte but one
		std::memcpy(g_bytes.data() + 0x400 - 28, ".?AVHandleEntryPointVisitor@", 28);
		Check(IsVirtualTableOf(g_image, table, ".?AVHandleEntryPointVisitor@"), "a name that ends exactly with the image is read");
		Put(record + 0xC, std::uint32_t{ 0x400 - 0x10 - 27 });
		std::memcpy(g_bytes.data() + 0x400 - 27, ".?AVHandleEntryPointVisitor@", 28);  // the last character lies just past the image
		Check(!IsVirtualTableOf(g_image, table, ".?AVHandleEntryPointVisitor@"), "nor one whose name would run past the image's end, though all of it inside matches");
		std::memset(g_bytes.data() + 0x3E0, 0, 0x30);
		Check(!IsVirtualTableOf(g_image, Base, ".?AVHandleEntryPointVisitor@") && !IsVirtualTableOf(g_image, 0, ".?AVHandleEntryPointVisitor@"), "nor the image's first address, or address 0");

		// A condition function's name.
		PutText(Base + 0x340, "HasMagicEffect");
		PutText(Base + 0x360, "HasMagicEffectKeyword");
		std::memcpy(g_bytes.data() + 0x400 - 14, "HasMagicEffect", 15);  // all 14 letters, and the 0 that ends them lies just past the image
		Check(IsName(g_image, Base + 0x340, "HasMagicEffect") && IsName(g_image, Base + 0x340, "hasmagiceffect"), "a function is found by its name, letter case aside");
		Check(!IsName(g_image, Base + 0x360, "HasMagicEffect"), "a longer name that starts the same is not taken for it");
		Check(!IsName(g_image, Base + 0x340, "HasMagicEffectKeyword") && !IsName(g_image, Base + 0x340, "GetRandomPercent"), "nor a shorter or a different one");
		Check(!IsName(g_image, Base + 0x400 - 14, "HasMagicEffect") && !IsName(g_image, 0, "HasMagicEffect"), "a name whose end would lie past the image's end, or at address 0, is refused");
		std::memset(g_bytes.data() + 0x3F0, 0, 0x10);

		// A table of named functions: rows of 0x20 bytes, the name's address at + 0x00, the function's at + 0x18.
		const std::uintptr_t rows{ Base + 0x80 };
		Put(rows + 0x00, Base + 0x360);  // "HasMagicEffectKeyword"
		Put(rows + 0x18, function);
		Put(rows + 0x20, std::uintptr_t{ 0x7FFF0000 });  // a name outside the image
		Put(rows + 0x38, function);
		Put(rows + 0x40, Base + 0x340);  // "HasMagicEffect"
		Put(rows + 0x58, function + 8);
		Check(FindNamedRow(g_image, rows, 3, 0x20, 0x00, 0x18, "HasMagicEffect") == rows + 0x40, "a row is found by its name, past a longer name and a name outside the image");
		Check(FindNamedRow(g_image, rows, 2, 0x20, 0x00, 0x18, "HasMagicEffect") == 0, "not beyond the number of rows given");
		Check(FindNamedRow(g_image, rows, 3, 0x20, 0x00, 0x18, "GetRandomPercent") == 0, "a name no row has is not found");
		Put(rows + 0x58, std::uintptr_t{ 0x7FFF0000 });
		Check(FindNamedRow(g_image, rows, 3, 0x20, 0x00, 0x18, "HasMagicEffect") == 0, "a row whose function lies outside the image is not taken");
		Put(Base + 0x3E0, Base + 0x340);  // one row that ends exactly with the image: name at + 0, function at + 8
		Put(Base + 0x3E8, function);
		Check(FindNamedRow(g_image, Base + 0x3E0, 1, 0x20, 0x00, 0x08, "HasMagicEffect") == Base + 0x3E0, "a table that ends exactly with the image is read");
		Put(Base + 0x3E8, Base + 0x340);  // the same row 8 bytes on: both fields still inside, the row's end is not
		Put(Base + 0x3F0, function);
		Check(FindNamedRow(g_image, Base + 0x3E8, 1, 0x20, 0x00, 0x08, "HasMagicEffect") == 0, "a table whose last row would run past the image's end is not, though the fields read lie inside");
		std::memset(g_bytes.data() + 0x3E0, 0, 0x20);
		Check(FindNamedRow(g_image, rows, ~std::size_t{ 0 } / 0x20, 0x20, 0x00, 0x18, "HasMagicEffect") == 0, "nor one of an impossible length");
		Check(FindNamedRow(g_image, rows, 3, 0, 0x00, 0x18, "HasMagicEffect") == 0, "nor one with rows of no size");
	}

	// Memory that can be told to refuse a write, or to take it and say it failed.
	struct Memory
	{
		std::map<std::uintptr_t, std::uintptr_t> cells;
		std::uintptr_t                           refuses{ 0 };  // writes of a hook to this address do not land
		int                                      writes{ 0 };

		auto Write()
		{
			return [this](std::uintptr_t a_address, std::uintptr_t a_value) {
				++writes;
				if (a_address == refuses && a_value >= 0x9000)
					return;
				cells[a_address] = a_value;
			};
		}
		auto Read()
		{
			return [this](std::uintptr_t a_address) { return cells[a_address]; };
		}
	};

	void TestWrites()
	{
		const std::array slots{ Slot{ 0x10, 0x1111, 0x9111 }, Slot{ 0x20, 0x2222, 0x9222 }, Slot{ 0x30, 0x3333, 0x9333 } };
		const auto       Fresh = [&] {
			Memory memory;
			for (const auto& slot : slots)
				memory.cells[slot.address] = slot.original;
			return memory;
		};

		auto memory = Fresh();
		bool restored{ false };
		Check(WriteAllOrNone(slots, memory.Write(), memory.Read(), restored), "three writes that take: installed");
		Check(memory.cells[0x10] == 0x9111 && memory.cells[0x20] == 0x9222 && memory.cells[0x30] == 0x9333 && memory.writes == 3, "each slot holds its hook, written once");

		for (const std::uintptr_t refused : { 0x10, 0x20, 0x30 }) {
			memory = Fresh();
			memory.refuses = refused;
			restored = false;
			Check(!WriteAllOrNone(slots, memory.Write(), memory.Read(), restored), "a write that does not take: not installed");
			Check(restored && memory.cells[0x10] == 0x1111 && memory.cells[0x20] == 0x2222 && memory.cells[0x30] == 0x3333, "and every slot holds the game's own function again, whichever write it was");
		}

		// A write that lands wrongly: the slot holds neither its hook nor its original, and has to be put back too.
		memory = Fresh();
		restored = false;
		const auto garbles = [&](std::uintptr_t a_address, std::uintptr_t a_value) {
			memory.cells[a_address] = a_address == 0x20 && a_value == 0x9222 ? 0x6666 : a_value;
		};
		Check(!WriteAllOrNone(slots, garbles, memory.Read(), restored), "a write that lands wrongly: not installed");
		Check(restored && memory.cells[0x10] == 0x1111 && memory.cells[0x20] == 0x2222 && memory.cells[0x30] == 0x3333, "and the slot it garbled is put back with the ones before it");

		// A slot that takes the hook but cannot be put back.
		memory = Fresh();
		memory.refuses = 0x20;
		restored = true;
		const auto stuck = [&](std::uintptr_t a_address, std::uintptr_t a_value) {
			if (a_address == 0x10 && a_value == 0x1111)
				return;  // the way back is refused
			memory.Write()(a_address, a_value);
		};
		std::vector<std::uintptr_t> touched;
		const auto                  logged = [&](std::uintptr_t a_address, std::uintptr_t a_value) {
			touched.push_back(a_address);
			stuck(a_address, a_value);
		};
		Check(!WriteAllOrNone(slots, logged, memory.Read(), restored) && !restored, "a slot that cannot be put back is reported");
		Check(std::find(touched.begin(), touched.end(), std::uintptr_t{ 0x30 }) == touched.end(), "and a slot after the failed one was never written");

		// Putting everything back after the call could not be changed.
		memory = Fresh();
		Check(WriteAllOrNone(slots, memory.Write(), memory.Read(), restored), "three hooks in");
		Check(RestoreAll(slots, memory.Write(), memory.Read()) && memory.cells[0x10] == 0x1111 && memory.cells[0x20] == 0x2222 && memory.cells[0x30] == 0x3333, "all three are put back");
		Check(WriteAllOrNone(slots, memory.Write(), memory.Read(), restored), "three hooks in again");
		const auto half = [&](std::uintptr_t a_address, std::uintptr_t a_value) {
			if (a_address != 0x20)
				memory.cells[a_address] = a_value;
		};
		Check(!RestoreAll(slots, half, memory.Read()) && memory.cells[0x10] == 0x1111 && memory.cells[0x30] == 0x3333, "a slot that cannot be put back is reported, and the others are put back all the same");
	}

	bool ReadsBadMemory(void*) noexcept
	{
		volatile int* nowhere{ nullptr };
		return *nowhere == 0;
	}

	void TestGuard()
	{
		int value{ 7 };
		Check(Guarded([](void* a_context) { return *static_cast<int*>(a_context) == 7; }, &value), "a read that works passes its answer on");
		Check(!Guarded([](void* a_context) { return *static_cast<int*>(a_context) == 8; }, &value), "also when the answer is no");
		Check(!Guarded(ReadsBadMemory, nullptr), "a read of memory that is not there, inside a noexcept function, counts as no");
		bool passedOn{ false };
		try {
			Guarded([](void*) -> bool { throw 1; }, nullptr);
		} catch (int) {
			passedOn = true;
		}
		Check(passedOn, "an exception of another kind is not swallowed");
	}
}

int main()
{
	TestLogic();
	TestScan();
	TestWrites();
	TestGuard();

	// The number of checks is pinned, so that a group of them cannot go missing unnoticed. Change it with the tests.
	constexpr int expected{ 121 };
	if (g_checks != expected) {
		std::printf("FAIL  %d checks ran, %d are expected\n", g_checks, expected);
		++g_failed;
	}

	std::printf("%d checks, %d failed\n", g_checks, g_failed);
	return g_failed ? 1 : 0;
}

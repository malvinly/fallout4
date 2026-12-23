// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 Malvin Ly
//
// Tests src/logic.h and src/scan.h without the game. The hooks are driven the way the game drives them, with
// stand-ins for the game's own functions, and the searches and checks run on a made-up image whose bytes are
// the ones the game has at those places in 1.11.240. Each check names a claim the mod makes. Prints
// "<n> checks, 0 failed" and returns 0 when all hold.
//
// Not tested here, because it needs the game: that main.cpp finds the right places in the running game, the
// arguments of the hooked functions, and that the game pays what the hooks answer. Those are the in-game
// checks. Nor is main.cpp's opening of the settings files (a file it cannot open), and that F4SE sends its two
// messages when the mod expects them: the in-game checks cover a changed slider and a missing file. Also not tested: the order in which main.cpp's Install calls the pieces tested here, which is checked
// by reading it.
#include "../src/logic.h"
#include "../src/scan.h"

#include <cstdio>
#include <fstream>
#include <iterator>
#include <thread>
#include <vector>

using namespace GetCompanionKillXP;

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

	// ---- the settings ----

	Percent Share(std::string_view a_text)
	{
		return ReadPercent(a_text, ShareName, ShareRange);
	}

	void TestSettings()
	{
		// one line of one file
		Check(!Share("").found && !Share("").Usable(), "an empty file has no line");
		Check(!Share("; nothing here\n[Main]\nfOther = 5\n").found, "nor has a file without the name");
		Check(Share("fFollowerKillXPPercent=100\n").percent == 100.0f && Share("fFollowerKillXPPercent=100\n").Usable(), "100 is read");
		Check(Share("[Main]\r\nfFollowerKillXPPercent=50.000000\r\n").percent == 50.0f, "the Mod Configuration Menu's way of writing 50 is read");
		Check(Share("fFollowerKillXPPercent = 50").percent == 50.0f, "so is 50 with spaces and without a line end");
		Check(Share("; text\r\n\r\nfFollowerKillXPPercent = 20\r\n").percent == 20.0f, "Windows line ends and comment lines are passed over");
		Check(Share("ffollowerkillxppercent = 30").percent == 30.0f, "the name's letter case does not matter");
		Check(Share("fFollowerKillXPPercent = 12.5 ; half of a quarter").percent == 12.5f, "a fraction, and a comment after the value");
		Check(Share("fFollowerKillXPPercent = 0").percent == 0.0f && Share("fFollowerKillXPPercent = 0").Usable(), "0 is a value, not a mistake");
		Check(Share("fFollowerKillXPPercent = 40\nfFollowerKillXPPercent = 60").percent == 40.0f, "the first line counts");
		Check(Share("; fFollowerKillXPPercent = 5\nfFollowerKillXPPercent = 70").percent == 70.0f, "a commented-out line is not read");
		Check(!Share("MyfFollowerKillXPPercent = 5").found && !Share("fFollowerKillXPPercents = 5").found, "a longer name is another name");
		Check(!Share("fDamageNeededPercent = 5").found, "the other setting's line is not this one's");

		const auto above = Share("fFollowerKillXPPercent = 250");
		Check(above.percent == 100.0f && above.clamped && above.valid, "above 100 becomes 100, and says so");
		const auto below = Share("fFollowerKillXPPercent = -5");
		Check(below.percent == 0.0f && below.clamped, "below 0 becomes 0, and says so");
		Check(!Share("fFollowerKillXPPercent = 100").clamped && !Share("fFollowerKillXPPercent = 0").clamped, "0 and 100 themselves are in range");

		// the damage needed has its own range: 1 to 100
		const auto needed = [](std::string_view a_text) { return ReadPercent(a_text, NeededName, NeededRange); };
		Check(needed("fDamageNeededPercent=1.000000").percent == 1.0f && !needed("fDamageNeededPercent=1").clamped, "a damage needed of 1 is in range");
		Check(needed("fDamageNeededPercent=0").percent == 1.0f && needed("fDamageNeededPercent=0").clamped, "0 becomes 1, and says so");
		Check(needed("fDamageNeededPercent=0.5").percent == 1.0f && needed("fDamageNeededPercent=0.5").clamped, "so does a value between 0 and 1");
		Check(needed("fDamageNeededPercent=75").percent == 75.0f && needed("fDamageNeededPercent=100").percent == 100.0f && !needed("fDamageNeededPercent=100").clamped, "75 and 100 are read");
		Check(needed("fDamageNeededPercent=101").percent == 100.0f && needed("fDamageNeededPercent=101").clamped, "above 100 becomes 100");

		Check(Share("fFollowerKillXPPercent = 50%").percent == 50.0f && Share("fFollowerKillXPPercent = 25 %").percent == 25.0f, "a percent sign behind the number is allowed");
		Check(Share("fFollowerKillXPPercent = +25").percent == 25.0f && Share("fFollowerKillXPPercent = +25").valid, "so is a plus sign in front");
		Check(Share("fFollowerKillXPPercent = 1e-50").valid == false, "a number too small to hold is not a number here");

		// how an editor may have saved the file
		Check(PlainText("fFollowerKillXPPercent = 0") == "fFollowerKillXPPercent = 0", "plain text stays as it is");
		const auto marked = Share(PlainText("\xEF\xBB\xBF" "fFollowerKillXPPercent = 0"));
		Check(marked.Usable() && marked.percent == 0.0f, "a UTF-8 byte-order mark in front of the line does not hide it");
		Check(!Share("\xEF\xBB\xBF" "fFollowerKillXPPercent = 0").found, "which it would without PlainText");
		using namespace std::string_view_literals;
		const auto wide = ReadPercent(PlainText("\xFF\xFE" "f\0D\0a\0m\0a\0g\0e\0N\0e\0e\0d\0e\0d\0P\0e\0r\0c\0e\0n\0t\0=\0\x37\0\x35\0\r\0\n\0"sv), NeededName, NeededRange);
		Check(wide.Usable() && wide.percent == 75.0f, "a UTF-16 file is read");
		Check(PlainText("\xFF\xFE"sv).empty() && PlainText("\xFF\xFE\x41"sv) == "A", "also one that is empty or cut off");

		for (const auto text : { "fFollowerKillXPPercent = lots", "fFollowerKillXPPercent =", "fFollowerKillXPPercent = %", "fFollowerKillXPPercent = +", "fFollowerKillXPPercent = 50%%", "fFollowerKillXPPercent = nan", "fFollowerKillXPPercent = inf", "fFollowerKillXPPercent = 5 0" }) {
			const auto share = Share(text);
			Check(share.found && !share.valid && !share.Usable(), "a value that is not a number is found, and is not usable");
		}

		// the two files together
		constexpr std::string_view shipped{ "[Main]\r\nfFollowerKillXPPercent=100\r\nfDamageNeededPercent=1\r\n" };
		auto all = ResolveAll("", "");
		Check(all.share.percent == 100.0f && all.share.source == Source::BuiltIn && all.needed.percent == 1.0f && all.needed.source == Source::BuiltIn, "without either file: 100 and 1, built in");
		Check(all.share.Fraction() == 1.0f && all.needed.Fraction() == 0.01f, "as fractions 1 and 0.01");
		all = ResolveAll("", "[Main]\nfFollowerKillXPPercent=80\nfDamageNeededPercent=30\n");
		Check(all.share.percent == 80.0f && all.share.source == Source::Shipped && all.needed.percent == 30.0f && all.needed.source == Source::Shipped, "without the user's file the shipped file's values count");
		all = ResolveAll("[Main]\r\nfDamageNeededPercent=25.000000\r\n", shipped);
		Check(all.needed.percent == 25.0f && all.needed.source == Source::User, "a setting in the user's file counts before the shipped one");
		Check(all.share.percent == 100.0f && all.share.source == Source::Shipped, "and a setting the user's file lacks falls through to the shipped file by itself");
		Check(all.needed.Fraction() == 0.25f, "25% is the fraction 0.25, the game's own share exactly");
		all = ResolveAll("fFollowerKillXPPercent=50\nfDamageNeededPercent=10\n", "fFollowerKillXPPercent=lots\n");
		Check(all.share.percent == 50.0f && !all.share.invalid && all.needed.percent == 10.0f, "a usable user value hides what the shipped file has, mistakes included");
		all = ResolveAll("fFollowerKillXPPercent=lots\n", "fFollowerKillXPPercent=60\n");
		Check(all.share.percent == 60.0f && all.share.source == Source::Shipped && all.share.invalid, "a user value that is not a number is passed over for the shipped one, and says so");
		Check(!all.needed.invalid && all.needed.source == Source::BuiltIn, "which does not touch the other setting");
		all = ResolveAll("fDamageNeededPercent=lots\n", "fDamageNeededPercent=\n");
		Check(all.needed.percent == 1.0f && all.needed.source == Source::BuiltIn && all.needed.invalid, "not a number in both files: the built-in value, and says so");
		all = ResolveAll("fDamageNeededPercent=0\nfFollowerKillXPPercent=400\n", shipped);
		Check(all.needed.percent == 1.0f && all.needed.clamped && all.needed.source == Source::User && all.share.percent == 100.0f && all.share.clamped, "a user value out of range is brought into range, and says so");
		Check(ResolveAll("", "fFollowerKillXPPercent=lots\n").share.invalid && ResolveAll("", "fFollowerKillXPPercent=lots\n").share.source == Source::BuiltIn, "a shipped value that is not a number says so by itself");

		// where the two files are
		const std::filesystem::path dll{ L"C:\\Game\\Data\\F4SE\\Plugins\\GetCompanionKillXP.dll" };
		Check(UserSettingsFile(dll) == std::filesystem::path{ L"C:\\Game\\Data\\MCM\\Settings\\GetCompanionKillXP.ini" }, "the menu's file is Data\\MCM\\Settings\\GetCompanionKillXP.ini, from the DLL's place");
		Check(ShippedSettingsFile(dll) == std::filesystem::path{ L"C:\\Game\\Data\\MCM\\Config\\GetCompanionKillXP\\settings.ini" }, "the defaults are Data\\MCM\\Config\\GetCompanionKillXP\\settings.ini");

		Check(OldSettingsFile(dll) == std::filesystem::path{ L"C:\\Game\\Data\\F4SE\\Plugins\\GetCompanionKillXP.ini" }, "version 1.0.0's file is beside the DLL, named after it");

		// when the settings are read again: F4SE's messages 0 to 10, and one past them
		for (std::uint32_t message = 0; message <= 11; ++message)
			Check(ReadsSettingsAgain(message) == (message == 3 || message == 5 || message == 8), "only F4SE's messages 3 (a saved game was loaded), 5 (a game was saved) and 8 (a new game) read the settings again");

		// the files the mod ships, read from the source folder (the test runs from the repository's top folder)
		const auto fileText = [](const char* a_path) {
			std::ifstream file(a_path, std::ios::binary);
			return std::string(std::istreambuf_iterator<char>(file), std::istreambuf_iterator<char>());
		};
		const auto defaults = fileText("get_companion_kill_xp/src/mcm/settings.ini");
		const auto page = fileText("get_companion_kill_xp/src/mcm/config.json");
		Check(!defaults.empty() && !page.empty(), "the shipped defaults and the page are found");
		all = ResolveAll("", defaults);
		Check(all.share.source == Source::Shipped && all.share.percent == ShareRange.builtIn && !all.share.clamped && !all.share.invalid, "the shipped defaults name the follower share and give it the built-in value");
		Check(all.needed.source == Source::Shipped && all.needed.percent == NeededRange.builtIn && !all.needed.clamped && !all.needed.invalid, "and the damage needed likewise");
		// one slider of the page: its id is the DLL's name for the setting, and its ends are the DLL's range
		const auto slider = [&](std::string_view a_name, const Range& a_range) {
			const auto id = page.find("\"id\": \"" + std::string(a_name) + ":Main\"");
			if (id == std::string::npos)
				return false;
			const auto block = std::string_view(page).substr(id, page.find('}', id) - id);
			const auto has = [&](const char* a_key, float a_value) { return block.find("\"" + std::string(a_key) + "\": " + std::to_string(static_cast<int>(a_value)) + ",") != std::string_view::npos; };
			return has("min", a_range.lowest) && has("max", a_range.highest);
		};
		Check(slider(ShareName, ShareRange), "the page's first slider writes the follower share's name, and ends where its range ends");
		Check(slider(NeededName, NeededRange), "the second writes the damage needed's name, and ends where its range ends");
		Check(!slider(NeededName, ShareRange) && !slider("fOther", ShareRange), "a slider with other ends, or another name, is not taken for one of them");
		std::string menuName;
		for (const auto letter : MenuName)
			menuName.push_back(static_cast<char>(letter));
		Check(page.find("\"modName\": \"" + menuName + "\"") != std::string::npos, "the page's mod name is the one the two files' places are built from");
		Check(!ResolveAll("", "fDamageNeededPercent=0\n").share.clamped && ResolveAll("", "fDamageNeededPercent=0\n").needed.clamped, "so is a shipped one, for its own setting only");
	}

	// ---- the hooks ----

	// A made-up death of a victim with 100 health.
	struct Death
	{
		bool  follower{ false };  // the killer is a follower
		bool  stranger{ false };  // the Mysterious Stranger dealt the kill: the game does not ask its damage test
		float tracked{ 0.0f };    // the damage the game tracked on the victim: the player's own
		float needed{ 0.25f };    // the share of the health that damage has to reach, as a fraction
		float share{ 1.0f };
	};

	struct Outcome
	{
		bool  paid{ false };
		float experience{ 0.0f };
		int   experienceCalls{ 0 };
		bool  scaled{ false };
		int   deathCalls{ 0 };
	};

	constexpr float FullXP{ 40.0f };
	constexpr float Health{ 100.0f };

	// The game's death function as far as this mod is concerned, with the "no tracked damage" branch removed:
	// unless the Mysterious Stranger dealt the kill it asks the damage test, and if XP is to be paid it works the XP out.
	Outcome Die(const Death& a_death)
	{
		Outcome outcome;
		HandleDeath(
			[&] { return a_death.follower; },
			[&] {
				++outcome.deathCalls;
				outcome.paid = a_death.stranger || PaysExperience(a_death.tracked, Health, a_death.needed, a_death.share);
				if (outcome.paid) {
					outcome.experience = KillExperience(a_death.share, outcome.scaled, [&] {
						++outcome.experienceCalls;
						return FullXP;
					});
				}
			});
		return outcome;
	}

	bool Idle()
	{
		return !t_state.followerKill && !t_state.shared;
	}

	void TestHooks()
	{
		Check(Idle(), "at rest nothing is noted");

		// A kill the game pays without asking the test.
		auto outcome = Die({ .stranger = true });
		Check(outcome.paid && outcome.experience == FullXP && !outcome.scaled, "the Mysterious Stranger's kill: full XP, not scaled");
		outcome = Die({ .follower = true, .stranger = true, .share = 0.2f });
		Check(outcome.experience == FullXP && !outcome.scaled, "a kill paid without the test is never scaled, whatever is noted");

		// The damage test at the game's own share, 25%. The player's own kill is "another's" here: the game asks the
		// test for it too, and nothing tells the two apart.
		outcome = Die({ .follower = true, .tracked = 80.0f, .share = 0.2f });
		Check(outcome.paid && outcome.experience == FullXP && !outcome.scaled, "a follower's kill the damage test passes: full XP, not scaled");
		outcome = Die({ .tracked = 80.0f, .share = 0.2f });
		Check(outcome.paid && outcome.experience == FullXP && !outcome.scaled, "another's kill the damage test passes: full XP, not scaled");
		outcome = Die({ .tracked = 10.0f });
		Check(!outcome.paid && outcome.experienceCalls == 0, "another's kill the damage test refuses: no XP");
		Check(Die({ .tracked = 25.0f }).paid && !Die({ .tracked = 24.9f }).paid, "at 25% the test passes from 25 damage on 100 health, not below");

		// The damage test at this mod's setting.
		Check(Die({ .tracked = 1.0f, .needed = 0.01f }).paid && Die({ .tracked = 1.0f, .needed = 0.01f }).experience == FullXP, "at 1% another's kill pays in full from 1 damage on 100 health");
		Check(!Die({ .tracked = 0.99f, .needed = 0.01f }).paid, "and not below");
		Check(Die({ .tracked = 100.0f, .needed = 1.0f }).paid && !Die({ .tracked = 99.9f, .needed = 1.0f }).paid, "at 100% only damage of the whole health passes");
		outcome = Die({ .follower = true, .tracked = 1.0f, .needed = 0.01f, .share = 0.2f });
		Check(outcome.experience == FullXP && !outcome.scaled, "a follower's kill that passes at 1% is paid in full, not at the follower share");
		outcome = Die({ .follower = true, .tracked = 0.5f, .needed = 0.01f, .share = 0.2f });
		Check(outcome.experience == FullXP * 0.2f && outcome.scaled, "one that stays below 1% is paid at the follower share");

		// Until the mod is installed, hook 2 decides as the game: its test, and nothing without tracked damage.
		int asked{ 0 };
		Check(PaysExperienceUnchanged(80.0f, Health, [&](float a_tracked, float a_health) { ++asked; return a_tracked == 80.0f && a_health == Health; }) && asked == 1, "before the install the game's own test is asked, with what the game passed");
		Check(!PaysExperienceUnchanged(80.0f, Health, [&](float, float) { ++asked; return false; }) && asked == 2, "and its no is the answer");
		Check(!PaysExperienceUnchanged(0.0f, Health, [&](float, float) { ++asked; return true; }) && asked == 2, "without tracked damage it is not asked, and the answer is no");

		// No tracked damage is never enough, whatever the setting: the branch this mod removes.
		outcome = Die({ .tracked = 0.0f, .needed = 0.01f });
		Check(!outcome.paid, "another's kill with no tracked damage: no XP, as the removed branch had it");
		Check(!Die({ .tracked = 0.0f, .needed = 0.0f }).paid, "also at a share of 0, which the settings cannot give");
		Check(!Die({ .tracked = -1.0f, .needed = 0.01f }).paid, "negative tracked damage counts as none");
		Check(!Die({ .tracked = std::nanf(""), .needed = 0.01f }).paid, "tracked damage that is not a number counts as none");
		Check(!Die({ .tracked = 50.0f, .needed = std::nanf("") }).paid, "a share that is not a number passes nothing");
		Check(!PaysExperience(50.0f, std::nanf(""), 0.01f, 1.0f), "nor does a health that is not a number");

		// What the mod adds for followers.
		outcome = Die({ .follower = true, .tracked = 0.0f });
		Check(outcome.paid && outcome.experience == FullXP && outcome.scaled, "a follower's kill with no damage of the player's: full XP at 100%");
		Check(outcome.experienceCalls == 1 && outcome.deathCalls == 1, "the game's functions each run once");
		outcome = Die({ .follower = true, .tracked = 10.0f });
		Check(outcome.paid && outcome.experience == FullXP && outcome.scaled, "a follower's kill the damage test refuses: full XP at 100%");
		outcome = Die({ .follower = true, .tracked = 0.0f, .share = 0.2f });
		Check(outcome.paid && outcome.experience == FullXP * 0.2f && outcome.scaled, "at 20% it pays a fifth");
		outcome = Die({ .follower = true, .tracked = 10.0f, .share = 0.5f });
		Check(outcome.experience == FullXP * 0.5f, "at 50% it pays half");
		outcome = Die({ .follower = true, .tracked = 0.0f, .share = 0.0f });
		Check(!outcome.paid && outcome.experienceCalls == 0, "at 0% a follower's kill pays nothing, as without the mod");
		outcome = Die({ .follower = true, .tracked = 80.0f, .share = 0.0f });
		Check(outcome.paid && outcome.experience == FullXP, "at 0% a follower's kill the damage test passes is still paid in full");
		outcome = Die({ .follower = true, .tracked = 0.0f, .share = std::nanf("") });
		Check(!outcome.paid, "a follower share that is not a number pays nothing");
		Check(Idle(), "after a death nothing stays noted");

		// The mark does not outlive its kill.
		bool        scaled{ false };
		const float later = KillExperience(0.2f, scaled, [] { return FullXP; });
		Check(later == FullXP && !scaled, "XP worked out outside a death is passed on unchanged");

		HandleDeath([] { return true; }, [&] {
			(void)PaysExperience(0.0f, 100.0f, 0.25f, 0.2f);
			Check(t_state.shared, "a follower's kill let through is marked");
			scaled = false;
			const float first = KillExperience(0.2f, scaled, [] { return FullXP; });
			const float second = KillExperience(0.2f, scaled, [] { return FullXP; });
			Check(first == FullXP * 0.2f && second == FullXP, "the share is applied once: XP worked out a second time is not scaled again");
		});

		// A let-through kill whose XP is never worked out leaves no mark behind.
		HandleDeath([] { return true; }, [] { (void)PaysExperience(0.0f, 100.0f, 0.25f, 0.2f); });
		scaled = false;
		Check(Idle() && KillExperience(0.2f, scaled, [] { return FullXP; }) == FullXP, "a mark that was not used is dropped with its death");

		// One death handled inside another: each has its own killer.
		HandleDeath([] { return true; }, [&] {
			const auto inner = Die({ .follower = false, .tracked = 0.0f, .share = 0.2f });
			Check(!inner.paid, "another's kill inside a follower's kill pays nothing");
			Check(t_state.followerKill, "and the outer death is a follower's kill again afterwards");
			Check(PaysExperience(0.0f, 100.0f, 0.25f, 0.2f), "which is then let through");
		});
		HandleDeath([] { return false; }, [&] {
			const auto inner = Die({ .follower = true, .tracked = 0.0f, .share = 0.2f });
			Check(inner.paid && inner.experience == FullXP * 0.2f, "a follower's kill inside another's kill is paid its share");
			Check(!PaysExperience(0.0f, 100.0f, 0.25f, 0.2f), "and the outer death still pays nothing");
			scaled = false;
			Check(KillExperience(0.2f, scaled, [] { return FullXP; }) == FullXP && !scaled, "nor is its XP scaled");
		});

		// What the game's death function answers is passed on.
		Check(HandleDeath([] { return false; }, [] { return 7; }) == 7, "what the game's function answers is passed on");

		// The notes are per thread.
		HandleDeath([] { return true; }, [] {
			bool otherPaid{ true };
			std::thread([&] { otherPaid = PaysExperience(0.0f, 100.0f, 0.25f, 1.0f); }).join();
			Check(!otherPaid, "a follower's kill on one thread lets nothing through on another");
		});
		Check(Idle(), "at rest again nothing is noted");
	}

	// ---- the searches and checks ----

	// A made-up image: 0x3000 bytes at an address of its own choosing.
	struct Fake
	{
		static constexpr std::uintptr_t Base{ 0x140000000 };
		std::vector<std::uint8_t>       bytes = std::vector<std::uint8_t>(0x3000, 0xCC);

		[[nodiscard]] Image image() const { return { bytes.data(), bytes.size(), Base }; }

		void Put(std::size_t a_at, std::initializer_list<int> a_bytes)
		{
			for (const auto byte : a_bytes)
				bytes[a_at++] = static_cast<std::uint8_t>(byte);
		}

		template <class T>
		void PutValue(std::size_t a_at, T a_value)
		{
			std::memcpy(bytes.data() + a_at, &a_value, sizeof(T));
		}

		void PutCall(std::size_t a_at, std::size_t a_target)
		{
			bytes[a_at] = 0xE8;
			PutValue(a_at + 1, static_cast<std::int32_t>(static_cast<std::intptr_t>(a_target) - static_cast<std::intptr_t>(a_at + 5)));
		}
	};

	constexpr std::size_t Function{ 0x1000 };   // the made-up death function
	constexpr std::size_t TestAt{ 0x100 };      // the made-up damage test
	constexpr std::size_t FormulaAt{ 0x200 };   // the made-up XP function
	constexpr std::size_t FlagAt{ Function + 0x20F };
	constexpr std::size_t CompareAt{ Function + 0xF1D };
	constexpr std::size_t BranchAt{ CompareAt + 4 };
	constexpr std::size_t CallAt{ CompareAt + 0x27 };
	constexpr std::size_t NoXPAt{ Function + 0x1054 };
	constexpr std::size_t FormulaCallAt{ CallAt + 0x45 };
	constexpr std::size_t ZeroAt{ Function + 0x51B };

	// The game's bytes at the places the mod looks at, as in 1.11.240.
	Fake MakeGame()
	{
		Fake game;
		// the damage test
		game.Put(TestAt, { 0xF3, 0x0F, 0x10, 0x15, 0, 0, 0, 0, 0xF3, 0x0F, 0x59, 0xD1, 0x0F, 0x2F, 0xC2, 0x0F, 0x93, 0xC0, 0xC3 });
		game.PutValue(TestAt + 4, std::int32_t{ 0x800 });
		// the teammate test
		game.Put(FlagAt, { 0x48, 0x85, 0xDB, 0x74, 0x1F, 0x8B, 0x83, 0xD0, 0x02, 0x00, 0x00, 0xC1, 0xE8, 0x1A, 0xA8, 0x01, 0x75, 0x04, 0x84, 0xC9, 0x74, 0x0E });
		// comiss xmm6, xmm8 / jbe NoXP / call ... / mov r8, [r12] / mov rcx, r12 / mov rdx, [rax + 0xD8] /
		// call [r8 + 0x18] / movaps xmm1, xmm0 / movaps xmm0, xmm6 / call DamageTest / test al, al / je NoXP
		game.Put(CompareAt, { 0x41, 0x0F, 0x2F, 0xF0, 0x0F, 0x86, 0, 0, 0, 0 });
		game.PutValue(BranchAt + 2, static_cast<std::int32_t>(NoXPAt - (BranchAt + 6)));
		game.PutCall(CompareAt + 10, 0x300);
		game.Put(CompareAt + 15, { 0x4D, 0x8B, 0x04, 0x24, 0x49, 0x8B, 0xCC, 0x48, 0x8B, 0x90, 0xD8, 0x00, 0x00, 0x00, 0x41, 0xFF, 0x50, 0x18, 0x0F, 0x28, 0xC8, 0x0F, 0x28, 0xC6 });
		game.PutCall(CallAt, TestAt);
		game.Put(CallAt + 5, { 0x84, 0xC0, 0x0F, 0x84, 0, 0, 0, 0 });
		game.PutValue(CallAt + 9, static_cast<std::int32_t>(NoXPAt - (CallAt + 13)));
		game.PutCall(FormulaCallAt, FormulaAt);
		game.Put(ZeroAt, { 0x45, 0x0F, 0x57, 0xC0 });  // xorps xmm8, xmm8
		return game;
	}

	constexpr std::uintptr_t At(std::size_t a_offset)
	{
		return Fake::Base + a_offset;
	}

	void TestScan()
	{
		const auto game = MakeGame();
		const auto image = game.image();

		// the image's bounds
		std::uint8_t byte{ 0 };
		Check(image.Read(At(0x2FFF), byte) && !image.Read(At(0x3000), byte), "the last byte of the image can be read, the one after it cannot");
		Check(!image.Read(Fake::Base - 1, byte), "nor the one before the image");
		std::uint32_t word{ 0 };
		Check(image.Read(At(0x2FFC), word) && !image.Read(At(0x2FFD), word), "a read may end at the image's end, not past it");

		// the damage test
		Check(IsDamageTest(image, At(TestAt)), "the game's damage test is recognised");
		Check(!IsDamageTest(image, At(TestAt + 1)) && !IsDamageTest(image, At(FormulaAt)), "another address is not");
		{
			auto other = MakeGame();
			other.Put(TestAt + 15, { 0x0F, 0x97 });  // seta in place of setae
			Check(!IsDamageTest(other.image(), At(TestAt)), "a test with another comparison is not");
			other = MakeGame();
			other.PutValue(TestAt + 4, std::int32_t{ 0x7FFFFFF0 });
			Check(!IsDamageTest(other.image(), At(TestAt)), "nor one whose share lies outside the image");
			other = MakeGame();
			other.PutValue(TestAt + 4, static_cast<std::int32_t>(0x3000 - 4 - (TestAt + 8)));
			Check(IsDamageTest(other.image(), At(TestAt)), "a share in the image's last four bytes still fits");
			other.PutValue(TestAt + 4, static_cast<std::int32_t>(0x3000 - 3 - (TestAt + 8)));
			Check(!IsDamageTest(other.image(), At(TestAt)), "one byte further it does not");
		}
		Check(!IsDamageTest(image, At(0x2FF0)), "a function cut off by the image's end is not");

		// the calls
		Check(FindOnlyCall(image, At(Function), 0x1400, At(TestAt)) == At(CallAt), "the call of the damage test is found");
		Check(FindOnlyCall(image, At(Function), 0x1400, At(FormulaAt)) == At(FormulaCallAt), "the call that works out the XP is found");
		Check(FindOnlyCall(image, At(Function), 0x1400, At(0x400)) == 0, "a function that is not called is not found");
		Check(FindOnlyCall(image, At(Function), CallAt - Function + 4, At(TestAt)) == 0, "a call that ends past the searched bytes is not found");
		Check(FindOnlyCall(image, At(Function), CallAt - Function + 5, At(TestAt)) == At(CallAt), "one that just fits is");
		Check(FindOnlyCall(image, At(Function), 0x2001, At(TestAt)) == 0, "a search that leaves the image finds nothing");
		{
			auto other = MakeGame();
			other.PutCall(Function + 0x40, TestAt);
			Check(FindOnlyCall(other.image(), At(Function), 0x1400, At(TestAt)) == 0, "two calls of the same function: neither is taken");
		}
		Check(CallDestination(image, At(CallAt)) == At(TestAt) && CallDestination(image, At(CallAt + 1)) == 0, "where a call goes is read only from a call");

		// the branch in front of the damage test
		Check(FindNoDamageBranch(image, At(CallAt)) == At(BranchAt), "the no-damage branch is found");
		Check(FindNoDamageBranch(image, At(FormulaCallAt)) == 0, "not in front of another call");
		{
			auto other = MakeGame();
			other.PutValue(BranchAt + 2, static_cast<std::int32_t>(NoXPAt + 1 - (BranchAt + 6)));
			Check(FindNoDamageBranch(other.image(), At(CallAt)) == 0, "a branch that jumps elsewhere than the test's own \"no\" is not it");
			other = MakeGame();
			other.Put(BranchAt, { 0x0F, 0x87 });  // ja in place of jbe
			Check(FindNoDamageBranch(other.image(), At(CallAt)) == 0, "nor another kind of jump");
			other = MakeGame();
			other.Put(CompareAt + 3, { 0x30 });  // comiss xmm6, [r8]: not two registers
			Check(FindNoDamageBranch(other.image(), At(CallAt)) == 0, "nor one that does not follow a comparison of two registers");
			other = MakeGame();
			other.Put(CallAt + 5, { 0x85, 0xC0 });  // test eax, eax
			Check(FindNoDamageBranch(other.image(), At(CallAt)) == 0, "nor when the call's answer is not tested as expected");
			other = MakeGame();
			other.Put(CallAt - 9, { 0x0F, 0x2F, 0xC1, 0x0F, 0x86, 0, 0, 0, 0 });
			other.PutValue(CallAt - 4, static_cast<std::int32_t>(NoXPAt - CallAt));
			Check(FindNoDamageBranch(other.image(), At(CallAt)) == 0, "two such branches: neither is taken");
		}
		Check(FindNoDamageBranch(image, At(CallAt), 0x27 - 4 + 3) == At(BranchAt), "a branch at the far end of the reach is found");
		Check(FindNoDamageBranch(image, At(CallAt), 0x27 - 4 + 2) == 0, "one byte beyond the reach it is not");
		Check(FindNoDamageBranch(image, At(0x2FFE)) == 0 && FindNoDamageBranch(image, Fake::Base + 8) == 0, "at the image's edges nothing is found");

		{
			auto other = MakeGame();
			other.Put(CompareAt + 1, { 0x0F, 0x2F, 0xC0 });  // comiss xmm0, xmm0: the first byte that means two registers
			other.Put(CompareAt, { 0x90 });
			Check(FindNoDamageBranch(other.image(), At(CallAt)) == At(BranchAt), "the lowest byte that names two registers is accepted");
			other.Put(CompareAt + 3, { 0xBF });  // the highest that names memory
			Check(FindNoDamageBranch(other.image(), At(CallAt)) == 0, "the one below it is not");
		}

		// what the branch compares
		Check(ComparesTrackedWithZero(image, At(BranchAt), At(CallAt), At(Function), 0x1400), "the branch compares the test's first argument with a register the function zeroes");
		{
			auto other = MakeGame();
			other.Put(ZeroAt, { 0xCC, 0xCC, 0xCC, 0xCC });
			Check(!ComparesTrackedWithZero(other.image(), At(BranchAt), At(CallAt), At(Function), 0x1400), "not when nothing zeroes the second register");
			other = MakeGame();
			other.Put(ZeroAt, { 0x45, 0x0F, 0x57, 0xC9 });  // xorps xmm9, xmm9
			Check(!ComparesTrackedWithZero(other.image(), At(BranchAt), At(CallAt), At(Function), 0x1400), "nor when another register is zeroed");
			other = MakeGame();
			other.Put(CallAt - 1, { 0xC7 });  // movaps xmm0, xmm7
			Check(!ComparesTrackedWithZero(other.image(), At(BranchAt), At(CallAt), At(Function), 0x1400), "nor when another register is handed to the test than the branch compared");
			other = MakeGame();
			other.Put(CallAt - 1, { 0xCE });  // movaps xmm1, xmm6
			Check(!ComparesTrackedWithZero(other.image(), At(BranchAt), At(CallAt), At(Function), 0x1400), "nor when it is not the test's first argument that is set");
			other = MakeGame();
			other.Put(CompareAt, { 0x90 });  // without the prefix: comiss xmm6, xmm0
			Check(!ComparesTrackedWithZero(other.image(), At(BranchAt), At(CallAt), At(Function), 0x1400), "nor when the branch compares with another register");
			other = MakeGame();
			other.Put(CompareAt, { 0x90, 0x0F, 0x2F, 0xF6 });  // comiss xmm6, xmm6
			Check(!ComparesTrackedWithZero(other.image(), At(BranchAt), At(CallAt), At(Function), 0x1400), "nor when it compares the value with itself");
			other = MakeGame();
			other.Put(CompareAt, { 0x90 });           // comiss xmm6, xmm0
			other.Put(ZeroAt, { 0x90, 0x0F, 0x57, 0xC0 });  // xorps xmm0, xmm0
			Check(ComparesTrackedWithZero(other.image(), At(BranchAt), At(CallAt), At(Function), 0x1400), "a lower register zeroed without a prefix is accepted");
		}
		Check(ComparesTrackedWithZero(image, At(BranchAt), At(CallAt), At(Function), ZeroAt - Function + 4), "a zeroing that just fits the searched bytes is found");
		Check(!ComparesTrackedWithZero(image, At(BranchAt), At(CallAt), At(Function), ZeroAt - Function + 3), "one that ends past them is not");

		// the XP call's place
		Check(FollowsWithin(At(CallAt), At(FormulaCallAt), 0x100), "the XP call after the damage test is accepted");
		Check(FollowsWithin(0x1000, 0x1100, 0x100) && !FollowsWithin(0x1000, 0x1101, 0x100), "at the reach it is, one byte past it is not");
		Check(!FollowsWithin(0x1000, 0x1000, 0x100) && !FollowsWithin(0x1000, 0xFFF, 0x100), "a call at or before the damage test is refused");
		Check(!FollowsWithin(0, 0x80, 0x100), "nothing follows a damage test that was not found");

		// the teammate test
		const auto flag = FindTeammateFlag(image, At(Function), 0x1400);
		Check(flag.found && flag.offset == 0x2D0 && flag.bit == 26, "the game's teammate test gives the flag's place: the bytes at 0x2D0, bit 26");
		Check(!FindTeammateFlag(image, At(Function), FlagAt - Function + 21).found, "a test that ends past the searched bytes is not found");
		Check(FindTeammateFlag(image, At(Function), FlagAt - Function + 22).found, "one that just fits is");
		{
			auto other = MakeGame();
			other.Put(Function + 0x400, { 0x48, 0x85, 0xDB, 0x74, 0x1F, 0x8B, 0x83, 0xD4, 0x02, 0x00, 0x00, 0xC1, 0xE8, 0x1A, 0xA8, 0x01, 0x75, 0x04, 0x84, 0xC9, 0x74, 0x0E });
			Check(!FindTeammateFlag(other.image(), At(Function), 0x1400).found, "two such tests: neither is taken");
			other = MakeGame();
			other.Put(FlagAt + 13, { 32 });
			Check(!FindTeammateFlag(other.image(), At(Function), 0x1400).found, "a bit beyond the flag word is refused");
			other.Put(FlagAt + 13, { 31 });
			Check(FindTeammateFlag(other.image(), At(Function), 0x1400).bit == 31, "the word's last bit is taken");
			other = MakeGame();
			other.PutValue(FlagAt + 7, std::uint32_t{ 0x1000 });
			Check(!FindTeammateFlag(other.image(), At(Function), 0x1400).found, "an offset too large for an actor is refused");
			other.PutValue(FlagAt + 7, std::uint32_t{ 0xFFF });
			Check(FindTeammateFlag(other.image(), At(Function), 0x1400).offset == 0xFFF, "the largest one allowed is taken");
			other = MakeGame();
			other.Put(FlagAt + 5, { 0x8B, 0x86 });  // mov eax, [rsi + ...]: not the killer's register
			Check(!FindTeammateFlag(other.image(), At(Function), 0x1400).found, "a test of another register is not it");
		}
		Check(IsTeammate(1u << 26, 26) && !IsTeammate(~(1u << 26), 26), "only the flag's own bit counts");
		Check(!IsTeammate(0xFFFFFFFF, 32), "a bit beyond the word is never set");
		{
			std::array<std::uint8_t, 0x2D8> actor{};
			Check(!IsTeammate(actor.data(), flag), "an actor without the flag is no teammate");
			const std::uint32_t set{ 1u << 26 };
			std::memcpy(actor.data() + 0x2D0, &set, sizeof(set));
			Check(IsTeammate(actor.data(), flag), "an actor with the flag is one");
			Check(!IsTeammate(static_cast<const void*>(nullptr), flag), "no killer is no teammate, and nothing is read");
			Check(!IsTeammate(actor.data(), TeammateFlag{}), "without the flag's place nobody is a teammate");
			actor.fill(0xFF);
			const std::uint32_t others{ ~set };
			std::memcpy(actor.data() + 0x2D0, &others, sizeof(others));
			Check(!IsTeammate(actor.data(), flag), "every other bit set, around the word and in it, does not make one");
		}

		// patterns
		constexpr std::array pattern{ 0x84, 0xC0, Any, 0x84 };
		Check(Matches(image, At(CallAt + 5), pattern), "a pattern matches where its fixed bytes agree");
		Check(!Matches(image, At(CallAt + 6), pattern) && !Matches(image, At(0x2FFD), pattern), "and nowhere else, nor across the image's end");
		Check(FindOnly(image, At(Function), 0x1400, pattern) == At(CallAt + 5), "the only match is found");
		Check(FindOnly(image, At(Function), 0x1400, std::span<const int>{}) == 0, "an empty pattern matches nothing");

		// the virtual table
		{
			Fake table;
			// the type descriptor at 0x500 with its name at + 0x10; the type record at 0x600 holding the
			// descriptor's place at + 0xC; the table at 0x708 with a pointer to the record in front of it
			constexpr std::string_view name{ ".?AVActor@@" };
			std::memcpy(table.bytes.data() + 0x510, name.data(), name.size());
			table.bytes[0x510 + name.size()] = 0;
			table.PutValue(0x60C, std::uint32_t{ 0x500 });
			table.PutValue(0x700, At(0x600));
			table.PutValue(0x708, At(Function));
			const auto tableImage = table.image();
			Check(IsVirtualTableOf(tableImage, At(0x708), ".?AVActor@@"), "the actor's table is recognised by the class's own name");
			Check(!IsVirtualTableOf(tableImage, At(0x708), ".?AVActorValue@@"), "not as another class's");
			Check(!IsVirtualTableOf(tableImage, At(0x710), ".?AVActor@@"), "another address is not the table");
			table.PutValue(0x708, std::uintptr_t{ 0x10 });
			Check(!IsVirtualTableOf(table.image(), At(0x708), ".?AVActor@@"), "a table whose first function lies outside the image is refused");
			std::memcpy(table.bytes.data() + 0x510, ".?AVActorMover@@", 17);
			table.PutValue(0x708, At(Function));
			Check(!IsVirtualTableOf(table.image(), At(0x708), ".?AVActor@@"), "a class whose name only starts the same is refused");
		}

		// reach
		Check(IsInside(0x1000, 0x1000, 32) && IsInside(0x101F, 0x1000, 32) && !IsInside(0x1020, 0x1000, 32) && !IsInside(0xFFF, 0x1000, 32), "inside means the first byte to the last");
		Check(IsInCallRange(0x100000000, 0x100000005 + 0x7FFFFFFF) && !IsInCallRange(0x100000000, 0x100000005 + 0x80000000), "a call reaches 2 GB forward and no further");
		Check(IsInCallRange(0x100000000, 0x100000005 - 0x80000000) && !IsInCallRange(0x100000000, 0x100000005 - 0x80000001), "and 2 GB back and no further");
	}

	// ---- the writes ----

	void TestWrites()
	{
		std::array<std::uint8_t, 32> memory{};
		for (std::size_t i = 0; i < memory.size(); ++i)
			memory[i] = static_cast<std::uint8_t>(i);
		const auto base = reinterpret_cast<std::uintptr_t>(memory.data());

		const std::array<std::uint8_t, 6> jump{ 4, 5, 6, 7, 8, 9 };
		const std::array                  changes{
            MakeChange(base + 16, std::uint64_t{ 0x1716151413121110 }, std::uint64_t{ 0x1122334455667788 }),
            MakeChange(base + 4, jump, NoOperation),
		};
		Check(changes[0].size == 8 && changes[1].size == 6, "a change is as long as what it replaces");
		Check(NoOperation == std::array<std::uint8_t, 6>{ 0x66, 0x0F, 0x1F, 0x44, 0x00, 0x00 }, "what replaces the branch is the six-byte instruction that does nothing");

		int        writes{ 0 };
		int        failAt{ -1 };       // the write with this number does nothing
		const auto write = [&](std::uintptr_t a_address, const std::uint8_t* a_bytes, std::size_t a_size) {
			if (writes++ != failAt)
				std::memcpy(reinterpret_cast<void*>(a_address), a_bytes, a_size);
		};
		const auto holds = [](std::uintptr_t a_address, const std::uint8_t* a_bytes, std::size_t a_size) {
			return std::memcmp(reinterpret_cast<const void*>(a_address), a_bytes, a_size) == 0;
		};
		const auto untouched = [&] {
			for (std::size_t i = 0; i < memory.size(); ++i) {
				if (memory[i] != i)
					return false;
			}
			return true;
		};

		bool restored{ false };
		failAt = 1;  // the second change does not take
		Check(!WriteAllOrNone(changes, write, holds, restored) && restored, "when a change does not take, the write fails and says everything was put back");
		Check(untouched(), "and every byte is as before");

		writes = 0;
		failAt = 0;  // the first change does not take
		Check(!WriteAllOrNone(changes, write, holds, restored) && restored && writes == 1, "when the first change does not take, the second is not tried");
		Check(untouched(), "and every byte is as before");

		writes = 0;
		failAt = -1;
		Check(WriteAllOrNone(changes, write, holds, restored), "when every change takes, the write succeeds");
		Check(holds(base + 4, NoOperation.data(), 6) && memory[3] == 3 && memory[10] == 10, "the six bytes are replaced and their neighbours are not");
		std::uint64_t pointer{ 0 };
		std::memcpy(&pointer, memory.data() + 16, 8);
		Check(pointer == 0x1122334455667788 && memory[15] == 15 && memory[24] == 24, "the eight bytes are replaced and their neighbours are not");

		// a first change that lands, a second that does not, and a put-back that does not land either
		for (std::size_t i = 0; i < memory.size(); ++i)
			memory[i] = static_cast<std::uint8_t>(i);
		writes = 0;
		int        call{ 0 };
		const auto stubborn = [&](std::uintptr_t a_address, const std::uint8_t* a_bytes, std::size_t a_size) {
			if (call++ == 0)
				std::memcpy(reinterpret_cast<void*>(a_address), a_bytes, a_size);
		};
		Check(!WriteAllOrNone(changes, stubborn, holds, restored) && !restored, "a change that cannot be put back is reported as not restored");

		// putting back
		for (std::size_t i = 0; i < memory.size(); ++i)
			memory[i] = static_cast<std::uint8_t>(i);
		writes = 0;
		failAt = -1;
		Check(RestoreAll(changes, write, holds) && writes == 0, "places that hold their original bytes are not written");
		Check(WriteAllOrNone(changes, write, holds, restored), "after every change is made");
		writes = 0;
		Check(RestoreAll(changes, write, holds) && writes == 2 && untouched(), "putting back restores every byte");
		Check(WriteAllOrNone(changes, write, holds, restored), "and made again");
		writes = 0;
		failAt = 1;
		Check(!RestoreAll(changes, write, holds), "a place that cannot be put back is reported");
		Check(holds(base + 16, changes[0].original.data(), 8), "while the others are put back all the same");
	}
}

int main()
{
	TestSettings();
	TestHooks();
	TestScan();
	TestWrites();

	// The number of checks is pinned, so that a group of them cannot go missing unnoticed. Change it with the tests.
	constexpr int expected{ 203 };
	if (g_checks != expected) {
		std::printf("FAIL  %d checks ran, %d are expected\n", g_checks, expected);
		++g_failed;
	}

	std::printf("%d checks, %d failed\n", g_checks, g_failed);
	return g_failed ? 1 : 0;
}

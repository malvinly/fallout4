-- Quest Savant: the plugin DLL, and the test program for what runs without the game (logic.h, scan.h, guard.h).
--
-- Three names are in play, and each drives something else:
--   quest_savant   the mod's folder; the release tag (quest_savant-v<version>) and the zip are named after it
--   QuestSavant    the target, and so the DLL's file name
--   Quest Savant   the plugin's name as F4SE and its log file show it, and the release's title
-- The mod's README and docs/quest_savant/nexus.bbcode quote the DLL's and the log's names.
--
-- The release workflow reads this file with two patterns: keep exactly one set_version line in it (none on the
-- test target), and let no "}" stand between the plugin rule's "{" and its name (.github/workflows/release.yml
-- holds the patterns).

target("QuestSavant", function()
    -- the release workflow reads this version and checks the tag against it
    set_version("1.0.1")

    -- the F4SE plugin rule of CommonLibF4: a DLL with the plugin's version record
    add_rules("commonlibf4.plugin", {
        name = "Quest Savant",
        author = "Malvin Ly",
        description = "Quest XP always triggers Idiot Savant",
        -- What the DLL tells F4SE about itself, written out because the mod's README quotes it: it finds the
        -- game's code through the Address Library and relies on the layout of the game's data. These are the
        -- library's defaults; here they stay put when the library is updated.
        options = { address_library = true, layout_dependent = true },
    })

    add_files("*.cpp")

    -- Copy the DLL into the mod's dist folder, laid out as it sits in the game's Data folder. dist is not
    -- committed: it is for trying a build in the game, and the release workflow zips it after its own build.
    after_build(function(target)
        os.cp(target:targetfile(), path.join(target:scriptdir(), "..", "dist", "F4SE", "Plugins") .. "/")
    end)
end)

-- What runs without the game (logic.h, scan.h, guard.h), tested: xmake test
target("QuestSavantTest", function()
    set_kind("binary")
    add_files("../test/*.cpp")
    add_tests("default")  -- xmake test runs it and fails on a non-zero exit code
end)

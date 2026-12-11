-- Get Companion Kill XP: the plugin DLL, and the test program for what runs without the game (logic.h, scan.h).
--
-- Three names are in play, and each drives something else:
--   get_companion_kill_xp   the mod's folder; the release tag (get_companion_kill_xp-v<version>) and the zip
--                           are named after it
--   GetCompanionKillXP      the target, and so the DLL's file name and the settings file's
--   Get Companion Kill XP   the plugin's name as F4SE and its log file show it, and the release's title
-- The mod's README and docs/get_companion_kill_xp/nexus.bbcode quote the DLL's, the settings file's and the
-- log's names.
--
-- The release workflow reads this file with two patterns: keep exactly one set_version line in it (none on the
-- test target), and let no "}" stand between the plugin rule's "{" and its name (.github/workflows/release.yml
-- holds the patterns).

target("GetCompanionKillXP", function()
    -- the release workflow reads this version and checks the tag against it
    set_version("1.0.0")

    -- the F4SE plugin rule of CommonLibF4: a DLL with the plugin's version record
    add_rules("commonlibf4.plugin", {
        name = "Get Companion Kill XP",
        author = "Malvin Ly",
        description = "Kill XP when a follower deals the kill",
        -- What the DLL tells F4SE about itself, written out because the mod's development.md quotes it: it
        -- finds the game's code through the Address Library and relies on the layout of the game's data. These
        -- are the library's defaults; here they stay put when the library is updated.
        options = { address_library = true, layout_dependent = true },
    })

    add_files("*.cpp")

    -- Copy the DLL and the settings file into the mod's dist folder, laid out as they sit in the game's Data
    -- folder. dist is not committed: it is for trying a build in the game, and the release workflow zips it
    -- after its own build.
    after_build(function(target)
        local plugins = path.join(target:scriptdir(), "..", "dist", "F4SE", "Plugins") .. "/"
        os.cp(target:targetfile(), plugins)
        os.cp(path.join(target:scriptdir(), "GetCompanionKillXP.ini"), plugins)
    end)
end)

-- What runs without the game (logic.h, scan.h), tested: xmake test
target("GetCompanionKillXPTest", function()
    set_kind("binary")
    add_files("../test/*.cpp")
    add_tests("default")  -- xmake test runs it and fails on a non-zero exit code
end)

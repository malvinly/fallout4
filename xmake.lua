-- Builds every mod. Each mod is a folder at the top of the repository: its src/ holds the source and an xmake.lua
-- that defines its targets. That file also copies the built DLL into the mod's dist/, laid out as in the game's
-- Data folder (an after_build step each mod writes itself; quest_savant/src/xmake.lua is the model).

-- set minimum xmake version
set_xmakever("3.0.0")

-- Pin the packages xmake downloads for the library (spdlog) in xmake-requires.lock: the version, and the
-- revision of xmake's package recipes that says where the source comes from and what its checksum must be.
-- A build then uses exactly what the lock names; the lock changes only through a commit.
set_policy("package.requires_lock", true)

-- include the library
includes("lib/commonlibf4")

-- set project
set_project("fallout4")
set_license("GPL-3.0-or-later")

-- set defaults
set_languages("c++23")
set_warnings("allextra")
set_encodings("utf-8")
set_defaultmode("releasedbg")

-- link the C++ runtime into each DLL, so it needs no redistributable
set_runtimes("MT")

-- keep the build machine's folder names out of every built file: out of what is compiled in (file names in log
-- calls), and out of the path of the debug file a DLL or program records (a DLL takes shflags, a program ldflags)
add_cxflags("/d1trimfile:" .. os.projectdir() .. "\\", { force = true })
add_shflags("/PDBALTPATH:%_PDB%", { force = true })
add_ldflags("/PDBALTPATH:%_PDB%", { force = true })

-- add rules
add_rules("mode.debug", "mode.releasedbg")

-- include the mods
includes("*/src/xmake.lua")

// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 Malvin Ly
//
// A guard for one read of the game's memory at an address this plugin cannot check by content. Free of the game
// and of CommonLibF4, so test/logic_test.cpp can show what it catches.
#pragma once

#include <excpt.h>

namespace QuestSavant
{
	// Runs a_function(a_context) and passes its answer on; false if it stopped on an access violation, also one
	// raised inside a function declared noexcept.
	//
	// What this does not catch: a read that follows wrong but readable memory in a circle never faults, it hangs.
	// A crash logger that watches first-chance exceptions sees the violation before this guard does. Any other
	// kind of exception is not ours to swallow and goes on to the game.
	//
	// The function holds no object with a destructor, which a function with __try may not: hence the plain
	// function pointer. It is not declared noexcept, so that another kind of exception can pass through it.
	inline bool Guarded(bool (*a_function)(void*), void* a_context)
	{
		__try {
			return a_function(a_context);
		} __except (_exception_code() == 0xC0000005 ? EXCEPTION_EXECUTE_HANDLER : EXCEPTION_CONTINUE_SEARCH) {  // access violation
			return false;
		}
	}
}

#pragma once

#include "gtest/gtest.h"

#include <vector>
#include <deque>
#include <list>
#include <map>
#include <set>
#include <unordered_map>
#include <unordered_set>
#include <string>
#include <cgdk/shared_buffer>
#if defined(__cpp_lib_flat_map)
	#include <flat_map>
#endif

#include "definitions.h"

#ifndef CGDK_BUFFER_BENCHMARK_ITERATIONS
#define CGDK_BUFFER_BENCHMARK_ITERATIONS 1000000
#endif
const int _TEST_COUNT = CGDK_BUFFER_BENCHMARK_ITERATIONS;

// - keeps the optimizer from removing the measured code (like benchmark::DoNotOptimize / ClobberMemory)
//   do_not_optimize(v) : v is treated as read (and possibly modified) by unknown code
//   opaque(v)          : returns v as a value the compiler can't know (no constant folding)
#if defined(_MSC_VER) && !defined(__clang__)
	void benchmark_use_pointer(const volatile void* _p);	// - (defined in common_data.cpp: another translation unit)
	template <class T> inline void do_not_optimize(const T& _value) { benchmark_use_pointer(&_value); _ReadWriteBarrier(); }
	template <class T> inline T opaque(T _value) { benchmark_use_pointer(&_value); _ReadWriteBarrier(); return _value; }
#else
	template <class T> inline void do_not_optimize(const T& _value)
	{
		if constexpr (std::is_integral_v<T> || std::is_pointer_v<T>)
			asm volatile("" : : "r,m"(_value) : "memory");
		else
			asm volatile("" : : "m"(_value) : "memory");
	}
	template <class T> inline T opaque(T _value)
	{
		if constexpr (std::is_integral_v<T> || std::is_pointer_v<T>)
			asm volatile("" : "+r"(_value) : : "memory");
		else
			asm volatile("" : "+m"(_value) : : "memory");
		return _value;
	}
#endif

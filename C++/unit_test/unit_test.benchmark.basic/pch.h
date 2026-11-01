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

#include "definitions.h"

#ifndef CGDK_BUFFER_BENCHMARK_ITERATIONS
#define CGDK_BUFFER_BENCHMARK_ITERATIONS 1000000
#endif
const int _TEST_COUNT = CGDK_BUFFER_BENCHMARK_ITERATIONS;

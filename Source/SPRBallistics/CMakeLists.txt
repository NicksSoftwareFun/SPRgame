cmake_minimum_required(VERSION 3.16)
project(SPRBallistics CXX)

set(CMAKE_CXX_STANDARD 17)
set(CMAKE_CXX_STANDARD_REQUIRED ON)
if(MSVC)
  add_compile_options(/W4)
else()
  add_compile_options(-Wall -Wextra -Wpedantic)
endif()

add_library(spr_ballistics src/Ballistics.cpp)
target_include_directories(spr_ballistics PUBLIC include)

add_executable(dope tools/dope.cpp)
target_link_libraries(dope PRIVATE spr_ballistics)

enable_testing()
add_executable(ballistics_tests tests/ballistics_tests.cpp)
target_link_libraries(ballistics_tests PRIVATE spr_ballistics)
add_test(NAME ballistics_tests COMMAND ballistics_tests)

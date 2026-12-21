cmake_minimum_required(VERSION 3.20)
project(embedded_c_to_csharp C CXX)
enable_testing()

add_subdirectory(native)

# Pattern 1: CMake drives the .NET build as an external step, and CTest runs the .NET tests.
find_program(DOTNET dotnet)
if(DOTNET)
  set(FRAMETOOL_OUT ${CMAKE_BINARY_DIR}/frametool)
  add_custom_target(frametool ALL
    COMMAND ${DOTNET} publish ${CMAKE_SOURCE_DIR}/src/FrameTool/FrameTool.csproj
            -c Release -o ${FRAMETOOL_OUT} --nologo
    COMMENT "dotnet publish FrameTool")
  add_dependencies(frametool crc16 cmdparser ring)
  add_custom_command(TARGET frametool POST_BUILD
    COMMAND ${CMAKE_COMMAND} -E copy $<TARGET_FILE:crc16> $<TARGET_FILE:cmdparser> $<TARGET_FILE:ring> ${FRAMETOOL_OUT})

  add_test(NAME dotnet.tests
    COMMAND ${DOTNET} run --project ${CMAKE_SOURCE_DIR}/tests/Fidus.Protocol.Tests -c Release
    WORKING_DIRECTORY ${CMAKE_SOURCE_DIR})
  set_tests_properties(dotnet.tests PROPERTIES
    ENVIRONMENT "FIDUS_NATIVE_DIR=${CMAKE_BINARY_DIR}/native;FIDUS_VECTORS=${CMAKE_SOURCE_DIR}/vectors")
endif()

enable_language(CXX)

if(MSVC)
  set(WARNINGS /W4)
else()
  set(WARNINGS -Wall -Wextra -Wpedantic)
endif()

add_library(crc16 SHARED crc16.c)
add_library(cmdparser SHARED cmdparser.c)
add_library(ring SHARED ring.cpp)
set_target_properties(ring PROPERTIES CXX_VISIBILITY_PRESET hidden CXX_STANDARD 17 CXX_STANDARD_REQUIRED ON)
foreach(lib crc16 cmdparser)
  target_compile_features(${lib} PRIVATE c_std_11)
  target_compile_options(${lib} PRIVATE ${WARNINGS})
  set_target_properties(${lib} PROPERTIES C_VISIBILITY_PRESET hidden)
endforeach()
target_compile_options(ring PRIVATE ${WARNINGS})

# Plain-C tests: link the sources directly so they also run where no shared library is built
add_executable(test_cmdparser test_cmdparser.c cmdparser.c)
add_executable(test_vectors_c test_vectors_c.c crc16.c)
foreach(t test_cmdparser test_vectors_c)
  target_compile_options(${t} PRIVATE ${WARNINGS})
  target_include_directories(${t} PRIVATE ${CMAKE_CURRENT_SOURCE_DIR})
endforeach()

# Two ways to replace a C dependency in a test
add_executable(test_sensor_link test_sensor_link.c sensor.c)
add_test(NAME c.sensor_link COMMAND test_sensor_link)
set(SENSOR_TESTS test_sensor_link)
if(NOT MSVC)                              # the Microsoft linker has no --wrap
  add_executable(test_sensor_wrap test_sensor_wrap.c sensor.c hal_real.c)
  target_link_options(test_sensor_wrap PRIVATE -Wl,--wrap=hal_adc_read)
  add_test(NAME c.sensor_wrap COMMAND test_sensor_wrap)
  list(APPEND SENSOR_TESTS test_sensor_wrap)
endif()
foreach(t ${SENSOR_TESTS})
  target_compile_options(${t} PRIVATE ${WARNINGS})
  target_include_directories(${t} PRIVATE ${CMAKE_CURRENT_SOURCE_DIR})
endforeach()

add_test(NAME c.cmdparser COMMAND test_cmdparser ${PROJECT_SOURCE_DIR}/vectors/cmdparser.txt)
add_test(NAME c.crc16     COMMAND test_vectors_c ${PROJECT_SOURCE_DIR}/vectors/crc16.txt)

cmake_minimum_required(VERSION 3.20)
project(crc16_only C)
add_library(crc16 SHARED ../crc16.c)
set_target_properties(crc16 PROPERTIES C_VISIBILITY_PRESET hidden)

# Copyright (c) Anubinx. Licensed under the MIT Licence.
# See the LICENCE file in the repository root for full licence text.

# Included right after cubeb's project() call, so the cubeb submodule stays unmodified. The
# sources are added once cubeb's CMakeLists.txt has defined its library target.

set(CUBEB_CS_DIR ${CMAKE_CURRENT_LIST_DIR})

function(cubeb_cs_add_sources)
  target_sources(cubeb PRIVATE ${CUBEB_CS_DIR}/cubeb_cs_log.c)
  target_include_directories(cubeb PRIVATE ${CUBEB_CS_DIR})
endfunction()

cmake_language(DEFER CALL cubeb_cs_add_sources)

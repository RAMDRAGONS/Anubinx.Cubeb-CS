/* CMake generates the real cubeb_export.h when building cubeb. The bindings
   only need CUBEB_EXPORT to expand to nothing. */
#ifndef CUBEB_EXPORT_H
#define CUBEB_EXPORT_H
#define CUBEB_EXPORT
#endif

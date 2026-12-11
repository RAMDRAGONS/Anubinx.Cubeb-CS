/*
 * Copyright (c) Anubinx. Licensed under the MIT Licence.
 * See the LICENCE file in the repository root for full licence text.
 */

#ifndef CUBEB_CS_H
#define CUBEB_CS_H

#include "cubeb/cubeb.h"
#include "cubeb_export.h"

#if defined(__cplusplus)
extern "C" {
#endif

/** Receives a cubeb log message that is already formatted. */
typedef void (*cubeb_cs_log_callback)(char const * message);

/** Sets the log callback with formatted messages, as callers that cannot implement a variadic
    function can't use cubeb_set_log_callback. It replaces a callback set before.
    @param log_level CUBEB_LOG_VERBOSE, CUBEB_LOG_NORMAL or CUBEB_LOG_DISABLED.
    @param log_callback A function called with each message, or NULL to disable logging.
    @retval CUBEB_OK
    @retval CUBEB_ERROR_INVALID_FORMAT if the log level is invalid. */
CUBEB_EXPORT int
cubeb_cs_set_log_callback(cubeb_log_level log_level,
                          cubeb_cs_log_callback log_callback);

#if defined(__cplusplus)
}
#endif

#endif /* CUBEB_CS_H */

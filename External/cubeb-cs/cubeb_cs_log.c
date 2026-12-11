/*
 * Copyright (c) Anubinx. Licensed under the MIT Licence.
 * See the LICENCE file in the repository root for full licence text.
 */

#include "cubeb_cs.h"
#include <stdarg.h>
#include <stdio.h>

/* cubeb truncates the messages it logs from audio threads to 256 bytes, the
   others are usually short. */
#define CUBEB_CS_LOG_MESSAGE_SIZE 1024

static cubeb_cs_log_callback volatile cs_log_callback;

static void
cubeb_cs_log(char const * fmt, ...)
{
  char message[CUBEB_CS_LOG_MESSAGE_SIZE];
  cubeb_cs_log_callback callback = cs_log_callback;
  va_list args;

  if (!callback) {
    return;
  }

  va_start(args, fmt);
  vsnprintf(message, sizeof(message), fmt, args);
  va_end(args);

  callback(message);
}

int
cubeb_cs_set_log_callback(cubeb_log_level log_level,
                          cubeb_cs_log_callback log_callback)
{
  if (log_level < CUBEB_LOG_DISABLED || log_level > CUBEB_LOG_VERBOSE) {
    return CUBEB_ERROR_INVALID_FORMAT;
  }

  /* cubeb refuses to replace a callback, so the current one is removed first. */
  cubeb_set_log_callback(CUBEB_LOG_DISABLED, NULL);

  cs_log_callback = log_callback;

  if (log_level == CUBEB_LOG_DISABLED || !log_callback) {
    return CUBEB_OK;
  }

  return cubeb_set_log_callback(log_level, cubeb_cs_log);
}

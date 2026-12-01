#pragma once

// Deliberately weak code, kept for the lesson. The caller must pass a zero-terminated line and a name
// buffer of at least 16 bytes. Nothing checks either, and a long name overflows a stack buffer.
int legacy_parse(const char* line, char* name_out);

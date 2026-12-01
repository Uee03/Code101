import ctypes
import pathlib
import sys

# Goal: also call wordstat_most_common from Python, with a buffer that Python provides.
# Usage: python use_wordstat.py <path of the wordstat library built in the lesson>

if len(sys.argv) != 2:
    sys.exit("usage: python use_wordstat.py <path of the wordstat library>")

library = ctypes.CDLL(str(pathlib.Path(sys.argv[1]).resolve()))

library.wordstat_create.argtypes = [ctypes.POINTER(ctypes.c_void_p)]
library.wordstat_create.restype = ctypes.c_int
library.wordstat_destroy.argtypes = [ctypes.c_void_p]
library.wordstat_destroy.restype = None
library.wordstat_add_text.argtypes = [ctypes.c_void_p, ctypes.c_char_p, ctypes.c_size_t]
library.wordstat_add_text.restype = ctypes.c_int
library.wordstat_most_common.argtypes = [ctypes.c_void_p, ctypes.c_char_p, ctypes.c_size_t, ctypes.POINTER(ctypes.c_uint64)]
library.wordstat_most_common.restype = ctypes.c_int

counter = ctypes.c_void_p()
if library.wordstat_create(ctypes.byref(counter)) != 0:
    sys.exit("wordstat_create failed")
try:
    text = b"The cat and the hat. THE END, and that is all."
    if library.wordstat_add_text(counter, text, len(text)) != 0:
        sys.exit("wordstat_add_text failed")
    buffer = ctypes.create_string_buffer(64)
    top_count = ctypes.c_uint64()
    status = library.wordstat_most_common(counter, buffer, ctypes.sizeof(buffer), ctypes.byref(top_count))
    if status != 0:
        sys.exit(f"wordstat_most_common failed with status {status}")
    print("most common:", buffer.value.decode("ascii"), "(" + str(top_count.value) + ")")
finally:
    library.wordstat_destroy(counter)

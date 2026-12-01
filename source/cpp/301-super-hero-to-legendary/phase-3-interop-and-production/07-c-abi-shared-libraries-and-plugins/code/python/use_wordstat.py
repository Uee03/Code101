import ctypes
import pathlib
import sys

if len(sys.argv) != 2:
    sys.exit("usage: python use_wordstat.py <path of the wordstat library>")

library = ctypes.CDLL(str(pathlib.Path(sys.argv[1]).resolve()))

library.wordstat_abi_version.argtypes = []
library.wordstat_abi_version.restype = ctypes.c_uint32
library.wordstat_create.argtypes = [ctypes.POINTER(ctypes.c_void_p)]
library.wordstat_create.restype = ctypes.c_int
library.wordstat_destroy.argtypes = [ctypes.c_void_p]
library.wordstat_destroy.restype = None
library.wordstat_add_text.argtypes = [ctypes.c_void_p, ctypes.c_char_p, ctypes.c_size_t]
library.wordstat_add_text.restype = ctypes.c_int
library.wordstat_count.argtypes = [ctypes.c_void_p, ctypes.c_char_p, ctypes.c_size_t, ctypes.POINTER(ctypes.c_uint64)]
library.wordstat_count.restype = ctypes.c_int
library.wordstat_total_words.argtypes = [ctypes.c_void_p]
library.wordstat_total_words.restype = ctypes.c_uint64

print("python sees ABI version", library.wordstat_abi_version())

counter = ctypes.c_void_p()
if library.wordstat_create(ctypes.byref(counter)) != 0:
    sys.exit("wordstat_create failed")
try:
    text = b"The cat and the hat. THE END, and that is all."
    if library.wordstat_add_text(counter, text, len(text)) != 0:
        sys.exit("wordstat_add_text failed")
    print("python total words:", library.wordstat_total_words(counter))
    word = b"the"
    found = ctypes.c_uint64()
    if library.wordstat_count(counter, word, len(word), ctypes.byref(found)) != 0:
        sys.exit("wordstat_count failed")
    print("python the:", found.value)
finally:
    library.wordstat_destroy(counter)

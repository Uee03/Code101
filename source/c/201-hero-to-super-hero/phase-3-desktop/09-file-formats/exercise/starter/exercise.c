#include <inttypes.h>
#include <stdint.h>
#include <stdio.h>
#include <stdlib.h>

/* Writes value into four bytes, most significant byte first ("big-endian", network order). */
static void put_u32_be(unsigned char *p, uint32_t value) {
    /* TODO 1: p[0] is the top byte (value >> 24), p[3] is the lowest byte. */
    (void)p;
    (void)value;
}

/* Reads four bytes written by put_u32_be. */
static uint32_t get_u32_be(const unsigned char *p) {
    /* TODO 2: cast each byte to uint32_t BEFORE you shift it. */
    (void)p;
    return 0;
}

int main(void) {
    unsigned char bytes[4] = {0, 0, 0, 0};
    put_u32_be(bytes, 0x12345678u);
    printf("bytes: %02x %02x %02x %02x\n", (unsigned)bytes[0], (unsigned)bytes[1], (unsigned)bytes[2],
           (unsigned)bytes[3]);
    printf("back: 0x%08" PRIx32 "\n", get_u32_be(bytes));

    const unsigned char top_only[4] = {0xff, 0, 0, 0};
    printf("high byte only: %" PRIu32 "\n", get_u32_be(top_only));
    return EXIT_SUCCESS;
}

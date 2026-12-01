#include "legacy.hpp"

#include <cstdlib>

int legacy_parse(const char* line, char* name_out) {
    char name[16];
    int i = 0;
    while (line[i] != '=' && line[i] != '\0') {
        name[i] = line[i];
        i++;
    }
    name[i] = '\0';
    if (line[i] == '\0') {
        return -1;
    }
    for (int j = 0; j <= i; j++) {
        name_out[j] = name[j];
    }
    return std::atoi(line + i + 1);
}

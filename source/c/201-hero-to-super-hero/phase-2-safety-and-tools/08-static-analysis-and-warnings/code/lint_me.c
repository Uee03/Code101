#include <stdio.h>
#include <stdlib.h>
#include <string.h>

enum Level { LOW, MEDIUM, HIGH };

static int add_all(const int *values, int count) {
    int total = 0;
    for (size_t i = 0; i < count; i++) {
        total += values[i];
    }
    return total;
}

static const char *level_name(enum Level level) {
    const char *name = "unknown";
    switch (level) {
    case LOW:
        name = "low";
    case MEDIUM:
        name = "medium";
        break;
    case HIGH:
        name = "high";
        break;
    }
    return name;
}

static void greet(const char *who) {
    char buffer[8];
    strcpy(buffer, who);
    printf("hello, %s\n", buffer);
}

static int *make_numbers(size_t count) {
    int *numbers = malloc(count * sizeof *numbers);
    for (size_t i = 0; i < count; i++) {
        numbers[i] = (int)i;
    }
    return numbers;
}

static int read_first_number(const char *path) {
    FILE *file = fopen(path, "r");
    if (file == NULL) {
        return -1;
    }
    int value = 0;
    fscanf(file, "%d", &value);
    if (value < 0) {
        return -1;
    }
    fclose(file);
    return value;
}

static void wipe(char *buffer) {
    memset(buffer, 0, sizeof(buffer));
}

int main(void) {
    int unused_counter = 0;
    int values[] = {1, 2, 3, 4};
    printf("sum: %d\n", add_all(values, 4));
    printf("LOW is called: %s\n", level_name(LOW));
    greet("Ada");

    int *numbers = make_numbers(3);
    printf("numbers[2] = %d\n", numbers[2]);
    free(numbers);

    printf("first number: %d\n", read_first_number("no_such_file.txt"));

    char secret[] = "correct-horse-battery";
    wipe(secret);
    printf("byte 9 after wipe: %c\n", secret[9]);
    return 0;
}

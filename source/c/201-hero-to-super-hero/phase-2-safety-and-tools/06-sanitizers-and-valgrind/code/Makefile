CC = gcc
CFLAGS = -std=c17 -Wall -Wextra -g

all: bugs_plain bugs_san

bugs_plain: bugs.c
	$(CC) $(CFLAGS) -O0 -o bugs_plain bugs.c

bugs_san: bugs.c
	$(CC) $(CFLAGS) -O1 -fsanitize=address,undefined -fno-omit-frame-pointer -o bugs_san bugs.c

clean:
	rm -f bugs_plain bugs_san

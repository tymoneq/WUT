#include <errno.h>
#include <limits.h>
#include <stdio.h>
#include <stdlib.h>

void usage(const char *name)
{
    fprintf(stderr, "USAGE: %s s\n", name);
    fprintf(stderr, "s - positive integer\n");
    exit(EXIT_FAILURE);
}

int parse_positive_int(const char *str, const char *progname)
{
    char *end;
    errno = 0;
    long val = strtol(str, &end, 10);

    if (errno == ERANGE)        /* poza zakresem long */
        usage(progname);
    if (end == str)             /* brak jakiejkolwiek cyfry */
        usage(progname);
    if (*end != '\0')           /* śmieci po liczbie, np. "5abc" */
        usage(progname);
    if (val <= 0 || val > INT_MAX)
        usage(progname);

    return (int)val;
}

int main(int argc, char **argv)
{
    if (argc != 2)
        usage(argv[0]);

    int s = parse_positive_int(argv[1], argv[0]);
    printf("s = %d\n", s);
    return EXIT_SUCCESS;
}

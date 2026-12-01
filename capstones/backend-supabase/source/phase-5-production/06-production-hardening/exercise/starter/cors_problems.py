"""Exercise 06: the production rule for CORS_ORIGINS as a function that lists the problems."""
from urllib.parse import urlparse


def cors_problems(value):
    """value is the text of CORS_ORIGINS: origins separated by commas. An empty list means it is fine."""
    found = []
    origins = [item.strip() for item in value.split(",") if item.strip()]
    # TODO 1: with no origin at all, add "no origin set"
    for origin in origins:
        # TODO 2: for "*" add f"wildcard: {origin}" and continue with the next origin
        parts = urlparse(origin)
        # TODO 3: when the scheme is not "https" add f"not https: {origin}"
        # TODO 4: when the host name is localhost or 127.0.0.1 add f"local address: {origin}"
        # TODO 5: when the URL has a path (anything after the host and port) add f"not an origin: {origin}"
    return found


if __name__ == "__main__":
    for case in ("https://app.example.com", "*", "http://localhost:4200", "https://a.example.com/path", ""):
        print(f"{case!r}: {cors_problems(case)}")

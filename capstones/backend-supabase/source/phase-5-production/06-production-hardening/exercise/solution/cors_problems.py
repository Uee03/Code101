"""Exercise 06: the production rule for CORS_ORIGINS as a function that lists the problems."""
from urllib.parse import urlparse


def cors_problems(value):
    """value is the text of CORS_ORIGINS: origins separated by commas. An empty list means it is fine."""
    found = []
    origins = [item.strip() for item in value.split(",") if item.strip()]
    if not origins:
        found.append("no origin set")
    for origin in origins:
        if origin == "*":
            found.append(f"wildcard: {origin}")
            continue
        parts = urlparse(origin)
        if parts.scheme != "https":
            found.append(f"not https: {origin}")
        if parts.hostname in ("localhost", "127.0.0.1"):
            found.append(f"local address: {origin}")
        if parts.path:
            found.append(f"not an origin: {origin}")
    return found


if __name__ == "__main__":
    for case in ("https://app.example.com", "*", "http://localhost:4200", "https://a.example.com/path", ""):
        print(f"{case!r}: {cors_problems(case)}")

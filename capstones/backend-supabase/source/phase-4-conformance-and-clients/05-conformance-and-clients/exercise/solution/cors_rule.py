"""Exercise 05: the CORS rule of the API as two small functions."""

ALLOWED = ["http://localhost:4200", "http://localhost:5173"]


def cors_headers(origin):
    """The CORS response headers for a request that carries this Origin header (None when it carries none)."""
    if origin is None or origin not in ALLOWED:
        return {}
    return {"Access-Control-Allow-Origin": origin, "Vary": "Origin"}


def preflight_status(origin):
    """The status of an OPTIONS preflight request."""
    return 204 if origin in ALLOWED else 403


if __name__ == "__main__":
    for origin in (None, "http://localhost:4200", "http://localhost:5173", "http://evil.example", "http://localhost:4200.evil.example"):
        print(origin, cors_headers(origin), preflight_status(origin))

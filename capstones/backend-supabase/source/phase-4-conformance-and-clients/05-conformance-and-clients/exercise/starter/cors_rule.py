"""Exercise 05: the CORS rule of the API as two small functions."""

ALLOWED = ["http://localhost:4200", "http://localhost:5173"]


def cors_headers(origin):
    """The CORS response headers for a request that carries this Origin header (None when it carries none)."""
    # TODO 1: no Origin header (a phone app, a desktop app, curl): return an empty dict
    # TODO 2: an origin that is not in ALLOWED: return an empty dict (the browser then blocks the answer)
    # TODO 3: an allowed origin: return {"Access-Control-Allow-Origin": origin, "Vary": "Origin"} (never "*")
    return None


def preflight_status(origin):
    """The status of an OPTIONS preflight request."""
    # TODO 4: 204 for an allowed origin, 403 for anything else
    return None


if __name__ == "__main__":
    for origin in (None, "http://localhost:4200", "http://localhost:5173", "http://evil.example", "http://localhost:4200.evil.example"):
        print(origin, cors_headers(origin), preflight_status(origin))

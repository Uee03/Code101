FROM mcr.microsoft.com/devcontainers/python:3.13-bookworm
# The base image ships its own pytest in /usr/local/py-utils/bin, which comes first on PATH.
# Put /usr/local/bin first so the pinned version installed below is the one that runs.
ENV PATH=/usr/local/bin:${PATH}
COPY requirements-dev.txt /tmp/requirements-dev.txt
RUN pip install --no-cache-dir -r /tmp/requirements-dev.txt \
    && rm /tmp/requirements-dev.txt

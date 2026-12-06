# Repo rules

These instructions apply throughout the `openboard` repository.

## Model preferences

- Use Opus for planning.
- Use Sonnet for implementation and tests.
- Apply these preferences when the client supports model selection or
  subagent routing. Otherwise, continue with the active model.

## Building a Windows port of Openboard

We are building a port of the Openboard app for the Windows Platform

1. It is not a clone of the Mac app.
2. We follow Windows platform guideance and do not try to port in Mac specific features.

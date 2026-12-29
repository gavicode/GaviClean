# Changelog

## Unreleased

- Cleanup checks again, right before deleting each file or empty folder, that the scanned folder is
  still in the same place and that no folder on the way was replaced by a shortcut (junction or
  symbolic link) after the scan. Before, a swapped folder could make an elevated cleanup
  delete files somewhere else.
- `powercfg`, `defrag` and `explorer` are called by their full path, so a program with the same name
  next to OtimizaPC is never started in their place.
- Automatic tests, security analysis of the code (CodeQL) and zero compiler warnings on every change.
- The READMEs and images no longer say that a cleanup can be undone: deleted files do not come back.
- Security policy with a private contact and an answer time.

## First version (2026-09-14)

Cleanup, duplicate finder, leftover scanner, disk space analyzer and performance settings for Windows.

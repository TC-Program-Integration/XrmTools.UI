# Contributing to XrmTools.UI

Thanks for working on this project. This guide covers how changes get in.

## Branches and pull requests

- `main` is the protected branch. Do not push directly to it.
- Create a branch for each change, for example `feature/short-name` or `fix/short-name`.
- Open a pull request into `main` and request a review before merging.
- Keep pull requests small and focused on one change. Describe what changed and why.

## Before you open a pull request

- This kit is compiled into several XrmToolBox plugins. A change here affects all of them. Note the affected plugins in the pull request and test at least one.
- See the README for build steps.

- Do not commit secrets, tokens, environment URLs with credentials, or real personal data.
- Keep generated output (build folders, `.out`, `dist`) out of git unless the project says otherwise.

## Review

- At least one approving review is expected before merge.
- Reviewers check correctness, tests, and whether the change fits the project's structure.
- Resolve review comments in the same pull request, or explain in the thread why you did not.

## Questions

Open an issue in this repository.